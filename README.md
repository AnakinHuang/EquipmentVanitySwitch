# Equipment & Vanity Switch 装备与时装切换器 (EVS)

Part of Anakin's QoL Collection · v4.1.1 development candidate.

**Equipment & Vanity Switch extends Terraria's native equipment and vanity systems.** Its goal is to make vanity equipment a genuinely functional second equipment set while preserving the original equipment set and native game behavior.

EVS builds on the established dual-equipment concept demonstrated by [Antisocial](https://steamcommunity.com/sharedfiles/filedetails/?id=2564872136), independently implementing and expanding it for the broader EVS feature set. EVS independently implements and expands that concept with a broader equipment-management feature set:

- **Dual functional armor:** vanity armor can grant piece effects and a second native armor-set evaluation, alongside the ordinary armor set.
- **Functional vanity accessories:** additional native and supported Mod vanity accessory slots can grant configured equipment and prefix effects.
- **Independent appearance controls:** per-slot armor, accessory and Mod-slot vanity visibility controls.
- **Effect controls and exclusions:** separate armor base/special/set switches, accessory effect/prefix switches, category permissions and item exclusions.
- **Effective slot management:** native and Mod accessory limits, unlimited mode, wing/shoe eligibility and server-side authority.
- **Statistics and HUD:** live equipment observations, a standalone statistics window and a native Status Buff entry point.
- **Series integration:** optional Summon & Buff Manager (SBM) and Live Mod Config (LMC) integration.
- **Engineering and localization:** bilingual configuration, bounded Debug diagnostics, automated policy tests and shared development standards.

EVS is not a source-code copy of Antisocial. It is an independently developed Mod with a wider scope, configuration model, user interface, diagnostics and collection integrations.

## Development status

The v4.1.1 candidate is under focused D2 architecture replacement and consolidated runtime acceptance. The current feature branch is not a final release; do not treat its current commit as Workshop publication authorization.

## Development checkout

The project requires the sibling `tModLoader.targets` file supplied by tModLoader. To inspect the current implementation candidate:

```powershell
$mods = "$env:USERPROFILE\Documents\My Games\Terraria\tModLoader\ModSources"
cd $mods
git clone --branch feature/v4.1.1-antisocial-style-equipment https://github.com/AnakinHuang/EquipmentVanitySwitch.git
cd EquipmentVanitySwitch
python docs/check_release.py
python docs/test_bootstrap_shared.py
python docs/test_normalize_text.py
```

Build + Reload and controlled in-game acceptance must be completed against the pinned tModLoader target before release.

## Design and development documents

- [Product contract](docs/product_contract.md) — approved scope, authority and current dual-equipment behavior.
- [Native research](docs/native_research.md) — pinned sources, target evidence and implementation decisions.
- [Development roadmap](docs/development_v4.md) — phases and acceptance gates.
- [Controlled acceptance contract](docs/acceptance_contract_vii.md) — manual and compatibility test scenarios.
- [Public API planning](docs/api_public_v1.md) — API contract and integration planning.
- [Shared baseline](docs/shared_baseline.json) — canonical shared-standard and tooling references.
