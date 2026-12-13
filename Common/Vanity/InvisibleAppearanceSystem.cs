using Terraria;
using Terraria.Graphics;
using Terraria.Graphics.Renderers;
using Terraria.ModLoader;

namespace EquipmentVanitySwitch.Common.Vanity;

// Keep invisibility disabled only for this player's complete local draw call.
// This lets vanilla and other mods build every player layer normally.
public sealed class InvisibleAppearanceSystem : ModSystem
{
    public override void Load()
    {
        if (!Main.dedServ)
            On_LegacyPlayerRenderer.DrawPlayerFull += DrawPlayerFull;
    }

    public override void Unload()
    {
        if (!Main.dedServ)
            On_LegacyPlayerRenderer.DrawPlayerFull -= DrawPlayerFull;
        InvisibleAppearanceCompatibility.Reset();
    }

    private static void DrawPlayerFull(On_LegacyPlayerRenderer.orig_DrawPlayerFull orig,
        LegacyPlayerRenderer self, Camera camera, Player drawPlayer)
    {
        if (drawPlayer.whoAmI != Main.myPlayer)
        {
            orig(self, camera, drawPlayer);
            return;
        }

        InvisibleAppearancePlayer player = drawPlayer.GetModPlayer<InvisibleAppearancePlayer>();
        if (!player.IsInvisibleDraw(drawPlayer))
        {
            orig(self, camera, drawPlayer);
            return;
        }

        bool wasInvisible = drawPlayer.invis;
        float existingOpacity = 1f;

        // If QoT wrapped this call first, it has already cleared invis and will
        // apply its slider in DrawEffects. EVS removes that multiplier later.
        if (!wasInvisible && player.ObservedInvisible)
        {
            if (player.HasInvisibleDrawScope)
                existingOpacity = player.CurrentExistingOpacity;
            else if (InvisibleAppearanceCompatibility.TryGetOpacity(out float qotOpacity))
                existingOpacity = qotOpacity;
        }

        player.BeginInvisibleDraw(existingOpacity);
        try
        {
            drawPlayer.invis = false;
            orig(self, camera, drawPlayer);
        }
        finally
        {
            drawPlayer.invis = wasInvisible || player.ObservedInvisible;
            player.EndInvisibleDraw();
        }
    }
}
