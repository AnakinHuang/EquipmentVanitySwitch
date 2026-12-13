using System;

namespace EquipmentVanitySwitch.Common.Vanity;

internal static class InvisibleAppearancePolicy
{
    internal const int DefaultOpacityPercent = 65;
    internal const int OpacityStepPercent = 5;

    internal static int NormalizeOpacityPercent(int percent) =>
        (Math.Clamp(percent, 0, 200) + OpacityStepPercent / 2) / OpacityStepPercent * OpacityStepPercent;

    internal static float GetOpacityFactor(int percent) =>
        NormalizeOpacityPercent(percent) / 100f;

    // Only undo an active QoT DrawEffects multiplier, before byte conversion.
    internal static float QotCorrection(float applied) =>
        float.IsFinite(applied) && applied >= 0.01f && applied <= 1f ? 1f / applied : 1f;

    // Preserve premultiplied color ratios at the alpha ceiling. Leave fully
    // opaque and additive (zero alpha) layers alone when boosting.
    internal static float LayerFactor(float requested, byte alpha) =>
        requested <= 1f ? requested : alpha == 0 ? 1f : Math.Min(requested, 255f / alpha);

    internal static byte ScaleChannel(byte channel, float factor)
    {
        if (!float.IsFinite(factor) || factor <= 0f)
            return 0;

        return (byte)Math.Min(255f, channel * factor + 0.5f);
    }

    // Wearing Shroomite alone is insufficient. Movement restores stealth to 1.
    internal static bool ShroomiteActive(bool equipped, float stealth) =>
        equipped && stealth >= 0f && stealth < 1f;

    internal static bool ShouldReveal(bool isLocalPlayer, bool isInvisible, bool isShadow, bool isHeadOnly) =>
        isLocalPlayer && isInvisible && !isShadow && !isHeadOnly;
}

// The two references belong to this precise renderer invocation. Nested calls
// restore their caller's temporary values even during exception unwinding.
internal readonly ref struct InvisibleDrawScope
{
    private readonly ref bool invis;
    private readonly ref float correction;
    private readonly bool savedInvis;
    private readonly float savedCorrection;

    internal InvisibleDrawScope(ref bool invis, ref float correction, float appliedOpacity)
    {
        this.invis = ref invis;
        this.correction = ref correction;
        savedInvis = invis;
        savedCorrection = correction;
        invis = false;
        if (correction == 0f)
            correction = InvisibleAppearancePolicy.QotCorrection(appliedOpacity);
    }

    public void Dispose()
    {
        invis = savedInvis;
        correction = savedCorrection;
    }
}

// A candidate becomes active only if vanilla actually selects its armor
// branch for this body. Other stealth sources and the inactive set pass through.
internal struct ArmorStealthPass
{
    internal bool Armed { get; }
    internal bool Applied { get; private set; }

    internal ArmorStealthPass(bool available, bool equipped, bool active) : this(available, equipped && active) { }

    private ArmorStealthPass(bool available, bool active)
    {
        Armed = available && active;
        Applied = false;
    }

    internal static ArmorStealthPass ForShroomite(bool available, bool equipped, float stealth) =>
        new(available, InvisibleAppearancePolicy.ShroomiteActive(equipped, stealth));

    internal void BeginLayers() => Applied = false;

    internal float Resolve(float native, bool shadow, bool headOnly)
    {
        Applied = Armed && !shadow && !headOnly && native >= 0f && native <= 1f;
        return Applied ? 1f : native;
    }
}
