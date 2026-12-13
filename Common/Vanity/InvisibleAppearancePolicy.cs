using System;

namespace EquipmentVanitySwitch.Common.Vanity;

internal static class InvisibleAppearancePolicy
{
    internal const int DefaultOpacityPercent = 30;
    internal const int OpacityStepPercent = 5;

    internal static int NormalizeOpacityPercent(int percent)
    {
        int clamped = Math.Clamp(percent, 0, 100);
        int steps = (int)Math.Round(clamped / (double)OpacityStepPercent, MidpointRounding.AwayFromZero);
        return Math.Clamp(steps * OpacityStepPercent, 0, 100);
    }

    internal static float GetOpacityFactor(int percent) =>
        NormalizeOpacityPercent(percent) / 100f;

    // QoT applies its own configured opacity in DrawEffects before EVS transforms
    // the completed draw cache. Divide it back out so the EVS value wins rather
    // than multiplying two independent transparency settings together.
    internal static float GetCorrectionFactor(int targetPercent, float existingOpacity)
    {
        float target = GetOpacityFactor(targetPercent);
        return float.IsFinite(existingOpacity) && existingOpacity > 0f
            ? target / existingOpacity
            : target;
    }

    // The outline stays visible even when the character opacity is set to zero.
    internal static float GetOutlineCorrectionFactor(float existingOpacity) =>
        float.IsFinite(existingOpacity) && existingOpacity > 0f
            ? 1f / existingOpacity
            : 1f;

    internal static byte ScaleChannel(byte channel, float factor)
    {
        if (!float.IsFinite(factor) || factor <= 0f)
            return 0;

        double scaled = channel * (double)factor;
        if (scaled >= byte.MaxValue)
            return byte.MaxValue;
        if (scaled <= 0d)
            return 0;

        return (byte)Math.Round(scaled, MidpointRounding.AwayFromZero);
    }

    internal static bool ShouldReveal(bool isLocalPlayer, bool isInvisible, bool isShadow, bool isHeadOnly) =>
        isLocalPlayer && isInvisible && !isShadow && !isHeadOnly;
}
