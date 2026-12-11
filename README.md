<div align="center">

<img src="icon.png" width="80" alt="Equipment & Vanity Switch icon">

<h1 align="center"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/assets/equipment_vanity_switch/title_dark.svg"><source media="(prefers-color-scheme: light)" srcset="docs/assets/equipment_vanity_switch/title_light.svg"><img src="docs/assets/equipment_vanity_switch/title_light.svg" width="698" alt="Equipment &amp; Vanity Switch 装备与时装切换器"></picture></h1>

<picture><source media="(prefers-color-scheme: dark)" srcset="docs/assets/equipment_vanity_switch/slogan_dark.svg"><source media="(prefers-color-scheme: light)" srcset="docs/assets/equipment_vanity_switch/slogan_light.svg"><img src="docs/assets/equipment_vanity_switch/slogan_light.svg" alt="Your equipment. Your control."></picture>

**你的装备，由你掌控。**  
*More freedom, beyond appearance.*

![Source version](https://img.shields.io/badge/version-v4.2.0-F29AAE) ![tModLoader](https://img.shields.io/badge/tModLoader-1.4.4-blue) [![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)

<img src="icon_workshop.png" width="360" alt="Equipment & Vanity Switch artwork">

[🎮 Steam Workshop / 创意工坊](https://steamcommunity.com/sharedfiles/filedetails/?id=3854015368) / [📦 Releases / 正式版本](https://github.com/AnakinHuang/EquipmentVanitySwitch/releases) / [💬 Issues / 问题反馈](https://github.com/AnakinHuang/EquipmentVanitySwitch/issues) / [🧩 Collection / 合集](https://steamcommunity.com/sharedfiles/filedetails/?id=3850056975)

[English](#english) / [简体中文](#simplified-chinese) / [Screenshots / 游戏截图](#screenshots)

</div>

<a id="english"></a>

## 🌐 English

### 💡 Why we made this mod

Terraria's vanity slots are a wonderful way to express your character, but sometimes we want more control over appearance and the equipment that contributes to gameplay. Inspired by the dual-equipment concept of [Antisocial](https://steamcommunity.com/sharedfiles/filedetails/?id=2564872136), EVS independently extends the native system with configurable functional vanity and per-slot appearance controls, without replacing ordinary equipment.

Appearance and gameplay are deliberately separate: use vanity visibility alone, or explicitly opt into selected functional effects under server policy.

### ✨ Features

- **Dual functional armor:** independently enable extra direct defense/life regeneration, per-piece special effects and a second native armor-set evaluation. Ordinary equipment remains in place; native predicates decide set rewards.
- **Functional vanity accessories:** independently enable effects and prefix benefits on eligible native and supported Mod vanity slots. Separate wing, multiple-wing and footwear permissions; duplicates may stack under native rules.
- **Independent appearance:** independent head/body/leg armor and vanity buttons, plus vanilla accessory vanity and supported modded vanity controls. Retain character/loadout preferences; turning visibility control off restores native appearance.
- **Flexible limits and exclusions:** separate native and Mod accessory budgets or unlimited modes, armor and accessory item exclusions, and native precise numeric input. Limits govern extra EVS grants, not the number of actual inventory slots.
- **Two execution modes:** Standard (default) uses reviewed selective dispatch; optional Full Functionality Mode follows Antisocial-style native execution. Extra ModItem/GlobalItem callbacks and Full mode are separate risk opt-ins.
- **Statistics and integration:** 47 read-only equipment statistics, standalone movable window, native default-on Status Buff, effective item/set tooltips with optional source attribution, optional LMC and SBM integration.
- **Multiplayer and localization:** local appearance preferences, validated owner cosmetic sync, server-governed gameplay policy, bilingual native configuration and opt-in bounded diagnostics. Both-side installation, no additional mod dependencies.

- **Appearance priority:** Visible vanity overrides visible armor. Hiding both shows your base appearance, without changing defense or bonuses. Four category controls can be toggled together or separately.

### 🎮 Getting started

EVS does not grant extra equipment effects by default. To use it purely for appearance, leave functional vanity off and click the native-style buttons on armor and supported vanity slots. Preferences are saved per character/loadout; unsupported paths retain native behavior.

To make vanity equipment functional, open Server Settings, enable **Enable functional vanity (master switch)** and the specific effect categories you want. Mod slots, Mod callbacks, wings and shoes require their own permissions. Item exclusions apply to extra EVS grants only; ordinary equipment is unaffected.

| Setting | Default | Meaning |
| --- | --- | --- |
| Armor and vanity visibility controls | All on | Cosmetic only; four linked categories, independent of functional vanity |
| Functional vanity master | Off | Enables extra EVS effects only with relevant child switches |
| Armor base / special / set effects | All off | Direct defense/regen, per-piece effects, independent second native set pass |
| Head / body / leg piece permission | On | Piece effects only; set pass independent |
| Accessory effects / prefixes | Both off | Independently enable native grant phases |
| Extra Mod callbacks / Full Functionality Mode | Both off | Separate risk opt-ins |
| Native unlimited / finite limit | On / 7 | 0-7, step 1 when unlimited is off |
| Mod slot effects / unlimited / finite limit | Off / on / 250 | 0-250, step 1 when unlimited is off; requires Mod slot permission |
| Vanity wings / multiple wings / shoes | All off | Separate eligibility choices |
| Server config protection | On | Host or offline server operator controls protection |

Standard counts eligible native rows with applicable grant phases; Full uses the first N physical native rows when finite. Mod finite limits count eligible rows receiving grants. Zero disables extra grants in that finite domain; unlimited does not create slots or bypass native eligibility. The separate armor-set pass uses native predicates, may qualify partial sets and does not deduplicate identical sets or rewards. Explicit armor exclusions and verified overlapping provider ownership still apply.

Right-click the Status Buff to toggle equipment statistics, or bind the print/toggle keys in Controls. The Buff waits for a free native slot, gives no gameplay bonuses and is independent of the functional master. Use native Local Settings for appearance and optional source hints; LMC can edit eligible scalars and display registered read-only statistics. Complex exclusions stay native.

### 🛠️ Stability & Compatibility

- **Appearance vs effects:** hiding a vanity item does not itself disable its extra effects. Native and third-party visual callbacks retain their own semantics; some mix visual and functional behavior. EVS does not move equipment, replace native inventory, or reconstruct arbitrary custom slot drawing.
- **Standard vs Full:** Standard uses scoped supported native hooks and fails closed for unavailable selective effects. Full uses direct native calls for complete requested phases where supported, without EVS-specific compatibility admission; selective requests still need verified hooks. It is not a promise of numerical parity with every Antisocial setup.
- **Use at your own risk:** extra Mod equipment callbacks (including GlobalItem callbacks on native items) and Full Functionality Mode default off. They can alter balance or conflict with third-party mechanics. Native callbacks determine outcomes; unsupported selective effects are not silently granted.
- **Coexistence:** verified overlapping Antisocial SocialArmor/SocialAccessories ownership is respected; ordinary gear and distinct slots are not intentionally re-granted. [Wing Slot Extra](https://steamcommunity.com/sharedfiles/filedetails/?id=2597324266) and [Shoe Slot](https://github.com/stormytuna/ShoeSlot) have been exercised in prior controlled coexistence scenarios, not a universal guarantee for all versions, equipment or custom slot systems. Native metadata controls wing/shoe identification.
- **Multiplayer:** install EVS on both clients and server. Native server authorization controls extra effects. When protection is off, active guests may request ordinary settings changes, but cannot change the protection itself. The cosmetic protocol sends bounded owner appearance preferences, not item data or custom stat grants. No remote dedicated-server admin authentication is provided.
- **Evidence:** tooltips and the 47 statistics distinguish configuration, observed grant/slot state, unavailable or externally owned paths and native set descriptions; they are not a universal measured attribute delta. See [product contract](docs/product_contract.md) and [A/B validation contract](docs/ats_parity_acceptance.md) for technical detail. No universal compatibility, numerical parity or zero-overhead claim.

<a id="simplified-chinese"></a>

## 🇨🇳 简体中文

**你的装备，由你掌控。**  
*超越外观，更多自由。*

### 💡 开发初衷

泰拉瑞亚的时装栏让角色充满个性，但有时我们希望更自由地控制外观及实际参与游戏机制的装备。受到 [Antisocial](https://steamcommunity.com/sharedfiles/filedetails/?id=2564872136) 双装备理念的启发，EVS 独立扩展原生系统，提供可配置的功能性时装及独立栏位外观控制，不替代普通装备。

外观与游戏机制有意解耦：可以仅使用时装可见性控制，也可在服务端策略下主动启用所需功能效果。

### ✨ 主要功能

- **双功能盔甲：** 独立启用额外直接防御/生命再生、单件特殊效果及第二次原生套装计算。普通装备保持原位，套装奖励由原生条件决定。
- **功能性时装饰品：** 符合条件的原版及受支持模组时装饰品栏可独立启用效果与词缀收益。翅膀、多翅膀和鞋靴权限分别设置；重复饰品可按原生规则叠加。
- **独立外观：** 原盔甲与时装各自拥有头、胸、腿独立可见性按钮，另支持原版饰品时装及受支持模组时装栏。保留角色及装备配置偏好；关闭可见性控制恢复原生外观。
- **灵活限额与排除：** 原版及模组饰品独立限额或无限模式，盔甲与饰品物品排除及原生精确输入。限额控制 EVS 额外生效栏位，不增加实际物品栏。
- **两种执行模式：** 标准模式（默认）采用经审查的选择性执行；可选完整功能模式采用 Antisocial 风格的原生执行。额外 ModItem/GlobalItem 回调及完整模式为独立风险选项。
- **统计与联动：** 47 项只读装备统计、独立可移动窗口、默认开启的原生状态 Buff、实际生效物品/套装提示及可选所属模组显示，可选 LMC 与 SBM 联动。
- **联机与本地化：** 本地外观偏好、经验证的所有者外观同步、服务端游戏机制策略、双语原生配置及默认关闭的有界诊断。双端安装，无额外前置依赖。

- **外观优先级：** 可见时装优先于原盔甲，两者都隐藏时显示基础外观，不改变防御或装备奖励。四类外观控制可批量或独立开关。

### 🎮 使用方式

EVS 默认不授予额外装备效果。仅需外观控制时，保持功能性时装关闭，点击原盔甲及受支持时装栏的原生风格按钮即可。偏好按角色及装备配置保存；不支持的路径保留原生行为。

需要功能性时装时，打开服务端设置，开启「启用功能性时装（总开关）」及所需效果子项。模组栏位、模组回调、翅膀及鞋靴各需独立权限。物品排除仅影响 EVS 额外效果，普通装备不受影响。

| 设置 | 默认值 | 含义 |
| --- | --- | --- |
| 原盔甲与时装可见性控制 | 全部开启 | 四类联动控制，仅外观，独立于时装功能化 |
| 功能性时装总开关 | 关闭 | 配合相应子项授予 EVS 额外效果 |
| 盔甲基础 / 特殊 / 套装效果 | 均关闭 | 直接防御与回血、单件效果、独立第二次原生套装计算 |
| 头 / 身 / 腿单件权限 | 开启 | 仅影响单件效果，套装计算独立 |
| 饰品效果 / 词缀收益 | 均关闭 | 独立启用原生生效阶段 |
| 额外模组回调 / 完整功能模式 | 均关闭 | 独立风险选项 |
| 原版无限 / 有限限额 | 开启 / 7 | 关闭无限后使用 0-7，步长 1 |
| 模组栏效果 / 无限 / 有限限额 | 关闭 / 开启 / 250 | 关闭无限后使用 0-250，步长 1；需模组栏权限 |
| 时装翅膀 / 多翅膀 / 鞋靴 | 均关闭 | 独立资格设置 |
| 服务端配置保护 | 开启 | 房主或离线服务器操作者控制保护 |

标准模式按具有适用生效阶段的合格原版栏位计数；完整模式的原版有限限额使用前 N 个物理栏位。模组有限限额按获得额外效果的合格栏位计数。有限域为 0 时不授予额外效果；无限模式不创建栏位、不绕过原生资格。独立套装计算依据原生条件，可认可部分套装，不去重相同套装或奖励。明确盔甲排除及已确认的重叠提供者归属仍然有效。

右键状态 Buff 切换装备统计，或在控制设置绑定输出/切换快捷键。状态 Buff 等待原生空闲栏位，不提供属性，独立于功能性时装总开关。在本地设置调整外观及所属模组提示；LMC 可编辑符合条件的标量并显示已注册只读统计，复杂排除列表仍使用原生设置。

### 🛠️ 稳定性与兼容性

- **外观与效果：** 隐藏时装本身不会关闭额外效果。原生与第三方视觉回调保留自身语义，有些回调混合外观及功能。EVS 不移动装备、不替换原生物品栏，也不重建任意自绘栏位。
- **标准与完整模式：** 标准模式依赖经审查的原生 Hook，无法安全分离的选择性效果不生效。完整模式在完整阶段请求受支持时直接调用原生方法，不受 EVS 特有兼容限制；选择性请求仍需验证的 Hook。不承诺与所有 Antisocial 配置数值等价。
- **后果自负：** 额外模组装备回调（含原版物品的 GlobalItem 回调）及完整功能模式默认关闭，可能改变平衡或与第三方机制冲突。效果由原生回调决定，不会悄悄授予不支持的选择性效果。
- **共存：** 尊重已验证的 Antisocial SocialArmor/SocialAccessories 重叠归属，不重复授予普通装备或同一已接管阶段。此前已测试与 [Wing Slot Extra](https://steamcommunity.com/sharedfiles/filedetails/?id=2597324266) 和 [Shoe Slot](https://github.com/stormytuna/ShoeSlot)，但不同版本、装备或自定义栏位的兼容性仍可能不同。翅膀/鞋靴依赖原生物品元数据识别。
- **联机：** 客户端及服务器均需安装 EVS。额外效果由原生服务端授权控制。关闭保护后，活跃访客可请求普通设置修改，但不能修改保护开关。外观协议仅同步有界的所有者外观偏好，不传输物品数据或自定义属性授予。不提供远程专用服务器管理员认证。
- **证据边界：** 提示及 47 项统计区分配置、观察到的生效/栏位状态、不可用或其他模组接管路径及原生套装描述，不代表普遍实测的属性变化量。技术细节见[产品契约](docs/product_contract.md)与[A/B 验收契约](docs/ats_parity_acceptance.md)。不保证兼容所有模组、数值等价或零性能开销。

<a id="screenshots"></a>

## 📸 Screenshots / 游戏截图

> These real in-game captures retain the original Icon v2 appearance. Current approved artwork uses Icon v3; historical screenshots are preserved without retouching. / 真实实机截图保留拍摄时的 Icon v2 外观，现行正式美术采用 Icon v3；历史截图保留原样，不进行修饰。

Real in-game captures from the accepted core with selected options enabled. Paired images illustrate the same feature, not necessarily identical settings or scenes. They do not establish quantitative before/after attribute changes. / 已验收核心在特定选项开启时的真实实机画面；双语组展示同类功能，不一定采用相同设置或场景，不代表定量属性前后对照。

### Functional vanity armor and effective set tooltip / 功能性时装盔甲与生效提示

| English | 简体中文 |
| --- | --- |
| <img src="docs/screenshots/screenshot_armor_effective_en.png" width="420" alt="Functional vanity armor and effective set tooltip"> | <img src="docs/screenshots/screenshot_armor_effective_zh.png" width="420" alt="功能性时装盔甲与生效提示"> |

### Native and supported Mod accessory visibility / 原版及受支持模组饰品栏可见性

| English | 简体中文 |
| --- | --- |
| <img src="docs/screenshots/screenshot_accessory_visibility_en.png" width="420" alt="Native and supported Mod accessory visibility"> | <img src="docs/screenshots/screenshot_accessory_visibility_zh.png" width="420" alt="原版及受支持模组饰品栏可见性"> |

### Native server-side functional vanity settings / 原生服务端功能性时装设置

| English | 简体中文 |
| --- | --- |
| <img src="docs/screenshots/screenshot_native_server_en.png" width="420" alt="Native server-side functional vanity settings"> | <img src="docs/screenshots/screenshot_native_server_zh.png" width="420" alt="原生服务端功能性时装设置"> |

### Equipment Status Buff and observed state / 装备状态 Buff 与观察状态

| English | 简体中文 |
| --- | --- |
| <img src="docs/screenshots/screenshot_status_buff_en.png" width="420" alt="Equipment Status Buff and observed state"> | <img src="docs/screenshots/screenshot_status_buff_zh.png" width="420" alt="装备状态 Buff 与观察状态"> |

## 📦 Installation / 安装

- 🎮 [Steam Workshop / 创意工坊](https://steamcommunity.com/sharedfiles/filedetails/?id=3854015368) - subscribe and enable on both sides / 双端订阅并启用。
- 📦 [GitHub Releases / 正式版本](https://github.com/AnakinHuang/EquipmentVanitySwitch/releases) - install a matching published `.tmod` in the Mods folder / 下载已发行的对应版本并放入 Mods 目录。
- 🛠️ Source / 源码：place `EquipmentVanitySwitch` under ModSources, keep native `tModLoader.targets`, then Workshop -> Develop Mods -> Build + Reload. / 将同名源码目录放入 ModSources，保留原生 targets 文件，构建并重载。
- Multiplayer / 联机：client and server must both install the matching version / 双端均需安装匹配版本。

## 📋 Changelog & documentation / 更新日志与文档

[CHANGELOG.md](CHANGELOG.md) / [Release notes / 发行说明](RELEASE_NOTES.md) / [Development Standard / 开发规范](docs/development_standard.md) / [Historical releases / 历史版本](docs/releases/README.md)

[Product contract / 产品契约](docs/product_contract.md) / [Native research / 原生研究](docs/native_research.md) / [Controlled acceptance / 验收契约](docs/acceptance_contract_vii.md) / [A/B validation / 对照验收](docs/ats_parity_acceptance.md) / [Development roadmap / 开发路线](docs/development_v4.md) / [Shared baseline / 共享基线](docs/shared_baseline.json) / [HUD & Statistics V1](docs/api_public_v1.md) / [Statistics V2 / 统计协议](docs/api_statistics_v2.md) / [Screenshot index / 截图索引](docs/screenshots/README.md)

## 🧩 Anakin's QoL Collection / 同系列模组

<div align="center">

<a href="https://steamcommunity.com/sharedfiles/filedetails/?id=3850056975"><img src="docs/assets/collection/background/background.png" width="720" alt="Anakin's QoL Collection artwork / 模组合集美术"></a>

**Your game. Your control. / 你的游戏，由你掌控。**

*Five independent quality-of-life mods. One consistent experience.*  
*五个独立的体验优化模组，一套统一的游玩体验。*

[🎮 View the collection / 查看合集](https://steamcommunity.com/sharedfiles/filedetails/?id=3850056975)

</div>

- <img src="docs/assets/movement_speed_limiter/icon_small.png" width="30" height="30" alt="MovementSpeedLimiter icon"> <picture><source media="(prefers-color-scheme: dark)" srcset="docs/assets/movement_speed_limiter/title_dark.svg"><source media="(prefers-color-scheme: light)" srcset="docs/assets/movement_speed_limiter/title_light.svg"><img src="docs/assets/movement_speed_limiter/title_light.svg" width="316" height="30" alt="Movement Speed Limiter 移动速度限制器"></picture> - [🎮 Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3849511589) / [💻 GitHub](https://github.com/AnakinHuang/MovementSpeedLimiter)
- <img src="docs/assets/live_mod_config/icon_small.png" width="30" height="30" alt="LiveModConfig icon"> <picture><source media="(prefers-color-scheme: dark)" srcset="docs/assets/live_mod_config/title_dark.svg"><source media="(prefers-color-scheme: light)" srcset="docs/assets/live_mod_config/title_light.svg"><img src="docs/assets/live_mod_config/title_light.svg" width="243" height="30" alt="Live Mod Config 模组实时配置器"></picture> - [🎮 Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3850561384) / [💻 GitHub](https://github.com/AnakinHuang/LiveModConfig)
- <img src="docs/assets/opacity_transparency_controller/icon_small.png" width="30" height="30" alt="OpacityTransparencyController icon"> <picture><source media="(prefers-color-scheme: dark)" srcset="docs/assets/opacity_transparency_controller/title_dark.svg"><source media="(prefers-color-scheme: light)" srcset="docs/assets/opacity_transparency_controller/title_light.svg"><img src="docs/assets/opacity_transparency_controller/title_light.svg" width="376" height="30" alt="Opacity &amp; Transparency Controller 透明度控制器"></picture> - [🎮 Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3850014669) / [💻 GitHub](https://github.com/AnakinHuang/OpacityTransparencyController)
- <img src="docs/assets/summon_buff_manager/icon_small.png" width="30" height="30" alt="SummonBuffManager icon"> <picture><source media="(prefers-color-scheme: dark)" srcset="docs/assets/summon_buff_manager/title_dark.svg"><source media="(prefers-color-scheme: light)" srcset="docs/assets/summon_buff_manager/title_light.svg"><img src="docs/assets/summon_buff_manager/title_light.svg" width="331" height="30" alt="Summon &amp; Buff Manager 召唤与Buff管理器"></picture> - [🎮 Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3854022157) / [💻 GitHub](https://github.com/AnakinHuang/SummonBuffManager)

All five mods are independently usable; integrations are optional. / 五个模组均可独立使用，联动为可选功能。

## 💬 Feedback & credits / 反馈与致谢

[GitHub Issues](https://github.com/AnakinHuang/EquipmentVanitySwitch/issues). Thanks to the tModLoader community and JavidPack's [Antisocial](https://steamcommunity.com/sharedfiles/filedetails/?id=2564872136) for the dual-equipment concept. EVS is independently implemented and does not copy or redistribute Antisocial source. Same-author series shared code retains MIT attribution. / 感谢 tModLoader 社区及 JavidPack 的 Antisocial 双装备理念；EVS 独立实现，未复制或再分发 Antisocial 源码。同作者系列共享代码保留 MIT 署名。See [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md) / 详见第三方声明。

## 📜 License / 开源协议

[MIT License](LICENSE) / [Third-party notices / 第三方声明](THIRD_PARTY_NOTICES.md).

---

<div align="center">

**Made for players who want more freedom in their Terraria equipment.**

献给每一位希望自由搭配泰拉瑞亚装备的玩家。

</div>
