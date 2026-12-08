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
        // C4: accepted-row quota, domain independence, metadata categories and invalid settings.
        Check(all.LimitsValid && all.NativeLimit == 7 && all.UnlimitedMod && all.AllowWings && all.AllowShoes,
            "C4 old five-argument options preserve unlimited/default behavior");
        Check(Plan(new[] { a, b, Extra(0, 102) }, all with { NativeLimit = 0 })
            .Select(x => x.Decision).SequenceEqual(new[] { AccessoryDecision.LimitReached, AccessoryDecision.LimitReached,
                AccessoryDecision.Accepted }), "C4 native zero does not disable Mod grants");
        Check(Plan(new[] { a, Extra(0, 102) }, all with { UnlimitedMod = false, ModLimit = 0 })
            .Select(x => x.Decision).SequenceEqual(new[] { AccessoryDecision.Accepted, AccessoryDecision.LimitReached }),
            "C4 Mod zero does not disable native grants");
        Check(Plan(new[] { b, a }, all with { NativeLimit = 1 })
            .Select(x => x.Decision).SequenceEqual(new[] { AccessoryDecision.Accepted, AccessoryDecision.LimitReached }),
            "C4 deterministic native budget in actual row order");
        Check(Plan(new[] { Extra(9, 109), Extra(2, 102), a }, all with { NativeLimit = 1, UnlimitedMod = false, ModLimit = 1 })
            .Select(x => x.Decision).SequenceEqual(new[] { AccessoryDecision.Accepted, AccessoryDecision.Accepted,
                AccessoryDecision.LimitReached }), "C4 independent domains and actual Mod loader order");
        Check(Plan(new[] { a with { Item = default }, b with { Excluded = true }, Row(5, 103) },
            all with { NativeLimit = 1 })[2].Decision == AccessoryDecision.Accepted,
            "C4 empty and excluded rows do not spend quota");
        Check(Plan(new[] { a, b, Row(5, 103), Row(6, 104) }, all with { NativeLimit = 1 },
            existing: new[] { Item(101) }, coverage: new(true, true, 1, false), equip: c => c.Order != 5)
            .Select(x => x.Decision).SequenceEqual(new[] { AccessoryDecision.ExternalOwner, AccessoryDecision.Duplicate,
                AccessoryDecision.NativeVeto, AccessoryDecision.Accepted }), "C4 foreign, duplicate and veto do not spend quota");
        Check(Plan(new[] { a with { Unlocked = false }, b with { DifficultyAllowed = false }, Row(5, 103) },
            all with { NativeLimit = 1 })[2].Decision == AccessoryDecision.Accepted, "C4 locked/difficulty rows do not spend quota");
        Check(Plan(new[] { a, b }, all with { NativeLimit = 1, Effects = false })[0].Grants == AccessoryGrant.Prefix &&
            Plan(new[] { a, b }, all with { NativeLimit = 1, Effects = false })[1].Decision == AccessoryDecision.LimitReached,
            "C4 prefix-only uses same physical row budget");
        Check(Plan(new[] { a, b }, all with { NativeLimit = 1 })[0].Grants == all.Grants,
            "C4 all enabled phases consume only one row");
        Check(Plan(Enumerable.Range(0, 260).Select(i => Extra(i, 1000 + i)).ToArray())
            .All(x => x.Decision == AccessoryDecision.Accepted), "C4 unlimited exceeds finite editor maximum");
        Check(Plan(Enumerable.Range(0, 260).Select(i => Extra(i, 1000 + i)).ToArray(),
            all with { UnlimitedMod = false, ModLimit = 250 }).Count(x => x.Decision == AccessoryDecision.Accepted) == 250,
            "C4 finite editor maximum is enforced only in finite mode");
        Check(Plan(new[] { Extra(0, 102) }, all with { ModSlots = false, UnlimitedMod = true })[0].Decision ==
            AccessoryDecision.Disabled, "C4 unlimited does not bypass Mod slot permission");
        Check(!FunctionalAccessoryPolicy.TryPlan(0, all with { NativeLimit = 8 }, default, true, empty,
            new[] { a }, (x,y) => true, c => true, out var badNative) && badNative.Length == 0,
            "C4 invalid native range fails closed");
        Check(!FunctionalAccessoryPolicy.TryPlan(0, all with { UnlimitedMod = false, ModLimit = -1 }, default, true, empty,
            new[] { Extra(0, 102) }, (x,y) => true, c => true, out var badMod) && badMod.Length == 0,
            "C4 invalid finite Mod range fails closed");
        Check(!FunctionalAccessoryPolicy.TryPlan(0, all with { ModLimit = 251 }, default, true, empty,
            new[] { a }, (x,y) => true, c => true, out _), "C4 invalid stored finite value rejected even while unlimited");
        var wing = a with { Item = Item(100, 1) };
        var shoe = b with { Item = Item(101) with { Shoes = true } };
        var modWing = Extra(0, 102) with { Item = Item(102) with { SampleWing = true } };
        var modShoe = Extra(1, 103) with { Item = Item(103) with { Shoes = true } };
        Check(Plan(new[] { wing, modWing, shoe, modShoe }, all with { AllowWings = false })
            .Select(x => x.Decision).SequenceEqual(new[] { AccessoryDecision.CategoryDisabled, AccessoryDecision.Accepted,
                AccessoryDecision.CategoryDisabled, AccessoryDecision.Accepted }), "C4 wing gate applies to actual and sample wings in both domains");
        Check(Plan(new[] { shoe, modShoe, wing }, all with { AllowShoes = false })
            .Select(x => x.Decision).SequenceEqual(new[] { AccessoryDecision.Accepted, AccessoryDecision.CategoryDisabled,
                AccessoryDecision.CategoryDisabled }), "C4 shoe gate independent of physical slot and wing gate");
        var mixed = modWing with { Item = modWing.Item with { Shoes = true } };
        Check(Plan(new[] { mixed }, all with { AllowShoes = false })[0].Grants == AccessoryGrant.None &&
            Plan(new[] { mixed }, all with { AllowWings = false })[0].Grants == AccessoryGrant.None &&
            Plan(new[] { mixed })[0].Decision == AccessoryDecision.Accepted, "C4 mixed-category item requires both permissions");
        Check(Plan(new[] { wing }, existing: new[] { Item(104) with { SampleWing = true } })[0].Decision ==
            AccessoryDecision.WingsConflict, "C4 existing sample wing retains occupancy priority");
        Check(Plan(new[] { modWing }, existing: new[] { Item(104, 2) })[0].Decision ==
            AccessoryDecision.WingsConflict, "C4 candidate sample wing conflicts with actual wing");
        Check(Plan(new[] { shoe, modShoe }).All(x => x.Decision == AccessoryDecision.Accepted),
            "C4 no invented global shoe conflict when native queries permit coexistence");
        Check(Plan(new[] { wing, b }, all with { NativeLimit = 1, AllowWings = false })[1].Decision ==
            AccessoryDecision.Accepted, "C4 category denial does not spend quota");
        Check(Plan(new[] { shoe }, all with { Effects = false, AllowShoes = false })[0].Grants ==
            AccessoryGrant.None, "C4 category gate also disables prefix-only grants");
        Check(!(all with { NativeLimit = 0, UnlimitedMod = false, ModLimit = 0 }).HasAvailableDomain &&
            !(all with { NativeLimit = 0, ModSlots = false }).HasAvailableDomain &&
            (all with { NativeLimit = 0, ModLimit = 0 }).HasAvailableDomain,
            "C4 zero-domain fast path and unlimited independence");
        Check(all != (all with { NativeLimit = 1 }) && all != (all with { ModLimit = 1 }) &&
            all != (all with { UnlimitedMod = false }) && all != (all with { AllowWings = false }) &&
            all != (all with { AllowShoes = false }), "C4 capture equality covers every new setting");
        Console.WriteLine($"Functional accessory policy: {total - failures}/{total} PASS");
        return failures == 0 ? 0 : 1;
    }
}
