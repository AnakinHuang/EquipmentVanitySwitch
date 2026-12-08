using System;
using System.Collections.Generic;
using System.Linq;
using EquipmentVanitySwitch.Common.Vanity;

namespace EquipmentVanitySwitch.Common.Functional;

[Flags]
internal enum AccessoryGrant : byte
{
    None = 0,
    Effects = 1,
    Prefix = 2,
    ModEquipmentCallbacks = 4
}

// No client visibility input. No saved state, inventory or effect mutation.
internal readonly record struct AccessoryOptions(bool Master, bool Effects, bool Prefixes,
    bool ModCallbacks, bool ModSlots, int NativeLimit = 7, int ModLimit = 250,
    bool UnlimitedMod = true, bool AllowWings = true, bool AllowShoes = true)
{
    internal const int NativeMaximum = 7;
    internal const int ModMaximum = 250;

    internal bool LimitsValid => NativeLimit >= 0 && NativeLimit <= NativeMaximum &&
        ModLimit >= 0 && ModLimit <= ModMaximum;

    internal bool HasAvailableDomain => NativeLimit > 0 || (ModSlots && (UnlimitedMod || ModLimit > 0));

    internal bool HasBudget(VanitySlotKind kind, int acceptedNative, int acceptedMod) =>
        kind == VanitySlotKind.Native ? acceptedNative < NativeLimit :
        ModSlots && (UnlimitedMod || acceptedMod < ModLimit);

    internal AccessoryGrant Grants => !Master ? AccessoryGrant.None :
        (Effects ? AccessoryGrant.Effects | (ModCallbacks ? AccessoryGrant.ModEquipmentCallbacks : AccessoryGrant.None) : AccessoryGrant.None) |
        (Prefixes ? AccessoryGrant.Prefix : AccessoryGrant.None);
}

internal enum AccessoryDecision : byte
{
    Accepted, Disabled, UnsupportedSlot, ExternalOwner, Empty, WrongKind,
    Locked, Difficulty, Excluded, Duplicate, WingsConflict, MutualExclusion, NativeVeto,
    CategoryDisabled, LimitReached
}

// Antisocial 1.7 native range is a prefix of vanity accessory rows;
// its Mod slot switch covers the separate Mod domain. A loaded but
// unverified config cannot be treated as having disabled extra grants.
internal readonly record struct AntisocialCoverage(bool Loaded, bool Verified, int NativeCount, bool ModSlots)
{
    internal bool Claims(VanitySlotKey key)
    {
        if (!Loaded) return false;
        if (!Verified || NativeCount < -1 || NativeCount > 7) return true;
        return key.Kind == VanitySlotKind.Mod ? ModSlots :
            key.Kind == VanitySlotKind.Native && key.NativeRow >= 3 &&
            (NativeCount == -1 || key.NativeRow - 3 < NativeCount);
    }
}

// Actual item identity, not a cloned item or a saved loader index.
// Native IsTheSameAs compares netID and type; prefixes do not differentiate.
internal readonly record struct AccessoryItem<T>(T Item, int Type, int NetId, int WingSlot,
    bool SampleWing = false, bool Shoes = false) where T : class
{
    internal bool IsWing => WingSlot > 0 || SampleWing;
    internal bool Present => Item != null && Type > 0;
    internal bool Same(AccessoryItem<T> other) =>
        Present && other.Present && (ReferenceEquals(Item, other.Item) ||
            (Type == other.Type && NetId == other.NetId));
}

internal readonly record struct AccessoryCandidate<T>(VanitySlotKey Key, int Order, AccessoryItem<T> Item,
    bool Supported, bool Accessory, bool Unlocked, bool DifficultyAllowed, bool Excluded) where T : class;

internal readonly record struct AccessoryPlanRow<T>(AccessoryCandidate<T> Candidate,
    AccessoryDecision Decision, AccessoryGrant Grants) where T : class;

// Builds one ephemeral ordered plan before any extra grants. The caller
// supplies the complete actual functional/foreign occupancy, including
// externally granted vanity items, and actual wearer-specific queries.
// Missing occupancy, ambiguous identities or thrown queries invalidate the
// whole plan before execution. Never dispatch grants while selecting.
internal static class FunctionalAccessoryPolicy
{
    internal static bool TryPlan<T>(int loadout, AccessoryOptions options, AntisocialCoverage antisocial,
        bool baselineComplete, IReadOnlyList<AccessoryItem<T>> existing,
        IReadOnlyList<AccessoryCandidate<T>> candidates,
        Func<T, T, bool> canCoexist, Func<AccessoryCandidate<T>, bool> canEquip,
        out AccessoryPlanRow<T>[] plan) where T : class
    {
        plan = Array.Empty<AccessoryPlanRow<T>>();
        if (!VanitySlotKey.ValidLoadout(loadout) || candidates == null) return false;
        // No foreign queries, baseline discovery, or conflict work for an
        // inactive feature. No plan rows may carry effect bits in this case.
        if (options.Grants == AccessoryGrant.None) return true;
        if (!options.LimitsValid || !baselineComplete || existing == null || canCoexist == null || canEquip == null) return false;

        var keys = new HashSet<VanitySlotKey>();
        var orders = new HashSet<(VanitySlotKind, int)>();
        foreach (var c in candidates)
        {
            if (!c.Key.IsValid || (!c.Key.IsShared && c.Key.Loadout != loadout) ||
                c.Order < 0 || (c.Key.Kind == VanitySlotKind.Native &&
                    (c.Key.NativeRow < 3 || c.Order != c.Key.NativeRow)) ||
                !keys.Add(c.Key) || !orders.Add((c.Key.Kind, c.Order)))
                return false;
        }

        try
        {
            var occupied = new List<AccessoryItem<T>>(existing.Count);
            foreach (var item in existing)
            {
                if (!item.Present) return false; // caller supplies occupied items only
                occupied.Add(item); // never discard existing conflicting items
            }
            var result = new List<AccessoryPlanRow<T>>(candidates.Count);
            int acceptedNative = 0, acceptedMod = 0;
            foreach (var c in candidates.OrderBy(c => c.Key.Kind).ThenBy(c => c.Order))
            {
                AccessoryDecision decision = Evaluate(c, options, antisocial, occupied,
                    acceptedNative, acceptedMod, canCoexist, canEquip);
                var grants = decision == AccessoryDecision.Accepted ? options.Grants : AccessoryGrant.None;
                result.Add(new(c, decision, grants));
                if (grants == AccessoryGrant.None) continue;
                // One accepted physical row, independent of the number of phases.
                // Native/foreign occupancy and rejected rows never spend EVS quota.
                occupied.Add(c.Item);
                if (c.Key.Kind == VanitySlotKind.Native) acceptedNative++;
                else acceptedMod++;
            }
            plan = result.ToArray();
            return true;
        }
        catch (Exception)
        {
            // Native/foreign qualification failure: no partial extra plan.
            return false;
        }
    }

    private static AccessoryDecision Evaluate<T>(AccessoryCandidate<T> c, AccessoryOptions options,
        AntisocialCoverage antisocial, List<AccessoryItem<T>> occupied,
        int acceptedNative, int acceptedMod, Func<T, T, bool> canCoexist, Func<AccessoryCandidate<T>, bool> canEquip) where T : class
    {
        if (c.Key.Kind == VanitySlotKind.Mod && !options.ModSlots) return AccessoryDecision.Disabled;
        if (!c.Supported) return AccessoryDecision.UnsupportedSlot;
        if (antisocial.Claims(c.Key)) return AccessoryDecision.ExternalOwner;
        if (!c.Item.Present) return AccessoryDecision.Empty;
        if (!c.Accessory) return AccessoryDecision.WrongKind;
        if (!c.Unlocked) return AccessoryDecision.Locked;
        if (!c.DifficultyAllowed) return AccessoryDecision.Difficulty;
        if (c.Excluded) return AccessoryDecision.Excluded;
        if ((c.Item.IsWing && !options.AllowWings) || (c.Item.Shoes && !options.AllowShoes))
            return AccessoryDecision.CategoryDisabled;
        if (!options.HasBudget(c.Key.Kind, acceptedNative, acceptedMod))
            return AccessoryDecision.LimitReached;
        // Cheap native checks before any external pair or eligibility query.
        foreach (var prior in occupied)
            if (c.Item.Same(prior)) return AccessoryDecision.Duplicate;
        foreach (var prior in occupied)
            if (c.Item.IsWing && prior.IsWing) return AccessoryDecision.WingsConflict;
        foreach (var prior in occupied)
            if (!canCoexist(prior.Item, c.Item.Item)) return AccessoryDecision.MutualExclusion;
        return canEquip(c) ? AccessoryDecision.Accepted : AccessoryDecision.NativeVeto;
    }
}
