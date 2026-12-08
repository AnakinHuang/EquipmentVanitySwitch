using System;
using System.Linq;
using EquipmentVanitySwitch.Common.Functional;
using EquipmentVanitySwitch.Common.Vanity;

internal static class FunctionalAccessoryPolicyTests
{
    private static int total, failures;
    private static void Check(bool ok, string name)
    {
        total++;
        if (!ok) failures++;
        Console.WriteLine((ok ? "PASS " : "FAIL ") + name);
    }

    private static VanitySlotKey Native(int row, int loadout = 0)
    {
        if (!VanitySlotKey.TryNativeRow(loadout, row, out var key)) throw new Exception();
        return key;
    }

    private static VanitySlotKey Mod(int order, int loadout = 0, bool shared = false)
    {
        if (!VanitySlotKey.TryMod(loadout, shared, "Provider/Slot" + order, out var key)) throw new Exception();
        return key;
    }

    private static AccessoryItem<object> Item(int type, int wing = 0) => new(new object(), type, type, wing);
    private static AccessoryCandidate<object> Row(int row, int type, int wing = 0) =>
        new(Native(row), row, Item(type, wing), true, true, true, true, false);
    private static AccessoryCandidate<object> Extra(int order, int type, bool shared = false) =>
        new(Mod(order, 0, shared), order, Item(type), true, true, true, true, false);

    private static readonly AccessoryOptions all = new(true, true, true, true, true);
    private static readonly AccessoryItem<object>[] empty = Array.Empty<AccessoryItem<object>>();

    private static AccessoryPlanRow<object>[] Plan(AccessoryCandidate<object>[] rows,
        AccessoryOptions? options = null, AccessoryItem<object>[] existing = null,
        AntisocialCoverage coverage = default, Func<object, object, bool> pair = null,
        Func<AccessoryCandidate<object>, bool> equip = null)
    {
        if (!FunctionalAccessoryPolicy.TryPlan(0, options ?? all, coverage, true,
            existing ?? empty, rows, pair ?? ((a,b) => true), equip ?? (c => true), out var result))
            throw new Exception("Invalid fixture");
        return result;
    }

    private static int Main()
    {
        var a = Row(3, 100);
        var b = Row(4, 101);
        Check(default(AccessoryOptions).Grants == AccessoryGrant.None, "All new grant options default off");
        Check((all with { Master = false }).Grants == AccessoryGrant.None, "Master dominates children");
        Check((all with { Effects = false }).Grants == AccessoryGrant.Prefix, "Prefix independent of effects and Mod callbacks");
        Check((all with { Prefixes = false, ModCallbacks = false }).Grants == AccessoryGrant.Effects, "Native effects independent of prefix and callbacks");
        Check((all with { Prefixes = false }).Grants == (AccessoryGrant.Effects | AccessoryGrant.ModEquipmentCallbacks), "Mod equipment callbacks subordinate to effects");
        Check(FunctionalAccessoryPolicy.TryPlan<object>(0, default, default, false, null, new[] { a }, null, null, out var inactive) &&
            inactive.Length == 0, "Inactive master does not query or require foreign occupancy");
        Check(Plan(new[] { a })[0].Grants == all.Grants, "Eligible actual item gets exactly requested phase bits");
        Check(Plan(new[] { a with { Excluded = true } })[0].Decision == AccessoryDecision.Excluded, "Exclusion wins");
        Check(Plan(new[] { a with { Item = default } })[0].Decision == AccessoryDecision.Empty, "Air cannot grant");
        Check(Plan(new[] { a with { Accessory = false } })[0].Decision == AccessoryDecision.WrongKind, "Wrong equipment kind");
        Check(Plan(new[] { a with { Unlocked = false } })[0].Decision == AccessoryDecision.Locked, "Locked row");
        Check(Plan(new[] { a with { DifficultyAllowed = false } })[0].Decision == AccessoryDecision.Difficulty, "Difficulty restriction");
        Check(Plan(new[] { Extra(0, 100) with { Supported = false } })[0].Decision == AccessoryDecision.UnsupportedSlot, "Unsupported custom slot");
        Check(Plan(new[] { Extra(0, 100) }, all with { ModSlots = false })[0].Decision == AccessoryDecision.Disabled, "Independent Mod slot gate");
        Check(Plan(new[] { a }, existing: new[] { Item(100) })[0].Decision == AccessoryDecision.Duplicate, "Existing functional item wins duplicate");
        Check(Plan(new[] { a with { Item = Item(100, 2) } }, existing: new[] { Item(102, 1) })[0].Decision ==
            AccessoryDecision.WingsConflict, "Existing functional wings win");
        Check(Plan(new[] { b, a with { Item = b.Item } }).Select(x => x.Decision).SequenceEqual(
            new[] { AccessoryDecision.Accepted, AccessoryDecision.Duplicate }), "Native row order, same item reference");
        Check(Plan(new[] { Extra(0, 100), a }).Select(x => x.Decision).SequenceEqual(
            new[] { AccessoryDecision.Accepted, AccessoryDecision.Duplicate }), "Native candidates precede Mod slots");
        Check(Plan(new[] { Extra(9, 100), Extra(2, 100) })[0].Candidate.Order == 2, "Actual Mod order, not stable-name sort");
        int pairs = 0, equips = 0;
        Check(Plan(new[] { a }, existing: new[] { Item(102) }, pair: (x,y) => { pairs++; return false; },
            equip: c => { equips++; return true; })[0].Decision == AccessoryDecision.MutualExclusion &&
            pairs == 1 && equips == 0, "Actual pair veto prevents extra equip query");
        Check(Plan(new[] { a }, equip: c => false)[0].Decision == AccessoryDecision.NativeVeto, "Native destination veto");
        Check(Plan(new[] { a with { Excluded = true }, b }, pair: (x,y) => throw new Exception(),
            equip: c => c.Key.NativeRow == 4)[1].Decision == AccessoryDecision.Accepted, "Denied item does not occupy the next candidate");
        Check(Plan(new[] { a, b }, coverage: new(true, true, 1, false)).Select(x => x.Decision).SequenceEqual(
            new[] { AccessoryDecision.ExternalOwner, AccessoryDecision.Accepted }), "Antisocial partial native range");
        Check(Plan(new[] { a, Extra(0, 102) }, coverage: new(true, true, -1, false)).Select(x => x.Decision).SequenceEqual(
            new[] { AccessoryDecision.ExternalOwner, AccessoryDecision.Accepted }), "Antisocial all native independent of Mod coverage");
        Check(Plan(new[] { a, Extra(0, 102) }, coverage: new(true, true, 0, true)).Select(x => x.Decision).SequenceEqual(
            new[] { AccessoryDecision.Accepted, AccessoryDecision.ExternalOwner }), "Antisocial Mod-only coverage");
        Check(Plan(new[] { a, Extra(0, 102) }, coverage: new(true, false, 0, false)).All(
            x => x.Decision == AccessoryDecision.ExternalOwner), "Unknown loaded Antisocial never inferred disabled");
        Check(Plan(new[] { a, Extra(0, 102) }, coverage: new(false, false, -99, true)).All(
            x => x.Decision == AccessoryDecision.Accepted), "Absent Antisocial has no claim");
        Check(Plan(new[] { a }, existing: new[] { Item(100), Item(100) })[0].Decision ==
            AccessoryDecision.Duplicate, "Preserve all existing occupancy even if foreign items already conflict");
        Check(!FunctionalAccessoryPolicy.TryPlan(0, all, default, false, empty, new[] { a },
            (x,y) => true, c => true, out var incomplete) && incomplete.Length == 0, "Incomplete external occupancy rejects plan");
        Check(!FunctionalAccessoryPolicy.TryPlan(0, all, default, true, empty, new[] { a, a },
            (x,y) => true, c => true, out var repeated) && repeated.Length == 0, "Duplicate candidate slot cannot dispatch");
        Check(!FunctionalAccessoryPolicy.TryPlan(0, all, default, true, empty, new[] { a with { Key = Native(3, 1) } },
            (x,y) => true, c => true, out _), "Wrong loadout rejects plan");
        Check(!FunctionalAccessoryPolicy.TryPlan(0, all, default, true, empty, new[] { a with { Key = Native(2), Order = 2 } },
            (x,y) => true, c => true, out _), "Armor identity not an accessory candidate");
        Check(!FunctionalAccessoryPolicy.TryPlan(0, all, default, true, empty, new[] { Extra(0, 100),
            Extra(1, 101) with { Order = 0 } }, (x,y) => true, c => true, out _), "Ambiguous native order rejected");
        Check(!FunctionalAccessoryPolicy.TryPlan(0, all, default, true, empty, new[] { a, b },
            (x,y) => throw new Exception(), c => true, out var failed) && failed.Length == 0,
            "Foreign exception discards whole plan before grant");
        Check(Plan(Enumerable.Range(0, 210).Reverse().Select(i => Extra(i, 1000 + i, i % 2 == 0)).ToArray())
            .All(x => x.Decision == AccessoryDecision.Accepted), "Dynamic 210 candidates no invented 25-slot limit");
        Check(Plan(new[] { a }, all with { Effects = false }, new[] { Item(100) })[0].Grants ==
            AccessoryGrant.None, "Prefix-only still respects functional priority");
        Check(Plan(new[] { Extra(0, 100, true) })[0].Candidate.Key.IsShared, "Shared slot retains stable logical identity");
        Console.WriteLine($"Functional accessory policy: {total - failures}/{total} PASS");
        return failures == 0 ? 0 : 1;
    }
}
