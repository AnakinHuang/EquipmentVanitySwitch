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
        Check(InvisibleAppearancePolicy.DefaultOpacityPercent == 65, "65 percent default");
        Check(InvisibleAppearancePolicy.OpacityStepPercent == 5, "five percent step");
        Check(InvisibleAppearancePolicy.NormalizeOpacityPercent(-10) == 0, "lower bound");
        Check(InvisibleAppearancePolicy.NormalizeOpacityPercent(0) == 0, "zero opacity");
        Check(InvisibleAppearancePolicy.NormalizeOpacityPercent(2) == 0, "round down below midpoint");
        Check(InvisibleAppearancePolicy.NormalizeOpacityPercent(3) == 5, "round up above midpoint");
        Check(InvisibleAppearancePolicy.NormalizeOpacityPercent(42) == 40, "nearest five below midpoint");
        Check(InvisibleAppearancePolicy.NormalizeOpacityPercent(43) == 45, "nearest five above midpoint");
        Check(InvisibleAppearancePolicy.NormalizeOpacityPercent(100) == 100, "upper bound");
        Check(InvisibleAppearancePolicy.NormalizeOpacityPercent(120) == 120, "boost range");
        Check(InvisibleAppearancePolicy.NormalizeOpacityPercent(198) == 200, "round up to 200");
        Check(InvisibleAppearancePolicy.NormalizeOpacityPercent(int.MaxValue) == 200, "upper clamp");
        Check(InvisibleAppearancePolicy.NormalizeOpacityPercent(int.MinValue) == 0, "lower clamp");
        Check(Near(InvisibleAppearancePolicy.GetOpacityFactor(65), 0.65f), "default opacity factor");
        Check(Near(InvisibleAppearancePolicy.GetOpacityFactor(200), 2f), "maximum boost");
        Check(Near(InvisibleAppearancePolicy.QotCorrection(0.3f) * 0.3f, 1f), "cancel active QoT");
        Check(Near(InvisibleAppearancePolicy.QotCorrection(0.05f) * 0.05f, 1f), "QoT low slider");
        Check(Near(InvisibleAppearancePolicy.QotCorrection(0f), 1f), "QoT disabled");
        Check(Near(InvisibleAppearancePolicy.QotCorrection(float.NaN), 1f), "invalid QoT");
        Check(Near(InvisibleAppearancePolicy.QotCorrection(2f), 1f), "unsupported QoT range");
        Check(Near(InvisibleAppearancePolicy.LayerFactor(2f, 255), 1f), "opaque layer stays neutral");
        Check(Near(InvisibleAppearancePolicy.LayerFactor(2f, 0), 1f), "no additive amplification");
        Check(Near(InvisibleAppearancePolicy.LayerFactor(2f, 200), 1.275f), "limit boost at alpha ceiling");
        Check(Near(InvisibleAppearancePolicy.LayerFactor(2f, 100), 2f), "double dimmed layer");
        Check(Near(InvisibleAppearancePolicy.LayerFactor(0f, 255), 0f), "hide opaque layer");
        Check(Near(InvisibleAppearancePolicy.LayerFactor(0.65f, 100), 0.65f), "ordinary fade");
        Check(InvisibleAppearancePolicy.ScaleChannel(0, 2f) == 0, "fully suppressed stays zero");
        Check(InvisibleAppearancePolicy.ScaleChannel(100, 2f) == 200, "boost visible alpha");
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

        TestScopes();
        TestVortex();
        TestShroomite();
        TestMask();
        TestOutlineCache();
        Console.WriteLine($"Invisible appearance policy: {total - failures}/{total} PASS");
        return failures == 0 ? 0 : 1;
    }

    private static void TestScopes()
    {
        bool invis = true;
        float correction = 0f;
        using (new InvisibleDrawScope(ref invis, ref correction, 1f))
        {
            Check(!invis && correction == 1f, "EVS owns native reveal");
            try
            {
                using var nested = new InvisibleDrawScope(ref invis, ref correction, 0.3f);
                Check(!invis && correction == 1f, "no nested overcorrection");
                throw new InvalidOperationException();
            }
            catch (InvalidOperationException)
            {
                Check(!invis && correction == 1f, "nested failure restores outer draw");
            }
        }

        Check(invis && correction == 0f, "native invis restored");
        invis = false;
        try
        {
            using var outer = new InvisibleDrawScope(ref invis, ref correction, 0.5f);
            Check(!invis && correction == 2f, "QoT owns outer reveal");
            using (new InvisibleDrawScope(ref invis, ref correction, 1f))
                Check(!invis && correction == 2f, "keep outer correction");

            throw new InvalidOperationException();
        }
        catch (InvalidOperationException)
        {
            Check(!invis && correction == 0f, "exception restores exact incoming false");
        }
    }

    private static void TestVortex()
    {
        var pass = new ArmorStealthPass(true, true, true);
        Check(!pass.Applied, "unrelated branches are not eligible");
        Check(pass.Resolve(0f, false, false) == 1f && pass.Applied, "full Vortex reveal without a potion");
        Check(pass.Resolve(0.25f, false, false) == 1f, "fade neutralized before tint");
        pass.BeginLayers();
        Check(!pass.Applied, "fresh body does not inherit previous match");
        Check(pass.Resolve(0.3f, true, false) == 0.3f && !pass.Applied, "keep Vortex shadow native");
        Check(pass.Resolve(0.3f, false, true) == 0.3f && !pass.Applied, "keep map portrait native");
        Check(float.IsNaN(pass.Resolve(float.NaN, false, false)) && !pass.Applied, "ignore invalid stealth");
        Check(pass.Resolve(1.5f, false, false) == 1.5f && !pass.Applied, "keep custom range");
        Check(new ArmorStealthPass(false, true, true).Resolve(0.2f, false, false) == 0.2f, "hook unavailable");
        Check(new ArmorStealthPass(true, false, true).Resolve(0.2f, false, false) == 0.2f, "missing set");
        Check(new ArmorStealthPass(true, true, false).Resolve(0.2f, false, false) == 0.2f, "toggle off");
        bool invis = false;
        float correction = 0f;
        using (new InvisibleDrawScope(ref invis, ref correction, 0.35f))
        {
            Check(pass.Resolve(0f, false, false) == 1f && Near(correction * 0.35f, 1f),
                "stacked QoT potion and Vortex use separate corrections");
            Check(InvisibleAppearancePolicy.ShouldReveal(true, correction > 0f || pass.Applied, false, false),
                "stacked sources route to one body transform");
        }
        Check(!invis && correction == 0f, "stacked QoT scope restored");
        Check(!InvisibleAppearancePolicy.ShouldReveal(false, pass.Applied, false, false), "never reveal remote Vortex");
    }

    private static void TestShroomite()
    {
        Check(!InvisibleAppearancePolicy.ShroomiteActive(false, 0f), "other sources are independent");
        Check(!InvisibleAppearancePolicy.ShroomiteActive(true, 1f), "movement restores normal body");
        Check(!InvisibleAppearancePolicy.ShroomiteActive(true, float.NaN), "ignore invalid stealth");
        Check(!InvisibleAppearancePolicy.ShroomiteActive(true, -1f), "ignore negative stealth");
        Check(!InvisibleAppearancePolicy.ShroomiteActive(true, 1.1f), "ignore custom values");
        foreach (float native in new[] { 0f, 0.03f, 0.5f, 0.99f })
        {
            var pass = ArmorStealthPass.ForShroomite(true, true, native);
            Check(pass.Resolve(native, false, false) == 1f && pass.Applied, "reset before Shroomite tint");
            Check(pass.Resolve(native, true, false) == native && !pass.Applied, "skip Shroomite shadow");
            Check(pass.Resolve(native, false, true) == native && !pass.Applied, "skip Shroomite head");
        }
    }

    private static void TestOutlineCache()
    {
        var pixels = new InvisibleOutlineCache<int>(4, 8);
        var active = new byte[4];
        pixels.Add(1, active, 0);
        pixels.Add(2, new byte[4], 0);
        Check(!pixels.MakeRoom(4, 40), "keep recent masks at pixel limit");
        Check(pixels.TryGet(1, 59, out var hit) && ReferenceEquals(hit, active), "hot mask is reused");
        Check(!pixels.MakeRoom(4, 60), "throttle repeated pressure scans");
        Check(pixels.MakeRoom(4, 70), "reclaim stale pixels for a new outfit");
        Check(!pixels.TryGet(2, 70, out _) && pixels.TryGet(1, 70, out _), "keep active textures");
        pixels.Add(3, new byte[4], 70);
        Check(!pixels.MakeRoom(1, 70), "pixel limit after replacement");
        Check(!pixels.MakeRoom(9, 150), "oversized requests cannot evict masks");
        var count = new InvisibleOutlineCache<int>(1, 8);
        count.Add(1, null, 0);
        Check(count.TryGet(1, 10, out var failed) && failed == null, "remember failed readbacks");
        Check(!count.MakeRoom(1, 30), "negative entry counts against source limit");
        Check(count.MakeRoom(1, 70), "reclaim stale negative entry at source limit");
        count.Add(2, new byte[1], 70);
        Check(count.TryGet(2, 70, out _) && !count.TryGet(1, 70, out _), "new source replaces old one");
    }

    private static void TestMask()
    {
        var mask = new InvisibleOutlineMask();
        bool Edge(int x, int y) => mask.Pixels[y * InvisibleOutlineMask.Size + x] != 0;
        int Count() => Array.FindAll(mask.Pixels, pixel => pixel != 0).Length;
        byte[] solid = { 255, 255, 255, 255 };
        Check(!mask.BuildEdge(), "empty mask");
        mask.Add(solid, 2, 0, 0, 2, 2, 10, 10, 0, 0, 1, 1, 0, false, false);
        Check(mask.BuildEdge() && Count() == 12, "one-pixel edge including corners");
        Check(!Edge(10, 10) && !Edge(11, 11), "zero-opacity body stays hollow");
        Check(Edge(9, 9) && Edge(12, 12) && !Edge(13, 13), "exact edge thickness");
        mask.Clear();
        Check(Count() == 0, "no previous silhouette");
        mask.Add(solid, 2, 0, 0, 2, 2, 10, 10, 0, 0, 1, 1, 0, false, false);
        mask.Add(solid, 2, 0, 0, 2, 2, 11, 10, 0, 0, 1, 1, 0, false, false);
        Check(mask.BuildEdge() && Count() == 14 && !Edge(12, 10), "no overlap seam");
        mask.Clear();
        byte[] atlas = { 0, 0, 0, 0, 1, 0 };
        mask.Add(atlas, 3, 1, 1, 2, 1, 20, 20, 0, 0, 1, 1, 0, true, false);
        Check(mask.BuildEdge() && Count() == 8 && Edge(20, 20) && !Edge(21, 20), "sprite frame and flip X");
        mask.Clear();
        mask.Add(atlas, 3, 1, 0, 1, 2, 20, 20, 0, 0, 1, 1, 0, false, true);
        Check(mask.BuildEdge() && !Edge(20, 20) && Edge(20, 21), "flip Y");
        mask.Clear();
        mask.Add(solid, 2, 0, 0, 2, 2, 30, 30, 1, 1, 2, 3, 0, false, false);
        Check(mask.BuildEdge() && Count() == 24 && Edge(27, 26) && !Edge(28, 27), "origin and nonuniform scale");
        mask.Clear();
        mask.Add(solid, 2, 0, 0, 2, 1, 30, 30, 0, 0, 1, 1, MathF.PI / 2, false, false);
        Check(mask.BuildEdge() && !Edge(29, 30) && Edge(30, 31) && Count() == 10, "quarter turn");
        mask.Clear();
        mask.Add(solid, 2, 0, 0, 2, 2, -1, -1, 0, 0, 1, 1, 0, false, false);
        Check(mask.BuildEdge() && Count() == 1 && Edge(1, 1), "safe edge clipping");
        mask.Clear();
        mask.Add(solid, 2, 1, 1, 2, 2, 20, 20, 0, 0, 1, 1, 0, false, false);
        mask.Add(solid, 2, 0, 0, 2, 2, float.NaN, 20, 0, 0, 1, 1, 0, false, false);
        mask.Add(solid, 2, 0, 0, 2, 2, 20, 20, 0, 0, 0, 1, 0, false, false);
        Check(!mask.BuildEdge(), "skip invalid source, position and scale");
    }
}
