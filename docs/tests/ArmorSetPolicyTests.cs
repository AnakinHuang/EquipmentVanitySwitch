using System;
using EquipmentVanitySwitch.Common.Functional;

internal static class ArmorSetPolicyTests
{
    private static int total, failed;
    private static void Check(bool ok, string name)
    {
        total++;
        if (!ok) { failed++; Console.WriteLine("FAIL: " + name); }
    }

    public static int Main()
    {
        var enabled = new ArmorOptions(true, false, false, false, true, true, true, true);
        Check(ArmorSetPolicy.ShouldReplay(enabled, true, false, true),
            "enabled vanity armor receives an independent native set pass");
        Check(ArmorSetPolicy.ShouldReplay(enabled, true, false, true),
            "same item type or same set is not filtered by EVS");
        Check(!ArmorSetPolicy.ShouldReplay(enabled with { Master = false }, true, false, true),
            "functional vanity master switch off");
        Check(!ArmorSetPolicy.ShouldReplay(enabled with { SetBonuses = false }, true, false, true),
            "set bonus switch off");
        Check(!ArmorSetPolicy.ShouldReplay(enabled, false, false, true),
            "unknown provider ownership does not double-dispatch");
        Check(!ArmorSetPolicy.ShouldReplay(enabled, true, true, true),
            "Antisocial SocialArmor ownership does not double-dispatch");
        Check(!ArmorSetPolicy.ShouldReplay(enabled, true, false, false),
            "empty vanity armor does not replay the native set pass");
        Check(ArmorSetPolicy.ShouldReplay(enabled, true, false, true),
            "different native IL groups are not compared or restricted");
        Check(ArmorSetPolicy.ShouldReplay(enabled with { Head = false, Body = false, Legs = false },
            true, false, true), "per-part piece permissions do not gate the independent set pass");
        Check(ArmorSetTooltipPolicy.ShouldShowBonus(true, "Leaf crystal shards"),
            "exact hovered vanity armor item receives a nonempty set description");
        Check(!ArmorSetTooltipPolicy.ShouldShowBonus(false, "Leaf crystal shards"),
            "functional armor and unrelated items do not receive vanity set descriptions");
        Check(!ArmorSetTooltipPolicy.ShouldShowBonus(true, ""),
            "empty native set descriptions are not fabricated");
        Check(ArmorSetTooltipPolicy.ShouldShowSourceMod(true, "Terraria (Vanilla)"),
            "source footer is shown when enabled");
        Check(!ArmorSetTooltipPolicy.ShouldShowSourceMod(false, "Calamity Mod"),
            "source footer can be hidden independently");
        Check(!ArmorSetTooltipPolicy.ShouldShowSourceMod(true, ""),
            "source footer is omitted when no source is available");
        // Phase 3: tooltip read policy only; no effect replay from hover.
        var player = new object();
        var otherPlayer = new object();
        var head = new ArmorItem<object>(new object(), 100, 100, 1, 5, -1, -1, false);
        var body = new ArmorItem<object>(new object(), 101, 101, 0, -1, 6, -1, false);
        Check(ArmorSetTooltipPolicy.MatchesSample(enabled, enabled, true, false), "matching accepted configuration");
        Check(!ArmorSetTooltipPolicy.MatchesSample(enabled, enabled with { Master = false }, true, false), "master changed");
        Check(!ArmorSetTooltipPolicy.MatchesSample(enabled, enabled with { SetBonuses = false }, true, false), "set gate changed");
        Check(!ArmorSetTooltipPolicy.MatchesSample(enabled, enabled with { ModCallbacks = true }, true, false), "callback gate changed");
        Check(!ArmorSetTooltipPolicy.MatchesSample(enabled, enabled, false, false), "unknown provider");
        Check(!ArmorSetTooltipPolicy.MatchesSample(enabled, enabled, true, true), "foreign owner");
        Check(ArmorSetTooltipPolicy.SameStamp(head, head), "same original armor reference and metadata");
        Check(!ArmorSetTooltipPolicy.SameStamp(head, head with { Item = new object() }), "replacement of same item type");
        Check(!ArmorSetTooltipPolicy.SameStamp(head, head with { Prefix = 2 }), "prefix changed");
        Check(!ArmorSetTooltipPolicy.SameStamp(head, head with { Head = 9 }), "armor appearance slot metadata changed");
        Check(!ArmorSetTooltipPolicy.SameStamp(head, default), "armor removed");
        Check(ArmorSetTooltipPolicy.CurrentPartAllowed(head, 0, true, false), "head eligible");
        Check(ArmorSetTooltipPolicy.CurrentPartAllowed(body, 1, true, false), "body eligible");
        Check(ArmorSetTooltipPolicy.CurrentPartAllowed(default(ArmorItem<object>), 2, false, false), "empty part in partial set allowed");
        Check(!ArmorSetTooltipPolicy.CurrentPartAllowed(head, 1, true, false), "wrong part");
        Check(!ArmorSetTooltipPolicy.CurrentPartAllowed(head, 0, false, false), "locked part");
        Check(!ArmorSetTooltipPolicy.CurrentPartAllowed(head, 0, true, true), "newly excluded part");
        Check(!ArmorSetTooltipPolicy.CurrentPartAllowed(head, 3, true, false), "invalid part");
        bool Hover(object current, int loadout = 1, ulong tick = 50, bool array = true,
            int slot = 10, bool original = true, bool clone = true, bool metadata = true) =>
            ArmorSetTooltipPolicy.ExactHover(player, current, 1, loadout, 50, tick, array, slot, original, clone, metadata);
        Check(Hover(player), "exact head hover");
        Check(Hover(player, slot: 12), "exact leg hover");
        Check(!Hover(otherPlayer), "different player");
        Check(!Hover(player, loadout: 2), "different loadout");
        Check(!Hover(player, tick: 51), "stale hover");
        Check(!Hover(player, tick: 49), "tick rollback");
        Check(!Hover(player, array: false), "different inventory");
        Check(!Hover(player, slot: 0), "ordinary armor row");
        Check(!Hover(player, slot: 13), "accessory row");
        Check(!Hover(player, original: false), "replacement original");
        Check(!Hover(player, clone: false), "unrelated hover clone");
        Check(!Hover(player, metadata: false), "changed item metadata");
        Check(!ArmorSetTooltipPolicy.ShouldShowBonus(true, " \n\t"), "whitespace only has no displayed bonus");
        Check(ArmorSetTooltipPolicy.ShouldShowBonus(true, "[c/FF00FF:First]\nSecond"), "nonempty rich multiline native description");
        Console.WriteLine($"Armor set replay and tooltip policy: {total - failed}/{total} PASS");
        return failed == 0 ? 0 : 1;
    }
}
