# Equipment & Vanity Manager 装备与时装管理器 (EVM)

Part of Anakin's QoL Collection · v4.1.0 development milestone · Phase VII-A.

**Development scaffold, not a playable feature release.** No equipment effects, visibility hooks, config settings, HUD, buffs, packets, or public API are implemented yet. The project version 0.1.0 denotes the seed only; final series release target is v4.1.1 Stable. Do not publish this package.

## Bootstrap / 初始化

Extract the single `EquipmentVanityManager` directory under `ModSources`. Keep its name unchanged. Before the initial Git commit, import the exact shared DS and tooling:

```powershell
cd "$env:USERPROFILE\Documents\My Games\Terraria\tModLoader\ModSources\EquipmentVanityManager"
python docs/bootstrap_shared.py
python docs/check_release.py
python docs/test_bootstrap_shared.py
python docs/test_normalize_text.py
```

The bootstrap reads pinned Git blobs from sibling series repositories, verifies their Git hashes, and refuses to overwrite differing files. If no sibling has every pinned blob, use `python docs/bootstrap_shared.py --fetch` to fetch the exact SBM commit in a disposable Git repository, without changing any sibling. A custom local repository can be supplied with `--reference PATH`. Network access is only attempted with `--fetch`. The four shared files are intentionally imported rather than reconstructed from excerpts. DS is the unchanged four-mod baseline; the five-mod extension will be coordinated later.

```powershell
git init -b main
git add -- .
git diff --cached --stat
git commit -m "Initialize EVM Phase VII-A project"
git branch dev/v3.0.1
```

Create an empty GitHub repository `AnakinHuang/EquipmentVanityManager` (no auto-generated README/license), then:

```powershell
git remote add origin https://github.com/AnakinHuang/EquipmentVanityManager.git
git push -u origin main
git switch dev/v3.0.1
git push -u origin dev/v3.0.1
```

The initial project requires the ordinary sibling `tModLoader.targets` provided by tML. Build + Reload is optional at this stage; target compilation is not claimed. Official icons, config classes and feature code will be added after the native design review. `check_release.py --final` deliberately rejects this scaffold.

## Design / 设计

- [Product contract](docs/product_contract.md) — approved scope, pending decisions and authority.
- [Native research](docs/native_research.md) — pinned sources, initial findings and unresolved target paths.
- [Development roadmap](docs/development_v4.md) — phases, acceptance matrix and adoption.
- [Public API planning](docs/api_public_v1.md) — planning only; no advertised capability.
- [Shared baseline](docs/shared_baseline.json) — canonical DS and reference hashes.

中文：先完成原生装备机制研究，再实施逐栏时装可见性和功能性时装。外观与实际装备效果分离；服务端控制实际效果；特定盔甲/饰品排除为必需功能。宠物、光宠、随从等专用系统不纳入独立功能范围。所有目标行为都需要实际源码和专项验收支持。
