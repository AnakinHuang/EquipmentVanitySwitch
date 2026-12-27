<div align="center">

# 🧩 Compatibility / 模组兼容

[Series guide / 系列指南](collection.md)

<a href="https://steamcommunity.com/sharedfiles/filedetails/?id=3850056975"><picture><source media="(prefers-reduced-motion: reduce)" srcset="assets/collection/background.png"><img src="assets/collection/background.gif" width="720" alt="Anakin's QoL Collection / Anakin的自制模组合集"></picture></a>

**Your game. Your control. / 你的游戏，由你掌控。**

[🎮 Collection / 创意工坊合集](https://steamcommunity.com/sharedfiles/filedetails/?id=3850056975) / [📖 Mod README / 模组介绍](../README.md) / [🎨 Artwork archive / 美术素材索引](assets/README.md)

[English](#english) / [简体中文](#chinese) / [HUD whitelist / HUD 兼容白名单](#hud-whitelist) / [🎨 Artwork / 美术设计](artwork.md)

</div>

<a id="english"></a>

## 🌐 English

### 🎮 Playing with other mods

I've tested the five QoL tools with [Fargo's Souls](https://steamcommunity.com/sharedfiles/filedetails/?id=2815540735), [Calamity](https://steamcommunity.com/sharedfiles/filedetails/?id=2824688072) and [Thorium](https://steamcommunity.com/sharedfiles/filedetails/?id=2909886416), and community players have tried them too. All six mods work independently. Project Zenith has its own test notes. The whitelist below covers changes to the Buff bar. It makes no guarantees about other features.

| Mod | What works together |
| --- | --- |
| [MSL](https://github.com/AnakinHuang/MovementSpeedLimiter) | Switch between five presets for movement, attack speed, mining and building. Use [LMC](https://steamcommunity.com/sharedfiles/filedetails/?id=3850561384) to fine-tune settings or [SBM](https://steamcommunity.com/sharedfiles/filedetails/?id=3854022157) to view stats. |
| [LMC](https://github.com/AnakinHuang/LiveModConfig) | Star a mod to pin its pages or star individual settings. Hide the list to give sliders more room. |
| [OTC](https://github.com/AnakinHuang/OpacityTransparencyController) | Fade a custom list of projectiles together. Pick them in tModLoader's Mod Configuration, then adjust the slider in [LMC](https://steamcommunity.com/sharedfiles/filedetails/?id=3850561384). |
| [SBM](https://github.com/AnakinHuang/SummonBuffManager) | Check timers in a group, right-click to manage individual buffs and choose which minions go first. SBM supports the Hide option in [Quality of Terraria](https://steamcommunity.com/sharedfiles/filedetails/?id=2797518634). If you install [FIFO Minions](https://github.com/tieeeeen1994/tModLoader-FIFO-Minions), it handles replacements when you use a summon staff. |
| [EVS](https://github.com/AnakinHuang/EquipmentVanitySwitch) | Show or hide armor and vanity gear separately, even with vanity bonuses off. Add up to four armor columns or wear a Super Armor Pocket. EVS skips bonuses it can tell [Antisocial](https://steamcommunity.com/sharedfiles/filedetails/?id=2564872136) already applies. |
| [PZ](https://github.com/AnakinHuang/ProjectZenith) | Optional endgame gear. Install on both sides. Calamity enables the rogue path. See [PZ compatibility](https://github.com/AnakinHuang/ProjectZenith/blob/main/docs/compatibility.md) for the separate test results. |

[LMC](https://steamcommunity.com/sharedfiles/filedetails/?id=3850561384) and [OTC](https://steamcommunity.com/sharedfiles/filedetails/?id=3850014669) are client-only. [MSL](https://steamcommunity.com/sharedfiles/filedetails/?id=3849511589), [SBM](https://steamcommunity.com/sharedfiles/filedetails/?id=3854022157), [EVS](https://steamcommunity.com/sharedfiles/filedetails/?id=3854015368) and [PZ](https://github.com/AnakinHuang/ProjectZenith) need matching versions on clients and server. Experimental settings retain their own warnings in the mod README.

### Reforging armor

In **Server Settings / Armor reforging**, allow accessory modifiers on helmets, chest pieces, leggings and matching vanity gear. The host can restrict rolls to vanilla modifiers, use legacy pricing or set the cost from 0% to 300%. Turning off new rolls keeps existing bonuses. Turning off modded modifiers pauses those bonuses until reenabled.

Armor Reforge takes priority in regular armor slots. Without it, EVS owns the base pool even alongside Project Zenith. Turning this option off in EVS keeps it off. Project Zenith adds optional class and Unbound rolls on functional armor only. Extra armor, vanity slots and Super Armor Pockets apply bonuses once when their individual stats are active. Cosmetic slots alone grant no stats.

### Reforging pets, carts, mounts and hooks

Use **Server Settings / Misc. equipment reforging**. Roll a modifier at the Goblin Tinkerer, then place the item in its own equipment slot. The default price scale is 100%. A hidden pet still occupies its slot. Functional vanity, the accessory slot limit and vanity prefixes do not control these five slots.

With Project Zenith installed, EVS handles the base price and pool. Project Zenith can add Unbound Accessory if unlocked. Turning the EVS switch off stops new rolls on those slots. Enabling Equipment Reforge gives it priority over both mods. Subscribing alone does not change the active rules.

### 🛠️ Specific integrations

- **[Project Zenith](https://steamcommunity.com/sharedfiles/filedetails/?id=3860534726)** - Change supported values with LMC. To use EVS invisibility settings while phased, opt in under Project Zenith local settings. If a status icon disappears, check the equipment group in SBM and any hide rules in Quality of Terraria.

- **Which preset is active?** Check the Status Buff. [MSL](https://steamcommunity.com/sharedfiles/filedetails/?id=3849511589) counts recyclers in your inventory, Void Vault (even when closed) and enabled accessory and vanity accessory slots on your current loadout. A spare in any of those slots brings you back to Default. Items inside [AccBag](https://steamcommunity.com/sharedfiles/filedetails/?id=3631557282), in other loadouts or on your cursor don't count.
- **Editing in [LMC](https://steamcommunity.com/sharedfiles/filedetails/?id=3850561384)** - Choose the preset to edit, then carry its recycler to try it. Resetting in LMC resets the visible controls for the selected preset. The native reset clears all five presets on that page.
- **[MSL](https://steamcommunity.com/sharedfiles/filedetails/?id=3849511589) and boots** - Use Sprint speed for running and Rocket boot boost time for jet bursts. If your boots switch to wing mode, use Wing duration. With wings equipped, leftover rocket time can extend your flight.
- **[MSL](https://steamcommunity.com/sharedfiles/filedetails/?id=3849511589) and combat** - Use Summon speed for casting and Whip speed for swings. Minions keep their own timing. Modded weapons that inherit throwing speed can use the throwing slider. Weapons with custom timers may ignore it.
- **[MSL](https://steamcommunity.com/sharedfiles/filedetails/?id=3849511589) and water** - Water settings apply while in ordinary water. Walking on the surface, honey, lava and Shimmer use different rules.

- [Quality of Terraria](https://steamcommunity.com/sharedfiles/filedetails/?id=2797518634): [SBM](https://steamcommunity.com/sharedfiles/filedetails/?id=3854022157) supports the Hide option and automatic switching between the regular and equipment Buff pages.
- [Wing Slot Extra](https://steamcommunity.com/sharedfiles/filedetails/?id=2597324266) and [Shoe Slot](https://github.com/stormytuna/ShoeSlot). Both work with [EVS](https://steamcommunity.com/sharedfiles/filedetails/?id=3854015368) visibility controls. With Wing Slot Extra 1.4.9, EVS may skip vanity accessory bonuses in Standard Mode. The combination of **Enable full functionality mode** and **Allow extra modded equipment effects** uses a different path. Read the warnings before changing either setting.
- **Super Armor Pocket icons** show the toggle state of the stored leggings. This includes the flying carpet on Auric Tesla Cuisses, the Catalyst upgrade and the movement toggle on [Zenith Greaves](https://github.com/AnakinHuang/ProjectZenith).
- **Vortex stealth** works in a complete set, including a Super Armor Pocket. If you bind the [Calamity](https://steamcommunity.com/sharedfiles/filedetails/?id=2824688072) armor set key and want to keep double-tapping, enable the double-tap option in Calamity instead of leaving it on Auto. Your own character can stay visible while stealthed.
- [Antisocial](https://steamcommunity.com/sharedfiles/filedetails/?id=2564872136): [EVS](https://steamcommunity.com/sharedfiles/filedetails/?id=3854015368) avoids double-applying bonuses it can verify Antisocial already handles.
- With [Multiple Armor Sets Framework](https://steamcommunity.com/sharedfiles/filedetails/?id=3721245166) 1.2.1, turn on both vanity set bonuses and extra modded equipment effects in [EVS](https://steamcommunity.com/sharedfiles/filedetails/?id=3854015368), even for vanilla sets. If [Antisocial](https://steamcommunity.com/sharedfiles/filedetails/?id=2564872136) 1.7 handles vanity armor, its own switch is enough. Armor bags keep their stacking rules.
- [Fargo's Souls](https://steamcommunity.com/sharedfiles/filedetails/?id=2815540735) adjusts accessory prefixes in Eternity Mode. Functional vanity slots use the same rules as equipment slots, including with [Calamity - Fargo's Souls DLC](https://steamcommunity.com/sharedfiles/filedetails/?id=3044249615). Enable both effects and prefixes to get both bonuses. The installed mods and world progress determine the values.
- **Reading a vanity slot** - Hover over the item. A green line lists the effects or prefix EVS processed. If only prefix benefits are enabled, an item without a prefix has no bonus. When the modded effect switch is off, the prefix can still count. Standard mode counts eligible rows. Full Functionality Mode checks the first N vanilla accessory slots, including empty ones. A slot check is not a measurement of the final stat change.
- Exodus Wings keep Empyrean Wrath active with a full Empyrean set in either armor or functional vanity slots. Hiding the wings is fine as long as their accessory effect is active.
- [EVS](https://steamcommunity.com/sharedfiles/filedetails/?id=3854015368) checks for an active Empyrean set in its own columns and Super Armor Pockets as well as [Armor Pockets](https://steamcommunity.com/sharedfiles/filedetails/?id=3241704749) 1.0, [AccBag](https://steamcommunity.com/sharedfiles/filedetails/?id=3631557282) 1.161 and [More Armor Slots](https://steamcommunity.com/sharedfiles/filedetails/?id=3691270845) 1.4. The mod providing each slot decides what it grants.
- [Catalyst](https://steamcommunity.com/sharedfiles/filedetails/?id=2838015851) 1.1.8 keeps the upgrade on each Auric Tesla+ piece. Use functional vanity, [EVS](https://steamcommunity.com/sharedfiles/filedetails/?id=3854015368) extra columns or Super Armor Pockets. All three pieces need the + for the upgraded set bonus. [Armor Pockets](https://steamcommunity.com/sharedfiles/filedetails/?id=3241704749) 1.0 can strip the upgrade when you put a piece in the original pocket.
  - Press Shift to see the Intergelactic bonus. You get one ring effect even with multiple sets.
  - Use [Catalyst](https://steamcommunity.com/sharedfiles/filedetails/?id=2838015851)'s **Toggle Intergelactic Setbonus Visibility** key to show or hide the asteroids around you and your minions. With the rogue helmet, stealth dims the ring to a minimum of 30% opacity.
  - **No asteroids around your character?** [Calamity & Catalyst Optimization Tweaks](https://steamcommunity.com/sharedfiles/filedetails/?id=3848570356) 1.0.3.1 removes the player rings, including those from Auric Tesla+. The key can still toggle the rocks around minions. Disable that mod to bring the player rings back.
- Extra armor columns and Super Armor Pockets work independently. In [AccBag](https://steamcommunity.com/sharedfiles/filedetails/?id=3631557282), enable accessory effects and check the active slot and duplicate limits. [EVS](https://steamcommunity.com/sharedfiles/filedetails/?id=3854015368) adds no pocket limit. Stored prefixes and item modes follow each armor mod's save and network support.
- [TerraPlayerBot](https://steamcommunity.com/sharedfiles/filedetails/?id=3817076614) 1.0.11 companions can wear pockets and use extra columns from the mod equipment panel. The panel integration targets this version.
- The pocket movement slider scales movement, jump and flight speed bonuses applied directly by each piece. It leaves prefixes, set bonuses, flight time and other slots alone. Effects a mod applies later in its own update can still change your speed.
- You can keep [More Armor Slots](https://steamcommunity.com/sharedfiles/filedetails/?id=3691270845) 1.4 enabled. [EVS](https://steamcommunity.com/sharedfiles/filedetails/?id=3854015368) leaves room for its column. See [credits](../THIRD_PARTY_NOTICES.md) for the original designs.
- Empty old bags and slots before removing their mods. [EVS](https://steamcommunity.com/sharedfiles/filedetails/?id=3854015368) syncs [Armor Pockets](https://steamcommunity.com/sharedfiles/filedetails/?id=3241704749) 1.0 contents, including pockets inside [AccBag](https://steamcommunity.com/sharedfiles/filedetails/?id=3631557282). It does not migrate equipment or sync the original [More Armor Slots](https://steamcommunity.com/sharedfiles/filedetails/?id=3691270845) inventory.
- The two [Calamity](https://steamcommunity.com/sharedfiles/filedetails/?id=2824688072) server options work independently of functional vanity. Glove stacking counts each type once, from Feral Claws through the Elemental Gauntlet. While [UnNerfs Calamity](https://steamcommunity.com/sharedfiles/filedetails/?id=2828997816) is loaded, use its glove setting. Removing the cross-class penalty leaves normal summon damage unchanged.
- [FIFO Minions](https://github.com/tieeeeen1994/tModLoader-FIFO-Minions): [SBM](https://steamcommunity.com/sharedfiles/filedetails/?id=3854022157) leaves staff replacement to it when installed.
- Right-click the [MSL](https://steamcommunity.com/sharedfiles/filedetails/?id=3849511589), [OTC](https://steamcommunity.com/sharedfiles/filedetails/?id=3850014669) or [EVS](https://steamcommunity.com/sharedfiles/filedetails/?id=3854015368) Status Buff to see stats in [SBM](https://steamcommunity.com/sharedfiles/filedetails/?id=3854022157). Right-click [LMC](https://steamcommunity.com/sharedfiles/filedetails/?id=3850561384)'s to open its editor.

<a id="chinese"></a>

## 🇨🇳 简体中文

### 🎮 和其他模组一起玩

我把五款实用工具分别和 [Fargo 魂灵](https://steamcommunity.com/sharedfiles/filedetails/?id=2815540735)、[Calamity（灾厄）](https://steamcommunity.com/sharedfiles/filedetails/?id=2824688072)、[Thorium（瑟银）](https://steamcommunity.com/sharedfiles/filedetails/?id=2909886416) 搭配测试过，社区玩家也帮忙实机体验了这些组合。六个模组都能单独使用，天顶计划的测试范围另列。下面的 [SBM](https://steamcommunity.com/sharedfiles/filedetails/?id=3854022157) HUD 白名单只涉及它自己的 Buff 栏，不代表名单中模组的所有功能或所有 AQoL 组合都经过适配。

| 模组 | 目前支持的内容 |
| --- | --- |
| [MSL 移动速度限制器](https://github.com/AnakinHuang/MovementSpeedLimiter) | 跑、跳、飞、攻速、挖掘和放置速度都能调，还能用回收器切换五套预设。可以用 [LMC](https://steamcommunity.com/sharedfiles/filedetails/?id=3850561384) 边玩边调，用 [SBM](https://steamcommunity.com/sharedfiles/filedetails/?id=3854022157) 查看统计。 |
| [LMC 模组实时配置器](https://github.com/AnakinHuang/LiveModConfig) | 点模组旁的星标置顶整组配置页，也可以只收藏单项设置。窗口小时可以收起模组列表。 |
| [OTC 透明度控制器](https://github.com/AnakinHuang/OpacityTransparencyController) | 在游戏自带的模组配置里把弹幕加入自定义列表，再用 [LMC](https://steamcommunity.com/sharedfiles/filedetails/?id=3850561384) 的滑块一起调淡。 |
| [SBM 召唤与Buff管理器](https://github.com/AnakinHuang/SummonBuffManager) | 选择先换掉哪只召唤物。悬停合集看倒计时，右键打开后可以单独管理 Buff。可以配合「[更好的体验](https://steamcommunity.com/sharedfiles/filedetails/?id=2797518634)」的隐藏选项使用。装了 [FIFO Minions](https://github.com/tieeeeen1994/tModLoader-FIFO-Minions) 后，用召唤杖时由它决定换掉哪只。 |
| [EVS 装备与时装切换器](https://github.com/AnakinHuang/EquipmentVanitySwitch) | 盔甲和时装各有显示开关，只改外观就不用开时装栏功能化。还可以加最多四列盔甲栏，或戴上超级盔甲袋。能确认由 [Antisocial](https://steamcommunity.com/sharedfiles/filedetails/?id=2564872136) 提供的加成，[EVS](https://steamcommunity.com/sharedfiles/filedetails/?id=3854015368) 会跳过。 |
| [PZ 天顶计划](https://github.com/AnakinHuang/ProjectZenith) | 可选的毕业装备与战斗内容，联机双方都要安装。装有灾厄时开放盗贼路线。实测范围见[天顶计划兼容说明](https://github.com/AnakinHuang/ProjectZenith/blob/main/docs/compatibility.md)。 |

[LMC](https://steamcommunity.com/sharedfiles/filedetails/?id=3850561384) 和 [OTC](https://steamcommunity.com/sharedfiles/filedetails/?id=3850014669) 只需自己安装，[MSL](https://steamcommunity.com/sharedfiles/filedetails/?id=3849511589)、[SBM](https://steamcommunity.com/sharedfiles/filedetails/?id=3854022157)、[EVS](https://steamcommunity.com/sharedfiles/filedetails/?id=3854015368) 和 [PZ](https://github.com/AnakinHuang/ProjectZenith) 联机时要和服务端装同一版本。实验性设置的说明见各模组介绍。

### 盔甲重铸

在 **服务端设置 / 盔甲重铸** 中，可以让头盔、胸甲、护腿和对应时装重铸饰品词缀。房主可限制为原版词缀、使用旧版计价，或将费用调为 0% 至 300%。关闭重铸后保留已有词缀和加成。关闭模组词缀后，对应加成暂停，重新开启即可恢复。

常规盔甲栏优先由 Armor Reforge 接管。未启用它时，即使同时启用天顶计划，基础重铸也由 EVS 管理。在 EVS 中关闭后，天顶计划不会接手。职业词缀和全解放盔甲词缀由天顶计划提供，仅限功能盔甲。额外盔甲栏、时装栏和超级盔甲袋在各自的单件属性生效时计入一次词缀加成。仅用于外观的栏位不提供属性。

### 宠物、矿车、坐骑与抓钩的重铸

在 **服务端设置 / 杂项重铸** 中调整。带着物品找哥布林工匠重铸，放入对应杂项栏即可获得词缀加成。费用倍率默认 100%。隐藏宠物时加成依然有效。时装栏功能化、饰品栏数量和时装饰品词缀开关均不影响这五栏。

与天顶计划同用时，EVS 负责基础计价和词缀池。解锁后，天顶计划可以加入全解放饰品词缀。关闭 EVS 的杂项重铸后，这五栏就不能再重铸。启用 Equipment Reforge 时由它优先接管。只订阅而未启用不会改变当前规则。

### 🛠️ 已有的适配

- **[天顶计划](https://steamcommunity.com/sharedfiles/filedetails/?id=3860534726)** - 可用 LMC 调整支持的数值。想让星璇虚化沿用 EVS 的隐身透明度，可在天顶计划的本地设置里开启联动。找不到套装状态图标时，先查看 SBM 的装备合集与 QoT 的隐藏规则。

- **怎么又回到默认预设了？** 先看状态 Buff，再检查背包、虚空袋和当前配装里可用的饰品栏、时装饰品栏。回收器只留一个，关着的虚空袋也算。放在 [AccBag](https://steamcommunity.com/sharedfiles/filedetails/?id=3631557282) 里、其他配装上或拿在鼠标上的都不算。
- **用 [LMC](https://steamcommunity.com/sharedfiles/filedetails/?id=3850561384) 调预设** - 先选要编辑的预设，带上对应的回收器就能试手感。LMC 恢复默认值时会重置可见选项，预设只重置正在编辑的那套。原生配置整页重置会把这一页的五套预设一起还原。
- **[MSL](https://steamcommunity.com/sharedfiles/filedetails/?id=3849511589) 和鞋子** - 跑起来有多快，调「跑鞋冲刺速度」。能喷多久，调「火箭靴喷射时间」。鞋子切到翅膀模式后，调「翅膀续航」。同时装备翅膀时，剩余喷射时间还能转成飞行时间。
- **[MSL](https://steamcommunity.com/sharedfiles/filedetails/?id=3849511589) 和攻速** - 想更快召出随从就调「召唤施放速度」，想加快挥鞭就调「鞭子攻击速度」。随从自己的攻击频率不变。继承投掷攻速的模组武器可以用「投掷攻击速度」，自行计时的武器可能不受影响。
- **[MSL](https://steamcommunity.com/sharedfiles/filedetails/?id=3849511589) 和水中移动** - 水中设置只在角色浸入普通水时生效。水面行走、蜂蜜、熔岩和微光不在这个范围内。

- [Quality of Terraria（更好的体验）](https://steamcommunity.com/sharedfiles/filedetails/?id=2797518634)：[SBM](https://steamcommunity.com/sharedfiles/filedetails/?id=3854022157) 支持它的隐藏选项，并可在常规页和装备页之间自动切换。
- [Wing Slot Extra（翅膀栏）](https://steamcommunity.com/sharedfiles/filedetails/?id=2597324266) 和 [Shoe Slot（鞋靴栏）](https://github.com/stormytuna/ShoeSlot) 均可配合 [EVS](https://steamcommunity.com/sharedfiles/filedetails/?id=3854015368) 控制外观。安装翅膀栏 1.4.9 时，EVS 标准模式下的时装饰品加成可能不生效。同时开启「启用完整功能模式」和「允许模组装备特殊效果」时不受这项检查限制。更改前请先看两项设置的风险提示。
- **超级盔甲袋图标**会显示袋内护腿的实际开关状态，包括古圣金源与金源+腿甲的飞毯，以及[天顶护胫](https://github.com/AnakinHuang/ProjectZenith)的移动开关。
- **星璇潜行**也能在超级盔甲袋里生效，三件要放在同一个袋里。已绑定[灾厄](https://steamcommunity.com/sharedfiles/filedetails/?id=2824688072)套装键，还想用双击？把灾厄的套装双击选项从自动改为开启。潜行时能看见自己，可能是因为设了隐身时的自身不透明度。
- [Antisocial](https://steamcommunity.com/sharedfiles/filedetails/?id=2564872136)：[EVS](https://steamcommunity.com/sharedfiles/filedetails/?id=3854015368) 会避开已确认由它处理的加成，不重复计算。
- 装了 [Multiple Armor Sets Framework](https://steamcommunity.com/sharedfiles/filedetails/?id=3721245166) 1.2.1 后，用 [EVS](https://steamcommunity.com/sharedfiles/filedetails/?id=3854015368) 管时装盔甲时，请同时开启「启用时装盔甲套装奖励」和「允许模组装备特殊效果」，原版套装也一样。交给 [Antisocial](https://steamcommunity.com/sharedfiles/filedetails/?id=2564872136) 1.7 时，只需打开它的「时装栏盔甲」。盔甲包仍按自己的设置叠加。
- [法狗魂灵](https://steamcommunity.com/sharedfiles/filedetails/?id=2815540735)的永恒模式会调整饰品词缀。时装栏和装备栏遵循同一套规则，搭配灾厄及[联动 DLC](https://steamcommunity.com/sharedfiles/filedetails/?id=3044249615) 也适用。需要两项加成时，请同时开启饰品效果与饰品词缀。具体数值随模组和世界进度变化。
- **怎么看时装栏提示** - 悬停看绿色提示里的效果和词缀。只开词缀加成时，没有词缀的物品不会获得加成。关掉模组装备特殊效果，词缀仍能单独生效。原版时装饰品上限设为 1 时，标准模式会找第一件符合条件的物品，完整功能模式只看第一格，留空也占一格。提示列出 EVS 处理的项目，最终数值还要看装备与其他模组的规则。
- [灾厄](https://steamcommunity.com/sharedfiles/filedetails/?id=2824688072)的皇天套装穿在盔甲栏或放在生效的时装栏里，配上逸界之翼就能常驻皇天之暴怒。翅膀可以隐藏，只要它的饰品效果生效就行。
- [EVS](https://steamcommunity.com/sharedfiles/filedetails/?id=3854015368) 的额外盔甲栏和超级盔甲袋里生效的皇天套装也能搭配逸界之翼。[Armor Pockets](https://steamcommunity.com/sharedfiles/filedetails/?id=3241704749) 1.0、[AccBag](https://steamcommunity.com/sharedfiles/filedetails/?id=3631557282) 1.161 和 [More Armor Slots](https://steamcommunity.com/sharedfiles/filedetails/?id=3691270845) 1.4 仍由各自的模组决定装备能否生效。
- [灾劫](https://steamcommunity.com/sharedfiles/filedetails/?id=2838015851) 1.1.8 的古圣金源+ 可以放在生效的时装栏、[EVS](https://steamcommunity.com/sharedfiles/filedetails/?id=3854015368) 额外盔甲栏或超级盔甲袋里。三件都带 + 才能激活强化套装奖励。请留意，旧模组 [Armor Pockets](https://steamcommunity.com/sharedfiles/filedetails/?id=3241704749) 1.0 的盔甲袋在装入时可能丢失强化。
  - 按 Shift 可以查看继承自异宇星凝套装的奖励。穿多套也只有一组星环。
  - 用[灾劫](https://steamcommunity.com/sharedfiles/filedetails/?id=2838015851)的「开关异宇星凝套装星环可见性」可以一起隐藏或显示自己和仆从身边的小行星。戴盗贼金源+头盔时，星环会随潜行值升高而变淡，最低保留 30% 不透明度。
  - **仆从身边有小行星，自己身边却没有？** [Calamity & Catalyst Optimization Tweaks](https://steamcommunity.com/sharedfiles/filedetails/?id=3848570356) 1.0.3.1 会移除人物星环，古圣金源+ 也受影响。快捷键仍能控制仆从身边的小行星。想恢复人物星环，停用这个模组即可。
- 两个功能都能单独用。[EVS](https://steamcommunity.com/sharedfiles/filedetails/?id=3854015368) 不限制盔甲袋数量。放进 [AccBag](https://steamcommunity.com/sharedfiles/filedetails/?id=3631557282) 时，请开启它的饰品效果，并检查生效栏位和重复饰品限制。装备词缀和模式能否保存、同步，也取决于装备所属模组。
- [TerraPlayerBot](https://steamcommunity.com/sharedfiles/filedetails/?id=3817076614) 1.0.11 的伙伴也能戴盔甲袋。在这个版本的模组装备面板里，还可以给伙伴穿上和取下额外盔甲。
- 袋内基础速度加成只调单件盔甲直接增加的移动、跳跃和飞行速度。词缀、套装奖励、飞行时间和其他栏位不受影响。有些模组会在装备生效后另算速度，这部分仍由原模组控制。
- 可以保留 [More Armor Slots](https://steamcommunity.com/sharedfiles/filedetails/?id=3691270845) 1.4。[EVS](https://steamcommunity.com/sharedfiles/filedetails/?id=3854015368) 会给它的盔甲栏留出一列。原作和作者见[致谢](../THIRD_PARTY_NOTICES.md)。
- 打算停用旧模组时，先把原来袋子和栏位里的装备取出来。[EVS](https://steamcommunity.com/sharedfiles/filedetails/?id=3854015368) 会同步 [Armor Pockets](https://steamcommunity.com/sharedfiles/filedetails/?id=3241704749) 1.0 的内容，包括 [AccBag](https://steamcommunity.com/sharedfiles/filedetails/?id=3631557282) 里的袋子。旧装备不会自动转移，原版 [More Armor Slots](https://steamcommunity.com/sharedfiles/filedetails/?id=3691270845) 的存档和同步仍由它自己负责。
- 服务端的两项[灾厄](https://steamcommunity.com/sharedfiles/filedetails/?id=2824688072)设置都可以单独用，不需要开启时装栏功能化。同款手套的攻速加成只算一次。启用了 [UnNerfs Calamity](https://steamcommunity.com/sharedfiles/filedetails/?id=2828997816)，请在那边设置手套叠加。取消跨职业惩罚不会提高原本的召唤伤害。
- [FIFO Minions](https://github.com/tieeeeen1994/tModLoader-FIFO-Minions)：安装后，用召唤杖时由它代替 [SBM](https://steamcommunity.com/sharedfiles/filedetails/?id=3854022157) 决定先移除哪只召唤物。
- 装了 [SBM](https://steamcommunity.com/sharedfiles/filedetails/?id=3854022157)，右键 [MSL](https://steamcommunity.com/sharedfiles/filedetails/?id=3849511589)、[OTC](https://steamcommunity.com/sharedfiles/filedetails/?id=3850014669) 或 [EVS](https://steamcommunity.com/sharedfiles/filedetails/?id=3854015368) 的状态 Buff 可以查看统计，右键 [LMC](https://steamcommunity.com/sharedfiles/filedetails/?id=3850561384) 的状态 Buff 仍会打开实时配置。

<a id="hud-whitelist"></a>

## 🛡️ SBM HUD whitelist / HUD 兼容白名单

SBM's HUD whitelist currently has **118 entries**. SBM uses it to decide when it can use its grouped Buff bar layout. The list only covers SBM's HUD handling; it doesn't mean every feature of the listed mods works with every AQoL mod. None of the listed mods are required. Safe mode never switches to SBM's layout automatically. In Default mode, automatic switching is allowed only when the whitelist is on and every relevant HUD change SBM detects comes from a listed mod. You can try other mods manually in Experimental mode.

SBM 的 HUD 白名单现有 **118 项**，用于判断什么时候可以使用自己的 Buff 分组布局。它只涉及 SBM 自己的 HUD 兼容处理，不代表名单中模组的所有功能都与 AQoL 全系列适配。名单里的模组都不是前置，按需安装即可。安全模式不会自动切换到 SBM 的布局。默认模式只有在开启白名单、且 SBM 检测到的相关 HUD 改动都来自名单内的模组时，才会自动切换。实验性模式可以手动尝试其他模组。

I've checked all ten of these Workshop items myself, and community players have tested them in game too: [Fargo's Souls Mod](https://steamcommunity.com/sharedfiles/filedetails/?id=2815540735), [Fargo's Music Mod](https://steamcommunity.com/sharedfiles/filedetails/?id=2782337219), [Fargo's Soul Mod Extras](https://steamcommunity.com/sharedfiles/filedetails/?id=2906451681), [Fargo's Enemy Modifiers](https://steamcommunity.com/sharedfiles/filedetails/?id=2567580488), [Calamity - Fargo's Souls DLC](https://steamcommunity.com/sharedfiles/filedetails/?id=3044249615), [Thorium Mod](https://steamcommunity.com/sharedfiles/filedetails/?id=2909886416), [the Thorium & More Add-ons translation patch](https://steamcommunity.com/sharedfiles/filedetails/?id=3055383223), [Spirit Classic](https://steamcommunity.com/sharedfiles/filedetails/?id=2982372319), [Spirit Reforged](https://steamcommunity.com/sharedfiles/filedetails/?id=3449158983) and [Spirit Music Mod](https://steamcommunity.com/sharedfiles/filedetails/?id=3449149200). Fargo's Souls and Thorium were already listed. The other eight brought the count to 93.

这十项我都亲自核对过，也有社区玩家帮忙实机测试：[Fargo 魂灵](https://steamcommunity.com/sharedfiles/filedetails/?id=2815540735)、[Fargo's Music Mod](https://steamcommunity.com/sharedfiles/filedetails/?id=2782337219)、[Fargo's Soul Mod Extras](https://steamcommunity.com/sharedfiles/filedetails/?id=2906451681)、[Fargo's Enemy Modifiers](https://steamcommunity.com/sharedfiles/filedetails/?id=2567580488)、[Calamity - Fargo's Souls DLC](https://steamcommunity.com/sharedfiles/filedetails/?id=3044249615)、[Thorium Mod](https://steamcommunity.com/sharedfiles/filedetails/?id=2909886416)、[瑟银&更多附属汉化补丁(繁体暂时停更)](https://steamcommunity.com/sharedfiles/filedetails/?id=3055383223)、[Spirit Classic](https://steamcommunity.com/sharedfiles/filedetails/?id=2982372319)、[Spirit Reforged](https://steamcommunity.com/sharedfiles/filedetails/?id=3449158983) 和 [Spirit Music Mod](https://steamcommunity.com/sharedfiles/filedetails/?id=3449149200)。Fargo's Souls 和 Thorium 原本就在名单里，另外八项加入后，白名单从 85 项增至 93 项。

[Project Zenith](https://steamcommunity.com/sharedfiles/filedetails/?id=3860534726) is on page 10. SBM recognizes the Workshop ID and the exact local mod name `ProjectZenith`. The five armor indicators follow your armor grouping settings. The whitelist controls HUD compatibility separately.

[天顶计划](https://steamcommunity.com/sharedfiles/filedetails/?id=3860534726) 现位于第 10 页。SBM 可按工坊 ID 或本地模组内部名 `ProjectZenith` 识别。天顶套的五个状态图标按盔甲分组设置显示。白名单开关单独决定 HUD 兼容处理。

SBM 5.1.0 adds 24 entries including DAYBREAK, Luminance, Fargo's Best of Both Worlds and Hide Projectiles & Effects. The [review record](https://github.com/AnakinHuang/SummonBuffManager/blob/main/docs/trusted_hud_catalog.md) lists all additions. In equipment settings, choose Separate to put three Thorium set effects in Armor and three accessories in Accessories. The Prime Staff indicator joins Summons. The King Slime medallion effect follows Accessories.

SBM 5.1.0 新增 24 项，包含 DAYBREAK、Luminance、Fargo's Best of Both Worlds 和 Hide Projectiles & Effects。完整增量见[核对记录](https://github.com/AnakinHuang/SummonBuffManager/blob/main/docs/trusted_hud_catalog.md)。装备分组选择分开时，瑟银三种套装状态归入盔甲组，三种饰品状态归入饰品组。机械骷髅王召唤状态跟随召唤组，史莱姆王勋章效果跟随饰品组。

Use `/sbmhud trusted [page]` in game to browse the list, 12 entries per page. / 游戏内输入 `/sbmhud trusted [页码]` 查看名单，每页 12 项。

<details>
<summary>📋 All 118 entries / 展开完整白名单（118 项）</summary>

| # | Mod / 模组 | Workshop ID |
| ---: | --- | ---: |
| 1 | [Summoners' Association](https://steamcommunity.com/sharedfiles/filedetails/?id=2561619075) | 2561619075 |
| 2 | [Better Zoom](https://steamcommunity.com/sharedfiles/filedetails/?id=2562953970) | 2562953970 |
| 3 | [Advanced World Generation](https://steamcommunity.com/sharedfiles/filedetails/?id=2562968836) | 2562968836 |
| 4 | [Magic Storage](https://steamcommunity.com/sharedfiles/filedetails/?id=2563309347) | 2563309347 |
| 5 | [Cheat Sheet](https://steamcommunity.com/sharedfiles/filedetails/?id=2563784437) | 2563784437 |
| 6 | [Dialogue Panel Rework](https://steamcommunity.com/sharedfiles/filedetails/?id=2563815443) | 2563815443 |
| 7 | [The Stars Above](https://steamcommunity.com/sharedfiles/filedetails/?id=2563862309) | 2563862309 |
| 8 | [Cheat Extensions for Hero's/Cheat Sheet](https://steamcommunity.com/sharedfiles/filedetails/?id=2564381975) | 2564381975 |
| 9 | [HP Awareness](https://steamcommunity.com/sharedfiles/filedetails/?id=2564503881) | 2564503881 |
| 10 | [HERO's Mod](https://steamcommunity.com/sharedfiles/filedetails/?id=2564645933) | 2564645933 |
| 11 | [Antisocial](https://steamcommunity.com/sharedfiles/filedetails/?id=2564872136) | 2564872136 |
| 12 | [Auto Trash](https://steamcommunity.com/sharedfiles/filedetails/?id=2565540604) | 2565540604 |
| 13 | [Ore Excavator](https://steamcommunity.com/sharedfiles/filedetails/?id=2565639705) | 2565639705 |
| 14 | [Chat Source](https://steamcommunity.com/sharedfiles/filedetails/?id=2566083800) | 2566083800 |
| 15 | [Ultimate Potions Mod](https://steamcommunity.com/sharedfiles/filedetails/?id=2566387467) | 2566387467 |
| 16 | [Fargo's Enemy Modifiers](https://steamcommunity.com/sharedfiles/filedetails/?id=2567580488) | 2567580488 |
| 17 | [Better Friendly NPCs](https://steamcommunity.com/sharedfiles/filedetails/?id=2568214360) | 2568214360 |
| 18 | [Fargo's Mutant Mod](https://steamcommunity.com/sharedfiles/filedetails/?id=2570931073) | 2570931073 |
| 19 | [Wing Slot Extra](https://steamcommunity.com/sharedfiles/filedetails/?id=2597324266) | 2597324266 |
| 20 | [AlchemistNPC Lite](https://steamcommunity.com/sharedfiles/filedetails/?id=2599842771) | 2599842771 |
| 21 | [Armor Modifiers & Reforging](https://steamcommunity.com/sharedfiles/filedetails/?id=2603400287) | 2603400287 |
| 22 | [Example Mod](https://steamcommunity.com/sharedfiles/filedetails/?id=2615761271) | 2615761271 |
| 23 | [Recipe Browser](https://steamcommunity.com/sharedfiles/filedetails/?id=2619954303) | 2619954303 |
| 24 | [Boss Checklist](https://steamcommunity.com/sharedfiles/filedetails/?id=2669644269) | 2669644269 |
| 25 | [Lights And Shadows](https://steamcommunity.com/sharedfiles/filedetails/?id=2670628346) | 2670628346 |
| 26 | [Census - Town NPC Checklist](https://steamcommunity.com/sharedfiles/filedetails/?id=2687866031) | 2687866031 |
| 27 | [ArmamentDisplay](https://steamcommunity.com/sharedfiles/filedetails/?id=2763158325) | 2763158325 |
| 28 | [Fargo's Music Mod](https://steamcommunity.com/sharedfiles/filedetails/?id=2782337219) | 2782337219 |
| 29 | [Subworld Library](https://steamcommunity.com/sharedfiles/filedetails/?id=2785100219) | 2785100219 |
| 30 | [Structure Helper](https://steamcommunity.com/sharedfiles/filedetails/?id=2790924965) | 2790924965 |
| 31 | [Colored Damage Types](https://steamcommunity.com/sharedfiles/filedetails/?id=2793782057) | 2793782057 |
| 32 | [Gravitation Don't Flip the Screen](https://steamcommunity.com/sharedfiles/filedetails/?id=2793971101) | 2793971101 |
| 33 | [Quality of Terraria / 更好的体验](https://steamcommunity.com/sharedfiles/filedetails/?id=2797518634) | 2797518634 |
| 34 | [Fargo's Best of Both Worlds](https://steamcommunity.com/sharedfiles/filedetails/?id=2802867430) | 2802867430 |
| 35 | [Equipment Modifiers & Reforging](https://steamcommunity.com/sharedfiles/filedetails/?id=2805399398) | 2805399398 |
| 36 | [Player Swap](https://steamcommunity.com/sharedfiles/filedetails/?id=2806899404) | 2806899404 |
| 37 | [Shared World Map](https://steamcommunity.com/sharedfiles/filedetails/?id=2815010161) | 2815010161 |
| 38 | [Fargo's Souls Mod](https://steamcommunity.com/sharedfiles/filedetails/?id=2815540735) | 2815540735 |
| 39 | [Vanilla Calamity Mod Music](https://steamcommunity.com/sharedfiles/filedetails/?id=2816188633) | 2816188633 |
| 40 | [Boss Cursor](https://steamcommunity.com/sharedfiles/filedetails/?id=2816694149) | 2816694149 |
| 41 | [Better Blending](https://steamcommunity.com/sharedfiles/filedetails/?id=2816941454) | 2816941454 |
| 42 | [Atmospheric Torches](https://steamcommunity.com/sharedfiles/filedetails/?id=2817496179) | 2817496179 |
| 43 | [Pylons Prevent Evils](https://steamcommunity.com/sharedfiles/filedetails/?id=2820025575) | 2820025575 |
| 44 | [Fancy Lighting](https://steamcommunity.com/sharedfiles/filedetails/?id=2822950837) | 2822950837 |
| 45 | [Calamity Mod](https://steamcommunity.com/sharedfiles/filedetails/?id=2824688072) | 2824688072 |
| 46 | [Calamity Mod Music](https://steamcommunity.com/sharedfiles/filedetails/?id=2824688266) | 2824688266 |
| 47 | [灾厄Mod-汉化补丁](https://steamcommunity.com/sharedfiles/filedetails/?id=2825151264) | 2825151264 |
| 48 | [More Accessory Slots](https://steamcommunity.com/sharedfiles/filedetails/?id=2825583251) | 2825583251 |
| 49 | [DPSExtreme](https://steamcommunity.com/sharedfiles/filedetails/?id=2827999994) | 2827999994 |
| 50 | [UnNerfs Calamity](https://steamcommunity.com/sharedfiles/filedetails/?id=2828997816) | 2828997816 |
| 51 | [Aimbot](https://steamcommunity.com/sharedfiles/filedetails/?id=2831179995) | 2831179995 |
| 52 | [Wikithis](https://steamcommunity.com/sharedfiles/filedetails/?id=2832487441) | 2832487441 |
| 53 | [Exotic Life Fruits](https://steamcommunity.com/sharedfiles/filedetails/?id=2836321449) | 2836321449 |
| 54 | [Catalyst Mod](https://steamcommunity.com/sharedfiles/filedetails/?id=2838015851) | 2838015851 |
| 55 | [Basic Automated (Vein) Mining](https://steamcommunity.com/sharedfiles/filedetails/?id=2838188064) | 2838188064 |
| 56 | [WorldGen Previewer](https://steamcommunity.com/sharedfiles/filedetails/?id=2843258712) | 2843258712 |
| 57 | [Chinese Patch for Fargo's Mutant Mod & Fargo's Souls Mod](https://steamcommunity.com/sharedfiles/filedetails/?id=2847120725) | 2847120725 |
| 58 | [Snatcher from AlchemistNPC](https://steamcommunity.com/sharedfiles/filedetails/?id=2859362196) | 2859362196 |
| 59 | [Smarter Cursor](https://steamcommunity.com/sharedfiles/filedetails/?id=2877850919) | 2877850919 |
| 60 | [Faster UI](https://steamcommunity.com/sharedfiles/filedetails/?id=2890863160) | 2890863160 |
| 61 | [Fargo's Soul Mod Extras](https://steamcommunity.com/sharedfiles/filedetails/?id=2906451681) | 2906451681 |
| 62 | [absoluteAquarian Utilities](https://steamcommunity.com/sharedfiles/filedetails/?id=2908170107) | 2908170107 |
| 63 | [Thorium Mod](https://steamcommunity.com/sharedfiles/filedetails/?id=2909886416) | 2909886416 |
| 64 | [Shoe Slot](https://steamcommunity.com/sharedfiles/filedetails/?id=2917091521) | 2917091521 |
| 65 | [Pinyin Search Support for Recipe Browser](https://steamcommunity.com/sharedfiles/filedetails/?id=2938711389) | 2938711389 |
| 66 | [DragonLens](https://steamcommunity.com/sharedfiles/filedetails/?id=2939737748) | 2939737748 |
| 67 | [Spirit Classic](https://steamcommunity.com/sharedfiles/filedetails/?id=2982372319) | 2982372319 |
| 68 | [Extra Accessory Slot](https://steamcommunity.com/sharedfiles/filedetails/?id=2984386500) | 2984386500 |
| 69 | [In-game Translate](https://steamcommunity.com/sharedfiles/filedetails/?id=3001536716) | 3001536716 |
| 70 | [Concise Mods List](https://steamcommunity.com/sharedfiles/filedetails/?id=3001692619) | 3001692619 |
| 71 | [Disable Meteor Dropping](https://steamcommunity.com/sharedfiles/filedetails/?id=3009011436) | 3009011436 |
| 72 | [Bank Buttons](https://steamcommunity.com/sharedfiles/filedetails/?id=3010989007) | 3010989007 |
| 73 | [True Tooltips](https://steamcommunity.com/sharedfiles/filedetails/?id=3014421997) | 3014421997 |
| 74 | [Magic Builder](https://steamcommunity.com/sharedfiles/filedetails/?id=3024322683) | 3024322683 |
| 75 | [Magic Storage Pinyin Search](https://steamcommunity.com/sharedfiles/filedetails/?id=3025497808) | 3025497808 |
| 76 | [Block's Info Accessories](https://steamcommunity.com/sharedfiles/filedetails/?id=3026604494) | 3026604494 |
| 77 | [Zenith Armor](https://steamcommunity.com/sharedfiles/filedetails/?id=3036601662) | 3036601662 |
| 78 | [Calamity - Fargo's Souls DLC](https://steamcommunity.com/sharedfiles/filedetails/?id=3044249615) | 3044249615 |
| 79 | [Cursor Indicator](https://steamcommunity.com/sharedfiles/filedetails/?id=3045309304) | 3045309304 |
| 80 | [UltraSonic](https://steamcommunity.com/sharedfiles/filedetails/?id=3046264015) | 3046264015 |
| 81 | [瑟银&更多附属汉化补丁(繁体暂时停更)](https://steamcommunity.com/sharedfiles/filedetails/?id=3055383223) | 3055383223 |
| 82 | [High FPS Support](https://steamcommunity.com/sharedfiles/filedetails/?id=3119712528) | 3119712528 |
| 83 | [More Accessories CN](https://steamcommunity.com/sharedfiles/filedetails/?id=3128243548) | 3128243548 |
| 84 | [Generated Housing](https://steamcommunity.com/sharedfiles/filedetails/?id=3141716573) | 3141716573 |
| 85 | [InfraSonic](https://steamcommunity.com/sharedfiles/filedetails/?id=3148310222) | 3148310222 |
| 86 | [Ultimate Potions-汉化](https://steamcommunity.com/sharedfiles/filedetails/?id=3170319792) | 3170319792 |
| 87 | [Lurrae's Core Mod](https://steamcommunity.com/sharedfiles/filedetails/?id=3175563903) | 3175563903 |
| 88 | [Terratweaks](https://steamcommunity.com/sharedfiles/filedetails/?id=3175569149) | 3175569149 |
| 89 | [MooMoo's MegaMap](https://steamcommunity.com/sharedfiles/filedetails/?id=3213525145) | 3213525145 |
| 90 | [Luminance](https://steamcommunity.com/sharedfiles/filedetails/?id=3222493606) | 3222493606 |
| 91 | [Armor Pockets](https://steamcommunity.com/sharedfiles/filedetails/?id=3241704749) | 3241704749 |
| 92 | [Off Hand Slot](https://steamcommunity.com/sharedfiles/filedetails/?id=3293218222) | 3293218222 |
| 93 | [Mod Folder System](https://steamcommunity.com/sharedfiles/filedetails/?id=3299699015) | 3299699015 |
| 94 | [环境瓶](https://steamcommunity.com/sharedfiles/filedetails/?id=3349758108) | 3349758108 |
| 95 | [SilkyUI](https://steamcommunity.com/sharedfiles/filedetails/?id=3403460014) | 3403460014 |
| 96 | [BetterChatBox](https://steamcommunity.com/sharedfiles/filedetails/?id=3429640606) | 3429640606 |
| 97 | [Surge Protector 电涌保护器](https://steamcommunity.com/sharedfiles/filedetails/?id=3434540432) | 3434540432 |
| 98 | [Auto Reforge Plus](https://steamcommunity.com/sharedfiles/filedetails/?id=3443694510) | 3443694510 |
| 99 | [Spirit Music Mod](https://steamcommunity.com/sharedfiles/filedetails/?id=3449149200) | 3449149200 |
| 100 | [Spirit Reforged](https://steamcommunity.com/sharedfiles/filedetails/?id=3449158983) | 3449158983 |
| 101 | [WeaponOut Lite](https://steamcommunity.com/sharedfiles/filedetails/?id=3455924006) | 3455924006 |
| 102 | [DAYBREAK](https://steamcommunity.com/sharedfiles/filedetails/?id=3478363753) | 3478363753 |
| 103 | [WeaponOutLite-个人汉化](https://steamcommunity.com/sharedfiles/filedetails/?id=3488801006) | 3488801006 |
| 104 | [角色创建预设CharCreationPreset](https://steamcommunity.com/sharedfiles/filedetails/?id=3493069544) | 3493069544 |
| 105 | [ExoticFruits汉化](https://steamcommunity.com/sharedfiles/filedetails/?id=3542415511) | 3542415511 |
| 106 | [Liquid Slopes Patch](https://steamcommunity.com/sharedfiles/filedetails/?id=3567964103) | 3567964103 |
| 107 | [ACCBag饰品包](https://steamcommunity.com/sharedfiles/filedetails/?id=3631557282) | 3631557282 |
| 108 | [Magic Storage - Mod List Tweaks](https://steamcommunity.com/sharedfiles/filedetails/?id=3732711988) | 3732711988 |
| 109 | [Settings Overhaul](https://steamcommunity.com/sharedfiles/filedetails/?id=3751487992) | 3751487992 |
| 110 | [Magic Storage Enhanced](https://steamcommunity.com/sharedfiles/filedetails/?id=3767720306) | 3767720306 |
| 111 | [tOptimization](https://steamcommunity.com/sharedfiles/filedetails/?id=3785078221) | 3785078221 |
| 112 | [TerraPlayerBot](https://steamcommunity.com/sharedfiles/filedetails/?id=3817076614) | 3817076614 |
| 113 | [Movement Speed Limiter 移动速度限制器](https://steamcommunity.com/sharedfiles/filedetails/?id=3849511589) | 3849511589 |
| 114 | [Opacity & Transparency Controller](https://steamcommunity.com/sharedfiles/filedetails/?id=3850014669) | 3850014669 |
| 115 | [Live Mod Config 模组实时配置器](https://steamcommunity.com/sharedfiles/filedetails/?id=3850561384) | 3850561384 |
| 116 | [Equipment & Vanity Switch 装备与时装切换器](https://steamcommunity.com/sharedfiles/filedetails/?id=3854015368) | 3854015368 |
| 117 | [Hide Projectiles & Effects (Client-Side Lag Reducer)](https://steamcommunity.com/sharedfiles/filedetails/?id=3858586480) | 3858586480 |
| 118 | [Project Zenith 天顶计划](https://steamcommunity.com/sharedfiles/filedetails/?id=3860534726) | 3860534726 |

</details>

[Whitelist history and details / 白名单维护记录](https://github.com/AnakinHuang/SummonBuffManager/blob/main/docs/trusted_hud_catalog.md) / [SBM source / 名单源码](https://github.com/AnakinHuang/SummonBuffManager/blob/main/Common/Hud/NativeCompactPolicy.cs)
