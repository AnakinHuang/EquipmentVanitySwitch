using Terraria;
using Terraria.Graphics;
using Terraria.Graphics.Renderers;
using Terraria.ModLoader;

namespace EquipmentVanitySwitch.Common.Vanity;

public sealed class InvisibleAppearanceSystem : ModSystem
{
    public override void Load()
    {
        if (!Main.dedServ)
            On_LegacyPlayerRenderer.DrawPlayerFull += DrawPlayerFull;
    }

    public override void OnWorldUnload() => InvisibleOutline.Release();

    public override void Unload()
    {
        try
        {
            if (!Main.dedServ)
                On_LegacyPlayerRenderer.DrawPlayerFull -= DrawPlayerFull;
        }
        finally
        {
            InvisibleAppearanceCompatibility.Reset();
            InvisibleOutline.Release();
        }
    }

    private static void DrawPlayerFull(On_LegacyPlayerRenderer.orig_DrawPlayerFull orig,
        LegacyPlayerRenderer self, Camera camera, Player drawPlayer)
    {
        if (Main.gameMenu || drawPlayer == null || !ReferenceEquals(drawPlayer, Main.LocalPlayer) ||
            !drawPlayer.active || drawPlayer.dead || !drawPlayer.TryGetModPlayer(out InvisibleAppearancePlayer player))
        {
            orig(self, camera, drawPlayer);
            return;
        }

        // If QoT is outside EVS it temporarily hides the real flag. Never infer
        // invisibility or a multiplier from its settings or an old update alone.
        float applied = 1f;
        if (!drawPlayer.invis && player.Correction == 0f &&
            !(player.ObservedInvisible && InvisibleAppearanceCompatibility.TryGetActiveOpacity(drawPlayer, out applied)))
        {
            orig(self, camera, drawPlayer);
            return;
        }

        using var scope = new InvisibleDrawScope(ref drawPlayer.invis, ref player.Correction, applied);
        orig(self, camera, drawPlayer);
    }
}
