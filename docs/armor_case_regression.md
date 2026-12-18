# EVS v5.0.0 RC1 | Super Armor Pockets and extra armor columns

2026-12-18. Baseline v4.3.3 at `bd669d7`. Terraria 1.4.4.9, tModLoader 2026.10.3.1 stable. This candidate builds on v4.4.0 RC2 (`c8e5230`), accepted in game on all 20 checks. The new interface and movement settings still need client acceptance.

## v5.0.0 RC1 review

- Checked both config views against tML's field-first ordering. Position and pocket preferences now use properties like the other client settings. The server groups extra columns before pocket effects. Both have separate controls for piece stats and prefixes, base defense and set bonuses.
- The previous absolute defaults and the manually aligned pair (-233, 430) map to zero displacement. Both axes follow the native inventory anchor. Custom coordinates migrate relative to the large minimap. The previous sets-only flag disables individual stats and retains the old defense setting.
- The shared bonus heading and body come from the equipment pass. The hover check compares the owner, loadout, inventory, exact item, clone and update tick. Extra columns also check the three recorded pieces. An empty description displays a gray fallback. Hovering never executes set callbacks.
- Pocket movement defaults to 100%. The probe checked every 10% from 0% through 100%. With +40% from the piece, +4% from Quick and +20% from its set, the measured movement multipliers were 1.24, 1.44 and 1.64 at 0%, 50% and 100%. Two such pockets retained 1.48 at 0%. Piece jump, running and wing modifiers were checked separately. Effects applied by another mod later in the tick cannot be attributed to an individual piece.
- The EVS storage schema, item ID, item texture, network messages and compatibility hooks for existing containers and bots stay unchanged.

## Findings

- PocketArmors 1.0 saves three items but does not send them with ItemIO. With EVS disabled and with 4.3.3, a direct network round trip lost all three pieces. An AccBag 1.161 round trip also lost the nested pieces and kept the adjacent Power Glove. A subsequent save persisted the empty slots. Local ItemIO save/load and TerraPlayerBot 1.0.11 owner inventory encoding both preserved the originals. This isolates a reproducible failure, without establishing which packet wrote the affected profile.
- The old pocket creates a fresh item by type when inserting armor. Its own insertion and equipment rules still apply. The EVS pocket swaps real items, deep-clones each piece, and uses the same network codec as the bridge for existing pockets. Third-party state depends on the item's own serialization.
- A dedicated server log recorded 6,575 full-mode EVS armor-set failures. Zenith Armor queried key bindings absent on the server. Other stacks include Catalyst and AccBag. The server bridge fills missing registered key entries without simulating input.
- The fatal client stack begins at Zenith Armor 0.8.7.6 DrawBackCrystals. OTC calls the original layer before recording appended draw data. More Armor Slots 1.4 was scanned, with no assembly load entry in that session. The exact array state is unknown. The guard skips only the two crystal layers for an invalid layout or incomplete frame arrays.
- More Armor Slots retains its own storage and effect rules. EVS does not sync those slots. EVS supplies its own four optional columns and a separate equippable pocket. Loose pockets in the main backpack are inert. Empty old containers before disabling their providers.

## Design and migration

- Reference versions supplied for testing were Armor Pockets 1.0 by cutiemolly (inspired by ginger’s Armor Bag) and More Armor Slots 1.4. EVS implements both designs with its own storage and equipment processing. The item texture is the EVS 30 × 30 dial layer, verified against the source PNG and the compiled texture.
- The pocket keeps the RC1 item ID and saves the original `piece0` through `piece2` keys. Shift + right-click unpacks available space only. Replacing a piece returns the original to inventory or to the cursor when full. Each equipped instance is eligible once per tick. AccBag controls its own slot limits.
- Four character-owned columns use independent keys and share all three loadouts. ItemSlot draws armor context 8, rows 0, 1 and 2. Native row offsets are 0, 47 and 95 pixels. EVS moves the columns left if they would overlap More Armor Slots. Manual offsets apply last. Reducing the active count leaves occupied rows available for withdrawal.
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
| EVS only | EVS_PROBE_PASS 79 |
| EVS, TerraPlayerBot 1.0.11, AccBag 1.161, PocketArmors 1.0, armor 1.4 | EVS_PROBE_PASS 102 |
| Previous row plus Calamity 2.2.4, Calamity Mod Music 2.1, Zenith Armor 0.8.7.6 and Surge Protector 1.4.2 | EVS_PROBE_PASS 111 |
| Previous row plus Antisocial 1.7 and Multiple Armor Sets Framework 1.2.1 | EVS_PROBE_PASS 111 |

All four runs used EVS binary SHA-256 `aa58b8d98f05ca9d68a2bd8e0515b0917bf8a56643420196d3e72018eb916500`. The earlier v4.4.0 RC2 binary had SHA-256 `5ef09bfe0703705c91569646aad79fed5b391906b760b3a8cc251dae8a4b9afa`. The counts include repeated controls. The eleven .NET test projects also passed 621 checks. All 16 Python tests passed. tML reported 30 CS1701 warnings for the Newtonsoft.Json runtime reference and no compilation errors.

The fixture tested both recipes, one through four columns, five separate pockets, partial sets, individual toggles, removal, prefix and mode persistence, cloning, AccBag nesting and the EVS packet handler with simulated senders. A test player registered with TerraPlayerBot exercised panel selection, transfer in both directions, stale selections, non-owner rejection, favorite protection and the bot profile save/load calls. The content run verified Empyrean Wrath with Exodus Wings on columns, pockets, nested pockets and vanity armor. It also verified the bot’s Zenith flag through columns, pockets and vanity armor. It did not launch a graphical client or connect two live players.

The content run logged a separate obsolete-hook message from Surge Protector and provider compatibility warnings. Check new client/server logs if those mods change.

## RC1 client acceptance

- Toggle the minimap and compare all three rows with vanilla, with and without More Armor Slots. Check the new section order and precision controls in LMC and native settings.
- Check primary, vanity, extra armor and pocket text in both languages. Break the set, swap equal pieces, then disable and re-enable the set switch.
- Compare the pocket slider at 0%, 50% and 100%. Leave the same set equipped and check the prefix and set contributions separately.
- Compare a mode-switching set in primary armor, a pocket and each extra column. Test the armor mod’s hotkey with the character moving.
- Equip several pockets, including one inside AccBag. Reduce the column count, withdraw inactive gear, switch loadouts and reopen the character.
- Host a multiplayer game with an AI companion wearing Zenith armor. Check joining, shield animation with OTC, nested inventory, reconnecting and returning to single player.
