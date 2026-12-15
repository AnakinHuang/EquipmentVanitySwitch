# Vanity set regression, v4.3.3 RC2

Target: tModLoader 1.4.4.9 stable 2026.10.3.1. Baseline: EVS 4.3.2 (`76e373e`).
The optional providers used for this check were [Antisocial 1.7](https://github.com/JavidPack/Antisocial/tree/c5966d9) and [Multiple Armor Sets Framework 1.2.1](https://github.com/fI8YGFSOcaTYxhhuu3/MultipleArmorSetsFramework/tree/2a16c5a).

## Runtime acceptance

The maintainer confirmed 15/15 in game on 2026-12-15 with the v4.3.3 RC2 build from `0d1e34964bb6ad54bf5175b84ef5d64270720e52`. This covers loading and localization, both ownership modes, set descriptions and equipment changes, glove stacking, cross-class summon damage, Exodus Wings and visual regression. The tests below describe the isolated checks and how to repeat the client checks. They do not extend coverage to other framework versions.

Accepted EquipmentVanitySwitch.tmod SHA-256 is `fdc96ce965a657ef1f2e04df55d2784316d3bc1532bf0a7a426005092a440f75`.

## Reproduction

Equip two different complete sets. Leave the primary slots untouched. Test with Antisocial's SocialArmor off, then on. For the EVS run, enable functional vanity, piece stats, special effects, set bonuses and mod callbacks. Check a measurable set-only bonus separately from the two tooltips.

MASF handles registered triples during UpdateEquips. Its replacement for Player.UpdateArmorSets only applies sound and dust changes for normal players. With 4.3.2 the second call granted no set bonus and ATS retained the primary string. Removing EVS left the ATS problem reproducible. Removing MASF restored both paths.

## Isolated tML run

The test used a temporary mod with a primary set granting 115 mana and a vanity helmet granting two minion slots individually and eight more for its complete set. A separately registered triple added 17 turret slots to check coexistence with another registration. The tests ran equipment hooks and simulated local hover clones without a graphical client.

| Case | Expected result |
| --- | --- |
| Base minion limit 1, complete vanity set | 11 with either owner, also on repeated updates |
| Remove the legs or disable only the set | 3, no set description |
| Restore the legs, change owner or replace a piece with a clone | 11, one vanity description, primary mana and text preserved |
| EVS set only, all piece grants disabled | 9 |
| Vanilla wood set | One more defense than with set bonuses disabled |
| Another player wearing just the helmet | 3, original player still at 11 |
| MASF plus a second registration | Extra 17 turret slots preserved even when EVS unregisters |

All four mod combinations passed the 27 observations per run. Only EVS was installed in every run. The other two mods were toggled independently. The framework has no vanilla-only registration mode, so EVS withdraws its triple when mod callbacks are disabled. When ATS owns the slots its own permission applies.

## In-game reproduction

With Calamity 2.2.4 and Item Bags 1.4.3, equip Empyrean in the primary slots and Demonshade in vanity. Keep another copy of Demonshade out of armor bags. Compare the minion cap with just the set toggle changed under EVS. Check both owners, break and restore the set, then swap loadouts. Verify the real client renders each tooltip once, with the matching set.

## Calamity checks in RC2

The tests used isolated tModLoader processes with a small fixture for the Calamity 2.2.2 public API. They did not load Calamity 2.2.4 or UnNerfs 0.9.4. The fixture implements the tier award, the summon penalty decision, the Empyrean set flag and the wings' primary-slot check. A separate presence stub tests the CalamityFly conflict guard.

| Other mods loaded with EVS and the fixture | Checks passed |
| --- | --- |
| None | 31 |
| Multiple Armor Sets Framework | 31 |
| Multiple Armor Sets Framework and Antisocial | 35 |
| Antisocial and the CalamityFly stub | 35 |

The standalone tests in `docs/tests/CalamityEquipmentTests.csproj` cover all 64 glove subsets in both orders with repeated items. Mechanical Glove and Fire Gauntlet give 14% by default and 26% with stacking enabled. A second copy of Fire Gauntlet alone adds nothing. Glove tooltips follow the active provider. The summon check covers forwarding, bypass and restoration of the predicate only.

For the client run, disable UnNerfs, reload, and check the EVS Calamity line in client.log. Compare glove speed with other bonuses removed. Hold a summon staff and then an ordinary melee weapon against the same target, comparing the same minion's hits with the penalty option off and on. Avoid other cross-class exemptions. With full health and no recent hits, put Empyrean in vanity and equip Exodus Wings. Hide their appearance, then unequip them or break the set. Check that Empyrean Wrath persists only while both effects are active. Repeat with Antisocial in charge and with the wings in an active vanity accessory slot.
