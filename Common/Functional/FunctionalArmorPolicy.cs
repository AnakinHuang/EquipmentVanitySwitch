using System;
using System.Collections.Generic;

namespace EquipmentVanitySwitch.Common.Functional;

[Flags]
internal enum ArmorGrant : byte { None = 0, BaseStats = 1, Special = 2, ModCallbacks = 4 }

internal readonly record struct ArmorOptions(bool Master, bool BaseStats, bool Special,
    bool ModCallbacks, bool Head, bool Body, bool Legs, bool SetBonuses = false)
{
    internal bool WantsSets => Master && SetBonuses;
    internal bool Allows(int part) => part switch { 0 => Head, 1 => Body, 2 => Legs, _ => false };
    internal ArmorGrant Grants => !Master ? ArmorGrant.None :
        (BaseStats ? ArmorGrant.BaseStats : ArmorGrant.None) |
        (Special ? ArmorGrant.Special | (ModCallbacks ? ArmorGrant.ModCallbacks : ArmorGrant.None) : ArmorGrant.None);
}

internal readonly record struct ArmorItem<T>(T Item, int Type, int NetId, int Prefix,
    int Head, int Body, int Legs, bool Accessory) where T : class
{
    internal bool Present => Item != null && Type > 0;
    // Same matching-slot semantics as UpdateEquips_CanItemGrantBenefits (A2).
    // No localized names, guessed defense threshold or item origin test.
    internal bool Matches(int part) => Present && !Accessory &&
        (part switch { 0 => Head >= 0, 1 => Body >= 0, 2 => Legs >= 0, _ => false });
    internal bool Conflicts(ArmorItem<T> other) => Present && other.Present &&
        (ReferenceEquals(Item, other.Item) || Type == other.Type);
}

internal readonly record struct ArmorCandidate<T>(int Part, ArmorItem<T> Item,
    bool Unlocked, bool DifficultyAllowed, bool Excluded) where T : class;
internal enum ArmorDecision : byte
{
    Accepted, Disabled, Empty, WrongKind, Locked, Difficulty, Excluded, ExternalOwner, Duplicate
}
internal readonly record struct ArmorPlanRow<T>(ArmorCandidate<T> Candidate,
    ArmorDecision Decision, ArmorGrant Grants) where T : class;

internal static class FunctionalArmorPolicy
{
    internal static bool ValidGrants(ArmorGrant grants) =>
        (grants & ~(ArmorGrant.BaseStats | ArmorGrant.Special | ArmorGrant.ModCallbacks)) == 0 &&
        ((grants & ArmorGrant.ModCallbacks) == 0 || (grants & ArmorGrant.Special) != 0);

    // Exactly three actual native vanity rows; ordinary and observed
    // foreign grants take precedence. This is piece qualification only,
    // not a set-recognition API.
    internal static bool TryPlan<T>(ArmorOptions options, bool providerKnown, bool foreignArmor,
        IReadOnlyList<ArmorItem<T>> existing, IReadOnlyList<ArmorCandidate<T>> candidates,
        out ArmorPlanRow<T>[] plan) where T : class
    {
        plan = Array.Empty<ArmorPlanRow<T>>();
        if (!providerKnown || existing == null || candidates == null || candidates.Count != 3) return false;
        var occupied = new List<ArmorItem<T>>();
        foreach (var item in existing)
        {
            if (!item.Present) return false;
            occupied.Add(item);
        }
        var result = new ArmorPlanRow<T>[3];
        for (int part = 0; part < 3; part++)
        {
            var c = candidates[part];
            if (c.Part != part) return false;
            ArmorDecision decision = Evaluate(options, foreignArmor, occupied, c);
            ArmorGrant grants = decision == ArmorDecision.Accepted ? options.Grants : ArmorGrant.None;
            result[part] = new(c, decision, grants);
            if (grants != ArmorGrant.None) occupied.Add(c.Item);
        }
        plan = result;
        return true;
    }

    private static ArmorDecision Evaluate<T>(ArmorOptions options, bool foreignArmor,
        List<ArmorItem<T>> occupied, ArmorCandidate<T> c) where T : class
    {
        if (options.Grants == ArmorGrant.None || !options.Allows(c.Part)) return ArmorDecision.Disabled;
        if (!c.Item.Present) return ArmorDecision.Empty;
        if (!c.Item.Matches(c.Part)) return ArmorDecision.WrongKind;
        if (!c.Unlocked) return ArmorDecision.Locked;
        if (!c.DifficultyAllowed) return ArmorDecision.Difficulty;
        if (c.Excluded) return ArmorDecision.Excluded;
        if (foreignArmor) return ArmorDecision.ExternalOwner;
        foreach (var item in occupied)
            if (c.Item.Conflicts(item)) return ArmorDecision.Duplicate;
        return ArmorDecision.Accepted;
    }
}
