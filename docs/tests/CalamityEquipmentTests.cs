using System;
using EquipmentVanitySwitch.Common.Functional;

internal static class CalamityEquipmentTests
{
    public static void Main()
    {
        GloveKind[] kinds = { GloveKind.Claws, GloveKind.Power, GloveKind.Berserker,
            GloveKind.Mechanical, GloveKind.Fire, GloveKind.Elemental };
        int[] speeds = { 10, 12, 12, 12, 14, 15 };
        int count = 0;
        for (int mask = 0; mask < (1 << kinds.Length); mask++)
        {
            foreach (bool reverse in new[] { false, true })
            {
                var state = new CalamityEquipmentState { Exodus = true };
                int expected = 0, strongest = 0;
                for (int j = 0; j < kinds.Length; j++)
                {
                    int i = reverse ? kinds.Length - 1 - j : j;
                    if ((mask & (1 << i)) == 0) continue;
                    state.Observe(kinds[i]);
                    state.Observe(kinds[i]);
                    expected += speeds[i];
                    strongest = Math.Max(strongest, speeds[i]);
                }
                state.Observe(GloveKind.None);
                if (state.ExtraPercent + strongest != expected || !state.Exodus)
                    throw new Exception($"Wrong contribution for mask {mask}, reverse={reverse}");
                state = default;
                if (state.ExtraPercent != 0 || state.Exodus)
                    throw new Exception("Stale equipment after reset");
                count++;
            }
        }
        Console.WriteLine($"{count}/128 PASS");
    }
}
