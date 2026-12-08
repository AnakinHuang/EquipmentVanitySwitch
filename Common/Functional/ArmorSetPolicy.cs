using System;
using System.Collections.Generic;
using System.Linq;

namespace EquipmentVanitySwitch.Common.Functional;

// Identity is an original native reward region or an actual provider
// callback, never the translated setBonus display string.
internal readonly record struct SetEquipIds(int Head, int Body, int Legs);
internal readonly record struct SetRewardIdentity(bool Global, object Provider, string Key);

internal sealed class SetRewardLedger
{
    private readonly HashSet<SetRewardIdentity> ordinary = new();
    private readonly HashSet<SetRewardIdentity> extra = new();

    internal static bool Valid(SetRewardIdentity id) =>
        id.Provider != null && (id.Global ? !string.IsNullOrEmpty(id.Key) : id.Key == null);

    // Never deduplicate the ordinary path; it belongs to tML.
    internal bool ObserveOrdinary(SetRewardIdentity id) =>
        Valid(id) && (ordinary.Add(id) || ordinary.Contains(id));

    internal bool TryEnterExtra(SetRewardIdentity id) =>
        Valid(id) && !ordinary.Contains(id) && extra.Add(id);
}

internal static class ArmorSetPolicy
{
    // Qualification independent of actual piece-grant toggles. No grant
    // bits from this temporary qualification plan are dispatched.
    internal static bool TryTriple<T>(ArmorOptions options, bool providerKnown, bool foreignArmor,
        IReadOnlyList<ArmorItem<T>> existing, IReadOnlyList<ArmorCandidate<T>> candidates,
        out ArmorCandidate<T>[] triple) where T : class
    {
        triple = Array.Empty<ArmorCandidate<T>>();
        if (!options.WantsSets ||
            !FunctionalArmorPolicy.TryPlan(options with { BaseStats = true, Special = false, ModCallbacks = false },
                providerKnown, foreignArmor, existing, candidates, out var qualified) ||
            qualified.Length != 3 || qualified.Any(x => x.Decision != ArmorDecision.Accepted))
            return false;
        triple = qualified.Select(x => x.Candidate).ToArray();
        return true;
    }
}
