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
        Console.WriteLine($"Armor set replay policy: {total - failed}/{total} PASS");
        return failed == 0 ? 0 : 1;
    }
}
