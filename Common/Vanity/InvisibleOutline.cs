using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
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

    private readonly InvisibleOutlineMask mask = new();
    private readonly Dictionary<Texture2D, byte[]> sources = new();
    private Color[] scratch = Array.Empty<Color>();
    private Texture2D edge;
    private readonly uint[] uploaded = new uint[Size * Size];
    private int cachedPixels;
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

    internal static bool TryAppend(ref PlayerDrawSet info, Color color, Mod mod)
    {
        current ??= new InvisibleOutline();
        if (current.disabled)
            return false;

        try
        {
            return current.Append(ref info, color);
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

        if (sources.TryGetValue(texture, out byte[] alpha))
            return alpha;

        // Bound cold-cache readbacks, including under frame interpolation.
        long pixels = (long)texture.Width * texture.Height;
        if (pixels <= 0 || pixels > MaxSourcePixels || cachedPixels + pixels > MaxCachedPixels ||
            sources.Count >= MaxSources || reads >= 4)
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
            sources.Add(texture, null);
            return null;
        }

        alpha = new byte[count];
        for (int i = 0; i < count; i++)
            alpha[i] = scratch[i].A;

        sources.Add(texture, alpha);
        cachedPixels += count;
        return alpha;
    }

    private bool Append(ref PlayerDrawSet info, Color color)
    {
        if (lastUpdate != Main.GameUpdateCount)
        {
            lastUpdate = Main.GameUpdateCount;
            reads = 0;
        }

        Vector2 center = info.Center - Main.screenPosition;
        Vector2 origin = new(MathF.Floor(center.X) - Size / 2, MathF.Floor(center.Y) - Size / 2);
        List<DrawData> cache = info.DrawDataCache;
        mask.Clear();
        for (int i = 0; i < Math.Min(cache.Count, MaxLayers); i++)
        {
            DrawData item = cache[i];
            if (item.color.A == 0)
                continue;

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
