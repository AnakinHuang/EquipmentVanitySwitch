# EVS v4.4.0 RC1 | Armor Case regression

2026-12-18. Baseline v4.3.3 at `bd669d7`. Terraria 1.4.4.9, tModLoader 2026.10.3.1 stable. This is a test build. Online acceptance is pending.

## Findings

- PocketArmors 1.0 saves three items but does not send them with ItemIO. With EVS disabled and with 4.3.3, a direct network round trip lost all three pieces. An AccBag 1.161 round trip also lost the nested pieces and kept the adjacent Power Glove. A subsequent save persisted the empty slots. Local ItemIO save/load and TerraPlayerBot 1.0.11 owner inventory encoding both preserved the originals. This isolates a reproducible failure, without establishing which packet wrote the affected profile.
- The old pocket creates a fresh item by type when inserting armor. Its own insertion and equipment rules still apply. The EVS case swaps real items, deep-clones each piece, and uses the same network codec as the bridge for existing pockets. Third-party state depends on the item's own serialization.
- A dedicated server log recorded 6,575 full-mode EVS armor-set failures. Zenith Armor queried key bindings absent on the server. Other stacks include Catalyst and AccBag. The server bridge fills missing registered key entries without simulating input.
- The fatal client stack begins at Zenith Armor 0.8.7.6 DrawBackCrystals. OTC calls the original layer before recording appended draw data. More Armor Slots 1.4 was scanned, with no assembly load entry in that session. The exact array state is unknown. The guard skips only the two crystal layers for an invalid layout or incomplete frame arrays.
- More Armor Slots retains its own storage and effect rules. EVS does not sync those slots. The EVS case offers one extra active set from the inventory without another mod. Empty old containers before disabling their providers.

## Repeatable dedicated server checks

Use a disposable tML save directory with a fresh EVS config. Copy [the probe](tests/ArmorCaseProbe.cs.txt) to `ModSources/EVSProbe/Probe.cs` in that directory, with this build.txt.

```ini
displayName = EVS tests
author = QA
version = 1.0
sortAfter = EquipmentVanitySwitch, TerraPlayerBot, PocketArmors, AccBag, armor
```

Build the probe separately. Start the dedicated server, read the EVSProbe lines after recipe setup and exit before choosing a world. The fixture uses a temporary player and restores its globals in a finally block. Never enable the probe for gameplay.

| Enabled in addition to the probe | Result |
| --- | --- |
| EVS only | EVS_PROBE_PASS 16 |
| EVS, TerraPlayerBot 1.0.11, AccBag 1.161, PocketArmors 1.0, armor 1.4 | EVS_PROBE_PASS 29 |

Both rows used EVS binary SHA-256 `63a99d0701e0e07bf84c1851670f560e176d075985aec8ed44dda3b52e7528dd`. The fixture tests legal prefixes, a mode-bearing piece, save/load, networking, removal, independent clones and one active inventory case. Ordinary iron armor and the complete case each added 9 defense in isolation. A case missing its chest piece added 4. The original 11 .NET test projects passed 621 checks.

## Additional tests on the same source before rebuilding

With Calamity 2.2.4, Zenith Armor 0.8.7.6 and the four providers loaded, a test player registered in the bot slot table received Empyrean Wrath with working Exodus Wings. Cases in inventory, equipped cases, AccBag, old pockets, extra armor and vanity slots were tested. Removing the wings or breaking the case set stopped the link. Two inventory cases matched the same 1.15 stealth reading as one. The tests also ran with Multiple Armor Sets Framework 1.2.1 and Antisocial 1.7. Zenith flags were present on the test bot. The two crystal layers remained visible at indices 0 and 3 and were hidden at 4 and 8 in a simulated draw-state check.

## In-game checks still needed

- Test the work bench recipe, right-click swaps, both languages and live server configuration.
- Compare a real mode-switching armor set and its mod-specific hotkey in primary armor and a case.
- Host a multiplayer game with an AI companion wearing Zenith armor. Test joining, reconnecting, taking damage, and shield recovery with OTC enabled.
- Save, reopen in single player and verify both direct and nested containers, including a deliberately empty slot.
