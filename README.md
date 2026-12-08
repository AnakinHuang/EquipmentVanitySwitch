# Equipment & Vanity Switch 装备与时装切换器 (EVS)

Part of Anakin's QoL Collection · v4.1.0 development milestone · Phase VII-A.

**Development scaffold, not a playable feature release.** No equipment effects, visibility hooks, config settings, HUD, buffs, packets, or public API are implemented yet. The project version 0.1.0 denotes the seed only; final series release target is v4.1.1 Stable. Do not publish this package.

## Development checkout / 开发环境

The repository includes the exact shared DS and tools. Clone directly into ModSources as EquipmentVanitySwitch. The original manual upload on main is historical; development is on dev/v3.0.1.

```powershell
$mods = "$env:USERPROFILE\Documents\My Games\Terraria\tModLoader\ModSources"
cd $mods
git clone --branch dev/v3.0.1 https://github.com/AnakinHuang/EquipmentVanitySwitch.git
cd EquipmentVanitySwitch
python docs/check_release.py
python docs/test_bootstrap_shared.py
python docs/test_normalize_text.py
```

The project requires the sibling tModLoader.targets provided by tML. Build + Reload is not required for the read-only research phase; target compilation is not claimed. Official icons, config classes and feature code follow native design review. The --final check deliberately rejects this scaffold. The DS is the unchanged four-mod canonical baseline; the EVS-specific adoption contract is in product_contract.md.

## Design / 设计

- [Product contract](docs/product_contract.md) — approved scope, pending decisions and authority.
- [Native research](docs/native_research.md) — pinned sources, initial findings and unresolved target paths.
- [Development roadmap](docs/development_v4.md) — phases, acceptance matrix and adoption.
- [Public API planning](docs/api_public_v1.md) — planning only; no advertised capability.
- [Shared baseline](docs/shared_baseline.json) — canonical DS and reference hashes.

中文：先完成原生装备机制研究，再实施逐栏时装可见性和功能性时装。外观与实际装备效果分离；服务端控制实际效果；特定盔甲/饰品排除为必需功能。宠物、光宠、随从等专用系统不纳入独立功能范围。所有目标行为都需要实际源码和专项验收支持。
