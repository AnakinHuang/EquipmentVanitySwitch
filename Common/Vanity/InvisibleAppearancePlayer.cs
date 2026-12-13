using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace EquipmentVanitySwitch.Common.Vanity;

public sealed class InvisibleAppearancePlayer : ModPlayer
{
    internal float Correction;
    internal VortexDrawPass Vortex;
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
            Correction > 0f || Vortex.Applied, info.shadow != 0f, info.headOnlyRender);

    public override void DrawEffects(PlayerDrawSet drawInfo, ref float r, ref float g, ref float b,
        ref float a, ref bool fullBright)
    {
        // Counteract QoT only in its own multiplier pipeline. Applying the
        // inverse to the final cache would brighten unrelated custom layers.
        Vortex.BeginLayers();
        if (Correction <= 1f || !IsBody(ref drawInfo))
            return;

        r *= Correction;
        g *= Correction;
        b *= Correction;
        a *= Correction;
    }

    public override void TransformDrawData(ref PlayerDrawSet drawInfo)
    {
        if (!IsBody(ref drawInfo) || drawInfo.DrawDataCache == null)
            return;

        var config = ModContent.GetInstance<EVSClientConfig>();
        var cache = drawInfo.DrawDataCache;
        int count = cache.Count;
        int percent = InvisibleAppearancePolicy.NormalizeOpacityPercent(config.InvisiblePlayerOpacity);
        float requested = InvisibleAppearancePolicy.GetOpacityFactor(percent);

        // Sample before fading, append after every original index. OTC records
        // layer identities by index and texture before this callback.
        bool outlined = config.ShowInvisibleOutline && config.InvisibleOutlineColor.A > 0 &&
            InvisibleOutline.TryAppend(ref drawInfo, config.InvisibleOutlineColor, Mod);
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

        if (config.DebugMode && Main.GameUpdateCount >= nextReport)
        {
            nextReport = Main.GameUpdateCount + 300;
            Mod.Logger.Info($"[EVS][INVIS] tick={Main.GameUpdateCount} opacity={percent}% " +
                $"invis={Correction > 0f} vortex={Vortex.Applied} stealth={Player.stealth:0.###} " +
                $"qotCorrection={System.Math.Max(1f, Correction):0.###} layers={count} " +
                $"outline={config.ShowInvisibleOutline} appended={outlined}");
        }
    }

    private static Color ScaleColor(Color color, float factor) => new(
        InvisibleAppearancePolicy.ScaleChannel(color.R, factor),
        InvisibleAppearancePolicy.ScaleChannel(color.G, factor),
        InvisibleAppearancePolicy.ScaleChannel(color.B, factor),
        InvisibleAppearancePolicy.ScaleChannel(color.A, factor));
}
