<div align="center">

<img src="icon.png" width="80" height="80" alt="Equipment & Vanity Switch icon">

<h1 align="center"><picture><source media="(prefers-color-scheme: dark)" srcset="docs/assets/equipment_vanity_switch/title/dark.svg"><source media="(prefers-color-scheme: light)" srcset="docs/assets/equipment_vanity_switch/title/light.svg"><img src="docs/assets/equipment_vanity_switch/title/light.svg" width="698" alt="Equipment &amp; Vanity Switch 装备与时装切换器"></picture></h1>

<picture><source media="(prefers-color-scheme: dark)" srcset="docs/assets/equipment_vanity_switch/slogan/dark.svg"><source media="(prefers-color-scheme: light)" srcset="docs/assets/equipment_vanity_switch/slogan/light.svg"><img src="docs/assets/equipment_vanity_switch/slogan/light.svg" alt="Your gear. Your control."></picture>

**你的装备，由你掌控。**  
*More freedom, beyond appearance.*

![Source version](https://img.shields.io/badge/version-v5.2.0-F29AAE) ![tModLoader](https://img.shields.io/badge/tModLoader-1.4.4-blue) [![Code: MIT](https://img.shields.io/badge/Code-MIT-yellow.svg)](LICENSE)

<img src="icon_workshop.png" width="360" alt="Equipment & Vanity Switch artwork">

[🎮 Steam Workshop / 创意工坊](https://steamcommunity.com/sharedfiles/filedetails/?id=3854015368) / [📦 Releases / 正式版本](https://github.com/AnakinHuang/EquipmentVanitySwitch/releases) / [💬 Issues / 问题反馈](https://github.com/AnakinHuang/EquipmentVanitySwitch/issues) / [🧩 Collection / 合集](https://steamcommunity.com/sharedfiles/filedetails/?id=3850056975)

[English](#english) / [简体中文](#simplified-chinese) / [Screenshots / 游戏截图](#screenshots) / [🧩 Compatibility / 模组兼容](docs/compatibility.md) / [🎨 Artwork / 美术设计](docs/artwork.md)

</div>

<a id="english"></a>

## 🌐 English

### 💡 Why I made this mod

Sometimes I want to see my helmet. Sometimes I want to see my hair. Either way, I'd rather leave my vanity hat in its slot. EVS gives the armor and vanity rows their own visibility buttons.

On a fresh install, armor and accessories in vanity slots grant bonuses right away. You also get one extra armor column. The server controls these effects.

### ✨ Features

- **Armor visibility** - Show or hide your helmet, chest piece and leggings independently. Defense and set bonuses stay the same.
- **Vanity visibility** - Hide a vanity hat to reveal your helmet, or hide both to see your hair. Toggle vanity accessories in vanilla and supported modded slots. The character list shows each character's current outfit.
- **Vanity armor** - Choose whether to add defense and life regeneration, apply individual piece effects or check for a second set bonus. The game decides which sets qualify.
- **Extra armor columns** - Wear up to four more sets from your inventory screen. Left-click to equip or swap a piece. Right-click with an empty cursor to take it back. The rows line up with your armor slots. Hover over a piece to see the set bonus for that column.
- **Super Armor Pockets** - Prefer to use accessory slots? At a loom, combine a Gold or Platinum Chainmail with 12 Silk, 5 Fallen Stars and 2 Iron or Lead Bars. Right-click a pocket with armor to store it. Shift + right-click to unpack it. Anything that won't fit stays inside. Wear several pockets, with or without extra columns. Hover over a pocket to check its set bonus. A loose pocket in your inventory is just storage.
- **Vanity accessories** - Enable effects and prefix bonuses separately in vanilla and supported modded slots. Wings, multiple wings and footwear have separate switches. Duplicate effects can stack when the game allows it.
- **See yourself while invisible** - Keep track of your character after drinking an Invisibility Potion, activating Vortex stealth or standing still in Shroomite armor. Other players see you as usual.
- **Limits and exclusions** - Type separate limits for vanilla and modded vanity accessories or leave either unlimited. Exclude individual armor pieces or accessories. Limits only affect how many slots can grant extra bonuses. Your inventory stays the same size.
- **Two modes** - Full Functionality Mode follows the game's normal equipment update order, much like [Antisocial](https://steamcommunity.com/sharedfiles/filedetails/?id=2564872136). Turn it off for Standard mode and finer control over supported effects. Extra ModItem/GlobalItem callbacks have their own switch. Both switches start on.
- **Stats and integrations** - Hover over vanity gear to check effects, prefixes and set bonuses. If another pair of wings takes priority or a slot limit applies, the tooltip tells you. You can also show the source mod. View 47 stats in a movable window. The Status Buff is on by default. [LMC](https://steamcommunity.com/sharedfiles/filedetails/?id=3850561384) and [SBM](https://steamcommunity.com/sharedfiles/filedetails/?id=3854022157) are optional.
- **Multiplayer** - Clients and server need EVS. Your gear visibility choices sync to other players. Your invisibility settings stay local. The server controls bonuses. English and Simplified Chinese are supported. Diagnostic logging is optional and limited. No other mods required.
- **Reforge your gear** - Bring armor, vanity pieces, pets, light pets, minecarts, mounts and hooks to the Goblin Tinkerer. A Warding hook grants 4 defense in its own slot, even between grapples.

### 🎮 Getting started

**New to EVS?** Put a spare helmet or accessory in a vanity slot and hover over it to see what counts. Hide the vanity hat to reveal your helmet, or hide both to see your hair. Both pieces stay equipped.

**Just changing your outfit?** In **Server Settings**, turn off **Enable functional vanity slots**, **Enable Super Armor Pocket effects**, **Enable armor reforging** and **Enable misc. equipment reforging**, then set **Extra armor columns** to 0. Equipped modifiers keep working. Visibility buttons still work. EVS saves your choices for each character and loadout.

In **Local Settings**, try **Enable invisible character controls** with the default 65% opacity. Want just the outline? Leave the outline on, pick a color and set opacity to 0%. Turn off the character controls to restore your usual view without losing these settings.

**Upgrading?** EVS keeps existing server settings. A server with no saved settings file gets the new defaults. You can change just the switches you want or reset the entire server settings page. Exclusions affect only bonuses from EVS.

One extra column and Super Armor Pockets work independently of functional vanity. Each column and each equipped pocket checks its own set bonus. To keep just the set bonus, turn off individual stats and prefixes and base defense in that section.

| Setting | Default | Meaning |
| --- | --- | --- |
| Invisible character | On, 65% | 0-200% in 5% steps. Outline on, #F29AAE. Independent of the four equipment categories |
| Armor and vanity visibility controls | All on | Cosmetic only; four linked categories, independent of functional vanity |
| Functional vanity | On | Allows the selected bonuses from vanity armor and accessories |
| Armor base / special / set effects | All on | Defense and life regeneration, individual effects and a separate check for set bonuses |
| Head / body / leg piece permission | On | Piece effects only; set pass independent |
| Extra armor columns | 1 | Up to 4 shared across loadouts. Choose stats, defense and set bonuses separately |
| Super Armor Pocket effects | On | Choose individual stats and prefixes, base defense and set bonuses separately |
| Pocket base defense / movement bonuses | 50% / 100% | Adjusts individual pieces only. Prefixes and set bonuses keep their full value |
| Accessory effects / prefixes | Both on | Each can be turned off separately |
| Armor reforging | On, 100% | Roll accessory modifiers on armor and vanity pieces. Armor Reforge takes priority, then EVS, then Project Zenith. |
| Miscellaneous equipment reforging | On, 100% | Roll accessory modifiers on pets, light pets, minecarts, mounts and hooks. EVS manages these slots alongside Project Zenith. Equipment Reforge takes priority when enabled. |
| Extra Mod callbacks / Full Functionality Mode | Both on | Each carries its own compatibility risks |
| Native unlimited / finite limit | On / 7 | 0-7, step 1 when unlimited is off |
| Mod slot effects / unlimited / finite limit | On / on / 250 | When unlimited is off, choose 0-250 slots in steps of 1 |
| Vanity wings / multiple wings / shoes | On / off / on | Wing stacking requires a separate opt-in |
| [Calamity](https://steamcommunity.com/sharedfiles/filedetails/?id=2824688072) glove stacking / summon penalty removal | Both off | Each works independently of functional vanity |
| Server config protection | On | Host or offline server operator controls protection |

With a vanilla limit of 2, Standard counts the first two slots that qualify for extra effects. Full checks slots 1 and 2, even if one is empty. Modded limits count qualifying slots that grant effects. Set a limit to 0 to disable extra effects for that group. Unlimited still respects item rules and doesn't add slots. The game checks vanity armor separately and may recognize partial sets. Identical bonuses can stack. Armor exclusions and confirmed effects from other providers still apply.

Right-click the Status Buff for equipment stats or bind the print and toggle shortcuts in Controls. The buff waits for a free slot, gives no bonuses and works even when functional vanity is off. Use Local Settings to customize appearance and show item sources. With [LMC](https://steamcommunity.com/sharedfiles/filedetails/?id=3850561384) you can edit supported values and view read-only stats. Edit complex exclusions in the original menu.

### 🛠️ Stability & Compatibility

- **Using EVS and [OTC](https://github.com/AnakinHuang/OpacityTransparencyController) together** - EVS handles your character by default. To use OTC instead, leave its master switch on and select **Use OTC character settings** in OTC. Turn off the character controls in the mod you chose to restore your usual view. OTC handles the map either way.
- **Above 100%** - Partly transparent layers can become easier to see. A layer the game skips entirely can't be brought back.
- **Character outline** - The outline follows your character, armor and boots. Wings are on by default, held weapons are off. You can toggle each separately. Armor set effects stay out.
- **Appearance and effects** - Hiding gear leaves it equipped and keeps its bonuses active. Some items combine visual and gameplay effects in the same code. Some custom slots draw their own UI and may lack visibility controls.
- **Standard and Full** - If Standard can't safely apply an effect on its own, it skips it. Full can call the game directly for a complete group of effects where supported, without the extra checks used by Standard. Individual choices still require compatible hooks. Results can differ from [Antisocial](https://steamcommunity.com/sharedfiles/filedetails/?id=2564872136).
- **Use at your own risk** - Full Functionality Mode and extra mod callbacks start on. GlobalItem callbacks can also affect vanilla items. If an item grants duplicate bonuses or misbehaves, exclude it or try switching off the two options separately.
- **Other equipment mods** - EVS skips bonuses it can verify [Antisocial](https://steamcommunity.com/sharedfiles/filedetails/?id=2564872136) already handles through SocialArmor or SocialAccessories. It avoids applying the same equipment effects twice. Tests covered specific setups with [Wing Slot Extra](https://steamcommunity.com/sharedfiles/filedetails/?id=2597324266) and [Shoe Slot](https://github.com/stormytuna/ShoeSlot). Other versions, items and custom slots may behave differently. EVS uses the game's item data to identify wings and shoes.
- **[Multiple Armor Sets Framework](https://steamcommunity.com/sharedfiles/filedetails/?id=3721245166) 1.2.1** - If EVS handles vanity armor, enable both vanity set bonuses and extra modded equipment effects, even for vanilla sets. If [Antisocial](https://steamcommunity.com/sharedfiles/filedetails/?id=2564872136) 1.7 handles it, use its vanity armor switch.
- **[Calamity](https://steamcommunity.com/sharedfiles/filedetails/?id=2824688072)** - Wear Exodus Wings with an active Empyrean set to keep Empyrean Wrath up. Two optional server settings let different gloves stack melee speed and let minions keep their damage while you hold another class's weapon.
- **[Catalyst](https://steamcommunity.com/sharedfiles/filedetails/?id=2838015851) 1.1.8** - For the upgraded Auric Tesla+ set bonus, use three + pieces in the same set. Store them in an EVS Super Armor Pocket. The original [Armor Pockets](https://steamcommunity.com/sharedfiles/filedetails/?id=3241704749) 1.0 can lose the upgrade on insertion.
- **Switching mods** - Take your armor out of old bags and slots before disabling their mods. EVS keeps its own gear separately. See [compatibility](docs/compatibility.md#english) for [AccBag](https://steamcommunity.com/sharedfiles/filedetails/?id=3631557282) and [TerraPlayerBot](https://steamcommunity.com/sharedfiles/filedetails/?id=3817076614).
- **Multiplayer** - Install the same version on clients and server. The server decides which extra effects are allowed. With host protection off, connected guests can request ordinary settings changes but can't change protection itself. Appearance sync covers equipment visibility only. Items and stat bonuses stay out of those messages. EVS provides no remote admin login for dedicated servers.
- **Reading the stats** - Tooltips and the 47 stats show settings, observed slot activity, effects handled by other mods, unavailable data and the game's set descriptions. Exact stat gains, compatibility and performance depend on your setup. See the [product contract](docs/product_contract.md) and [A/B validation contract](docs/ats_parity_acceptance.md) for details.

<a id="simplified-chinese"></a>

## 🇨🇳 简体中文

**你的装备，由你掌控。**  
*超越外观，更多自由。*

### 💡 开发初衷

有时想露出头盔，有时又想看看发型。我只是不想每次都得把时装帽摘下来，再往背包里找个空位。于是给盔甲和时装各放了一组显示开关。

新装 EVS，把备用盔甲和饰品放进时装栏就能获得加成，还会多出一列盔甲栏。联机时由服务端决定哪些效果生效。

### ✨ 主要功能

- **盔甲显示开关** - 头、胸、腿可以分别隐藏，防御和套装奖励照常生效。
- **时装显示开关** - 隐藏帽子就能看到头盔，两件都隐藏就能看到发型。原版时装饰品栏和部分模组栏位也有按钮。每个角色的三套装备配置分别保存，选角色时就能看到当前穿搭。
- **时装栏里的盔甲** - 可以分别开启防御和生命再生、单件特殊效果、第二套套装奖励。能否凑出套装由游戏判定。
- **额外盔甲栏** - 打开背包，最多还能穿 4 套盔甲。每列从上往下是头盔、胸甲和护腿，左键穿上或替换，空手右键取下。默认和原版盔甲栏对齐，鼠标移上去就能看到这一列的套装奖励。
- **超级盔甲袋** - 想用饰品栏穿盔甲也行。在织布机旁，用金链甲或铂金链甲、12 个丝绸、5 颗坠落之星和 2 个铁锭或铅锭做一个。拿着盔甲右键装进去，Shift + 右键取出，背包放不下的会留在袋里。可以同时戴多个，也能和额外盔甲栏一起用。鼠标移到袋子上能看到套装奖励。只放在背包里就用来收纳。
- **时装栏里的饰品** - 原版和受支持的模组栏位都能分别开启饰品效果和词缀加成。翅膀、多翅膀、鞋靴各有开关。游戏允许时，重复饰品的效果可以叠加。
- **隐身时也能看见自己** - 喝了隐身药水、开启星璇套潜行，或穿蘑菇套站着不动时，自己也能看清角色。其他玩家看到的效果不变。
- **上限和排除名单** - 原版和模组时装饰品栏可以分别输入上限，也能选不限数量。盔甲和饰品可以按物品排除。上限只管有多少栏位能额外生效，物品栏大小不变。
- **两种模式** - 默认的完整功能模式沿用游戏的装备更新顺序，做法接近 [Antisocial](https://steamcommunity.com/sharedfiles/filedetails/?id=2564872136)。关闭后回到标准模式，可以细调支持的效果。额外 ModItem/GlobalItem 回调有独立开关，两项默认都开。
- **统计与联动** - 悬停查看时装饰品的效果、词缀和盔甲的套装奖励。已有翅膀生效或栏位已满时，提示会告诉你原因。也可以显示来源模组。独立窗口能移动，提供 47 项统计。状态 Buff 默认开启，支持 [LMC](https://steamcommunity.com/sharedfiles/filedetails/?id=3850561384) 和 [SBM](https://steamcommunity.com/sharedfiles/filedetails/?id=3854022157) 联动。
- **联机** - 服务端和客户端都要装 EVS。装备显示偏好会同步给其他玩家。隐身人物设置只影响自己的画面，额外效果由服务端控制。支持中英双语，诊断日志默认关闭，记录量有上限。无需其他前置模组。
- **带上装备去找哥布林** - 盔甲、时装、宠物、光照宠物、矿车、坐骑和抓钩都能重铸饰品词缀。把护佑抓钩放进抓钩栏，即使没有甩出钩爪，也能获得 4 点防御。

### 🎮 使用方式

**第一次用？** 把备用头盔或饰品放进时装栏，悬停就能看到哪些加成已计入。隐藏时装帽就能露出头盔，两件都隐藏就能看到发型，装备不用摘。

**只想换造型？** 在「服务端设置」里关闭「启用时装栏功能化」「启用超级盔甲袋效果」「开启盔甲重铸」和「开启杂项重铸」，把「额外盔甲栏数量」调到 0。已有词缀仍然生效。显示按钮照常可用，每个角色的外观选择按配装分别保存。

在「本地设置」里找到「启用隐身人物控制」，先试试默认的 65%。想只留一圈轮廓？保持描边开启，选好颜色，再把人物不透明度调到 0%。关掉人物控制就能恢复原来的显示，调好的数值和颜色都会保留。

**从旧版升级？** 已保存的服务端设置会保留，没有配置文件时使用新默认值。可以只调整需要的选项，也可以恢复整页默认值。排除名单只影响 EVS 额外提供的效果。

额外盔甲栏默认开放一列，和超级盔甲袋一样，不依赖时装栏功能化。每列、每个戴在身上的袋子各算一套。只想要套装奖励，就在对应分区关掉「启用单件属性和词缀」和「启用基础防御力」。

| 设置 | 默认值 | 含义 |
| --- | --- | --- |
| 隐身人物控制 | 开启，65% | 0-200%，步长 5%。描边默认开启，颜色 #F29AAE。与四类装备显示开关相互独立 |
| 盔甲和时装的显示按钮 | 全部开启 | 四类按钮只改外观，关闭时装栏功能化后也能用 |
| 时装栏功能化 | 开启 | 选择要生效的时装盔甲和饰品加成 |
| 盔甲基础 / 特殊 / 套装效果 | 均开启 | 防御和生命再生、单件效果、单独判定第二套套装奖励 |
| 头 / 身 / 腿单件权限 | 开启 | 仅影响单件效果，套装计算独立 |
| 额外盔甲栏 | 1 列 | 最多 4 列，三套装备配置共用。单件效果、基础防御和套装奖励可以分开设置 |
| 超级盔甲袋效果 | 开启 | 单件属性和词缀、基础防御力、套装奖励可分开设置 |
| 袋内基础防御力 / 基础速度加成 | 50% / 100% | 只调整单件盔甲的加成，词缀和套装奖励保留原值 |
| 饰品效果 / 词缀收益 | 均开启 | 可以单独关闭任一项 |
| 盔甲重铸 | 开启，费用 100% | 盔甲和对应的时装都能重铸饰品词缀。依次由 Armor Reforge、EVS、天顶计划负责基础重铸。 |
| 杂项重铸 | 开启，费用 100% | 宠物、光照宠物、矿车、坐骑和抓钩可重铸饰品词缀。与天顶计划同用时由 EVS 管理基础重铸，启用 Equipment Reforge 时由它接管。 |
| 额外模组回调 / 完整功能模式 | 均开启 | 两项都可能影响兼容性 |
| 原版栏位不限数量 / 数量上限 | 开启 / 7 | 关闭不限数量后可设为 0-7，每次调 1 |
| 模组栏效果 / 不限数量 / 数量上限 | 开启 / 开启 / 250 | 关闭不限数量后可设为 0-250，每次调 1 |
| 时装翅膀 / 多翅膀 / 鞋靴 | 开启 / 关闭 / 开启 | 多翅膀叠加需要手动开启 |
| [灾厄](https://steamcommunity.com/sharedfiles/filedetails/?id=2824688072)手套攻速叠加 / 取消召唤跨职业伤害惩罚 | 均关闭 | 两项可单独开启，无需启用时装栏功能化 |
| 服务端配置保护 | 开启 | 由房主或在服务器离线时管理配置的人控制 |

假设原版饰品栏上限设为 2。标准模式会找前两个符合生效条件的栏位。完整模式只看第 1、2 格，哪怕其中一格是空的。模组栏位按实际额外生效的格数算。某类上限设为 0，这一类就不再提供额外效果。不限数量也不会增加栏位或绕过物品限制。游戏会单独判定时装栏的套装奖励，部分套装不必穿齐就能生效，相同奖励可能叠加。盔甲排除名单和其他模组已确认接管的效果仍然有效。

右键状态 Buff 查看装备统计，也可以在控制设置里绑定输出和切换快捷键。状态 Buff 有空位时才显示，不加属性，关掉功能性时装也能用。本地设置可以调整外观和物品来源提示。[LMC](https://steamcommunity.com/sharedfiles/filedetails/?id=3850561384) 支持实时修改部分设置、查看只读统计。复杂的排除名单仍要在原配置页里改。

### 🛠️ 稳定性与兼容性

- **同时使用 EVS 和 [OTC](https://github.com/AnakinHuang/OpacityTransparencyController)** - 人物默认用 EVS 的设置。想改用 OTC，就打开 OTC 总开关，勾选「优先使用 OTC 的人物设置」。想恢复原来的显示，关掉所选模组的「启用隐身人物控制」即可。地图头像始终由 OTC 管。
- **超过 100%** - 可以让半透明的部分更清楚。游戏完全没画出来的部分无法补回。
- **人物描边** - 隐身时会勾勒人物、盔甲和鞋子的轮廓，套装特效不描边。翅膀和手持武器可以分别开关，默认只勾选翅膀。
- **外观和效果** - 隐藏装备后，物品还在原来的栏位，加成也会保留。有些物品把外观和属性写在同一段逻辑里。部分模组自己绘制的栏位可能没有外观按钮。
- **标准模式和完整模式** - 标准模式会跳过无法安全分开处理的效果。完整模式在支持时可以直接调用游戏方法，一次应用整组效果，略过标准模式的部分额外检查。只开其中几项仍需兼容的钩子。实际数值可能和 [Antisocial](https://steamcommunity.com/sharedfiles/filedetails/?id=2564872136) 不同。
- **风险提示** - 完整功能模式和额外模组回调默认都开。GlobalItem 回调也可能影响原版物品。遇到重复加成或效果异常，可以先把该物品加入排除名单，或分别关闭两项开关排查。
- **与其他装备模组一起用** - 能确认已由 [Antisocial](https://steamcommunity.com/sharedfiles/filedetails/?id=2564872136) 的 SocialArmor 或 SocialAccessories 处理的效果，EVS 会跳过，避免重复生效。已经在特定配置下测试过 [Wing Slot Extra](https://steamcommunity.com/sharedfiles/filedetails/?id=2597324266) 和 [Shoe Slot](https://github.com/stormytuna/ShoeSlot)。版本、物品或自定义栏位不同时，结果可能有差异。翅膀和鞋靴根据游戏里的物品数据识别。
- **[Multiple Armor Sets Framework](https://steamcommunity.com/sharedfiles/filedetails/?id=3721245166) 1.2.1** - 用 EVS 管时装盔甲时，请同时开启「启用时装盔甲套装奖励」和「允许模组装备特殊效果」，原版套装也一样。用 [Antisocial](https://steamcommunity.com/sharedfiles/filedetails/?id=2564872136) 1.7 接管时，打开它的「时装栏盔甲」即可。
- **[灾厄](https://steamcommunity.com/sharedfiles/filedetails/?id=2824688072)模组** - 皇天套装生效时，搭配逸界之翼也能常驻皇天之暴怒。服务端还可以单独开启手套攻速叠加，或取消召唤跨职业伤害惩罚。
- **[灾劫](https://steamcommunity.com/sharedfiles/filedetails/?id=2838015851) 1.1.8** - 古圣金源+ 要在同一套里凑齐三件带 + 的盔甲，才能激活强化套装奖励。想把它收进袋里，请用 EVS 的超级盔甲袋。旧版 [Armor Pockets](https://steamcommunity.com/sharedfiles/filedetails/?id=3241704749) 1.0 在装入时可能丢失强化。
- **换模组前** - 先把旧袋子和旧栏位里的装备取出来，再停用原模组。EVS 的盔甲栏和盔甲袋单独存放装备。[AccBag](https://steamcommunity.com/sharedfiles/filedetails/?id=3631557282) 和 [TerraPlayerBot](https://steamcommunity.com/sharedfiles/filedetails/?id=3817076614) 的用法见[模组兼容](docs/compatibility.md#chinese)。
- **联机** - 服务端和所有玩家都要装相同版本，额外效果由服务端决定。关闭房主保护后，其他在线玩家可以申请修改普通设置，但不能改保护开关。外观同步只传装备显示偏好，不传物品或属性加成。EVS 不提供专用服务器的远程管理员登录功能。
- **怎么看统计** - 提示和 47 项统计会显示设置、实际生效的栏位、其他模组接管的效果、暂时读不到的数据和游戏里的套装说明。具体加了多少属性、兼容性和性能都要看实际配置。技术细节见[产品契约](docs/product_contract.md)和[A/B 验收契约](docs/ats_parity_acceptance.md)。

<a id="screenshots"></a>

## 📸 Screenshots / 游戏截图

<div align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/screenshots/v5/update/dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="docs/screenshots/v5/update/light.svg">
    <img src="docs/screenshots/v5/update/light.svg" width="756" alt="HUGE UPDATE! / 重大更新！ v5.2.0">
  </picture>
</div>

Try the visibility buttons first. If the server allows extra gear, compare the armor columns with a full set worn in a single pocket.

先看盔甲和时装各自的显示开关。服务端开放额外装备后，可以按列穿上盔甲，也能把一整套装进超级盔甲袋。

[**All v5 screenshots / 完整图册**](docs/screenshots/README.md) / [Earlier versions / 历史截图](docs/screenshots/v4/README.md)

### Armor and vanity buttons / 盔甲与时装按钮

| English | 简体中文 |
| --- | --- |
| <img src="docs/screenshots/v5/screenshot_armor_visibility_en.png" width="420" alt="Armor and vanity buttons"> | <img src="docs/screenshots/v5/screenshot_armor_visibility_zh.png" width="420" alt="盔甲与时装按钮"> |

### Switch the visible headpiece / 切换头部外观

| English | 简体中文 |
| --- | --- |
| <img src="docs/screenshots/v5/screenshot_vanity_visibility_en.png" width="420" alt="Switch the visible headpiece"> | <img src="docs/screenshots/v5/screenshot_vanity_visibility_zh.png" width="420" alt="切换头部外观"> |

### Four extra armor columns / 四列额外盔甲栏

| English | 简体中文 |
| --- | --- |
| <img src="docs/screenshots/v5/screenshot_extra_armor_slots_en.png" width="420" alt="Four extra armor columns"> | <img src="docs/screenshots/v5/screenshot_extra_armor_slots_zh.png" width="420" alt="四列额外盔甲栏"> |

### Super Armor Pocket / 超级盔甲袋

| English | 简体中文 |
| --- | --- |
| <img src="docs/screenshots/v5/screenshot_super_armor_pocket_en.png" width="420" alt="Super Armor Pocket"> | <img src="docs/screenshots/v5/screenshot_super_armor_pocket_zh.png" width="420" alt="超级盔甲袋"> |

### Modded vanity slots / 模组时装饰品栏

| English | 简体中文 |
| --- | --- |
| <img src="docs/screenshots/v5/screenshot_modded_vanity_en.png" width="420" alt="Modded vanity slots"> | <img src="docs/screenshots/v5/screenshot_modded_vanity_zh.png" width="420" alt="模组时装饰品栏"> |

## 📦 Installation / 安装

- 🎮 [Steam Workshop / 创意工坊](https://steamcommunity.com/sharedfiles/filedetails/?id=3854015368) - Subscribe, then enable the mod in tModLoader. / 订阅后，在 tModLoader 中启用模组。
- 📦 [GitHub Releases / 正式版本](https://github.com/AnakinHuang/EquipmentVanitySwitch/releases) - Download the matching `.tmod` file and put it in your Mods folder. / 下载对应版本的 `.tmod` 文件，放入 Mods 文件夹。
- 🛠️ Source / 源码 - Put the source in `ModSources/EquipmentVanitySwitch` and keep `tModLoader.targets`. In tModLoader, choose Workshop -> Develop Mods -> Build + Reload. / 将源码放入 `ModSources/EquipmentVanitySwitch`，保留 `tModLoader.targets`，然后在创意工坊的模组开发页面构建并重载。
- Multiplayer / 联机 - Install the same version on the server and every client. / 服务端和所有玩家都要安装相同版本。

## 📋 Changelog & documentation / 更新日志与文档

[CHANGELOG.md](CHANGELOG.md) / [Release notes / 发行说明](RELEASE_NOTES.md) / [Development Standard / 开发规范](docs/development_standard.md) / [Historical releases / 历史版本](docs/releases/README.md)

[Product contract / 产品契约](docs/product_contract.md) / [Native research / 原生研究](docs/native_research.md) / [Controlled acceptance / 验收契约](docs/acceptance_contract_vii.md) / [A/B validation / 对照验收](docs/ats_parity_acceptance.md) / [Development roadmap / 开发路线](docs/development_v4.md) / [Shared baseline / 共享基线](docs/shared_baseline.json) / [HUD & Statistics V1](docs/api_public_v1.md) / [Statistics V2 / 统计协议](docs/api_statistics_v2.md) / [Screenshot index / 截图索引](docs/screenshots/README.md)

## 🧩 Anakin's QoL Collection / 同系列模组

<div align="center">

<a href="https://steamcommunity.com/sharedfiles/filedetails/?id=3850056975"><picture><source media="(prefers-reduced-motion: reduce)" srcset="docs/assets/collection/background.png"><img src="docs/assets/collection/background.gif" width="720" alt="Anakin's QoL Collection artwork / 模组合集美术"></picture></a>

**Your game. Your control. / 你的游戏，由你掌控。**

*Five QoL tools and an optional set of endgame gear. Each mod works on its own.*<br>
*五款实用工具，一套可选的毕业装备。六个模组都能独立使用。*

[🎮 View the collection / 查看合集](https://steamcommunity.com/sharedfiles/filedetails/?id=3850056975)

[📚 Compare all six / 六款模组与安装要求](docs/collection.md)

</div>

<ul>
  <li>
    <img src="docs/assets/movement_speed_limiter/icon/small.png" width="30" height="30" alt="MovementSpeedLimiter icon">
    <picture>
      <source media="(prefers-color-scheme: dark)" srcset="docs/assets/movement_speed_limiter/title/dark.svg">
      <source media="(prefers-color-scheme: light)" srcset="docs/assets/movement_speed_limiter/title/light.svg">
      <img src="docs/assets/movement_speed_limiter/title/light.svg" width="316" alt="Movement Speed Limiter 移动速度限制器">
    </picture>
    - <a href="https://steamcommunity.com/sharedfiles/filedetails/?id=3849511589">🎮 Workshop</a> / <a href="https://github.com/AnakinHuang/MovementSpeedLimiter">💻 GitHub</a>
  </li>
  <li>
    <img src="docs/assets/live_mod_config/icon/small.png" width="30" height="30" alt="LiveModConfig icon">
    <picture>
      <source media="(prefers-color-scheme: dark)" srcset="docs/assets/live_mod_config/title/dark.svg">
      <source media="(prefers-color-scheme: light)" srcset="docs/assets/live_mod_config/title/light.svg">
      <img src="docs/assets/live_mod_config/title/light.svg" width="243" alt="Live Mod Config 模组实时配置器">
    </picture>
    - <a href="https://steamcommunity.com/sharedfiles/filedetails/?id=3850561384">🎮 Workshop</a> / <a href="https://github.com/AnakinHuang/LiveModConfig">💻 GitHub</a>
  </li>
  <li>
    <img src="docs/assets/opacity_transparency_controller/icon/small.png" width="30" height="30" alt="OpacityTransparencyController icon">
    <picture>
      <source media="(prefers-color-scheme: dark)" srcset="docs/assets/opacity_transparency_controller/title/dark.svg">
      <source media="(prefers-color-scheme: light)" srcset="docs/assets/opacity_transparency_controller/title/light.svg">
      <img src="docs/assets/opacity_transparency_controller/title/light.svg" width="376" alt="Opacity &amp; Transparency Controller 透明度控制器">
    </picture>
    - <a href="https://steamcommunity.com/sharedfiles/filedetails/?id=3850014669">🎮 Workshop</a> / <a href="https://github.com/AnakinHuang/OpacityTransparencyController">💻 GitHub</a>
  </li>
  <li>
    <img src="docs/assets/summon_buff_manager/icon/small.png" width="30" height="30" alt="SummonBuffManager icon">
    <picture>
      <source media="(prefers-color-scheme: dark)" srcset="docs/assets/summon_buff_manager/title/dark.svg">
      <source media="(prefers-color-scheme: light)" srcset="docs/assets/summon_buff_manager/title/light.svg">
      <img src="docs/assets/summon_buff_manager/title/light.svg" width="331" alt="Summon &amp; Buff Manager 召唤与Buff管理器">
    </picture>
    - <a href="https://steamcommunity.com/sharedfiles/filedetails/?id=3854022157">🎮 Workshop</a> / <a href="https://github.com/AnakinHuang/SummonBuffManager">💻 GitHub</a>
  </li>
  <li>
    <picture><source media="(prefers-reduced-motion: reduce)" srcset="docs/assets/project_zenith/icon/small.png"><img src="docs/assets/project_zenith/icon/small.gif" width="30" height="30" alt="Project Zenith icon"></picture>
    <picture>
      <source media="(prefers-color-scheme: dark)" srcset="docs/assets/project_zenith/title/dark.svg">
      <source media="(prefers-color-scheme: light)" srcset="docs/assets/project_zenith/title/light.svg">
      <img src="docs/assets/project_zenith/title/light.svg" width="182" alt="Project Zenith 天顶计划">
    </picture>
    - <a href="https://steamcommunity.com/sharedfiles/filedetails/?id=3860534726">🎮 Workshop</a> / <a href="https://github.com/AnakinHuang/ProjectZenith">💻 GitHub</a> / <a href="https://github.com/AnakinHuang/ProjectZenith/blob/main/docs/actions.md">🎬 Gameplay / 实录</a>
    <br>Optional endgame gear, combat abilities and reforging / 可选毕业装备、战斗能力与重铸
  </li>
</ul>

## 🌐 Translations & Patches / 汉化与补丁

<ul>
  <li>
    <img src="https://raw.githubusercontent.com/AnakinHuang/StarsAboveCNUltra/main/icon_small.png" width="30" height="30" alt="StarsAboveCNUltra icon">
    <picture><source media="(prefers-color-scheme: dark)" srcset="https://raw.githubusercontent.com/AnakinHuang/StarsAboveCNUltra/main/docs/assets/stars_above_cn_ultra/title/zh/dark.svg"><source media="(prefers-color-scheme: light)" srcset="https://raw.githubusercontent.com/AnakinHuang/StarsAboveCNUltra/main/docs/assets/stars_above_cn_ultra/title/zh/light.svg"><img src="https://raw.githubusercontent.com/AnakinHuang/StarsAboveCNUltra/main/docs/assets/stars_above_cn_ultra/title/zh/light.svg" width="186" alt="星海苍穹 &#183; 个人深度汉化"></picture>
    <picture><source media="(prefers-color-scheme: dark)" srcset="https://raw.githubusercontent.com/AnakinHuang/StarsAboveCNUltra/main/docs/assets/stars_above_cn_ultra/title/en/dark.svg"><source media="(prefers-color-scheme: light)" srcset="https://raw.githubusercontent.com/AnakinHuang/StarsAboveCNUltra/main/docs/assets/stars_above_cn_ultra/title/en/light.svg"><img src="https://raw.githubusercontent.com/AnakinHuang/StarsAboveCNUltra/main/docs/assets/stars_above_cn_ultra/title/en/light.svg" width="299" alt="The Stars Above &#183; Unofficial CN Ultra"></picture>
    <a href="https://steamcommunity.com/sharedfiles/filedetails/?id=3863511478">🎮&nbsp;Workshop</a>&nbsp;/&nbsp;<a href="https://github.com/AnakinHuang/StarsAboveCNUltra">💻&nbsp;GitHub</a>
    <br>Client-side Simplified Chinese translation for <a href="https://steamcommunity.com/sharedfiles/filedetails/?id=2563862309">The Stars Above</a> / 需启用原模组，汉化只需安装在客户端。
  </li>
</ul>

## 💬 Feedback & credits / 反馈与致谢

[GitHub Issues / 问题反馈](https://github.com/AnakinHuang/EquipmentVanitySwitch/issues)

Thanks to the tModLoader community and to the authors of [Antisocial](https://steamcommunity.com/sharedfiles/filedetails/?id=2564872136), [More Armor Slots](https://steamcommunity.com/sharedfiles/filedetails/?id=3691270845) and [Armor Pockets](https://steamcommunity.com/sharedfiles/filedetails/?id=3241704749). I liked being able to wear a second set in vanity, add a column or tuck a whole set into an accessory. EVS lets you mix and match all three.

感谢 tModLoader 社区，也谢谢 [Antisocial](https://steamcommunity.com/sharedfiles/filedetails/?id=2564872136)、[More Armor Slots](https://steamcommunity.com/sharedfiles/filedetails/?id=3691270845) 和 [Armor Pockets](https://steamcommunity.com/sharedfiles/filedetails/?id=3241704749) 的作者。我很喜欢这三种玩法。有人习惯把第二套盔甲穿在时装栏里，有人想多开几列，也有人喜欢把整套盔甲装进一个饰品。现在你可以自己搭配了。

[Third-party notices / 第三方声明](THIRD_PARTY_NOTICES.md)

## 📜 License / 授权说明

**MIT Code + Reserved Artwork + Reserved Branding.**

[MIT License / 源码许可](LICENSE) / [Artwork & Branding Rights / 美术与品牌授权](ARTWORK_LICENSE.md) / [Third-party notices / 第三方声明](THIRD_PARTY_NOTICES.md)

Code and technical docs remain open under MIT. Original artwork and official visual identity have separate permissions. Gameplay screenshots, videos, guides and ordinary development forks are welcome; valid prior grants remain intact.

源码和技术文档继续采用 MIT，原创美术和官方视觉标识单独授权。欢迎分享截图、视频、攻略及正常开发 Fork，已有有效授权不变。

---

<div align="center">

**Made for players who want more freedom in their Terraria equipment.**

献给每一位希望自由搭配泰拉瑞亚装备的玩家。

</div>
