using System;
using System.Collections.Generic;

namespace EquipmentVanitySwitch.Common.Functional;

// Scoped to the actual wearer and actual item. Ordinary equipment remains
// untouched; duplicate item types across functional and vanity rows are allowed.
internal static class ArmorPieceExecution<TPlayer, TItem> where TPlayer : class where TItem : class
{
    [ThreadStatic] private static bool running, enteredNative;
    [ThreadStatic] private static TPlayer wearer;
    [ThreadStatic] private static TItem item;
    [ThreadStatic] private static ArmorGrant grants;

    internal static bool Running => running;
    internal static void InvokeSelective(TPlayer player, TItem current, ArmorGrant allowed, Action action)
    {
        if (running) throw new InvalidOperationException("Recursive EVS armor scope");
        running = true; wearer = player; item = current; grants = allowed; enteredNative = false;
        try
        {
            action();
            if (!enteredNative) throw new InvalidOperationException("EVS selective armor entry not observed");
        }
        finally { Clear(); running = false; }
    }
    internal static bool IsScoped(TPlayer player, TItem current) =>
        running && wearer != null && item != null &&
        ReferenceEquals(player, wearer) && ReferenceEquals(current, item);
    internal static bool SkipBase(TPlayer player, TItem current) =>
        IsScoped(player, current) && (grants & ArmorGrant.BaseStats) == 0;
    internal static bool SkipSpecial(TPlayer player, TItem current) =>
        IsScoped(player, current) && (grants & ArmorGrant.Special) == 0;
    internal static bool SkipModCallbacks(TPlayer player, TItem current) =>
        IsScoped(player, current) && (grants & ArmorGrant.ModCallbacks) == 0;

    internal static bool SuppressRepeatedEntry(TPlayer player, TItem current)
    {
        if (!IsScoped(player, current)) return false;
        if (enteredNative) return true;
        enteredNative = true;
        return false;
    }

    internal static AccessoryExecutionResult Run(TPlayer player, IReadOnlyList<ArmorPlanRow<TItem>> plan,
        ArmorGrant allowed, Func<ArmorCandidate<TItem>, bool> valid, Action<TPlayer,TItem> dispatch,
        out int entered, out Exception failure)
    {
        entered = 0;
        failure = null;
        if (running) return AccessoryExecutionResult.Reentrant;
        if (player == null || plan == null || plan.Count != 3 || valid == null || dispatch == null ||
            !FunctionalArmorPolicy.ValidGrants(allowed)) return AccessoryExecutionResult.InvalidPlan;
        running = true;
        try
        {
            var accepted = new List<ArmorPlanRow<TItem>>();
            for (int i = 0; i < 3; i++)
            {
                var row = plan[i];
                var c = row.Candidate;
                if (c.Part != i || !FunctionalArmorPolicy.ValidGrants(row.Grants) ||
                    (row.Decision == ArmorDecision.Accepted) != (row.Grants != ArmorGrant.None) ||
                    (row.Grants != ArmorGrant.None && row.Grants != allowed))
                    return AccessoryExecutionResult.InvalidPlan;
                if (row.Grants == ArmorGrant.None) continue;
                if (!c.Item.Matches(i) || !c.Unlocked || !c.DifficultyAllowed || c.Excluded)
                    return AccessoryExecutionResult.InvalidPlan;
                accepted.Add(row);
            }
            foreach (var row in accepted)
                if (!valid(row.Candidate)) return AccessoryExecutionResult.Changed;

            foreach (var row in accepted)
            {
                if (!valid(row.Candidate)) return AccessoryExecutionResult.Changed;
                wearer = player;
                item = row.Candidate.Item.Item;
                grants = row.Grants;
                enteredNative = false;
                try
                {
                    entered++;
                    dispatch(player, item);
                    if (!enteredNative) return AccessoryExecutionResult.Changed;
                }
                finally { Clear(); }
            }
            return AccessoryExecutionResult.Completed;
        }
        catch (Exception ex) { failure = ex; return AccessoryExecutionResult.Failed; }
        finally { Clear(); running = false; }
    }

    private static void Clear()
    {
        wearer = null;
        item = null;
        grants = ArmorGrant.None;
        enteredNative = false;
    }
}
