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
    [ThreadStatic] private static bool preserveNativeTail;
    [ThreadStatic] private static bool enteredNative;

    internal static bool SuppressFunctionalTail(TPlayer player, TItem current) =>
        !preserveNativeTail && IsScoped(player, current, AccessoryPhase.Functional);

    // Selective callback gate only; Full Functionality never truncates the native tail.
    internal static void InvokeSelective(TPlayer player, TItem current, AccessoryPhase currentPhase,
        AccessoryGrant allowed, Action action)
    {
        if (running) throw new InvalidOperationException("Recursive EVS accessory scope");
        running = true; preserveNativeTail = true;
        wearer = player; item = current; phase = currentPhase; grants = allowed;
        try { action(); }
        finally { ClearScope(); preserveNativeTail = false; running = false; }
    }

    internal static bool IsScoped(TPlayer player, TItem current, AccessoryPhase expected) =>
        running && expected != AccessoryPhase.None && phase == expected &&
        ReferenceEquals(player, wearer) && ReferenceEquals(current, item);

    // An outer wrapper may invoke the same native body twice. Only guard this
    // dispatch, never an ordinary slot, another player, or the next vanity row.
    internal static bool SuppressRepeatedEntry(TPlayer player, TItem current, AccessoryPhase expected)
    {
        if (!IsScoped(player, current, expected)) return false;
        if (enteredNative) return true;
        enteredNative = true;
        return false;
    }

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

        int phaseCount = 0;
        running = true;
        try
        {
            // Keep a private, stable copy across callbacks, sized once for
            // populated plans. Empty plans do not need a dispatch buffer.
            List<AccessoryPlanRow<TItem>> accepted = null;
            HashSet<VanitySlotKey> modKeys = null;
            int priorDomain = -1, priorOrder = -1;
            for (int i = 0; i < plan.Count; i++)
            {
                var row = plan[i];
                var candidate = row.Candidate;
                int domain = (int)candidate.Key.Kind;
                if (!FunctionalAccessoryPolicy.ValidSlot(candidate, loadout, ref modKeys) || domain < priorDomain ||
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
                (accepted ??= new(plan.Count)).Add(row);
            }

            if (accepted == null) return AccessoryExecutionResult.Completed;

            // All current identities checked before any native call. The
            // runtime validator is a read-only identity check, not another
            // run of native/foreign qualification callbacks.
            foreach (var row in accepted)
                if (!stillValid(row.Candidate)) return AccessoryExecutionResult.Changed;

            // ATS: native prefix/equip, native functional, then each Mod row's phases.
            bool PrefixEquip(AccessoryPlanRow<TItem> row)
            {
                if ((row.Grants & AccessoryGrant.Prefix) != 0)
                {
                    if (!stillValid(row.Candidate)) return false;
                    phaseCount++;
                    Invoke(player, row, AccessoryPhase.Prefix, prefix);
                }
                if ((row.Grants & AccessoryGrant.Effects) != 0)
                {
                    if (!stillValid(row.Candidate)) return false;
                    phaseCount++;
                    Invoke(player, row, AccessoryPhase.Equip, equip);
                }
                return true;
            }
            bool Functional(AccessoryPlanRow<TItem> row)
            {
                if ((row.Grants & AccessoryGrant.Functional) == 0) return true;
                if (!stillValid(row.Candidate)) return false;
                phaseCount++;
                InvokeFunctional(player, row, functional);
                return true;
            }
            foreach (var row in accepted)
                if (row.Candidate.Key.Kind == VanitySlotKind.Native && !PrefixEquip(row))
                    return AccessoryExecutionResult.Changed;
            foreach (var row in accepted)
                if (row.Candidate.Key.Kind == VanitySlotKind.Native && !Functional(row))
                    return AccessoryExecutionResult.Changed;
            foreach (var row in accepted)
                if (row.Candidate.Key.Kind == VanitySlotKind.Mod && (!PrefixEquip(row) || !Functional(row)))
                    return AccessoryExecutionResult.Changed;
            return AccessoryExecutionResult.Completed;
        }
        catch (Exception ex)
        {
            failure = ex;
            return AccessoryExecutionResult.Failed;
        }
        finally
        {
            entered = phaseCount;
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
        enteredNative = false;
        wearer = null;
        item = null;
        phase = AccessoryPhase.None;
        grants = AccessoryGrant.None;
    }
}
