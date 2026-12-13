using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace EquipmentVanitySwitch.Common.Vanity;

// Keep the active SpriteBatch, render targets and native shaders untouched.
// Only a single EVS-owned texture is uploaded. No GPU readback of the scene.
internal sealed class InvisibleOutline
{
    private const int MaxSourcePixels = 512 * 1024;
    private const int MaxCachedPixels = 8 * 1024 * 1024;
    private const int MaxSources = 512;
    private const int MaxLayers = 128;
    private const int Size = InvisibleOutlineMask.Size;
    private static InvisibleOutline current;
    private static int rebirthSlot = -1;
    private static Asset<Texture2D> rebirthWings;

    // Calamity registers a blank wing sprite. Its child layer submits the
    // actual nine-frame sprite, with its own frame, direction and dye.
    internal static void LoadWingSource(Mod mod)
    {
        const string path = "CalamityMod/Items/Accessories/Wings/WingsofRebirth_Wings_Real";
        try
        {
            if (!ModLoader.TryGetMod("CalamityMod", out var calamity) || !ModContent.HasAsset(path))
                return;

            int slot = EquipLoader.GetEquipSlot(calamity, "WingsofRebirth", EquipType.Wings);
            if (slot <= 0)
                return;

            rebirthWings = ModContent.Request<Texture2D>(path, AssetRequestMode.AsyncLoad);
            rebirthSlot = slot;
        }
        catch (Exception error)
        {
            mod.Logger.Warn($"Wings of Rebirth outline unavailable: {error.GetType().Name}");
        }
    }

    internal static void UnloadWingSource()
    {
        // The asset belongs to Calamity. Only drop our reference.
        rebirthWings = null;
        rebirthSlot = -1;
    }

    private readonly InvisibleOutlineMask mask = new();
    private readonly InvisibleOutlineCache<Texture2D> sources = new(MaxSources, MaxCachedPixels);
    private readonly HashSet<Texture2D> silhouette = new(32, ReferenceEqualityComparer.Instance);
    private Color[] scratch = Array.Empty<Color>();
    private Texture2D edge;
    private readonly uint[] uploaded = new uint[Size * Size];
    private ulong lastUpdate = ulong.MaxValue;
    private int reads;
    private bool disabled;

    internal static void Release()
    {
        Texture2D owned = current?.edge;
        current = null;
        if (owned != null)
            Main.QueueMainThreadAction(owned.Dispose);
    }

    internal static bool TryAppend(ref PlayerDrawSet info, Color color, Mod mod, bool wings, bool weapon)
    {
        current ??= new InvisibleOutline();
        if (current.disabled)
            return false;

        try
        {
            return current.Append(ref info, color, wings, weapon);
        }
        catch (Exception error)
        {
            // A device/upload failure should not interrupt normal opacity or
            // keep throwing on every frame. Retry on the next world load.
            current.disabled = true;
            mod.Logger.Warn($"[EVS][INVIS] Outline unavailable for this world: {error.GetType().Name}");
            return false;
        }
    }

    private byte[] GetAlpha(Texture2D texture)
    {
        if (texture == null || texture.IsDisposed || texture is RenderTarget2D ||
            texture.Format != SurfaceFormat.Color)
            return null;

        if (sources.TryGet(texture, lastUpdate, out byte[] alpha))
            return alpha;

        // Bound cold-cache readbacks, including under frame interpolation.
        long pixels = (long)texture.Width * texture.Height;
        if (pixels <= 0 || pixels > MaxSourcePixels || reads >= 4 ||
            !sources.MakeRoom((int)pixels, lastUpdate))
            return null;

        reads++;
        int count = (int)pixels;
        if (scratch.Length < count)
            scratch = new Color[count];

        try
        {
            texture.GetData(0, null, scratch, 0, count);
        }
        catch (Exception)
        {
            sources.Add(texture, null, lastUpdate);
            return null;
        }

        alpha = new byte[count];
        for (int i = 0; i < count; i++)
            alpha[i] = scratch[i].A;

        sources.Add(texture, alpha, lastUpdate);
        return alpha;
    }

    // Use the current visual slots (including vanity), never the inventory.
    // A source only contributes if its sprite is also in this frame's draw list.
    private void CollectSources(ref PlayerDrawSet info, bool wings, bool weapon)
    {
        silhouette.Clear();
        Player player = info.drawPlayer;
        var skin = TextureAssets.Players;
        if (skin != null && (uint)info.skinVar < (uint)skin.GetLength(0))
            for (int part = 0; part < skin.GetLength(1); part++)
                Include(skin[info.skinVar, part]);

        IncludeSlot(TextureAssets.PlayerHair, player.hair, allowZero: true);
        IncludeSlot(TextureAssets.PlayerHairAlt, player.hair, allowZero: true);
        IncludeSlot(TextureAssets.ArmorHead, player.head);
        int[] back = ArmorIDs.Head.Sets.FrontToBackID;
        if (player.head > 0 && back != null && player.head < back.Length)
            IncludeSlot(TextureAssets.ArmorHead, back[player.head]);

        IncludeSlot(TextureAssets.ArmorBody, player.body);
        IncludeSlot(TextureAssets.ArmorBodyComposite, player.body);
        IncludeSlot(TextureAssets.ArmorArm, player.body);
        IncludeSlot(TextureAssets.FemaleBody, player.body);
        IncludeSlot(TextureAssets.ArmorLeg, player.legs);
        IncludeSlot(TextureAssets.AccShoes, player.shoe);
        if (wings)
        {
            IncludeSlot(TextureAssets.Wings, player.wings);
            if (player.wings > 0 && player.wings == rebirthSlot)
                Include(rebirthWings);
        }

        // Only the held sprite, never its shots, trails or the entire item atlas.
        if (weapon && info.heldItem is { type: > 0, damage: > 0 } held)
            IncludeSlot(TextureAssets.Item, held.type);
    }

    private void IncludeSlot(Asset<Texture2D>[] assets, int slot, bool allowZero = false)
    {
        if (assets != null && slot >= (allowZero ? 0 : 1) && slot < assets.Length)
            Include(assets[slot]);
    }

    private void Include(Asset<Texture2D> asset)
    {
        if (asset?.State == AssetState.Loaded && asset.Value is { } texture)
            silhouette.Add(texture);
    }

    private bool Append(ref PlayerDrawSet info, Color color, bool wings, bool weapon)
    {
        if (lastUpdate != Main.GameUpdateCount)
        {
            lastUpdate = Main.GameUpdateCount;
            reads = 0;
        }

        Vector2 center = info.Center - Main.screenPosition;
        Vector2 origin = new(MathF.Floor(center.X) - Size / 2, MathF.Floor(center.Y) - Size / 2);
        List<DrawData> cache = info.DrawDataCache;
        CollectSources(ref info, wings, weapon);
        mask.Clear();
        int layers = 0;
        for (int i = 0; i < cache.Count && layers < MaxLayers; i++)
        {
            DrawData item = cache[i];
            if (item.color.A == 0 || !silhouette.Contains(item.texture))
                continue;

            layers++;
            Texture2D texture = item.texture;
            byte[] alpha = GetAlpha(texture);
            if (alpha == null)
                continue;

            Rectangle rect = item.sourceRect ?? texture.Bounds;
            if (rect.Width <= 0 || rect.Height <= 0)
                continue;

            Vector2 position = item.position;
            Vector2 scale = item.scale;
            if (item.useDestinationRectangle)
            {
                Rectangle dest = item.destinationRectangle;
                position = new Vector2(dest.X, dest.Y);
                scale = new Vector2((float)dest.Width / rect.Width, (float)dest.Height / rect.Height);
            }

            mask.Add(alpha, texture.Width, rect.X, rect.Y, rect.Width, rect.Height,
                position.X - origin.X, position.Y - origin.Y, item.origin.X, item.origin.Y,
                scale.X, scale.Y, item.rotation, (item.effect & SpriteEffects.FlipHorizontally) != 0,
                (item.effect & SpriteEffects.FlipVertically) != 0);
        }

        if (!mask.BuildEdge())
            return false;

        bool create = edge == null || edge.IsDisposed;
        if (create)
            edge = new Texture2D(Main.instance.GraphicsDevice, Size, Size, false, SurfaceFormat.Color);

        // Walking across the screen and changing tint do not necessarily
        // change the silhouette. In that case reuse the GPU copy.
        if (create || !mask.Pixels.AsSpan().SequenceEqual(uploaded))
        {
            edge.SetData(mask.Pixels);
            mask.Pixels.CopyTo(uploaded, 0);
        }

        cache.Add(new DrawData(edge, origin, null, color, 0f, Vector2.Zero, 1f, SpriteEffects.None));
        return true;
    }
}
