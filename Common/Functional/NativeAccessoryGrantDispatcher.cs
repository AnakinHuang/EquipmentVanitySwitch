using System;
using System.Collections.Generic;
using Terraria;
using EquipmentVanitySwitch.Common.Vanity;

namespace EquipmentVanitySwitch.Common.Functional;

// C3 supplies the verified complete occupancy/plan, current server policy,
// and actual slot identity validator. No caller from a game update in C2.
internal static class NativeAccessoryGrantDispatcher
{
    internal static AccessoryExecutionResult Execute(Player player, int loadout,
        IReadOnlyList<AccessoryPlanRow<Item>> plan, AccessoryGrant allowed,
        Func<AccessoryCandidate<Item>, bool> stillValid,
        Func<AccessoryCandidate<Item>, bool> effectiveHide,
        out int entered, out Exception failure)
    {
        entered = 0;
        failure = null;
        if (!NativeAccessoryGrantHooks.Ready || !NativeAccessoryEligibility.HasWearerContext(player) ||
            player.CurrentLoadoutIndex != loadout || plan == null || stillValid == null || effectiveHide == null)
            return AccessoryExecutionResult.InvalidPlan;
        // Identity and per-item visual input resolved before any grant;
        // visibility is never used to decide membership or grant bits.
        var hide = new Dictionary<Item, bool>(ReferenceEqualityComparer.Instance);
        try
        {
            foreach (var row in plan)
                if (row.Grants != AccessoryGrant.None && (row.Grants & AccessoryGrant.Effects) != 0)
                {
                    if (!row.Candidate.Item.Present || !hide.TryAdd(row.Candidate.Item.Item, effectiveHide(row.Candidate)))
                        return AccessoryExecutionResult.InvalidPlan;
                }
        }
        catch (Exception ex)
        {
            failure = ex;
            return AccessoryExecutionResult.Failed;
        }

        return AccessoryExecution<Player, Item>.Run(player, loadout, plan, allowed,
            candidate => NativeAccessoryGrantHooks.Ready && NativeAccessoryEligibility.HasWearerContext(player) &&
                player.CurrentLoadoutIndex == loadout && stillValid(candidate),
            (wearer, item) => wearer.GrantPrefixBenefits(item),
            (wearer, item) => wearer.GrantArmorBenefits(item),
            (wearer, item) => wearer.ApplyEquipFunctional(item, hide[item]),
            out entered, out failure);
    }
}
