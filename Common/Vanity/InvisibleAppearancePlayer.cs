using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace EquipmentVanitySwitch.Common.Vanity;

public sealed class InvisibleAppearancePlayer : ModPlayer
{
    internal float Correction;
    internal ArmorStealthPass Vortex;
    internal ArmorStealthPass Shroomite;
    internal bool ObservedInvisible { get; private set; }
    private ulong nextReport;

    public override void PostUpdate()
    {
        if (!Main.dedServ && ReferenceEquals(Player, Main.LocalPlayer))
            ObservedInvisible = Player.invis;
    }

    private bool IsBody(ref PlayerDrawSet info) =>
        ReferenceEquals(info.drawPlayer, Player) &&
        InvisibleAppearancePolicy.ShouldReveal(ReferenceEquals(Player, Main.LocalPlayer),
            Correction > 0f || Vortex.Applied || Shroomite.Applied, info.shadow != 0f, info.headOnlyRender);

    public override void DrawEffects(PlayerDrawSet drawInfo, ref float r, ref float g, ref float b,
        ref float a, ref bool fullBright)
    {
        // Counteract QoT only in its own multiplier pipeline. Applying the
        // inverse to the final cache would brighten unrelated custom layers.
        Vortex.BeginLayers();
        Shroomite.BeginLayers();
        if (Correction <= 1f || !IsBody(ref drawInfo))
            return;

        r *= Correction;
        g *= Correction;
        b *= Correction;
        a *= Correction;
    }

    public override void TransformDrawData(ref PlayerDrawSet drawInfo)
    {
        if (!InvisibleAppearanceSystem.DeferredToOtc)
            ApplyBody(ref drawInfo);
    }

    // PlayerDrawSet is a value type. Only the shared draw cache is edited.
    internal static void RenderAfterEquipment(PlayerDrawSet info, bool preferOtc, int opacity,
        bool outline, Color color, bool debug)
    {
        if (info.drawPlayer.TryGetModPlayer(out InvisibleAppearancePlayer player))
            player.ApplyBody(ref info, preferOtc, opacity, outline, color, debug);
    }

    private void ApplyBody(ref PlayerDrawSet drawInfo, bool preferOtc = false, int opacity = 0,
        bool outline = false, Color color = default, bool debug = false)
    {
        if (!IsBody(ref drawInfo) || drawInfo.DrawDataCache == null)
            return;

        (bool Wings, bool Weapon) parts;
        if (preferOtc)
            parts = InvisibleAppearanceSystem.OtcParts;
        else
        {
            var config = ModContent.GetInstance<EVSClientConfig>();
            parts = (config.OutlineInvisibleWings, config.OutlineInvisibleWeapon);
            opacity = config.InvisiblePlayerOpacity;
            outline = config.ShowInvisibleOutline;
            color = config.InvisibleOutlineColor;
            debug = config.DebugMode;
        }
        var cache = drawInfo.DrawDataCache;
        int count = cache.Count;
        int percent = InvisibleAppearancePolicy.NormalizeOpacityPercent(opacity);
        float requested = InvisibleAppearancePolicy.GetOpacityFactor(percent);

        // Sample before fading, append after every original index. OTC records
        // layer identities by index and texture before this callback.
        bool outlined = outline && color.A > 0 &&
            InvisibleOutline.TryAppend(ref drawInfo, color, Mod, parts.Wings, parts.Weapon);
        if (percent != 100)
        {
            for (int i = 0; i < count; i++)
            {
                DrawData item = cache[i];
                float factor = InvisibleAppearancePolicy.LayerFactor(requested, item.color.A);
                if (factor == 1f)
                    continue;

                item.color = ScaleColor(item.color, factor);
                if (percent == 0)
                    item.shader = 0;
                cache[i] = item;
            }
        }

        if (debug && Main.GameUpdateCount >= nextReport)
        {
            nextReport = Main.GameUpdateCount + 300;
            Mod.Logger.Info($"[EVS][INVIS] tick={Main.GameUpdateCount} opacity={percent}% " +
                $"invis={Correction > 0f} vortex={Vortex.Applied} shroomite={Shroomite.Applied} stealth={Player.stealth:0.###} " +
                $"qotCorrection={System.Math.Max(1f, Correction):0.###} layers={count} " +
                $"otc={preferOtc} outline={outline} appended={outlined}");
        }
    }

    private static Color ScaleColor(Color color, float factor) => new(
        InvisibleAppearancePolicy.ScaleChannel(color.R, factor),
        InvisibleAppearancePolicy.ScaleChannel(color.G, factor),
        InvisibleAppearancePolicy.ScaleChannel(color.B, factor),
        InvisibleAppearancePolicy.ScaleChannel(color.A, factor));
}
