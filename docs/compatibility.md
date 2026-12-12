<div align="center">

# 🧩 Compatibility / 模组兼容

<a href="https://steamcommunity.com/sharedfiles/filedetails/?id=3850056975"><img src="assets/collection/background/background.png" width="720" alt="Anakin's QoL Collection / Anakin的自制模组合集"></a>

**Your game. Your control. / 你的游戏，由你掌控。**

[🎮 Collection / 创意工坊合集](https://steamcommunity.com/sharedfiles/filedetails/?id=3850056975) / [📖 Mod README / 模组介绍](../README.md) / [🎨 Artwork archive / 美术素材索引](assets/README.md)

[English](#english) / [简体中文](#chinese) / [HUD whitelist / HUD 兼容白名单](#hud-whitelist) / [🎨 Artwork / 美术设计](artwork.md)

</div>

<a id="english"></a>

## 🌐 English

### 🎮 Playing with other mods

You can use any AQoL mod with [Fargo's Souls](https://steamcommunity.com/sharedfiles/filedetails/?id=2815540735), [Calamity](https://steamcommunity.com/sharedfiles/filedetails/?id=2824688072) and [Thorium](https://steamcommunity.com/sharedfiles/filedetails/?id=2909886416). I've tried these combinations in game, and players have tested them too. Install just the mods you want.

| Mod | What works together |
| --- | --- |
| [MSL](https://github.com/AnakinHuang/MovementSpeedLimiter) | Keep your gear and adjust how you move. Use LMC to fine-tune settings or SBM to view stats. |
| [LMC](https://github.com/AnakinHuang/LiveModConfig) | Search and change supported settings while you play. Star your favorites and view stats from mods that share them. |
| [OTC](https://github.com/AnakinHuang/OpacityTransparencyController) | Fade supported projectiles, summons and gear. Adjust opacity in LMC or check your settings in SBM. |
| [EVS](https://github.com/AnakinHuang/EquipmentVanitySwitch) | Show or hide armor and vanity gear. Tested with Wing Slot Extra and Shoe Slot. EVS skips bonuses it can tell Antisocial already applies. |
| [SBM](https://github.com/AnakinHuang/SummonBuffManager) | Choose which minions go first and group your buffs. SBM works with Quality of Terraria's Hide option. If you install FIFO Minions, it handles replacements when you use a summon staff. |

LMC and OTC are client-only. MSL, EVS and SBM need matching versions on clients and server. Experimental settings retain their own warnings in the mod README.

### 🛠️ Specific integrations

- [Quality of Terraria](https://steamcommunity.com/sharedfiles/filedetails/?id=2797518634): SBM supports the Hide option and automatic switching between the regular and equipment Buff pages.
- [Wing Slot Extra](https://steamcommunity.com/sharedfiles/filedetails/?id=2597324266) and [Shoe Slot](https://github.com/stormytuna/ShoeSlot): EVS supports the tested equipment setups.
- [Antisocial](https://steamcommunity.com/sharedfiles/filedetails/?id=2564872136): EVS avoids double-applying bonuses it can verify Antisocial already handles.
- [FIFO Minions](https://github.com/tieeeeen1994/tModLoader-FIFO-Minions): SBM leaves staff replacement to it when installed.
- Right-click the MSL, OTC or EVS Status Buff to see stats in SBM. Right-click LMC's to open its editor.

<a id="chinese"></a>

## 🇨🇳 简体中文

### 🎮 和其他模组一起玩

这五个模组都能搭配 [Fargo's Souls](https://steamcommunity.com/sharedfiles/filedetails/?id=2815540735)、[Calamity（灾厄）](https://steamcommunity.com/sharedfiles/filedetails/?id=2824688072)、[Thorium（瑟银）](https://steamcommunity.com/sharedfiles/filedetails/?id=2909886416) 使用。我和社区玩家都在游戏里试过这些搭配。五个模组可以单独用，挑喜欢的装就好。

| 模组 | 目前支持的内容 |
| --- | --- |
| [MSL 移动速度限制器](https://github.com/AnakinHuang/MovementSpeedLimiter) | 不用换装备就能调跑、跳、飞。可以用 LMC 边玩边调，用 SBM 查看统计。 |
| [LMC 模组实时配置器](https://github.com/AnakinHuang/LiveModConfig) | 跨模组搜索设置，收藏常用选项，边玩边改。支持联动的模组还能在这里显示统计。 |
| [OTC 透明度控制器](https://github.com/AnakinHuang/OpacityTransparencyController) | 把挡视线的弹幕、召唤物和装备调淡。可以用 LMC 调不透明度，用 SBM 查看设置。 |
| [EVS 装备与时装切换器](https://github.com/AnakinHuang/EquipmentVanitySwitch) | 盔甲和时装可以分开显示或隐藏。已搭配翅膀栏和鞋靴栏测试。能确认由 Antisocial 提供的加成，EVS 会跳过。 |
| [SBM 召唤与Buff管理器](https://github.com/AnakinHuang/SummonBuffManager) | 选择先换掉哪只召唤物，给 Buff 分组。可以配合「更好的体验」的隐藏选项使用。装了 FIFO Minions 后，用召唤杖时由它决定换掉哪只。 |

LMC 和 OTC 只需自己安装，MSL、EVS 和 SBM 联机时要和服务端装同一版本。实验性设置的说明见各模组介绍。

### 🛠️ 已有的适配

- [Quality of Terraria（更好的体验）](https://steamcommunity.com/sharedfiles/filedetails/?id=2797518634)：SBM 支持它的隐藏选项，并可在常规页和装备页之间自动切换。
- [Wing Slot Extra（翅膀栏）](https://steamcommunity.com/sharedfiles/filedetails/?id=2597324266) 和 [Shoe Slot（鞋靴栏）](https://github.com/stormytuna/ShoeSlot)：EVS 已测试相应装备搭配。
- [Antisocial](https://steamcommunity.com/sharedfiles/filedetails/?id=2564872136)：EVS 会避开已确认由它处理的加成，不重复计算。
- [FIFO Minions](https://github.com/tieeeeen1994/tModLoader-FIFO-Minions)：安装后，用召唤杖时由它代替 SBM 决定先移除哪只召唤物。
- 装了 SBM，右键 MSL、OTC 或 EVS 的状态 Buff 可以查看统计，右键 LMC 的状态 Buff 仍会打开实时配置。

<a id="hud-whitelist"></a>

## 🛡️ SBM HUD whitelist / HUD 兼容白名单

The current list contains **85 mods**. It helps SBM choose how to organize the Buff bar when other mods change its layout. None of them are required. In Safe mode the layout never switches automatically. In Default mode, the whitelist must be enabled and cover all detected relevant HUD extensions before SBM can switch automatically. Experimental compatibility can be selected manually.

当前白名单共 **85 个模组**，用于 SBM 整理 Buff 栏时判断其他模组的界面改动，不是前置模组列表。安全模式不会自动切换。默认模式下，白名单开启且检测到的相关 HUD 扩展都在名单内时，才可能自动切换。实验性兼容也可以手动选择。

Use `/sbmhud trusted [page]` in game to browse the list, 12 entries per page. / 游戏内输入 `/sbmhud trusted [页码]` 查看名单，每页 12 项。

<details>
<summary>📋 All 85 entries / 展开完整白名单（85 项）</summary>

| # | Mod / 模组 | Workshop ID |
| ---: | --- | ---: |
| 1 | [Summoners' Association](https://steamcommunity.com/sharedfiles/filedetails/?id=2561619075) | 2561619075 |
| 2 | [Better Zoom](https://steamcommunity.com/sharedfiles/filedetails/?id=2562953970) | 2562953970 |
| 3 | [Magic Storage](https://steamcommunity.com/sharedfiles/filedetails/?id=2563309347) | 2563309347 |
| 4 | [Cheat Sheet](https://steamcommunity.com/sharedfiles/filedetails/?id=2563784437) | 2563784437 |
| 5 | [Dialogue Panel Rework](https://steamcommunity.com/sharedfiles/filedetails/?id=2563815443) | 2563815443 |
| 6 | [The Stars Above](https://steamcommunity.com/sharedfiles/filedetails/?id=2563862309) | 2563862309 |
| 7 | [HP Awareness](https://steamcommunity.com/sharedfiles/filedetails/?id=2564503881) | 2564503881 |
| 8 | [HERO's Mod](https://steamcommunity.com/sharedfiles/filedetails/?id=2564645933) | 2564645933 |
| 9 | [Antisocial](https://steamcommunity.com/sharedfiles/filedetails/?id=2564872136) | 2564872136 |
| 10 | [Auto Trash](https://steamcommunity.com/sharedfiles/filedetails/?id=2565540604) | 2565540604 |
| 11 | [Ore Excavator](https://steamcommunity.com/sharedfiles/filedetails/?id=2565639705) | 2565639705 |
| 12 | [Chat Source](https://steamcommunity.com/sharedfiles/filedetails/?id=2566083800) | 2566083800 |
| 13 | [Ultimate Potions Mod](https://steamcommunity.com/sharedfiles/filedetails/?id=2566387467) | 2566387467 |
| 14 | [Better Friendly NPCs](https://steamcommunity.com/sharedfiles/filedetails/?id=2568214360) | 2568214360 |
| 15 | [Fargo's Mutant Mod](https://steamcommunity.com/sharedfiles/filedetails/?id=2570931073) | 2570931073 |
| 16 | [Wing Slot Extra](https://steamcommunity.com/sharedfiles/filedetails/?id=2597324266) | 2597324266 |
| 17 | [AlchemistNPC Lite](https://steamcommunity.com/sharedfiles/filedetails/?id=2599842771) | 2599842771 |
| 18 | [Armor Modifiers & Reforging](https://steamcommunity.com/sharedfiles/filedetails/?id=2603400287) | 2603400287 |
| 19 | [Example Mod](https://steamcommunity.com/sharedfiles/filedetails/?id=2615761271) | 2615761271 |
| 20 | [Recipe Browser](https://steamcommunity.com/sharedfiles/filedetails/?id=2619954303) | 2619954303 |
| 21 | [Boss Checklist](https://steamcommunity.com/sharedfiles/filedetails/?id=2669644269) | 2669644269 |
| 22 | [Lights And Shadows](https://steamcommunity.com/sharedfiles/filedetails/?id=2670628346) | 2670628346 |
| 23 | [Census - Town NPC Checklist](https://steamcommunity.com/sharedfiles/filedetails/?id=2687866031) | 2687866031 |
| 24 | [ArmamentDisplay](https://steamcommunity.com/sharedfiles/filedetails/?id=2763158325) | 2763158325 |
| 25 | [Subworld Library](https://steamcommunity.com/sharedfiles/filedetails/?id=2785100219) | 2785100219 |
| 26 | [Structure Helper](https://steamcommunity.com/sharedfiles/filedetails/?id=2790924965) | 2790924965 |
| 27 | [Colored Damage Types](https://steamcommunity.com/sharedfiles/filedetails/?id=2793782057) | 2793782057 |
| 28 | [Gravitation Don't Flip the Screen](https://steamcommunity.com/sharedfiles/filedetails/?id=2793971101) | 2793971101 |
| 29 | [Quality of Terraria / 更好的体验](https://steamcommunity.com/sharedfiles/filedetails/?id=2797518634) | 2797518634 |
| 30 | [Equipment Modifiers & Reforging](https://steamcommunity.com/sharedfiles/filedetails/?id=2805399398) | 2805399398 |
| 31 | [Player Swap](https://steamcommunity.com/sharedfiles/filedetails/?id=2806899404) | 2806899404 |
| 32 | [Shared World Map](https://steamcommunity.com/sharedfiles/filedetails/?id=2815010161) | 2815010161 |
| 33 | [Fargo's Souls Mod](https://steamcommunity.com/sharedfiles/filedetails/?id=2815540735) | 2815540735 |
| 34 | [Vanilla Calamity Mod Music](https://steamcommunity.com/sharedfiles/filedetails/?id=2816188633) | 2816188633 |
| 35 | [Boss Cursor](https://steamcommunity.com/sharedfiles/filedetails/?id=2816694149) | 2816694149 |
| 36 | [Better Blending](https://steamcommunity.com/sharedfiles/filedetails/?id=2816941454) | 2816941454 |
| 37 | [Atmospheric Torches](https://steamcommunity.com/sharedfiles/filedetails/?id=2817496179) | 2817496179 |
| 38 | [Pylons Prevent Evils](https://steamcommunity.com/sharedfiles/filedetails/?id=2820025575) | 2820025575 |
| 39 | [Fancy Lighting](https://steamcommunity.com/sharedfiles/filedetails/?id=2822950837) | 2822950837 |
| 40 | [Calamity Mod](https://steamcommunity.com/sharedfiles/filedetails/?id=2824688072) | 2824688072 |
| 41 | [Calamity Mod Music](https://steamcommunity.com/sharedfiles/filedetails/?id=2824688266) | 2824688266 |
| 42 | [灾厄Mod-汉化补丁](https://steamcommunity.com/sharedfiles/filedetails/?id=2825151264) | 2825151264 |
| 43 | [More Accessory Slots](https://steamcommunity.com/sharedfiles/filedetails/?id=2825583251) | 2825583251 |
| 44 | [DPSExtreme](https://steamcommunity.com/sharedfiles/filedetails/?id=2827999994) | 2827999994 |
| 45 | [UnNerfs Calamity](https://steamcommunity.com/sharedfiles/filedetails/?id=2828997816) | 2828997816 |
| 46 | [Aimbot](https://steamcommunity.com/sharedfiles/filedetails/?id=2831179995) | 2831179995 |
| 47 | [Wikithis](https://steamcommunity.com/sharedfiles/filedetails/?id=2832487441) | 2832487441 |
| 48 | [Exotic Life Fruits](https://steamcommunity.com/sharedfiles/filedetails/?id=2836321449) | 2836321449 |
| 49 | [Basic Automated (Vein) Mining](https://steamcommunity.com/sharedfiles/filedetails/?id=2838188064) | 2838188064 |
| 50 | [WorldGen Previewer](https://steamcommunity.com/sharedfiles/filedetails/?id=2843258712) | 2843258712 |
| 51 | [Chinese Patch for Fargo's Mutant Mod & Fargo's Souls Mod](https://steamcommunity.com/sharedfiles/filedetails/?id=2847120725) | 2847120725 |
| 52 | [Snatcher from AlchemistNPC](https://steamcommunity.com/sharedfiles/filedetails/?id=2859362196) | 2859362196 |
| 53 | [Smarter Cursor](https://steamcommunity.com/sharedfiles/filedetails/?id=2877850919) | 2877850919 |
| 54 | [absoluteAquarian Utilities](https://steamcommunity.com/sharedfiles/filedetails/?id=2908170107) | 2908170107 |
| 55 | [Thorium Mod](https://steamcommunity.com/sharedfiles/filedetails/?id=2909886416) | 2909886416 |
| 56 | [Shoe Slot](https://steamcommunity.com/sharedfiles/filedetails/?id=2917091521) | 2917091521 |
| 57 | [Pinyin Search Support for Recipe Browser](https://steamcommunity.com/sharedfiles/filedetails/?id=2938711389) | 2938711389 |
| 58 | [DragonLens](https://steamcommunity.com/sharedfiles/filedetails/?id=2939737748) | 2939737748 |
| 59 | [Extra Accessory Slot](https://steamcommunity.com/sharedfiles/filedetails/?id=2984386500) | 2984386500 |
| 60 | [In-game Translate](https://steamcommunity.com/sharedfiles/filedetails/?id=3001536716) | 3001536716 |
| 61 | [Disable Meteor Dropping](https://steamcommunity.com/sharedfiles/filedetails/?id=3009011436) | 3009011436 |
| 62 | [Bank Buttons](https://steamcommunity.com/sharedfiles/filedetails/?id=3010989007) | 3010989007 |
| 63 | [True Tooltips](https://steamcommunity.com/sharedfiles/filedetails/?id=3014421997) | 3014421997 |
| 64 | [Magic Builder](https://steamcommunity.com/sharedfiles/filedetails/?id=3024322683) | 3024322683 |
| 65 | [Magic Storage Pinyin Search](https://steamcommunity.com/sharedfiles/filedetails/?id=3025497808) | 3025497808 |
| 66 | [Zenith Armor](https://steamcommunity.com/sharedfiles/filedetails/?id=3036601662) | 3036601662 |
| 67 | [Cursor Indicator](https://steamcommunity.com/sharedfiles/filedetails/?id=3045309304) | 3045309304 |
| 68 | [UltraSonic](https://steamcommunity.com/sharedfiles/filedetails/?id=3046264015) | 3046264015 |
| 69 | [High FPS Support](https://steamcommunity.com/sharedfiles/filedetails/?id=3119712528) | 3119712528 |
| 70 | [More Accessories CN](https://steamcommunity.com/sharedfiles/filedetails/?id=3128243548) | 3128243548 |
| 71 | [Generated Housing](https://steamcommunity.com/sharedfiles/filedetails/?id=3141716573) | 3141716573 |
| 72 | [InfraSonic](https://steamcommunity.com/sharedfiles/filedetails/?id=3148310222) | 3148310222 |
| 73 | [Ultimate Potions-汉化](https://steamcommunity.com/sharedfiles/filedetails/?id=3170319792) | 3170319792 |
| 74 | [MooMoo's MegaMap](https://steamcommunity.com/sharedfiles/filedetails/?id=3213525145) | 3213525145 |
| 75 | [Armor Pockets](https://steamcommunity.com/sharedfiles/filedetails/?id=3241704749) | 3241704749 |
| 76 | [Off Hand Slot](https://steamcommunity.com/sharedfiles/filedetails/?id=3293218222) | 3293218222 |
| 77 | [SilkyUI](https://steamcommunity.com/sharedfiles/filedetails/?id=3403460014) | 3403460014 |
| 78 | [BetterChatBox](https://steamcommunity.com/sharedfiles/filedetails/?id=3429640606) | 3429640606 |
| 79 | [Surge Protector 电涌保护器](https://steamcommunity.com/sharedfiles/filedetails/?id=3434540432) | 3434540432 |
| 80 | [ExoticFruits汉化](https://steamcommunity.com/sharedfiles/filedetails/?id=3542415511) | 3542415511 |
| 81 | [Liquid Slopes Patch](https://steamcommunity.com/sharedfiles/filedetails/?id=3567964103) | 3567964103 |
| 82 | [Movement Speed Limiter 移动速度限制器](https://steamcommunity.com/sharedfiles/filedetails/?id=3849511589) | 3849511589 |
| 83 | [Opacity & Transparency Controller](https://steamcommunity.com/sharedfiles/filedetails/?id=3850014669) | 3850014669 |
| 84 | [Live Mod Config 模组实时配置器](https://steamcommunity.com/sharedfiles/filedetails/?id=3850561384) | 3850561384 |
| 85 | [Equipment & Vanity Switch 装备与时装切换器](https://steamcommunity.com/sharedfiles/filedetails/?id=3854015368) | 3854015368 |

</details>

[Whitelist history and details / 白名单维护记录](https://github.com/AnakinHuang/SummonBuffManager/blob/main/docs/trusted_hud_catalog.md) / [SBM source / 名单源码](https://github.com/AnakinHuang/SummonBuffManager/blob/main/Common/Hud/NativeCompactPolicy.cs)
