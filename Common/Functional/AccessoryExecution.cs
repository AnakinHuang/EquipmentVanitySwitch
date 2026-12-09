using System;
using System.Collections.Generic;
using EquipmentVanitySwitch.Common.Vanity;

namespace EquipmentVanitySwitch.Common.Functional;

internal enum AccessoryPhase : byte { None, Prefix, Equip, Functional }
internal enum AccessoryExecutionResult : byte { Completed, InvalidPlan, Reentrant, Changed, Failed }

// One synchronous execution, scoped to the exact wearer, item and phase.
// No scope survives a callback exception. No retries/rollback of stats or
// side effects: once a native call was entered it may have changed state.
internal static class AccessoryExecution<TPlayer, TItem> where TPlayer : class where TItem : class
{
    [ThreadStatic] private static bool running;
    [ThreadStatic] private static TPlayer wearer;
    [ThreadStatic] private static TItem item;
    [ThreadStatic] private static AccessoryPhase phase;
    [ThreadStatic] private static AccessoryGrant grants;

    internal static bool IsScoped(TPlayer player, TItem current, AccessoryPhase expected) =>
        running && expected != AccessoryPhase.None && phase == expected &&
        ReferenceEquals(player, wearer) && ReferenceEquals(current, item);

    internal static bool SkipModCallbacks(TPlayer player, TItem current, AccessoryPhase expected) =>
        IsScoped(player, current, expected) && (grants & AccessoryGrant.ModEquipmentCallbacks) == 0;

    private static bool ValidGrants(AccessoryGrant bits) =>
        (bits & ~(AccessoryGrant.Effects | AccessoryGrant.Prefix | AccessoryGrant.ModEquipmentCallbacks | AccessoryGrant.Functional)) == 0 &&
        ((bits & AccessoryGrant.ModEquipmentCallbacks) == 0 ||
            (bits & (AccessoryGrant.Effects | AccessoryGrant.Functional)) != 0);

    internal static AccessoryExecutionResult Run(TPlayer player, int loadout,
        IReadOnlyList<AccessoryPlanRow<TItem>> plan, AccessoryGrant allowed,
        Func<AccessoryCandidate<TItem>, bool> stillValid,
        Action<TPlayer, TItem> prefix, Action<TPlayer, TItem> equip,
        Action<TPlayer, AccessoryCandidate<TItem>> functional, out int entered, out Exception failure)
    {
        entered = 0;
        failure = null;
        if (running) return AccessoryExecutionResult.Reentrant;
        if (player == null || !VanitySlotKey.ValidLoadout(loadout) || plan == null ||
            stillValid == null || prefix == null || equip == null || functional == null || !ValidGrants(allowed))
            return AccessoryExecutionResult.InvalidPlan;

        running = true;
        try
        {
            var accepted = new List<AccessoryPlanRow<TItem>>();
            var keys = new HashSet<VanitySlotKey>();
            int priorDomain = -1, priorOrder = -1;
            foreach (var row in plan)
            {
                var candidate = row.Candidate;
                int domain = (int)candidate.Key.Kind;
                if (!candidate.Key.IsValid || (!candidate.Key.IsShared && candidate.Key.Loadout != loadout) ||
                    candidate.Order < 0 || (candidate.Key.Kind == VanitySlotKind.Native &&
                        (candidate.Key.NativeRow < 3 || candidate.Order != candidate.Key.NativeRow)) ||
                    !keys.Add(candidate.Key) || domain < priorDomain ||
                    (domain == priorDomain && candidate.Order <= priorOrder) ||
                    !ValidGrants(row.Grants) || (row.Grants & ~allowed) != 0 ||
                    (row.Decision == AccessoryDecision.Accepted) != (row.Grants != AccessoryGrant.None))
                    return AccessoryExecutionResult.InvalidPlan;
                priorDomain = domain;
                priorOrder = candidate.Order;
                if (row.Grants == AccessoryGrant.None) continue;
                if (!candidate.Item.Present || !candidate.Supported ||
                    !candidate.Unlocked || candidate.Excluded)
                    return AccessoryExecutionResult.InvalidPlan;
                // Repeated item types/references and multiple wings in separate
                // logical vanity rows are intentional and must remain independent.
                accepted.Add(row);
            }

            // All current identities checked before any native call. The
            // runtime validator is a read-only identity check, not another
            // run of native/foreign qualification callbacks.
            foreach (var row in accepted)
                if (!stillValid(row.Candidate)) return AccessoryExecutionResult.Changed;

            // Mirror the native split: prefix + equip per item, then the
            // functional pass in the same deterministic slot order.
            foreach (var row in accepted)
            {
                if ((row.Grants & AccessoryGrant.Prefix) != 0)
                {
                    if (!stillValid(row.Candidate)) return AccessoryExecutionResult.Changed;
                    entered++;
                    Invoke(player, row, AccessoryPhase.Prefix, prefix);
                }
                if ((row.Grants & AccessoryGrant.Effects) != 0)
                {
                    if (!stillValid(row.Candidate)) return AccessoryExecutionResult.Changed;
                    entered++;
                    Invoke(player, row, AccessoryPhase.Equip, equip);
                }
            }
            foreach (var row in accepted)
                if ((row.Grants & AccessoryGrant.Functional) != 0)
                {
                    if (!stillValid(row.Candidate)) return AccessoryExecutionResult.Changed;
                    entered++;
                    InvokeFunctional(player, row, functional);
                }
            return AccessoryExecutionResult.Completed;
        }
        catch (Exception ex)
        {
            failure = ex;
            return AccessoryExecutionResult.Failed;
        }
        finally
        {
            ClearScope();
            running = false;
        }
    }

    private static void Invoke(TPlayer player, AccessoryPlanRow<TItem> row, AccessoryPhase current,
        Action<TPlayer, TItem> action)
    {
        wearer = player;
        item = row.Candidate.Item.Item;
        grants = row.Grants;
        phase = current;
        try { action(player, item); }
        finally { ClearScope(); }
    }

    private static void InvokeFunctional(TPlayer player, AccessoryPlanRow<TItem> row,
        Action<TPlayer, AccessoryCandidate<TItem>> action)
    {
        wearer = player;
        item = row.Candidate.Item.Item;
        grants = row.Grants;
        phase = AccessoryPhase.Functional;
        try { action(player, row.Candidate); }
        finally { ClearScope(); }
    }

    private static void ClearScope()
    {
        wearer = null;
        item = null;
        phase = AccessoryPhase.None;
        grants = AccessoryGrant.None;
    }
}
