using System;
using EquipmentVanitySwitch.Common.Vanity;

internal static class InvisibleAppearancePolicyTests
{
    private static int total;
    private static int failures;

    private static void Check(bool pass, string name)
    {
        total++;
        if (!pass)
        {
            failures++;
            Console.WriteLine("FAIL: " + name);
        }
    }

    private static bool Near(float actual, float expected) => Math.Abs(actual - expected) < 0.0001f;

    public static int Main()
    {
        Check(InvisibleAppearancePolicy.DefaultOpacityPercent == 30, "30 percent default");
        Check(InvisibleAppearancePolicy.OpacityStepPercent == 5, "five percent step");
        Check(InvisibleAppearancePolicy.NormalizeOpacityPercent(-10) == 0, "lower bound");
        Check(InvisibleAppearancePolicy.NormalizeOpacityPercent(0) == 0, "zero opacity");
        Check(InvisibleAppearancePolicy.NormalizeOpacityPercent(2) == 0, "round down below midpoint");
        Check(InvisibleAppearancePolicy.NormalizeOpacityPercent(3) == 5, "round up above midpoint");
        Check(InvisibleAppearancePolicy.NormalizeOpacityPercent(42) == 40, "nearest five below midpoint");
        Check(InvisibleAppearancePolicy.NormalizeOpacityPercent(43) == 45, "nearest five above midpoint");
        Check(InvisibleAppearancePolicy.NormalizeOpacityPercent(100) == 100, "upper bound");
        Check(InvisibleAppearancePolicy.NormalizeOpacityPercent(120) == 100, "clamp above upper bound");
        Check(Near(InvisibleAppearancePolicy.GetOpacityFactor(30), 0.3f), "default opacity factor");
        Check(Near(InvisibleAppearancePolicy.GetCorrectionFactor(30, 0.3f), 1f), "QoT default is not applied twice");
        Check(Near(InvisibleAppearancePolicy.GetCorrectionFactor(50, 0.3f), 5f / 3f), "EVS overrides QoT opacity");
        Check(Near(InvisibleAppearancePolicy.GetCorrectionFactor(50, 1f), 0.5f), "opacity without upstream adjustment");
        Check(Near(InvisibleAppearancePolicy.GetCorrectionFactor(0, 0.3f), 0f), "zero opacity overrides QoT");
        Check(Near(InvisibleAppearancePolicy.GetOutlineCorrectionFactor(0.3f), 10f / 3f), "outline remains full opacity after QoT");
        Check(Near(InvisibleAppearancePolicy.GetOutlineCorrectionFactor(0f), 1f), "no upstream outline adjustment");
        Check(InvisibleAppearancePolicy.ScaleChannel(200, 0.5f) == 100, "channel scaling");
        Check(InvisibleAppearancePolicy.ScaleChannel(255, 0.5f) == 128, "rounded channel scaling");
        Check(InvisibleAppearancePolicy.ScaleChannel(200, 2f) == 255, "channel saturation");
        Check(InvisibleAppearancePolicy.ScaleChannel(200, 0f) == 0, "zero channel");
        Check(InvisibleAppearancePolicy.ScaleChannel(200, float.NaN) == 0, "invalid factor fails closed");
        Check(InvisibleAppearancePolicy.ShouldReveal(true, true, false, false), "local invisible full player draw");
        Check(!InvisibleAppearancePolicy.ShouldReveal(false, true, false, false), "remote player unchanged");
        Check(!InvisibleAppearancePolicy.ShouldReveal(true, false, false, false), "visible player unchanged");
        Check(!InvisibleAppearancePolicy.ShouldReveal(true, true, true, false), "afterimages unchanged");
        Check(!InvisibleAppearancePolicy.ShouldReveal(true, true, false, true), "map/head-only draw unchanged");

        Console.WriteLine($"Invisible appearance policy: {total - failures}/{total} PASS");
        return failures == 0 ? 0 : 1;
    }
}
