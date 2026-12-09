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
        Console.WriteLine($"Armor set replay and tooltip policy: {total - failed}/{total} PASS");
        return failed == 0 ? 0 : 1;
    }
}
