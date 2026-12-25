using System;
using System.Collections.Generic;
using System.Linq;
using EquipmentVanitySwitch.Common.Vanity;

namespace EquipmentVanitySwitch.Common.Functional;

[Flags]
internal enum AccessoryGrant : byte
{
    None = 0,
    Effects = 1,                 // Player.GrantArmorBenefits
    Prefix = 2,                  // Player.GrantPrefixBenefits
    ModEquipmentCallbacks = 4,
    Functional = 8               // Player.ApplyEquipFunctional
}

internal readonly record struct AccessoryOptions(bool Master, bool Effects, bool Prefixes,
    bool ModCallbacks, bool ModSlots, int NativeLimit = 7, int ModLimit = 250,
    bool UnlimitedMod = true, bool AllowWings = false, bool AllowShoes = false,
    bool UnlimitedNative = true, bool AllowMultipleWings = false, bool FullFunctionality = false)
{
    internal const int NativeMaximum = 7;
    internal const int ModMaximum = 250;
    internal bool LimitsValid => NativeLimit >= 0 && NativeLimit <= NativeMaximum &&
        ModLimit >= 0 && ModLimit <= ModMaximum;
    internal bool HasAvailableDomain =>
        (UnlimitedNative || NativeLimit > 0) || (ModSlots && (UnlimitedMod || ModLimit > 0));
    internal bool HasBudget(VanitySlotKind kind, int acceptedNative, int acceptedMod) =>
        kind == VanitySlotKind.Native ? UnlimitedNative || acceptedNative < NativeLimit :
        ModSlots && (UnlimitedMod || acceptedMod < ModLimit);
    internal AccessoryGrant Grants => !Master ? AccessoryGrant.None :
        (Effects ? AccessoryGrant.Effects | AccessoryGrant.Functional |
            (ModCallbacks ? AccessoryGrant.ModEquipmentCallbacks : AccessoryGrant.None) : AccessoryGrant.None) |
        (Prefixes ? AccessoryGrant.Prefix : AccessoryGrant.None);
}

internal enum AccessoryDecision : byte
{
    Accepted, Disabled, UnsupportedSlot, ExternalOwner, Empty, NoApplicableGrant,
    Locked, Excluded, CategoryDisabled, WingStackingDisabled, LimitReached
}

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

internal readonly record struct AccessoryItem<T>(T Item, int Type, int NetId, int WingSlot,
    bool SampleWing = false, bool Shoes = false) where T : class
{
    internal bool IsWing => WingSlot > 0 || SampleWing;
    internal bool Present => Item != null && Type > 0;
}

internal readonly record struct AccessoryCandidate<T>(VanitySlotKey Key, int Order, AccessoryItem<T> Item,
    bool Supported, bool Accessory, bool Unlocked, bool DifficultyAllowed, bool Excluded) where T : class;

internal readonly record struct AccessoryPlanRow<T>(AccessoryCandidate<T> Candidate,
    AccessoryDecision Decision, AccessoryGrant Grants) where T : class;

// Baseline occupancy is required for completeness and to observe an earlier native/foreign wing effect.
// It never vetoes duplicate identity/type or native pair compatibility. AllowMultipleWings only decides
// whether EVS adds a vanity-wing effect after a wing effect was already observed; it never changes slot admission.
internal static class FunctionalAccessoryPolicy
{
    internal static bool TryPlan<T>(int loadout, AccessoryOptions options, AntisocialCoverage antisocial,
        bool baselineComplete, IReadOnlyList<AccessoryCandidate<T>> candidates,
        out AccessoryPlanRow<T>[] plan) where T : class =>
        TryPlan(loadout, options, antisocial, baselineComplete, false, candidates, out plan);

    internal static bool TryPlan<T>(int loadout, AccessoryOptions options, AntisocialCoverage antisocial,
        bool baselineComplete, bool existingWingActive, IReadOnlyList<AccessoryCandidate<T>> candidates,
        out AccessoryPlanRow<T>[] plan) where T : class
    {
        plan = Array.Empty<AccessoryPlanRow<T>>();
        if (!VanitySlotKey.ValidLoadout(loadout) || candidates == null) return false;
        if (options.Grants == AccessoryGrant.None) return true;
        if (!options.LimitsValid || !baselineComplete) return false;

        // Runtime input is already in native / loader order. Keep the sorted
        // fallback for other callers. Equal orders are rejected in either path.
        bool ordered = true;
        for (int i = 1; i < candidates.Count; i++)
        {
            var previous = candidates[i - 1];
            var current = candidates[i];
            if (previous.Key.Kind > current.Key.Kind ||
                (previous.Key.Kind == current.Key.Kind && previous.Order > current.Order))
            {
                ordered = false;
                break;
            }
        }
        if (!ordered) candidates = candidates.OrderBy(c => c.Key.Kind).ThenBy(c => c.Order).ToArray();

        // Native keys are unique by loadout and row. Only modded slots can
        // present the same logical key at different loader indices.
        HashSet<VanitySlotKey> modKeys = null;
        var result = new AccessoryPlanRow<T>[candidates.Count];
        int acceptedNative = 0, acceptedMod = 0;
        for (int i = 0; i < candidates.Count; i++)
        {
            var c = candidates[i];
            if (!ValidSlot(c, loadout, ref modKeys) ||
                (i != 0 && candidates[i - 1].Key.Kind == c.Key.Kind && candidates[i - 1].Order >= c.Order))
                return false;
            AccessoryGrant requestedGrants = options.Grants;
            // Antisocial grants prefix benefits only to accessory items.
            // Native expertOnly gates the prefix/armor-benefit pass, not the
            // later functional pass; Mod vanity slots have no extra gate.
            if (!c.Accessory) requestedGrants &= ~AccessoryGrant.Prefix;
            if (c.Key.Kind == VanitySlotKind.Native && !c.DifficultyAllowed)
                requestedGrants &= ~(AccessoryGrant.Prefix | AccessoryGrant.Effects);
            if ((requestedGrants & (AccessoryGrant.Effects | AccessoryGrant.Functional)) == 0)
                requestedGrants &= ~AccessoryGrant.ModEquipmentCallbacks;
            AccessoryDecision decision = Evaluate(c, options, antisocial, acceptedNative, acceptedMod, existingWingActive, requestedGrants);
            var grants = decision == AccessoryDecision.Accepted ? requestedGrants : AccessoryGrant.None;
            result[i] = new(c, decision, grants);
            if (grants == AccessoryGrant.None) continue;
            if (c.Key.Kind == VanitySlotKind.Native) acceptedNative++;
            else acceptedMod++;
        }
        plan = result;
        return true;
    }

    // Both callers separately enforce strictly increasing order within a domain.
    internal static bool ValidSlot<T>(AccessoryCandidate<T> candidate, int loadout,
        ref HashSet<VanitySlotKey> modKeys) where T : class
    {
        var key = candidate.Key;
        if (!key.IsValid || (!key.IsShared && key.Loadout != loadout) || candidate.Order < 0) return false;
        return key.Kind switch
        {
            VanitySlotKind.Native => key.NativeRow >= 3 && key.NativeRow == candidate.Order,
            VanitySlotKind.Mod => (modKeys ??= new()).Add(key),
            _ => false
        };
    }

    private static AccessoryDecision Evaluate<T>(AccessoryCandidate<T> c, AccessoryOptions options,
        AntisocialCoverage antisocial, int acceptedNative, int acceptedMod, bool existingWingActive,
        AccessoryGrant requestedGrants) where T : class
    {
        if (c.Key.Kind == VanitySlotKind.Mod && !options.ModSlots) return AccessoryDecision.Disabled;
        if (!c.Supported) return AccessoryDecision.UnsupportedSlot;
        if (antisocial.Claims(c.Key)) return AccessoryDecision.ExternalOwner;
        if (!c.Item.Present) return AccessoryDecision.Empty;
        if (requestedGrants == AccessoryGrant.None) return AccessoryDecision.NoApplicableGrant;
        if (!c.Unlocked) return AccessoryDecision.Locked;
        if (c.Excluded) return AccessoryDecision.Excluded;
        if ((c.Item.IsWing && !options.AllowWings) || (c.Item.Shoes && !options.AllowShoes))
            return AccessoryDecision.CategoryDisabled;
        if (c.Item.IsWing && existingWingActive && !options.AllowMultipleWings)
            return AccessoryDecision.WingStackingDisabled;
        if (!options.HasBudget(c.Key.Kind, acceptedNative, acceptedMod))
            return AccessoryDecision.LimitReached;
        return AccessoryDecision.Accepted;
    }
}
