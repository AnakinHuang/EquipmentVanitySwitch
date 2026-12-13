using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.Graphics;
using Terraria.Graphics.Renderers;
using Terraria.ModLoader;

namespace EquipmentVanitySwitch.Common.Vanity;

public sealed class InvisibleAppearanceSystem : ModSystem
{
    public override void Load()
    {
        if (!Main.dedServ)
        {
            On_LegacyPlayerRenderer.DrawPlayerFull += DrawPlayerFull;
            VortexDrawHook.Install(Mod);
        }
    }

    // null means EVS owns the settings. An explicit false from OTC bypasses
    // the entire draw scope, including potion correction and both armor hooks.
    private static Func<bool?> otcControl;
    private static Func<(bool Wings, bool Weapon)> otcParts;
    internal static (bool Wings, bool Weapon) OtcParts => otcParts?.Invoke() ?? (true, false);
    private static bool ControlEnabled() =>
        otcControl?.Invoke() ?? ModContent.GetInstance<EVSClientConfig>().EnableInvisibleSelf;

    internal static bool DeferredToOtc { get; private set; }

    public override void PostSetupContent()
    {
        if (Main.dedServ)
            return;
        InvisibleOutline.LoadWingSource(Mod);
        if (!ModLoader.TryGetMod("ProjectileEffectOpacity", out var otc))
            return;

        // Register once. Older OTC builds return null and EVS keeps its normal pass.
        try
        {
            Action<PlayerDrawSet, bool, int, bool, Color, bool> render = InvisibleAppearancePlayer.RenderAfterEquipment;
            var control = otc.Call("GetInvisibleSelfControlV1") as Func<bool?>;
            DeferredToOtc = otc.Call("RegisterInvisibleSelfV1", Mod, render) is true;
            if (DeferredToOtc)
            {
                otcControl = control;
                otcParts = otc.Call("GetInvisibleOutlinePartsV1") as Func<(bool, bool)>;
            }
        }
        catch (Exception error)
        {
            Mod.Logger.Warn($"[EVS] Retaining local invisibility pass: {error.GetType().Name}");
        }
    }

    public override void OnWorldUnload() => InvisibleOutline.Release();

    public override void Unload()
    {
        try
        {
            otcControl = null;
            otcParts = null;
            DeferredToOtc = false;
            if (!Main.dedServ)
                On_LegacyPlayerRenderer.DrawPlayerFull -= DrawPlayerFull;
        }
        finally
        {
            try
            {
                VortexDrawHook.Uninstall();
            }
            finally
            {
                InvisibleAppearanceCompatibility.Reset();
                InvisibleOutline.UnloadWingSource();
                InvisibleOutline.Release();
            }
        }
    }

    private static void DrawPlayerFull(On_LegacyPlayerRenderer.orig_DrawPlayerFull orig,
        LegacyPlayerRenderer self, Camera camera, Player drawPlayer)
    {
        if (Main.gameMenu || drawPlayer == null || !ReferenceEquals(drawPlayer, Main.LocalPlayer) ||
            !drawPlayer.active || drawPlayer.dead || drawPlayer.ghost || !ControlEnabled() ||
            !drawPlayer.TryGetModPlayer(out InvisibleAppearancePlayer player))
        {
            orig(self, camera, drawPlayer);
            return;
        }

        // If QoT is outside EVS it temporarily hides the real flag. Never infer
        // invisibility or a multiplier from its settings or an old update alone.
        float applied = 1f;
        bool invisible = drawPlayer.invis || player.Correction != 0f ||
            (player.ObservedInvisible && InvisibleAppearanceCompatibility.TryGetActiveOpacity(drawPlayer, out applied));
        var previous = player.Vortex;
        var previousShroomite = player.Shroomite;
        player.Shroomite = ArmorStealthPass.ForShroomite(VortexDrawHook.ShroomiteReady,
            drawPlayer.shroomiteStealth, drawPlayer.stealth);
        player.Vortex = new ArmorStealthPass(VortexDrawHook.Ready, drawPlayer.setVortex, drawPlayer.vortexStealthActive);
        try
        {
            if (!invisible)
            {
                orig(self, camera, drawPlayer);
                return;
            }

            using var scope = new InvisibleDrawScope(ref drawPlayer.invis, ref player.Correction, applied);
            orig(self, camera, drawPlayer);
        }
        finally
        {
            player.Vortex = previous;
            player.Shroomite = previousShroomite;
        }
    }
}
