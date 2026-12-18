# EVS v4.4.0 RC2 | Super Armor Pockets and extra armor columns

2026-12-18. Baseline v4.3.3 at `bd669d7`. Terraria 1.4.4.9, tModLoader 2026.10.3.1 stable. This is a test build. Online acceptance is pending.

## Findings

- PocketArmors 1.0 saves three items but does not send them with ItemIO. With EVS disabled and with 4.3.3, a direct network round trip lost all three pieces. An AccBag 1.161 round trip also lost the nested pieces and kept the adjacent Power Glove. A subsequent save persisted the empty slots. Local ItemIO save/load and TerraPlayerBot 1.0.11 owner inventory encoding both preserved the originals. This isolates a reproducible failure, without establishing which packet wrote the affected profile.
- The old pocket creates a fresh item by type when inserting armor. Its own insertion and equipment rules still apply. The EVS pocket swaps real items, deep-clones each piece, and uses the same network codec as the bridge for existing pockets. Third-party state depends on the item's own serialization.
- A dedicated server log recorded 6,575 full-mode EVS armor-set failures. Zenith Armor queried key bindings absent on the server. Other stacks include Catalyst and AccBag. The server bridge fills missing registered key entries without simulating input.
- The fatal client stack begins at Zenith Armor 0.8.7.6 DrawBackCrystals. OTC calls the original layer before recording appended draw data. More Armor Slots 1.4 was scanned, with no assembly load entry in that session. The exact array state is unknown. The guard skips only the two crystal layers for an invalid layout or incomplete frame arrays.
- More Armor Slots retains its own storage and effect rules. EVS does not sync those slots. EVS supplies its own four optional columns and a separate equippable pocket. Loose pockets in the main backpack are inert. Empty old containers before disabling their providers.

## Design and migration

- Reference versions supplied for testing were Armor Pockets 1.0 by cutiemolly (inspired by ginger’s Armor Bag) and More Armor Slots 1.4. EVS implements both designs with its own storage and equipment processing. The item texture is the EVS 30 × 30 dial layer, verified against the source PNG and the compiled texture.
- The pocket keeps the RC1 item ID and saves the original `piece0` through `piece2` keys. Shift + right-click unpacks available space only. Replacing a piece returns the original to inventory or to the cursor when full. Each equipped instance is eligible once per tick. AccBag controls its own slot limits.
- Four character-owned columns use independent keys and share all three loadouts. ItemSlot draws armor context 8, rows 0, 1 and 2. When the legacy slots mod is present, EVS leaves a 46-pixel gap for it. Reducing the active count leaves occupied rows available for withdrawal.
- The reported client had 53 mod accessory slots. Adding 12 more would put two vanity indices beyond the positive range of the tML signed-byte slot message. EVS registers zero new accessory slots. Its framed column packets carry a single triple, validate the sender and replace a column only after decoding every part.
- The optional TerraPlayerBot 1.0.11 integration adds named rows to the mod equipment panel, verifies the bot owner and item snapshots, and uses the bot’s native ModPlayer profile persistence. Other versions keep their own panel handling. The earlier keybind, old pocket sync and Zenith crystal guards remain in place.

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
| EVS only | EVS_PROBE_PASS 44 |
| EVS, TerraPlayerBot 1.0.11, AccBag 1.161, PocketArmors 1.0, armor 1.4 | EVS_PROBE_PASS 67 |
| Previous row plus Calamity 2.2.4, Calamity Mod Music 2.1, Zenith Armor 0.8.7.6 and Surge Protector 1.4.2 | EVS_PROBE_PASS 76 |

All three runs used EVS binary SHA-256 `5ef09bfe0703705c91569646aad79fed5b391906b760b3a8cc251dae8a4b9afa`. The counts include repeated controls. The eleven .NET test projects also passed 621 checks.

The fixture tested both recipes, one through four columns, five separate pockets, partial sets, individual toggles, removal, prefix and mode persistence, cloning, AccBag nesting and the EVS packet handler with simulated senders. A test player registered with TerraPlayerBot exercised panel selection, transfer in both directions, stale selections, non-owner rejection, favorite protection and the bot profile save/load calls. The content run verified Empyrean Wrath with Exodus Wings on columns, pockets, nested pockets and vanity armor. It also verified the bot’s Zenith flag through columns, pockets and vanity armor. It did not launch a graphical client or connect two live players.

The content run logged a separate obsolete-hook message from Surge Protector and provider compatibility warnings. Check new client/server logs if those mods change.

## In-game checks still needed

- Open the inventory at the intended UI scale. Check silhouettes, offsets, the pocket dial and both languages. Try LMC and the native precision controls.
- Compare a mode-switching set in primary armor, a pocket and each extra column. Test the armor mod’s hotkey with the character moving.
- Equip several pockets, including one inside AccBag. Reduce the column count, withdraw inactive gear, switch loadouts and reopen the character.
- Host a multiplayer game with an AI companion wearing Zenith armor. Check joining, shield animation with OTC, nested inventory, reconnecting and returning to single player.
