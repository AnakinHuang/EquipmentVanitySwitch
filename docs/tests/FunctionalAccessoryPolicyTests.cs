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
    private static AccessoryItem<object> Item(int type, int wing = 0, bool sampleWing = false, bool shoes = false) =>
        new(new object(), type, type, wing, sampleWing, shoes);
    private static AccessoryCandidate<object> Row(int row, int type, int wing = 0,
        bool sampleWing = false, bool shoes = false) =>
        new(Native(row), row, Item(type, wing, sampleWing, shoes), true, true, true, true, false);
    private static AccessoryCandidate<object> Extra(int order, int type, bool shared = false) =>
        new(Mod(order, 0, shared), order, Item(type), true, true, true, true, false);
    private static readonly AccessoryOptions all = new(true, true, true, true, true, AllowWings: true, AllowShoes: true);
    private static AccessoryPlanRow<object>[] Plan(AccessoryCandidate<object>[] rows,
        AccessoryOptions? options = null, AntisocialCoverage coverage = default, bool baselineComplete = true,
        bool existingWingActive = false)
    {
        if (!FunctionalAccessoryPolicy.TryPlan(0, options ?? all, coverage, baselineComplete, existingWingActive, rows, out var result))
            throw new Exception("Invalid fixture");
        return result;
    }

    private static int Main()
    {
        var a = Row(3, 100);
        var b = Row(4, 101);
        Check(default(AccessoryOptions).Grants == AccessoryGrant.None, "A zero-initialized policy grants nothing");
        var defaults = new AccessoryOptions(true, true, true, true, true);
        Check(defaults.AllowWings && defaults.AllowShoes && !defaults.AllowMultipleWings,
            "Wings and shoes default on without wing stacking");
        Check(Plan(new[] { Row(3, 110, 1), Row(4, 111, 0, false, true) }, defaults)
            .All(x => x.Decision == AccessoryDecision.Accepted),
            "Default permissions allow a wing and shoes");
        Check(Plan(new[] { Row(3, 110, 1), Row(4, 111, 0, false, true) },
            defaults with { AllowWings = false, AllowShoes = false })
            .All(x => x.Decision == AccessoryDecision.CategoryDisabled),
            "Explicit category switches still suppress vanity wings and shoes");
        Check((all with { Master = false }).Grants == AccessoryGrant.None, "Master dominates children");
        Check((all with { Effects = false }).Grants == AccessoryGrant.Prefix, "Prefix independent of effects and Mod callbacks");
        Check((all with { Prefixes = false, ModCallbacks = false }).Grants ==
            (AccessoryGrant.Effects | AccessoryGrant.Functional), "Armor and functional phases independent of prefix/callbacks");
        Check((all with { Prefixes = false }).Grants ==
            (AccessoryGrant.Effects | AccessoryGrant.Functional | AccessoryGrant.ModEquipmentCallbacks),
            "Mod equipment callbacks subordinate to effect phases");
        Check(FunctionalAccessoryPolicy.TryPlan<object>(0, default, default, false, new[] { a }, out var inactive) &&
            inactive.Length == 0, "Inactive master does not require occupancy or foreign queries");
        Check(Plan(new[] { a })[0].Grants == all.Grants, "Eligible item gets exactly requested phase bits");
        Check(Plan(new[] { a with { Excluded = true } })[0].Decision == AccessoryDecision.Excluded, "Explicit exclusion wins");
        Check(Plan(new[] { a with { Item = default } })[0].Decision == AccessoryDecision.Empty, "Air cannot grant");
        var nonAccessory = a with { Accessory = false };
        Check(Plan(new[] { nonAccessory })[0].Grants ==
            (AccessoryGrant.Effects | AccessoryGrant.Functional | AccessoryGrant.ModEquipmentCallbacks),
            "Non-accessory item still receives armor/equip effects but no prefix benefits");
        Check(Plan(new[] { nonAccessory }, all with { Effects = false, Prefixes = true })[0].Decision ==
            AccessoryDecision.NoApplicableGrant, "Prefix-only phase requires an accessory item");
        Check(Plan(new[] { a with { Unlocked = false } })[0].Decision == AccessoryDecision.Locked, "Locked vanity row");
        var expertOnlyNative = Plan(new[] { a with { DifficultyAllowed = false } })[0];
        Check(expertOnlyNative.Decision == AccessoryDecision.Accepted &&
            expertOnlyNative.Grants == (AccessoryGrant.Functional | AccessoryGrant.ModEquipmentCallbacks),
            "Native expertOnly outside Expert retains ApplyEquipFunctional but skips prefix and armor benefits");
        var expertOnlyMod = Plan(new[] { Extra(0, 103) with { DifficultyAllowed = false } })[0];
        Check(expertOnlyMod.Decision == AccessoryDecision.Accepted && expertOnlyMod.Grants == all.Grants,
            "Mod vanity slots do not receive an extra expertOnly gate");
        Check(Plan(new[] { Extra(0, 100) with { Supported = false } })[0].Decision == AccessoryDecision.UnsupportedSlot,
            "Unsupported custom slot");
        Check(Plan(new[] { Extra(0, 100) }, all with { ModSlots = false })[0].Decision == AccessoryDecision.Disabled,
            "Independent Mod slot gate");

        var sameReference = b with { Item = a.Item };
        Check(Plan(new[] { a, sameReference }).All(x => x.Decision == AccessoryDecision.Accepted),
            "Same Item reference in two vanity rows is accepted twice");
        Check(Plan(new[] { a, b with { Item = Item(100) } }).All(x => x.Decision == AccessoryDecision.Accepted),
            "Same item type in two vanity rows is accepted twice");
        Check(Plan(new[] { Row(3, 110, 1), Row(4, 111, 2) }, all with { AllowMultipleWings = true }).All(x => x.Decision == AccessoryDecision.Accepted),
            "Multiple actual wings may stack when enabled");
        Check(Plan(new[] { Row(3, 110, 0, true), Row(4, 111, 0, true) }, all with { AllowMultipleWings = true }).All(x => x.Decision == AccessoryDecision.Accepted),
            "Multiple sample-classified wings may stack when enabled");
        Check(Plan(new[] { Row(3, 110, 1) }, existingWingActive: true)[0].Decision == AccessoryDecision.WingStackingDisabled,
            "Default off suppresses an extra vanity wing after a wing effect was observed");
        Check(Plan(new[] { Row(3, 110, 1) }, existingWingActive: false)[0].Decision == AccessoryDecision.Accepted,
            "Default off still allows a vanity wing when no other wing effect is active");
        Check(Plan(new[] { Row(3, 110, 1) }, all with { AllowMultipleWings = true }, existingWingActive: true)[0].Decision == AccessoryDecision.Accepted,
            "AllowMultipleWings permits an additional vanity wing alongside an existing wing");
        Check(Plan(new[] { a }, existingWingActive: true)[0].Decision == AccessoryDecision.Accepted,
            "Existing wing state never suppresses non-wing accessories");
        Check(Plan(new[] { Row(3, 110, 1), Row(4, 111, 2) }, existingWingActive: false).All(x => x.Decision == AccessoryDecision.Accepted),
            "EVS does not impose an internal wing cap when no prior wing effect exists");

        var atsAll = new AntisocialCoverage(true, true, -1, true);
        Check(Plan(new[] { a }, coverage: atsAll)[0].Decision == AccessoryDecision.ExternalOwner,
            "Antisocial full native ownership prevents duplicate provider dispatch");
        Check(Plan(new[] { a, b }, coverage: new(true, true, 1, false))
            .Select(x => x.Decision).SequenceEqual(new[] { AccessoryDecision.ExternalOwner, AccessoryDecision.Accepted }),
            "Partial Antisocial ownership blocks only the claimed native prefix");
        Check(Plan(new[] { Extra(0, 100) }, coverage: new(true, true, 0, true))[0].Decision ==
            AccessoryDecision.ExternalOwner, "Antisocial Mod ownership is independent");
        Check(Plan(new[] { a }, coverage: new(true, false, 0, false))[0].Decision ==
            AccessoryDecision.ExternalOwner, "Unverified loaded Antisocial fails closed");

        Check(all.LimitsValid && all.NativeLimit == 7 && all.UnlimitedNative && all.UnlimitedMod,
            "Native and Mod unlimited defaults are both on");
        Check(Plan(new[] { a, b }, all with { NativeLimit = 0, UnlimitedNative = true })
            .All(x => x.Decision == AccessoryDecision.Accepted), "Native unlimited ignores the retained finite slider");
        Check(Plan(new[] { a, b }, all with { NativeLimit = 0, UnlimitedNative = false })
            .All(x => x.Decision == AccessoryDecision.LimitReached), "Native finite zero disables only native grants");
        Check(Plan(new[] { a, b }, all with { NativeLimit = 1, UnlimitedNative = false })
            .Select(x => x.Decision).SequenceEqual(new[] { AccessoryDecision.Accepted, AccessoryDecision.LimitReached }),
            "Native finite budget follows native row order");
        Check(Plan(new[] { a, Extra(0, 102) }, all with { NativeLimit = 0, UnlimitedNative = false })
            .Select(x => x.Decision).SequenceEqual(new[] { AccessoryDecision.LimitReached, AccessoryDecision.Accepted }),
            "Native zero does not disable the independent Mod domain");
        Check(Plan(new[] { Extra(0, 102), Extra(1, 103) }, all with { UnlimitedMod = false, ModLimit = 1 })
            .Select(x => x.Decision).SequenceEqual(new[] { AccessoryDecision.Accepted, AccessoryDecision.LimitReached }),
            "Mod finite budget remains independent");
        Check(Plan(new[] { Extra(0, 102) }, all with { UnlimitedMod = false, ModLimit = 0 })[0].Decision ==
            AccessoryDecision.LimitReached, "Mod finite zero disables only Mod grants");
        Check(Plan(Enumerable.Range(0, 260).Select(i => Extra(i, 1000 + i)).ToArray())
            .All(x => x.Decision == AccessoryDecision.Accepted), "Unlimited Mod domain has no invented 250-row runtime cap");
        Check(Plan(Enumerable.Range(0, 260).Select(i => Extra(i, 1000 + i)).ToArray(),
            all with { UnlimitedMod = false, ModLimit = 250 }).Count(x => x.Decision == AccessoryDecision.Accepted) == 250,
            "Mod finite editor maximum is enforced only in finite mode");
        Check(!(all with { NativeLimit = 0, UnlimitedNative = false, UnlimitedMod = false, ModLimit = 0 }).HasAvailableDomain,
            "Zero finite domains take the inactive fast path");
        Check((all with { NativeLimit = 0, UnlimitedNative = true, ModSlots = false }).HasAvailableDomain,
            "Native unlimited remains available without Mod slots");

        Check(Plan(new[] { Row(3, 110, 1), Extra(0, 111) }, all with { AllowWings = false })
            .Select(x => x.Decision).SequenceEqual(new[] { AccessoryDecision.CategoryDisabled, AccessoryDecision.Accepted }),
            "Wing permission is an explicit category gate");
        Check(Plan(new[] { Row(3, 110, 0, false, true), Extra(0, 111) }, all with { AllowShoes = false })
            .Select(x => x.Decision).SequenceEqual(new[] { AccessoryDecision.CategoryDisabled, AccessoryDecision.Accepted }),
            "Shoe permission is an explicit category gate");
        var mixed = Row(3, 112, 1, true, true);
        Check(Plan(new[] { mixed }, all with { AllowShoes = false })[0].Decision == AccessoryDecision.CategoryDisabled &&
            Plan(new[] { mixed }, all with { AllowWings = false })[0].Decision == AccessoryDecision.CategoryDisabled &&
            Plan(new[] { mixed })[0].Decision == AccessoryDecision.Accepted,
            "Mixed-category item requires both explicit permissions");

        Check(!FunctionalAccessoryPolicy.TryPlan(1, all, default, true, new[] { a }, out _),
            "Candidate from another loadout is rejected");
        Check(!FunctionalAccessoryPolicy.TryPlan(0, all, default, false, new[] { a }, out _),
            "Incomplete baseline observation rejects the whole plan");
        Check(!FunctionalAccessoryPolicy.TryPlan(0, all with { NativeLimit = 8 }, default, true, new[] { a }, out _),
            "Invalid native range fails closed even while unlimited");
        Check(!FunctionalAccessoryPolicy.TryPlan(0, all with { ModLimit = 251 }, default, true, new[] { a }, out _),
            "Invalid stored Mod value fails closed even while unlimited");
        Check(!FunctionalAccessoryPolicy.TryPlan(0, all with { UnlimitedMod = false, ModLimit = -1 }, default, true,
            new[] { Extra(0, 102) }, out _), "Negative finite Mod value fails closed");
        Check(!FunctionalAccessoryPolicy.TryPlan(0, all, default, true, new[] { a, a }, out _),
            "Repeated logical row cannot dispatch twice");
        Check(Plan(new[] { a with { Unlocked = false }, b }).Last().Decision == AccessoryDecision.Accepted,
            "Denied row does not consume the accepted-row budget");
        Check(Plan(new[] { a, b }, all with { Effects = false, Prefixes = true, NativeLimit = 1, UnlimitedNative = false })
            .Select(x => x.Grants).SequenceEqual(new[] { AccessoryGrant.Prefix, AccessoryGrant.None }),
            "Prefix-only grants use the same native physical-row budget");
        Check(Plan(new[] { a, b }, all with { NativeLimit = 1, UnlimitedNative = false })[0].Grants == all.Grants,
            "All enabled phases consume one accepted physical row");
        Check(Plan(new[] { Extra(2, 202), b, Extra(1, 201), a }).Select(x => x.Candidate.Item.Type)
            .SequenceEqual(new[] { 100, 101, 201, 202 }), "Shuffled input keeps native then loader order");
        Check(!FunctionalAccessoryPolicy.TryPlan(0, all, default, true,
            new[] { Extra(1, 201), Extra(2, 202) with { Order = 1 } }, out _), "Duplicate loader index fails closed");
        Check(!FunctionalAccessoryPolicy.TryPlan(0, all, default, true,
            new[] { Extra(1, 201), Extra(1, 202) with { Order = 4 } }, out _), "Duplicate logical Mod key fails closed");
        VanitySlotKey.TryFunctionalArmor(0, 1, out var armorKey);
        Check(!FunctionalAccessoryPolicy.TryPlan(0, all, default, true,
            new[] { a with { Key = armorKey } }, out _), "Armor visibility keys are not accessory rows");
        Console.WriteLine($"Functional accessory policy: {total - failures}/{total} PASS");
        return failures == 0 ? 0 : 1;
    }
}
