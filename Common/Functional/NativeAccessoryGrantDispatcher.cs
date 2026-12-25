using System;
using System.Collections.Generic;
using Terraria;
using EquipmentVanitySwitch.Common.Vanity;

namespace EquipmentVanitySwitch.Common.Functional;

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

        Dictionary<VanitySlotKey, bool> hide = null;
        try
        {
            foreach (var row in plan)
                if (row.Grants != AccessoryGrant.None &&
                    (row.Grants & (AccessoryGrant.Effects | AccessoryGrant.Functional)) != 0)
                {
                    if (!row.Candidate.Item.Present ||
                        !(hide ??= new(plan.Count)).TryAdd(row.Candidate.Key, effectiveHide(row.Candidate)))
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
            (wearer, candidate) => wearer.ApplyEquipFunctional(candidate.Item.Item, hide[candidate.Key]),
            out entered, out failure);
    }
}
