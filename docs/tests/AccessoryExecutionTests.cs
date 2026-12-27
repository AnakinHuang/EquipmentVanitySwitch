using System;
using System.Collections.Generic;
using System.Linq;
using EquipmentVanitySwitch.Common.Functional;
using EquipmentVanitySwitch.Common.Vanity;
using Exec = EquipmentVanitySwitch.Common.Functional.AccessoryExecution<object, object>;

internal static class AccessoryExecutionTests
{
    private static int total, failures;
    private static void Check(bool ok, string name)
    {
        total++;
        if (!ok) failures++;
        Console.WriteLine((ok ? "PASS " : "FAIL ") + name);
    }
    private static readonly object player = new(), other = new();
    private const AccessoryGrant All = AccessoryGrant.Effects | AccessoryGrant.Prefix | AccessoryGrant.ModEquipmentCallbacks | AccessoryGrant.Functional;

    private static AccessoryPlanRow<object> Row(int row, int type, AccessoryGrant grants = All)
    {
        if (!VanitySlotKey.TryNativeRow(0, row, out var key)) throw new Exception();
        return new(new(key, row, new(new object(), type, type, 0), true, true, true, true, false),
            AccessoryDecision.Accepted, grants);
    }
    private static AccessoryExecutionResult Run(AccessoryPlanRow<object>[] rows, List<string> calls,
        out int entered, out Exception failure, AccessoryGrant allowed = All,
        Func<AccessoryCandidate<object>, bool> valid = null,
        Action<object, object> onPrefix = null, Action<object, object> onEquip = null,
        Action<object, object> onFunctional = null) =>
        Exec.Run(player, 0, rows, allowed, valid ?? (_ => true),
            (p,i) => { calls.Add("prefix"); onPrefix?.Invoke(p,i); },
            (p,i) => { calls.Add("equip"); onEquip?.Invoke(p,i); },
            (p,candidate) => { calls.Add("functional"); onFunctional?.Invoke(p,candidate.Item.Item); },
            out entered, out failure);

    private static int Main()
    {
        var a = Row(3, 100);
        var b = Row(4, 101);
        var calls = new List<string>();
        Check(!Exec.IsScoped(player, a.Candidate.Item.Item, AccessoryPhase.Equip), "Unscoped native call unchanged");
        Check(Run(new[] { a, b }, calls, out int entered, out var failure) == AccessoryExecutionResult.Completed &&
            entered == 6 && failure == null &&
            calls.SequenceEqual(new[] { "prefix", "equip", "prefix", "equip", "functional", "functional" }),
            "Native per-item prefix/equip then functional order");
        calls.Clear();
        VanitySlotKey.TryMod(0,false,"Provider/A",out var ma);
        VanitySlotKey.TryMod(0,false,"Provider/B",out var mb);
        var modA=a with { Candidate=a.Candidate with { Key=ma,Order=0 } };
        var modB=b with { Candidate=b.Candidate with { Key=mb,Order=1 } };
        Check(Run(new[]{a,b,modA,modB},calls,out entered,out _) == AccessoryExecutionResult.Completed &&
            entered==12 && calls.SequenceEqual(new[]{"prefix","equip","prefix","equip","functional","functional",
                "prefix","equip","functional","prefix","equip","functional"}),"ATS mixed native and per-Mod-row order");
        bool fullScope=false;
        Exec.InvokeSelective(player,a.Candidate.Item.Item,AccessoryPhase.Functional,AccessoryGrant.Functional,() =>
            fullScope=Exec.SkipModCallbacks(player,a.Candidate.Item.Item,AccessoryPhase.Functional) &&
                !Exec.SuppressFunctionalTail(player,a.Candidate.Item.Item));
        Check(fullScope && !Exec.IsScoped(player,a.Candidate.Item.Item,AccessoryPhase.Functional),"Full selective scope retains native tail and clears");
        bool threw=false;
        try { Exec.InvokeSelective(player,a.Candidate.Item.Item,AccessoryPhase.Equip,AccessoryGrant.Effects,() => throw new Exception()); }
        catch (Exception) { threw=true; }
        Check(threw && !Exec.IsScoped(player,a.Candidate.Item.Item,AccessoryPhase.Equip),"Full selective scope clears after exception");
        calls.Clear();
        Check(Run(new[] { a with { Grants = AccessoryGrant.Prefix } }, calls, out entered, out _,
            AccessoryGrant.Prefix) == AccessoryExecutionResult.Completed && entered == 1 && calls.SequenceEqual(new[] { "prefix" }),
            "Prefix only calls no equip/functional");
        calls.Clear();
        bool suppressed = false, foreignUnaffected = false, phaseExact = false;
        Check(Run(new[] { a with { Grants = AccessoryGrant.Effects } }, calls, out entered, out _,
            AccessoryGrant.Effects, onEquip: (p,i) =>
            {
                suppressed = Exec.SkipModCallbacks(p,i,AccessoryPhase.Equip);
                foreignUnaffected = !Exec.SkipModCallbacks(other,i,AccessoryPhase.Equip) &&
                    !Exec.SkipModCallbacks(p,new object(),AccessoryPhase.Equip);
                phaseExact = !Exec.SkipModCallbacks(p,i,AccessoryPhase.Functional);
            }) == AccessoryExecutionResult.Completed && entered == 1 &&
            calls.SequenceEqual(new[] { "equip" }) && suppressed && foreignUnaffected && phaseExact,
            "Exact wearer/item/phase Mod callback suppression");
        // Re-entry is scoped to a single phase, wearer and item. Even a repeated
        // physical item is eligible again in a different logical vanity row.
        var same = b with { Candidate = b.Candidate with { Item = a.Candidate.Item } };
        int bodies = 0;
        void Entry(object p, object item, AccessoryPhase phase)
        {
            Check(!Exec.SuppressRepeatedEntry(other, item, phase) &&
                !Exec.SuppressRepeatedEntry(p, new object(), phase), "Foreign calls unaffected");
            if (!Exec.SuppressRepeatedEntry(p, item, phase)) bodies++;
            Check(Exec.SuppressRepeatedEntry(p, item, phase), "Second native entry in this scope is suppressed");
        }
        Check(Run(new[] { a, same }, new List<string>(), out _, out _,
            onEquip: (p,i) => Entry(p,i,AccessoryPhase.Equip),
            onFunctional: (p,i) => Entry(p,i,AccessoryPhase.Functional)) == AccessoryExecutionResult.Completed &&
            bodies == 4 && !Exec.SuppressRepeatedEntry(player, a.Candidate.Item.Item, AccessoryPhase.Equip),
            "Two distinct rows and two phases each remain independent");
        bool modAllowed = false, prefixUnchanged = false;
        calls.Clear();
        Check(Run(new[] { a }, calls, out _, out _, onEquip: (p,i) =>
            modAllowed = !Exec.SkipModCallbacks(p,i,AccessoryPhase.Equip),
            onPrefix: (p,i) => prefixUnchanged = !Exec.SkipModCallbacks(p,i,AccessoryPhase.Equip) &&
                Exec.IsScoped(p,i,AccessoryPhase.Prefix)) == AccessoryExecutionResult.Completed && modAllowed && prefixUnchanged,
            "Allowed Mod equip callbacks and independent native prefix");
        bool tailScope = false;
        Check(Run(new[] { a }, calls, out _, out _, onFunctional: (p,i) =>
            tailScope = Exec.IsScoped(p,i,AccessoryPhase.Functional) &&
                !Exec.IsScoped(other,i,AccessoryPhase.Functional)) == AccessoryExecutionResult.Completed && tailScope,
            "Owner tail gate only exact functional scope");
        calls.Clear();
        Check(Run(new[] { b, a }, calls, out entered, out _) == AccessoryExecutionResult.InvalidPlan && entered == 0,
            "Unordered rows cannot dispatch");
        Check(Run(new[] { a, a }, calls, out entered, out _) == AccessoryExecutionResult.InvalidPlan && entered == 0,
            "Repeated logical row cannot dispatch");
        calls.Clear();
        Check(Run(new[] { a, b with { Candidate = b.Candidate with { Item = a.Candidate.Item } } },
            calls, out entered, out _) == AccessoryExecutionResult.Completed && entered == 6 &&
            calls.SequenceEqual(new[] { "prefix", "equip", "prefix", "equip", "functional", "functional" }),
            "Same Item reference in distinct vanity rows dispatches independently");
        calls.Clear();
        var sameType = b with { Candidate = b.Candidate with
            { Item = new(new object(), a.Candidate.Item.Type, a.Candidate.Item.NetId, 0) } };
        Check(Run(new[] { a, sameType }, calls, out entered, out _) == AccessoryExecutionResult.Completed &&
            entered == 6, "Same item type in distinct vanity rows dispatches independently");
        calls.Clear();
        var wingA = a with { Candidate = a.Candidate with { Item = new(new object(), 100, 100, 1) } };
        var wingB = b with { Candidate = b.Candidate with { Item = new(new object(), 101, 101, 2) } };
        Check(Run(new[] { wingA, wingB }, calls, out entered, out _) == AccessoryExecutionResult.Completed &&
            entered == 6, "Multiple wing items dispatch independently");
        // Start the negative/preflight scenarios with an empty callback trace.
        // Keep their shared trace intact so any unexpected dispatch is detected.
        calls.Clear();
        Check(Run(new[] { a with { Grants = AccessoryGrant.ModEquipmentCallbacks } }, calls, out entered, out _) ==
            AccessoryExecutionResult.InvalidPlan && entered == 0, "Callback bit requires effect bit");
        Check(Run(new[] { a }, calls, out entered, out _, AccessoryGrant.Prefix) == AccessoryExecutionResult.InvalidPlan &&
            entered == 0, "Plan cannot exceed current allowed bits");
        Check(Run(new[] { a with { Decision = AccessoryDecision.Excluded } }, calls, out entered, out _) ==
            AccessoryExecutionResult.InvalidPlan && entered == 0, "Denied row cannot carry a grant");
        Check(Run(new[] { a with { Candidate = a.Candidate with { Excluded = true } } }, calls, out entered, out _) ==
            AccessoryExecutionResult.InvalidPlan && entered == 0, "Excluded item cannot dispatch even malformed accepted row");
        Check(Run(new[] { a, b }, calls, out entered, out _, valid: c => c.Key.NativeRow == 3) ==
            AccessoryExecutionResult.Changed && entered == 0 && calls.Count == 0, "All current identities validated before dispatch");
        bool valid = true;
        Check(Run(new[] { a, b }, calls, out entered, out _, valid: _ => valid,
            onPrefix: (p,i) => valid = false) == AccessoryExecutionResult.Changed && entered == 1 &&
            calls.SequenceEqual(new[] { "prefix" }), "Mid-dispatch mutation stops remaining phases without replay");
        calls.Clear();
        Check(Run(new[] { a, b }, calls, out entered, out failure, onEquip: (p,i) => throw new InvalidOperationException("fixture")) ==
            AccessoryExecutionResult.Failed && entered == 2 && failure is InvalidOperationException &&
            calls.SequenceEqual(new[] { "prefix", "equip" }) &&
            !Exec.IsScoped(player,a.Candidate.Item.Item,AccessoryPhase.Equip), "Thrown native callback stops and clears scope");
        calls.Clear();
        int nestedEntered = -1;
        AccessoryExecutionResult nested = AccessoryExecutionResult.Completed;
        Check(Run(new[] { a }, calls, out entered, out _, onPrefix: (p,i) =>
            nested = Run(new[] { a }, new List<string>(), out nestedEntered, out _)) ==
            AccessoryExecutionResult.Completed && entered == 3 && nestedEntered == 0 &&
            nested == AccessoryExecutionResult.Reentrant, "No nested EVS dispatch");
        calls.Clear();
        Check(Run(new[] { a with { Decision = AccessoryDecision.Locked, Grants = AccessoryGrant.None }, b },
            calls, out entered, out _) == AccessoryExecutionResult.Completed && entered == 3, "Denied row retains no phase");
        Check(Run(new[] { a with { Decision = AccessoryDecision.WingStackingDisabled, Grants = AccessoryGrant.None }, b },
            calls, out entered, out _) == AccessoryExecutionResult.Completed && entered == 3, "Wing stacking opt-out does not block unrelated vanity rows");
        Check(!Exec.IsScoped(player,b.Candidate.Item.Item,AccessoryPhase.Functional), "Successful execution clears scope");
        calls.Clear();
        Check(Run(Array.Empty<AccessoryPlanRow<object>>(), calls, out entered, out _, AccessoryGrant.None) ==
            AccessoryExecutionResult.Completed && entered == 0 && calls.Count == 0, "Empty disabled plan no native effects");
        VanitySlotKey.TryFunctionalArmor(0, 1, out var armorKey);
        var wrongKey = a with { Candidate = a.Candidate with { Key = armorKey } };
        Check(Run(new[] { wrongKey }, calls, out entered, out _) == AccessoryExecutionResult.InvalidPlan &&
            entered == 0, "Reject armor keys even when supplied directly to execution");
        VanitySlotKey.TryMod(0, false, "Owner/SharedKey", out var duplicate);
        var firstMod = a with { Candidate = a.Candidate with { Key = duplicate, Order = 0 } };
        var nextMod = b with { Candidate = b.Candidate with { Key = duplicate, Order = 1 } };
        Check(Run(new[] { firstMod, nextMod }, calls, out entered, out _) == AccessoryExecutionResult.InvalidPlan &&
            entered == 0, "Logical Mod keys stay unique across distinct loader indices");
        Console.WriteLine($"Accessory execution: {total - failures}/{total} PASS");
        return failures == 0 ? 0 : 1;
    }
}
