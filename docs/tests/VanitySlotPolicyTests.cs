using System;
using System.Collections.Generic;
using System.Linq;
using EquipmentVanitySwitch.Common.Vanity;

internal static class VanitySlotPolicyTests
{
    private static int total;
    private static int failures;

    private static void Check(bool ok, string name)
    {
        total++;
        if (!ok)
            failures++;
        Console.WriteLine((ok ? "PASS " : "FAIL ") + name);
    }

    private static VanitySlotKey Native(int loadout, int row)
    {
        if (!VanitySlotKey.TryNativeRow(loadout, row, out VanitySlotKey key))
            throw new InvalidOperationException("Invalid fixture");
        return key;
    }

    private static VanitySlotKey Mod(int loadout, bool shared, string name)
    {
        if (!VanitySlotKey.TryMod(loadout, shared, name, out VanitySlotKey key))
            throw new InvalidOperationException("Invalid fixture");
        return key;
    }

    private static int Main()
    {
        Check(!default(VanitySlotKey).IsValid, "Default key invalid");
        Check(Enumerable.Range(0, 3).All(loadout =>
            Enumerable.Range(10, 10).All(index => VanitySlotKey.TryNativeVanityIndex(loadout, index, out var key) &&
                key == Native(loadout, index - 10))), "All three loadouts and ten vanity rows map exactly");
        Check(!VanitySlotKey.TryNativeVanityIndex(0, 9, out _) &&
            !VanitySlotKey.TryNativeVanityIndex(0, 20, out _), "Functional and out-of-range indexes rejected");
        Check(!VanitySlotKey.TryNativeRow(-1, 0, out _) && !VanitySlotKey.TryNativeRow(3, 0, out _),
            "Native loadout bounds");
        Check(!VanitySlotKey.TryNativeRow(0, -1, out _) && !VanitySlotKey.TryNativeRow(0, 10, out _),
            "Native row bounds");
        Check(Native(0, 3) != Native(1, 3), "Native loadout identity independent");
        const string slot = "ExampleMod/ExtraVanity";
        var shared = Mod(0, true, slot);
        var per0 = Mod(0, false, slot);
        var per1 = Mod(1, false, slot);
        Check(shared.IsShared && shared == Mod(2, true, slot), "Shared Mod slot stable across loadouts");
        Check(per0 != per1 && shared != per0, "Per-loadout and shared identities independent");
        Check(per0 != Mod(0, false, "examplemod/ExtraVanity"), "Exact case-sensitive Mod name");
        Check(!VanitySlotKey.TryMod(3, true, slot, out _), "Even shared slots require valid active loadout");
        Check(!VanitySlotKey.TryStoredMod(-2, slot, out _) && !VanitySlotKey.TryStoredMod(3, slot, out _),
            "Persisted Mod loadout bounds");
        Check(new[] { null, "", " ", "Slot", "/Slot", "Mod/", "Mod/Bad\n", "Mod/" + new string('x', 513) }
            .All(name => !VanitySlotKey.TryStoredMod(0, name, out _)), "Malformed and oversized names rejected");

        var state = new VanityPreferences();
        Check(!state.IsHidden(Native(0, 0)) && !state.IsHidden(shared), "Default visible");
        Check(!state.SetHidden(default, true) && !state.IsHidden(default), "Invalid key cannot hide");
        Check(state.SetHidden(Native(0, 0), true) && state.IsHidden(Native(0, 0)) &&
            !state.SetHidden(Native(0, 0), true), "Hide once, repeated hide no change");
        Check(!state.IsHidden(Native(1, 0)), "Hide does not affect another loadout");
        Check(state.SetHidden(Native(0, 0), false) && !state.IsHidden(Native(0, 0)), "Show removes stored entry");
        state.SetHidden(Native(0, 9), true);
        state.SetHidden(Native(2, 1), true);
        state.SetHidden(shared, true);
        state.SetHidden(per1, true);
        state.SetHidden(Mod(0, false, "UninstalledMod/Vanity"), true);
        Check(state.CaptureNativeMasks().SequenceEqual(new ushort[] { 512, 0, 2 }), "Compact native masks");
        var keys = state.CaptureModKeys();
        Check(keys.SequenceEqual(new[] { shared, Mod(0, false, "UninstalledMod/Vanity"), per1 }),
            "Deterministic Mod key capture");
        var masks = state.CaptureNativeMasks();
        masks[0] = 0;
        keys[0] = default;
        Check(state.IsHidden(Native(0, 9)) && state.IsHidden(shared), "Snapshots cannot mutate stored state");

        var restored = new VanityPreferences();
        Check(restored.TryRestore(VanityPreferences.SaveSchema, state.CaptureNativeMasks(), state.CaptureModKeys()) &&
            restored.CaptureNativeMasks().SequenceEqual(state.CaptureNativeMasks()) &&
            restored.CaptureModKeys().SequenceEqual(state.CaptureModKeys()), "Round trip including absent Mod identity");
        Check(!restored.TryRestore(3, state.CaptureNativeMasks(), state.CaptureModKeys()), "Unsupported schema rejected");
        Check(!restored.TryRestore(1, new ushort[] { 0, 0 }, Array.Empty<VanitySlotKey>()), "Wrong native mask count");
        Check(!restored.TryRestore(1, new ushort[] { 1024, 0, 0 }, Array.Empty<VanitySlotKey>()), "Unknown native mask bits");
        Check(!restored.TryRestore(1, new ushort[3], new[] { Native(0, 0) }), "Wrong kind in Mod save list");
        Check(!restored.TryRestore(1, new ushort[3], new[] { default(VanitySlotKey) }), "Invalid saved Mod key");
        Check(!restored.TryRestore(1, new ushort[3], new[] { shared, shared }), "Duplicate saved identity rejected");
        var excessive = Enumerable.Range(0, VanityPreferences.MaxSavedModKeys + 1)
            .Select(i => Mod(0, false, "ExampleMod/Slot" + i));
        Check(!restored.TryRestore(1, new ushort[3], excessive), "Defensive persisted-data bound");
        Check(restored.IsHidden(Native(0, 9)) && restored.IsHidden(shared), "Invalid save leaves prior state unchanged");
        Check(restored.TryRestore(1, new ushort[3], Array.Empty<VanitySlotKey>()) &&
            !restored.IsHidden(Native(0, 9)) && !restored.IsHidden(shared), "Valid empty save restores defaults");
        restored.SetHidden(per0, true);
        restored.Clear();
        Check(!restored.IsHidden(per0) && restored.CaptureModKeys().Length == 0, "Explicit clear");

        Check(VanitySlotKey.TryModVanityType(170, 160, 170, out int first) && first == 0 &&
            VanitySlotKey.TryModVanityType(170, 160, 329, out int last) && last == 159,
            "Actual total offset and loaded Mod vanity range");
        Check(!VanitySlotKey.TryModVanityType(170, 160, 169, out _) &&
            !VanitySlotKey.TryModVanityType(170, 160, 330, out _) &&
            !VanitySlotKey.TryModVanityType(170, 160, 340, out _),
            "Functional, unloaded and beyond-range Mod indices rejected");
        Check(!VanitySlotKey.TryModVanityType(0, 0, 0, out _) &&
            !VanitySlotKey.TryModVanityType(5, 6, 5, out _) &&
            !VanitySlotKey.TryModVanityType(5, -1, 5, out _) &&
            !VanitySlotKey.TryModVanityType(5, 5, int.MinValue, out _),
            "Malformed Mod slot dimensions rejected");
        Check(VanitySlotKey.TryModVanityType(15, 10, 19, out int beforeType) && beforeType == 4 &&
            VanitySlotKey.TryModVanityType(33, 20, 37, out int afterType) && afterType == 4 &&
            Mod(1, false, slot) == per1, "Changed total slot offset does not change logical identity");

        var capped = new VanityPreferences();
        var maximum = Enumerable.Range(0, VanityPreferences.MaxSavedModKeys)
            .Select(i => Mod(0, false, "ExampleMod/Cap" + i)).ToArray();
        Check(maximum.All(key => capped.SetHidden(key, true)) &&
            capped.CaptureModKeys().Length == maximum.Length, "All supported hidden preference capacity usable");
        var extra = Mod(0, false, "ExampleMod/Extra");
        Check(!capped.SetHidden(extra, true) && !capped.IsHidden(extra) &&
            !capped.SetHidden(maximum[0], true) && capped.IsHidden(maximum[0]),
            "Over-limit and repeated hide leave existing preferences intact");
        Check(capped.SetHidden(Native(0, 0), true), "Native preference remains available at Mod storage bound");
        var fullCopy = capped.Copy();
        Check(fullCopy.HasHidden && fullCopy.CaptureModKeys().SequenceEqual(capped.CaptureModKeys()) &&
            fullCopy.SetHidden(maximum[0], false) && fullCopy.SetHidden(extra, true) &&
            capped.IsHidden(maximum[0]) && !capped.IsHidden(extra), "Deep copy and capacity reuse are isolated");
        var fullRestore = new VanityPreferences();
        Check(fullRestore.TryRestoreSaved(1, new[] { 1, 0, 1023 }, maximum) &&
            fullRestore.IsHidden(Native(2, 9)) && !fullRestore.SetHidden(extra, true),
            "Exact saved capacity round trips and restores write bound");
        Check(!fullRestore.TryRestoreSaved(1, new[] { 65536, 0, 0 }, maximum) &&
            !fullRestore.TryRestoreSaved(1, new[] { -1, 0, 0 }, maximum) &&
            !fullRestore.TryRestoreSaved(1, new[] { 1024, 0, 0 }, maximum) &&
            fullRestore.IsHidden(Native(2, 9)), "Signed saved masks validated before narrowing");
        Check(!fullRestore.TryRestoreSaved(1, null, maximum) &&
            !fullRestore.TryRestoreSaved(1, new[] { 0, 0 }, maximum) &&
            fullRestore.IsHidden(maximum[0]), "Missing and malformed saved masks preserve state");
        Check(fullRestore.SetHidden(maximum[0], false) && fullRestore.SetHidden(extra, true),
            "Removal after restore frees one stored preference");
        fullRestore.Clear();
        Check(!fullRestore.HasHidden && fullRestore.SetHidden(extra, true),
            "Clear resets capacity and empty-state tracking");

        Check(Enumerable.Range(0, 3).All(loadout => Enumerable.Range(0, 3)
            .All(row => Native(loadout, row).MatchesInventoryContext(9))),
            "All native armor vanity rows accept armor context");
        Check(Enumerable.Range(0, 3).All(loadout => Enumerable.Range(3, 7)
            .All(row => Native(loadout, row).MatchesInventoryContext(11))),
            "All native accessory vanity rows accept accessory context");
        Check(!Native(0, 0).MatchesInventoryContext(11) &&
            !Native(0, 3).MatchesInventoryContext(9), "Armor/accessory context crossing rejected");
        Check(new[] { 8, 10, 12, -10, -11, -12, 0 }.All(context =>
            !Native(0, 0).MatchesInventoryContext(context) &&
            !Native(0, 3).MatchesInventoryContext(context)), "Native functional/dye/foreign contexts rejected");
        Check(shared.MatchesInventoryContext(-11) && per1.MatchesInventoryContext(-11) &&
            new[] { 9, 10, 11, 12, -10, -12 }.All(context => !shared.MatchesInventoryContext(context)) &&
            !default(VanitySlotKey).MatchesInventoryContext(-11), "Signed Mod vanity context only, invalid key rejected");

        Check(!VanityVisibilityPolicy.Allows(Native(0, 0), false, true, true, true) &&
            !VanityVisibilityPolicy.Allows(shared, false, true, true, true), "Visibility master dominates all categories");
        Check(Enumerable.Range(0, 3).All(row => VanityVisibilityPolicy.Allows(Native(1, row), true, true, false, false)),
            "Independent armor visibility category");
        Check(Enumerable.Range(3, 7).All(row => !VanityVisibilityPolicy.Allows(Native(1, row), true, true, false, false)) &&
            !VanityVisibilityPolicy.Allows(shared, true, true, false, false), "Armor gate never hides accessory or Mod slot");
        Check(VanityVisibilityPolicy.Allows(Native(2, 9), true, false, true, false) &&
            !VanityVisibilityPolicy.Allows(Native(2, 2), true, false, true, false), "Independent native accessory category");
        Check(VanityVisibilityPolicy.Allows(shared, true, false, false, true) &&
            VanityVisibilityPolicy.Allows(per1, true, false, false, true) &&
            !VanityVisibilityPolicy.Allows(Native(0, 3), true, false, false, true), "Independent Mod category");
        Check(!VanityVisibilityPolicy.Allows(default, true, true, true, true), "Invalid identity never effective");
        restored.SetHidden(Native(0, 2), true);
        Check(restored.IsHidden(Native(0, 2)) &&
            !VanityVisibilityPolicy.Allows(Native(0, 2), false, true, false, false) &&
            VanityVisibilityPolicy.Allows(Native(0, 2), true, true, false, false) &&
            restored.IsHidden(Native(0, 2)), "Master off preserves stored preferences");

        Check(Enumerable.Range(3, 7).All(row => VanityVisibilityPolicy.Allows(Native(0, row), true, false, true, false)),
            "All seven native accessory visibility rows");
        Check(!VanityVisibilityPolicy.Allows(Native(0, 9), true, true, false, true) &&
            !VanityVisibilityPolicy.Allows(shared, true, true, true, false), "Independent accessory and Mod gates");
        var manySlots = new VanityPreferences();
        var largeKeys = Enumerable.Range(0, 210).Select(i => Mod(i % 3, false, "Provider/Slot" + i)).ToArray();
        Check(largeKeys.All(key => manySlots.SetHidden(key, true)) &&
            largeKeys.All(manySlots.IsHidden), "Combined 160 + 50 logical Mod identities without small slot cap");
        Check(manySlots.SetHidden(shared, true) && manySlots.SetHidden(per1, true) &&
            !manySlots.IsHidden(per0) && manySlots.IsHidden(shared), "Shared and loadout-specific preferences independent");
        Check(!VanityVisibilityPolicy.Allows(shared, false, true, true, true) && manySlots.IsHidden(shared),
            "Disabled master does not erase shared preferences");

        var map = VanityCosmeticSnapshot.Fingerprint(new[] { "A/One", "B/Two", "C/Three" });
        Check(map.Length == 32 && map.SequenceEqual(VanityCosmeticSnapshot.Fingerprint(new[] { "A/One", "B/Two", "C/Three" })) &&
            !map.SequenceEqual(VanityCosmeticSnapshot.Fingerprint(new[] { "B/Two", "A/One", "C/Three" })),
            "Exact deterministic registry fingerprint");
        Check(VanityCosmeticSnapshot.TryCreate(2, 513, new[] { 0, 2 }, 3, out var snapshot) &&
            snapshot.HidesRow(2, 0) && snapshot.HidesRow(2, 9) && !snapshot.HidesRow(2, 1) &&
            snapshot.HidesId(2, 2) && !snapshot.HidesId(2, 1), "Native mask and sorted Mod identities");
        Check(!snapshot.HidesRow(1, 0) && !snapshot.HidesId(1, 0), "Different wearer loadout is visible fallback");
        byte[] ownerPacket = snapshot.Encode(VanityCosmeticSnapshot.OwnerMessage, -1, map);
        byte[] relayPacket = snapshot.Encode(VanityCosmeticSnapshot.RelayMessage, 17, map);
        Check(VanityCosmeticSnapshot.TryDecode(ownerPacket, true, map, 3, out int ownerId, out var ownerRoundtrip) &&
            ownerId == -1 && ownerRoundtrip.Same(snapshot), "Owner packet cannot claim player ID");
        Check(VanityCosmeticSnapshot.TryDecode(relayPacket, false, map, 3, out int relayId, out var relayRoundtrip) &&
            relayId == 17 && relayRoundtrip.Same(snapshot), "Relay roundtrip with server-supplied ID");
        Check(!VanityCosmeticSnapshot.TryDecode(relayPacket, true, map, 3, out _, out _) &&
            !VanityCosmeticSnapshot.TryDecode(ownerPacket, false, map, 3, out _, out _), "Direction spoof rejected");
        Check(!VanityCosmeticSnapshot.TryDecode(ownerPacket, true, new byte[32], 3, out _, out _), "Registry mismatch rejected");
        Check(!VanityCosmeticSnapshot.TryDecode(ownerPacket.Take(ownerPacket.Length - 1).ToArray(), true, map, 3, out _, out _) &&
            !VanityCosmeticSnapshot.TryDecode(ownerPacket.Concat(new byte[] { 0 }).ToArray(), true, map, 3, out _, out _),
            "Truncation and trailing bytes rejected");
        var wrongSchema = (byte[])ownerPacket.Clone(); wrongSchema[1] = 1;
        Check(!VanityCosmeticSnapshot.TryDecode(wrongSchema, true, map, 3, out _, out _), "Unknown protocol rejected");
        Check(!VanityCosmeticSnapshot.TryCreate(3, 0, Array.Empty<int>(), 3, out _) &&
            !VanityCosmeticSnapshot.TryCreate(0, 8192, Array.Empty<int>(), 3, out _) &&
            !VanityCosmeticSnapshot.TryCreate(0, -1, Array.Empty<int>(), 3, out _), "Invalid loadout and mask rejected");
        Check(!VanityCosmeticSnapshot.TryCreate(0, 0, new[] { 1, 1 }, 3, out _) &&
            !VanityCosmeticSnapshot.TryCreate(0, 0, new[] { 2, 0 }, 3, out _) &&
            !VanityCosmeticSnapshot.TryCreate(0, 0, new[] { -1 }, 3, out _) &&
            !VanityCosmeticSnapshot.TryCreate(0, 0, new[] { 3 }, 3, out _), "Duplicate, unsorted and unknown IDs rejected");
        Check(VanityCosmeticSnapshot.TryCreate(0, 0, Enumerable.Range(0, 4096), 4096, out var largest) &&
            largest.Encode(VanityCosmeticSnapshot.RelayMessage, 254, map).Length == VanityCosmeticSnapshot.MaxPayload &&
            VanityCosmeticSnapshot.TryDecode(largest.Encode(VanityCosmeticSnapshot.RelayMessage, 254, map),
                false, map, 4096, out _, out var largeRoundtrip) && largeRoundtrip.Same(largest),
            "Maximum persisted key count fits one bounded native packet");
        Check(!VanityCosmeticSnapshot.TryCreate(0, 0, Enumerable.Range(0, 4097), 4097, out _) &&
            !VanityCosmeticSnapshot.TryDecode(new byte[VanityCosmeticSnapshot.MaxPayload + 1], true, map, 4097, out _, out _),
            "Overbound snapshot rejected");
        Check(VanityCosmeticSnapshot.EffectiveNativeMask(1023, 0) == 0 &&
            VanityCosmeticSnapshot.EffectiveNativeMask(1023, 1) == 7 &&
            VanityCosmeticSnapshot.EffectiveNativeMask(1023, 2) == 1016 &&
            VanityCosmeticSnapshot.EffectiveNativeMask(1023, 7) == 1023, "Owner category effective native mask");
        Check(VanityCosmeticSnapshot.TryFrameLength(ownerPacket.Length + 4, 1, 65535, out int frame1) &&
            frame1 == ownerPacket.Length &&
            VanityCosmeticSnapshot.TryFrameLength(ownerPacket.Length + 5, 2, 65535, out int frame2) &&
            frame2 == ownerPacket.Length, "Both native mod-ID header widths");
        Check(!VanityCosmeticSnapshot.TryFrameLength(3, 2, 100, out _) &&
            !VanityCosmeticSnapshot.TryFrameLength(100, 1, 10, out _) &&
            !VanityCosmeticSnapshot.TryFrameLength(65536, 1, 65536, out _) &&
            !VanityCosmeticSnapshot.TryFrameLength(100, 3, 100, out _), "Invalid native frame extent rejected");
        // v4.2: preserve all old bits; new functional armor uses a distinct key domain.
        Check(Enumerable.Range(0, 3).All(loadout => Enumerable.Range(0, 3).All(part =>
            VanitySlotKey.TryFunctionalArmor(loadout, part, out var key) &&
            key.Kind == VanitySlotKind.FunctionalArmor && key.NativeRow == 10 + part &&
            key.MatchesInventoryContext(8) && !key.MatchesInventoryContext(9) &&
            key != Native(loadout, part))), "Functional armor identity independent of vanity");
        Check(!VanitySlotKey.TryFunctionalArmor(0, 3, out _) && !VanitySlotKey.TryFunctionalArmor(-1, 0, out _),
            "Functional identity range validation");
        VanitySlotKey.TryFunctionalArmor(0, 0, out var functionalHead);
        Check(VanityVisibilityPolicy.Allows(functionalHead, true, false, false, false, true) &&
            !VanityVisibilityPolicy.Allows(functionalHead, true, true, true, true, false) &&
            !VanityVisibilityPolicy.Allows(functionalHead, false, true, true, true, true) &&
            !VanityVisibilityPolicy.Allows(Native(0, 0), true, false, false, false, true),
            "Functional armor capability is independent of vanity and master state");
        var migrated = new VanityPreferences();
        Check(migrated.TryRestoreSaved(1, new[] { 1023, 2, 0 }, Array.Empty<VanitySlotKey>()) &&
            migrated.CaptureNativeMasks().SequenceEqual(new ushort[] { 1023, 2, 0 }),
            "Legacy schema preserves all old bits and defaults new armor visible");
        VanitySlotKey.TryFunctionalArmor(1, 2, out var functionalLegs);
        Check(migrated.SetHidden(functionalLegs, true) && migrated.CaptureNativeMasks()[1] == 4098 &&
            migrated.IsHidden(Native(1, 1)), "Functional legs use independent bit");
        var v2 = new VanityPreferences();
        Check(v2.TryRestoreSaved(2, new[] { 8191, 4098, 0 }, Array.Empty<VanitySlotKey>()) &&
            v2.IsHidden(functionalLegs) && !v2.IsHidden(Native(1, 2)), "Schema 2 restores distinct masks");
        Check(!v2.TryRestoreSaved(1, new[] { 0, 4096, 0 }, Array.Empty<VanitySlotKey>()) &&
            !v2.TryRestoreSaved(2, new[] { 8192, 0, 0 }, Array.Empty<VanitySlotKey>()) &&
            v2.IsHidden(functionalLegs), "Invalid old/new masks preserve prior state");
        Check(VanityCosmeticSnapshot.EffectiveNativeMask(8191, 8) == 7168 &&
            VanityCosmeticSnapshot.EffectiveNativeMask(8191, 15) == 8191,
            "Functional category independent of vanity and accessory bits");
        Check(VanityCosmeticSnapshot.TryCreate(1, 4098, Array.Empty<int>(), 3, out var armorSnapshot) &&
            VanityCosmeticSnapshot.TryDecode(armorSnapshot.Encode(VanityCosmeticSnapshot.OwnerMessage, -1, map),
                true, map, 3, out _, out var armorRoundtrip) &&
            armorRoundtrip.HidesRow(1, 12) && !armorRoundtrip.HidesRow(0, 12),
            "Functional armor packet roundtrip and loadout separation");
        Console.WriteLine($"{total - failures}/{total} PASS");
        return failures == 0 ? 0 : 1;
    }
}
