namespace EquipmentVanitySwitch.Common.Functional;

// Bit positions distinguish the two gloves that share Calamity's tier 2.
// Count a given item type only once, even across multiple slot providers.
internal enum GloveKind : byte { None, Claws, Power, Berserker, Mechanical, Fire, Elemental }

internal struct CalamityEquipmentState
{
    private int seen;
    private int sum, highest;
    internal bool Exodus;

    internal void Observe(GloveKind glove)
    {
        int bit = 1 << (int)glove;
        if (glove == GloveKind.None || (seen & bit) != 0) return;
        seen |= bit;
        int percent = glove switch
        {
            GloveKind.Claws => 10,
            GloveKind.Power or GloveKind.Berserker or GloveKind.Mechanical => 12,
            GloveKind.Fire => 14,
            GloveKind.Elemental => 15,
            _ => 0
        };
        sum += percent;
        if (percent > highest) highest = percent;
    }

    // Calamity grants the strongest tier in PostUpdateMiscEffects.
    internal readonly int ExtraPercent => sum - highest;
}
