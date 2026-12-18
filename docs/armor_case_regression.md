# EVS v5.0.0 | Super Armor Pockets and extra armor columns

2026-12-18. Baseline v4.3.3 at `bd669d7`. Terraria 1.4.4.9, tModLoader 2026.10.3.1 stable. This candidate builds on v4.4.0 RC2 (`c8e5230`), accepted in game on all 20 checks. The maintainer confirmed the following client results on 2026-12-18.

## Release review

| Build | Source | In-game result | Scope |
| --- | --- | --- | --- |
| v5.0.0 RC1 | `36064e0` | 12/12 | Interface, active set descriptions, pocket movement and combined gameplay |
| v5.0.0 RC2 | `7bef81f` | 8/8 | Catalyst armor, class changes, storage, visibility, bot and multiplayer checks |
| v5.0.0 RC3 | `29afa0b` | 10/10 | Catalyst Shift pages, helmet changes and asteroid visibility |
| v5.0.0 RC4 | `7fa2d25` | 5/5 | Vortex activation and cancellation, removal, Solar recharge and Auric Tesla+ regression |

The RC3 acceptance closes the follow-up on Shift details and asteroid visibility. The RC2 review reused the same file in all eight dedicated server runs. The tests passed 403 general and 363 Catalyst assertions, including repeated controls. The automated runs use temporary players. Client acceptance comes from the maintainer.

The archive `EVS_v5.0.0_RC2.zip` has SHA-256 `1d001a29fb33aba0d9595479e0573284d7564a0537d0530849a945bf5ab799fb`. Its only entry is `EquipmentVanitySwitch.tmod` (248,281 bytes). The digest below identifies this earlier build only. Its metadata identifies EVS 5.0.0. The embedded descriptions, changelog and English and Chinese localization match the reviewed sources. The probes and optional mods are external test inputs.

The initial RC2 review changed only documentation and Workshop copy excluded from the mod. No new build, tag, release or Workshop upload was made during this review.

## v5.0.0 RC4 | Persistent armor set effects

The maintainer confirmed all five in-game checks on 2026-12-18. The archive `EVS_v5.0.0_RC4.zip` has SHA-256 `4180c7fc9144f2b760f1448675a24a3ab4a13cad6f8cf63bd5d11c8224be02b6`. Its single entry, `EquipmentVanitySwitch.tmod`, is 252,938 bytes with SHA-256 `377c936094260017d139a1d2787292fc3789c407b3c0a7cb77e1fb812ad075c0`.

- The original 42 checks passed 25/42 on RC3 and 42/42 after the fix. The expanded RC4 test passed 71/71. The two provider runs passed 57/57 each and the framework run passed 28/28.
- A local copy of the armor slots and an AccBag containing 22 Super Armor Pockets was replayed for 130 player updates in a temporary world. Both the native double-tap entry point and Calamity's armor key toggled Vortex on and off. Solar charge advanced once per update.
- The EVS pocket probe passed 86/86 alone and 118/118 with other mods, including a repeat with Multiple Armor Sets Framework. Catalyst passed 378/378. Dedicated probes use simulated input. Only the maintainer's 5/5 above describes the final client session.

## v5.0.0 RC3 | Auric Tesla+ pages and asteroids

The accepted archive `EVS_v5.0.0_RC3.zip` has SHA-256 `0f61f402f11fdd87d1a29564444180a09add72491d6f7efb8be015a660656350`. Its only entry, `EquipmentVanitySwitch.tmod`, is 251,514 bytes. SHA-256 `dcc3be5e021f05183fb54f601557cd02fa46e074eb3cf7c7a1cdd80e0ba5aa1e`. The assembly and portable PDB match. All 93 source checksums match after accounting for the compiler’s UTF-8 preamble. The final joint runs used the accepted MSL RC1 binary.

- Calamity forwards chest and leg details to the primary helmet and hardcodes Tarragon on page one. EVS uses the complete, active triple under the cursor. Page one describes Intergelactic effects for that class. Calamity still formats pages two and three. Releasing Shift restores the overview. Ordinary and incomplete sets do not acquire a + page.
- Each owner simulation checks the source item, damage, buff, one live projectile after two equipment updates, draw data and absence of the unmodified Tarragon flags for a single upgraded set. The missing-callback test clears the ring source, runs the repair twice and checks that the second pass leaves it alone.
- A second set can set Calamity’s rogue armor flag. At full stealth the original Catalyst draw pass then produced transparent asteroids with a faint purple outline. With summon Auric Tesla+ in the primary slots or a Super Armor Pocket and a regular rogue set in an extra column, the body alpha changed from 0 to 255 and the blue component of the glow from 24 to 120. For a rogue + helmet, EVS keeps a 30% local visibility floor at full stealth and restores the original alpha after drawing.
- In both the native slots and the pocket, the same live projectile follows seven helmet changes across all five classes. A stale 16-entry list cannot supply the 48 entries a melee frame needs. EVS skips a mismatched frame while Catalyst updates its data.
- The original Catalyst key toggles its own saved visibility flag. For Auric Tesla+, both passes of the character ring and the separate minion orbit honor it. The probe calls the original trigger handler, checks visibility across equipment ticks and checks that an imp's satellites remain active and damaging while hidden. It does not bind or poll a physical key.
- The dedicated probe uses temporary players, simulated keys and a dimension-only texture placeholder for the front and back draw commands. It does not render pixels or reproduce the reporting player's exact mod list. The maintainer reported the in-game result separately above.

| Mods enabled alongside EVS and CatalystProbe | Result |
| --- | --- |
| Calamity 2.2.4, Calamity Mod Music 2.1, Catalyst 1.1.8 | CAT_PROBE_PASS 374 |
| Previous row plus TerraPlayerBot, AccBag, Armor Pockets, More Armor Slots, Surge Protector and Zenith Armor | CAT_PROBE_PASS 377 |
| Previous row plus Antisocial 1.7 | CAT_PROBE_PASS 378 |
| Previous row plus Multiple Armor Sets Framework 1.2.1 and MSL 5.0.0 RC1 | CAT_PROBE_PASS 378 |

The four general server runs without Catalyst passed 79, 102, 111 and 111 checks. The offline suites passed 624 C# assertions and 16 Python tests. The build reported 30 CS1701 reference warnings and no errors. Optional mod logs included the known Surge Protector obsolete hook and a network ping failure from ForOneAdvertisementSystem. The probe instructions below also apply to RC3. Use the current test file for these counts.

### Final joint review and ring visibility

- Repeated the EVS-only run (79/79) and the combined armor run (111/111) with MSL RC1, Calamity, Catalyst, Antisocial, AccBag, Armor Pockets, More Armor Slots, Multiple Armor Sets Framework, TerraPlayerBot, Zenith Armor, Surge Protector and a test build of LMC. The LMC build enables its client code on the test host.
- A separate headless run (401/401, including repeated controls) loaded saved ranged Auric Tesla+ pieces and the Catalyst visibility flag from a copy. With MSL RC1 and a test build of OTC 4.3.2, the supplied OTC settings preserved all 32 nonzero-alpha draws for the 16 asteroids. Hiding them skipped both render passes while the projectile stayed active. AccBag was absent in this run.
- Enabling CatalystPartialFix 1.0.3.1 instead left the buff active but no live `AstralRocksProj` on all five sampled updates, even with visibility enabled. Its `CatalystRingKiller` suppresses that projectile on spawn and before AI. Minion orbits use their own projectile. The maintainer confirmed normal behavior after disabling the mod. See [compatibility](compatibility.md#english).
- The logs include third-party warnings about optional TerraPlayerBot integrations, an obsolete Surge Protector hook and a failed network ping. No EVS or MSL failures appeared in the test runs. No release archive, tag or Workshop upload was created during review.

## v5.0.0 RC2 | Catalyst Mod 1.1.8

The uploaded Catalyst build had SHA-256 `043cd2656a0873d1b33ff7a3f7bfbd3c10bdc77a7d1e48832d61f373bbb97aaa`. The probe takes the upgraded armor from the actual recipe results. A fresh item of the same type is the ordinary control.

- On RC1 (`36064e0`), a complete melee Auric Tesla+ set granted 158 defense in primary armor and 140 in functional vanity, a column or a 100% pocket. Catalyst reads only the primary slots for the upgrade defense. The original upgrade flags were still present. Each upgraded piece now contributes its own defense from Catalyst's augment table, scaled with the rest of the base defense.
- A missing server key profile could interrupt Catalyst's set callback. The server now supplies missing key entries, and the EVS set pass runs before Catalyst evaluates its rocks. The 1.2.1 framework could omit the global callback and read the wrong helmet. Under that framework, EVS handles complete upgraded triples in a temporary armor context and skips their separate registration. Ordinary and mixed sets retain the usual processing.
- Each test compares the upgraded native set with functional vanity, a column and a 100% pocket. Checks include the class of the rocks, buff, damage initialization, column and pocket descriptions, saved and networked item data, equal-type replacements, icon data and removal. Catalyst has one rock state per player. EVS does not create additional rings or infer a missing upgrade from an item type.
- The draw fixture binds Catalyst's actual method and simulates hidden slots. It checks frame values and retained item references without rendering textures. The equipment tests use a temporary player and real item codecs. A live connection, projectile rendering and hotkey behavior are outside the automated fixture.

| Helmet | Ordinary defense | Upgraded defense |
| --- | ---: | ---: |
| Melee | 140 | 158 |
| Ranged | 125 | 143 |
| Magic | 110 | 128 |
| Summon | 104 | 122 |
| Rogue | 120 | 138 |

Use the dedicated test procedure below with [CatalystProbe](tests/CatalystProbe.cs.txt) in `ModSources/CatalystProbe/Probe.cs` in place of EVSProbe. Use this build.txt.

```ini
displayName = EVS Catalyst tests
author = QA
version = 1.0
modReferences = EquipmentVanitySwitch, CalamityMod, CatalystMod
sortAfter = MultipleArmorSetsFramework, Antisocial, TerraPlayerBot, AccBag
```

| Mods enabled alongside CatalystProbe | Result |
| --- | --- |
| EVS, Calamity 2.2.4, Calamity Mod Music 2.1, Catalyst 1.1.8 | CAT_PROBE_PASS 88 |
| Previous row plus TerraPlayerBot, AccBag, Armor Pockets, More Armor Slots, Surge Protector and Zenith Armor | CAT_PROBE_PASS 91 |
| Previous row plus Antisocial 1.7 | CAT_PROBE_PASS 92 |
| Previous row plus Multiple Armor Sets Framework 1.2.1 | CAT_PROBE_PASS 92 |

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

All eight RC2 runs used EVS binary SHA-256 `f7a0c876b2948d88b0859a7a2295ba818f4f35a4c1d6fa63f322f383e5c82f47`. The preceding v5.0.0 RC1 used `aa58b8d98f05ca9d68a2bd8e0515b0917bf8a56643420196d3e72018eb916500`. The earlier v4.4.0 RC2 binary had SHA-256 `5ef09bfe0703705c91569646aad79fed5b391906b760b3a8cc251dae8a4b9afa`. The counts include repeated controls. The eleven .NET test projects also passed 624 checks. All 16 Python tests passed. tML reported 30 CS1701 warnings for the Newtonsoft.Json runtime reference and no compilation errors.

The fixture tested both recipes, one through four columns, five separate pockets, partial sets, individual toggles, removal, prefix and mode persistence, cloning, AccBag nesting and the EVS packet handler with simulated senders. A test player registered with TerraPlayerBot exercised panel selection, transfer in both directions, stale selections, non-owner rejection, favorite protection and the bot profile save/load calls. The content run verified Empyrean Wrath with Exodus Wings on columns, pockets, nested pockets and vanity armor. It also verified the bot’s Zenith flag through columns, pockets and vanity armor. It did not launch a graphical client or connect two live players.

In the final review, the five runs with Surge Protector 1.4.2 logged its hook on an obsolete tile placement method. All five probes completed. Recheck that message when updating the provider.

## Client regression scenarios for future changes

- Cycle all five + helmets without taking off the chest and legs. Repeat in a Super Armor Pocket. Use the bound Catalyst key twice with a minion out. Check both the orbit and damage. Try a second rogue set at full stealth, and check Shift on all three pieces.

- Move a crafted Auric Tesla+ set between armor, vanity, a column and a 100% pocket. Compare the bonus, defense and orbiting rocks with a different helmet in the primary row. Toggle the visibility of the vanity helmet and breastplate, then check the cape.
- Swap just the chest piece for the ordinary version, then swap back. Reopen the character and reconnect with an EVS pocket inside AccBag. Verify all three upgrades after unpacking. Avoid the original Armor Pockets 1.0 insertion path for these items.

- Toggle the minimap and compare all three rows with vanilla, with and without More Armor Slots. Check the new section order and precision controls in LMC and native settings.
- Check primary, vanity, extra armor and pocket text in both languages. Break the set, swap equal pieces, then disable and re-enable the set switch.
- Compare the pocket slider at 0%, 50% and 100%. Leave the same set equipped and check the prefix and set contributions separately.
- Compare a mode-switching set in primary armor, a pocket and each extra column. Test the armor mod’s hotkey with the character moving.
- Equip several pockets, including one inside AccBag. Reduce the column count, withdraw inactive gear, switch loadouts and reopen the character.
- Host a multiplayer game with an AI companion wearing Zenith armor. Check joining, shield animation with OTC, nested inventory, reconnecting and returning to single player.
