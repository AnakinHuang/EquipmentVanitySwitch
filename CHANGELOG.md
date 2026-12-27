# 📋 Changelog

## 5.2.0 - Reforge Your Gear

- Reforge armor and vanity pieces without any other mod. Armor Reforge takes priority for these items. Otherwise EVS handles the base pool, even with Project Zenith enabled.
- Take pets, light pets, minecarts, mounts and grappling hooks to the Goblin Tinkerer. Their accessory modifiers take effect in the matching equipment slots, even with functional vanity turned off.
- Both types of reforging start on. The host can allow modded modifiers, choose the pricing method and set the cost from 0% to 300%. Ordinary accessories keep their usual price.
- EVS handles base reforging alongside Project Zenith. Project Zenith controls new Unbound Accessory rolls. Enable Equipment Reforge to let it manage the five slots instead. Each bonus applies once.
- Turning off reforging keeps existing modifiers. Turning off modded modifiers pauses their bonuses until you turn them back on.

### 🇨🇳 中文更新日志

- 只装 EVS 就能给盔甲和对应的时装重铸饰品词缀。启用 Armor Reforge 时由它优先接管。只和天顶计划同用时，由 EVS 管理基础重铸。
- 带上宠物、光照宠物、矿车、坐骑和抓钩去找哥布林工匠。重铸出的饰品词缀放进对应杂项栏就能生效，关闭时装栏功能化也能用。
- 盔甲和杂项重铸默认开启。房主可以选择是否允许模组词缀、切换计价方式，或把费用调到 0% 至 300%。普通饰品的价格照旧。
- 与天顶计划同用时，EVS 管理基础重铸，天顶计划决定杂项能否抽到全解放饰品词缀。启用 Equipment Reforge 后由它接管，词缀加成只计一次。
- 关闭重铸会保留已有词缀。关闭模组词缀时，对应加成暂时停用，重新开启即可恢复。

Super Armor Pocket and extra armor column saves are unchanged. If you use TerraPlayerBot, AccBag, Armor Pockets or More Armor Slots, leave your gear where it is for this update.

超级盔甲袋和额外盔甲栏沿用原存档格式。搭配 TerraPlayerBot、AccBag、Armor Pockets 或 More Armor Slots 时，更新 EVS 无需转移装备。

[🧩 Compatibility / 模组兼容](https://github.com/AnakinHuang/EquipmentVanitySwitch/blob/main/docs/compatibility.md) / [🎨 Artwork / 美术设计](https://github.com/AnakinHuang/EquipmentVanitySwitch/blob/main/docs/artwork.md) / [🎮 Project Zenith / 天顶计划](https://steamcommunity.com/sharedfiles/filedetails/?id=3860534726)

## 5.1.3 - Vanity bonuses by default

- Put armor or accessories in vanity slots to get their bonuses right away. New server settings enable armor stats, individual effects, set bonuses, accessory effects and prefixes, including supported modded slots.
- Full Functionality Mode and extra mod callbacks both start on. Wings and shoes work in vanity slots. Wing stacking and both optional Calamity balance changes stay off.
- Start with one extra armor column. An equipped Super Armor Pocket grants individual stats, prefixes and set bonuses, with 50% base defense and 100% movement bonuses from individual pieces.
- EVS keeps saved server settings, including switches that were off. New defaults apply when there is no settings file or when you reset the server settings page.

### 🇨🇳 中文更新日志

- 新装后，把盔甲和饰品放进时装栏就能获得加成。盔甲基础属性、单件效果、套装奖励、饰品效果和词缀默认开启，支持的模组时装栏也能生效。
- 「允许模组装备特殊效果」和「启用完整功能模式」默认都开。时装翅膀和鞋靴默认生效，多翅膀叠加、灾厄手套攻速叠加和取消召唤跨职业惩罚仍默认关闭。
- 额外盔甲栏默认开放 1 列。戴上超级盔甲袋即可获得单件属性、词缀和套装奖励。袋内单件盔甲的基础防御按 50% 计入，移动加成按 100% 计入。
- 已保存的服务端设置会保留，原先关闭的选项仍然关闭。没有配置文件或恢复整页默认值时，才会使用新默认设置。

Super Armor Pocket and extra armor column saves are unchanged. If you use TerraPlayerBot, AccBag, Armor Pockets or More Armor Slots, leave your gear where it is for this update.

超级盔甲袋和额外盔甲栏沿用原存档格式。搭配 TerraPlayerBot、AccBag、Armor Pockets 或 More Armor Slots 时，更新 EVS 无需转移装备。

[🧩 Compatibility / 模组兼容](https://github.com/AnakinHuang/EquipmentVanitySwitch/blob/main/docs/compatibility.md) / [🎨 Artwork / 美术设计](https://github.com/AnakinHuang/EquipmentVanitySwitch/blob/main/docs/artwork.md) / [🎮 Project Zenith / 天顶计划](https://steamcommunity.com/sharedfiles/filedetails/?id=3860534726)

## 5.1.2 - Vanity accessory compatibility

- Fixed the red accessory warning and missing vanity bonuses after a Fargo's Souls update. A Violent Shackle now grants the same defense and attack speed in either slot when effects and prefixes are enabled.
- Vanity gear uses the same prefix rules as regular equipment, including Eternity Mode and Calamity changes. Updating a mod no longer disables bonuses just because its version number changed.
- When Antisocial handles a vanity slot, EVS leaves that slot to Antisocial. Your exclusions, slot limits and separate effect and prefix switches still apply to slots managed by EVS.

### 🇨🇳 中文更新日志

- 修复更新法狗魂灵后时装饰品显示红字、加成失效的问题。开启饰品效果和词缀后，暴力脚镣放在装备栏或时装栏，防御和攻速加成都一致。
- 时装饰品沿用装备栏的词缀规则，包括永恒模式和灾厄的调整。其他模组更新版本号后，只要相关接口仍兼容，加成就能继续生效。
- 由 Antisocial 接管的时装栏只结算一次。EVS 管理的栏位继续遵守排除名单、栏位上限以及饰品效果和词缀的独立开关。

Super Armor Pocket and extra armor column saves are unchanged. If you use TerraPlayerBot, AccBag, Armor Pockets or More Armor Slots, leave your gear where it is for this update.

超级盔甲袋和额外盔甲栏沿用原存档格式。搭配 TerraPlayerBot、AccBag、Armor Pockets 或 More Armor Slots 时，更新 EVS 无需转移装备。

[🧩 Compatibility / 模组兼容](https://github.com/AnakinHuang/EquipmentVanitySwitch/blob/main/docs/compatibility.md) / [🎨 Artwork / 美术设计](https://github.com/AnakinHuang/EquipmentVanitySwitch/blob/main/docs/artwork.md) / [🎮 Project Zenith / 天顶计划](https://steamcommunity.com/sharedfiles/filedetails/?id=3860534726)

## 5.1.0 - Vanity tooltips and Fargo's Souls

- Hover over a vanity accessory to check effects and prefixes separately. If a slot limit, the exclusion list or another pair of wings blocks it, the tooltip tells you why.
- The Chinese tooltips for active vanity armor and accessories now use the same wording.
- Vanity armor now distinguishes individual pieces from set bonuses. Changing gear clears outdated results. With only prefixes enabled, an unmodified accessory no longer gets a green label.
- Reduced temporary allocations when checking accessory slots. Existing limits, stacking rules and defaults stay the same.
- Fixed the red accessory warning and missing vanity bonuses with Fargo's Souls 2.0.0.9, including Calamity with Fargo's Souls DLC.
- Functional vanity accessories now use the same prefix adjustments as equipped accessories in Eternity Mode, including the defense changes before and after Hardmode.

### 🇨🇳 中文更新日志

- 鼠标移到时装饰品上，就能分清饰品效果和词缀加成。遇到栏位上限、排除名单或已有翅膀生效，提示会说明原因。
- 盔甲和饰品的时装栏提示统一以「已计入」开头。
- 时装盔甲分开标明单件效果与套装奖励。换装后不沿用旧结果。只开启词缀加成时，无词缀饰品不再显示绿色提示。
- 减少饰品栏检查时的临时内存分配，保留原有的栏位上限、叠加规则与默认设置。
- 修复与 Fargo's Souls 2.0.0.9 一起使用时，时装饰品显示红字、加成失效的问题。也适用于灾厄与 Fargo 双开并启用联动 DLC 的组合。
- 在永恒模式下，生效的时装饰品与装备栏沿用相同的词缀规则，包括肉山前后的防御加成变化。

Super Armor Pocket storage, extra armor columns and compatibility with TerraPlayerBot, AccBag, Armor Pockets and More Armor Slots are unchanged.

超级盔甲袋、额外盔甲栏以及与 TerraPlayerBot、AccBag、Armor Pockets 和 More Armor Slots 的兼容性保持不变。

[🧩 Compatibility / 模组兼容](https://github.com/AnakinHuang/EquipmentVanitySwitch/blob/main/docs/compatibility.md) / [🎨 Artwork / 美术设计](https://github.com/AnakinHuang/EquipmentVanitySwitch/blob/main/docs/artwork.md) / [🎮 Project Zenith / 天顶计划](https://steamcommunity.com/sharedfiles/filedetails/?id=3860534726)

## 5.0.2 - Super Armor Pocket icons

- The Super Armor Pocket preview now shows the actual toggle state of Auric Tesla Cuisses, their Catalyst upgrade and Zenith Greaves.
- Find Project Zenith in the collection links. In its local settings you can use EVS opacity during Vortex phase. This option starts off.

### 🇨🇳 中文更新日志

- 超级盔甲袋现在会正确显示金源、金源+腿甲的飞毯开关和天顶护胫的移动开关。
- 合集链接现可直达天顶计划。在天顶计划本地设置中，可让星璇虚化沿用 EVS 的隐身透明度，默认关闭。

Extra armor columns and compatibility with TerraPlayerBot, AccBag, Armor Pockets and More Armor Slots are unchanged.

额外盔甲栏的功能以及与 TerraPlayerBot、AccBag、Armor Pockets 和 More Armor Slots 的兼容性保持不变。

[🧩 Compatibility / 模组兼容](https://github.com/AnakinHuang/EquipmentVanitySwitch/blob/main/docs/compatibility.md) / [🎨 Artwork / 美术设计](https://github.com/AnakinHuang/EquipmentVanitySwitch/blob/main/docs/artwork.md) / [🎮 Project Zenith / 天顶计划](https://steamcommunity.com/sharedfiles/filedetails/?id=3860534726)

## 5.0.1 - Armor and Vanity in Pictures

- Compare the visibility buttons, four extra armor columns and a Super Armor Pocket with its set bonus.
- Find the notes for TerraPlayerBot, AccBag, Armor Pockets and More Armor Slots in the compatibility guide. Equipment effects and stored items are unchanged.

### 🇨🇳 中文更新日志

- 新图展示了盔甲和时装开关、四列额外盔甲栏，以及超级盔甲袋里的套装奖励。
- 兼容页补上了 TerraPlayerBot、AccBag、Armor Pockets 和 More Armor Slots 的链接。装备效果和已保存的物品保持不变。

[🧩 Compatibility / 模组兼容](https://github.com/AnakinHuang/EquipmentVanitySwitch/blob/main/docs/compatibility.md) / [🎨 Artwork / 美术设计](https://github.com/AnakinHuang/EquipmentVanitySwitch/blob/main/docs/artwork.md)

## 5.0.0 - Extra Armor Slots, Super Armor Pockets and Multiplayer Fixes

- Add up to four extra armor columns. Each column checks its own set bonus. Turn off a column and you can still take your armor out.
- Craft Super Armor Pockets at a loom with a Gold or Platinum Chainmail, 12 Silk, 5 Fallen Stars and 2 Iron or Lead Bars. Equip as many as your accessory slots allow.
- Enable either feature or both in server settings. Both start off. Right-click a pocket with armor to swap it in. Shift + right-click to unpack it.
- Extra columns line up with your armor slots. Hover over a piece or a pocket to see its active set bonus.
- Too fast with several pockets? Turn down the movement bonuses from individual armor pieces. Prefixes and set bonuses still apply in full.
- Give TerraPlayerBot companions extra armor through the mod equipment panel. Pockets keep prefixes and saved item data.
- Exodus Wings work with active Empyrean sets in extra columns, pockets and AccBag, including sets provided by Armor Pockets or More Armor Slots.
- Auric Tesla+ from Catalyst keeps its extra defense and class-specific set bonus in functional vanity slots, extra armor columns and Super Armor Pockets.
- Armor Pockets 1.0 now sends its three slots in multiplayer. This also covers pockets inside AccBag. It cannot recover items already missing from a save.
- Fixed missing keybind errors during TerraPlayerBot equipment updates on dedicated servers. Zenith Armor's shield crystals now skip drawing when their animation data is out of range.

### 🇨🇳 中文更新日志

- 最多可以再穿 4 套盔甲。每列单独算套装奖励，关掉的栏位也能把装备取回来。
- 在织布机旁，用金链甲或铂金链甲、12 个丝绸、5 颗坠落之星和 2 个铁锭或铅锭制作超级盔甲袋。有多少饰品栏就能戴多少个。
- 额外盔甲栏和盔甲袋效果默认关闭，可以在服务端设置里分开开启，也能一起用。拿着盔甲右键装入或替换，Shift + 右键取出。
- 额外盔甲栏默认和原版对齐。鼠标移到盔甲或盔甲袋上，就能看到当前生效的套装奖励。
- 盔甲袋戴多了，跑得太快？可以单独调低袋内盔甲的基础速度加成。词缀和套装奖励照常生效。
- 在 TerraPlayerBot 的模组装备面板里也能给伙伴穿额外盔甲。袋内装备保留词缀和物品本身保存的状态。
- 额外盔甲栏、盔甲袋和 AccBag 里生效的皇天套装，配上逸界之翼也能常驻皇天之暴怒。原来的 Armor Pockets 和 More Armor Slots 也支持。
- 灾劫的古圣金源+ 放在生效的时装栏、额外盔甲栏或超级盔甲袋里，也能获得强化防御和对应职业的套装奖励。
- 补上了 Armor Pockets 1.0 的联机同步，放进 AccBag 的盔甲袋也会同步里面的三件装备。存档里已经丢失的装备无法找回。
- 修复了 TerraPlayerBot 在独立服务端触发装备效果时找不到按键的问题。天顶套护盾的动画数据异常时，会跳过这一帧的水晶绘制。

[🧩 Compatibility / 模组兼容](https://github.com/AnakinHuang/EquipmentVanitySwitch/blob/main/docs/compatibility.md) / [🎨 Artwork / 美术设计](https://github.com/AnakinHuang/EquipmentVanitySwitch/blob/main/docs/artwork.md)

## 4.3.3 - Vanity Set Bonuses and Calamity Gear

- With Multiple Armor Sets Framework 1.2.1 installed, your vanity set can grant its bonus alongside your equipped set again. Turn on extra modded equipment effects in EVS, even for vanilla sets.
- If Antisocial 1.7 handles vanity armor, hovering over it now shows its own set bonus. Break the set and the bonus disappears.
- Exodus Wings now keep Empyrean Wrath active when your Empyrean set is working in vanity slots.
- Two new Calamity options let you stack melee speed from different gloves and keep full minion damage while holding another class's weapon. Both are off by default.

### 🇨🇳 中文更新日志

- 装了 Multiple Armor Sets Framework 1.2.1 后，盔甲栏和时装栏的套装奖励又能一起生效了。用 EVS 管时装盔甲时，原版套装也要开启「允许模组装备特殊效果」。
- 交给 Antisocial 1.7 时，鼠标移到时装盔甲上就能看到这套时装的奖励。拆掉一件凑不齐套装，奖励就会消失。
- 皇天套装放在时装栏生效时，搭配逸界之翼也能常驻皇天之暴怒了。
- 灾厄玩家可以在服务端设置里让不同手套的近战攻速叠加，也可以取消手持其他职业武器时的召唤伤害惩罚。两项默认关闭。

[🧩 Compatibility / 模组兼容](https://github.com/AnakinHuang/EquipmentVanitySwitch/blob/main/docs/compatibility.md) / [🎨 Artwork / 美术设计](https://github.com/AnakinHuang/EquipmentVanitySwitch/blob/main/docs/artwork.md)

## 4.3.2 - Armor and Vanity in the Character List

- The character list now shows the armor, vanity gear and accessories you chose to display for each character's active loadout.
- Hide your vanity hat in EVS to show your helmet. If you use OTC too, the helmet keeps its opacity setting.

### 🇨🇳 中文更新日志

- 现在选角色时也能看到每个角色当前的穿搭，隐藏的盔甲、时装和饰品不会再冒出来。
- 比如在 EVS 里隐藏时装栏的帽子，就能看到下面的头盔。装了 OTC，还会沿用头盔的不透明度。

[🧩 Compatibility / 模组兼容](https://github.com/AnakinHuang/EquipmentVanitySwitch/blob/main/docs/compatibility.md) / [🎨 Artwork / 美术设计](https://github.com/AnakinHuang/EquipmentVanitySwitch/blob/main/docs/artwork.md)

## 4.3.1 - See Yourself While Invisible

- Keep track of your character while invisible, even in Vortex or Shroomite stealth. Only you see the change.
- Adjust your opacity from 0 to 200% in 5% steps. The default is 65%. At 0%, you can leave just a colored outline.
- Turn off the character controls to go back to your usual view. Your opacity and outline color are saved.
- Centered the text on the All on and All off buttons.
- The outline follows your character, armor and boots. Wings are on by default, held weapons are off. You can toggle each separately. Armor set effects stay out.
- If you use both EVS and OTC, EVS handles your character by default. You can switch to OTC in its Local Settings.

### 🇨🇳 中文更新日志

- 喝了隐身药水，或穿着星璇套、蘑菇套进入潜行后，自己也能看清角色。只有你看到的画面会变。
- 人物不透明度默认 65%，范围 0-200%，每次调 5%。想只看轮廓，调到 0% 再选个喜欢的描边颜色就行。
- 关闭隐身人物控制就能恢复原来的显示，调好的不透明度和描边颜色会保留。
- 「全部开启」和「全部关闭」两个按钮的文字现在居中了。
- 隐身时会勾勒人物、盔甲和鞋子的轮廓，套装特效不描边。翅膀和手持武器可以分别开关，默认只勾选翅膀。
- 同时装了 EVS 和 OTC 时，人物默认用 EVS 的设置。想用 OTC 的设置，可以在 OTC 的「本地设置」里切换。

[🧩 Compatibility / 模组兼容](https://github.com/AnakinHuang/EquipmentVanitySwitch/blob/main/docs/compatibility.md) / [🎨 Artwork / 美术设计](https://github.com/AnakinHuang/EquipmentVanitySwitch/blob/main/docs/artwork.md)

## 4.2.1 - Stable Maintenance Release

- Fixed a bug that hid the visibility buttons next to your helmet, chest armor and leg armor.
- Your loadouts, appearance choices, equipment bonuses and multiplayer settings stay as before.

### 🇨🇳 中文更新日志

- 修复了盔甲栏里头盔、胸甲和护腿旁的显示按钮消失的问题。
- 装备配置、外观选择、装备加成和联机设置保持不变。

[🧩 Compatibility / 模组兼容](https://github.com/AnakinHuang/EquipmentVanitySwitch/blob/main/docs/compatibility.md) / [🎨 Artwork / 美术设计](https://github.com/AnakinHuang/EquipmentVanitySwitch/blob/main/docs/artwork.md)

## 4.2.0 - Independent Armor Visibility

- Show or hide your helmet, chest armor and leg armor separately from vanity gear. The new buttons are on by default.
- Visible vanity items still take priority. EVS saves each loadout separately, syncs your look in multiplayer and keeps your old vanity preferences.
- Toggle four appearance categories together and see whether all, some or none are enabled. This also works in Live Mod Config.
- Turn off unlimited mode before changing the accessory limit. Server permissions are unchanged and extra effects remain off by default.
- The new armor visibility entry brings the total to 47 stats. English and Chinese settings now explain how to use the controls.

### 🇨🇳 中文更新日志

- 头盔、胸甲和护腿都有单独的显示按钮，和时装分开控制。新按钮默认开启。
- 时装仍然优先显示。三套装备配置分别保存，联机时其他玩家也能看到你的选择。升级后会沿用之前的时装设置。
- 四类外观可以一起开关，按钮会显示全开、部分开启或全关。也可以在 Live Mod Config 里操作。
- 先关闭不限数量，才能修改饰品栏上限。服务端权限不变，额外效果仍默认关闭。
- 新增盔甲显示状态，共 47 项统计。中英文设置里都补充了按钮的用法。

## 4.1.3 - Documentation & Publication Alignment

> Package and in-game checks accepted on 2026-12-11. / 编译包及实机专项验收于 2026-12-11 完成。

- Refine bilingual README, in-game and Workshop descriptions; align feature summaries, usage guidance, compatibility warnings and series links.
- Clarify independent vanity appearance, opt-in functional equipment, native set evaluation, server authority and separate risky execution options.
- Add the original collection background to the README and organize shared artwork layers and fixed frame masters without changing image bytes. Preserve curated in-game screenshots.
- Align maintained API and release documentation, preserve historical evidence, and synchronize the shared Development Standard and publication checks.
- Preserve the accepted gameplay behavior, configuration defaults, public APIs, multiplayer scope and Icon v3 artwork.

### 🇨🇳 中文更新日志

- 完善双语 README、游戏内简介及创意工坊描述，统一功能摘要、使用说明、兼容性警告与系列链接。
- 明确独立时装外观、可选功能性装备、原生套装计算、服务端权限及独立风险执行选项。
- 在 README 中引用原始合集背景，规范共享美术图层及固定边框母版的命名与归档，不改变图片字节；保留精选实机截图。
- 统一现行 API 与发行文档，保留历史验收证据，同步共享开发规范及发行检查。
- 保留已验收的游戏行为、配置默认值、公共 API、联机安装范围及 Icon v3 正式美术。

## 4.1.1 - Series Consolidation (first public release)

- First public release: independent per-slot armor, native accessory and supported Mod vanity visibility; saved character/loadout preferences and bounded owner cosmetic synchronization.
- Optional dual functional armor: base stats, special effects and independent native set evaluation, with native predicates and explicit exclusions.
- Optional vanity accessory effects and prefixes, separate native/Mod slot budgets, wing/multiple-wing/shoe permissions and item exclusions.
- Standard selective dispatch and optional Full Functionality Mode; extra Mod callbacks and verified overlapping provider ownership policies.
- Native local/server settings, host protection, 46 read-only statistics, native Status Buff, effective equipment tooltips and optional LMC/SBM integration.
- Bilingual native configuration, Icon v3, curated screenshots and shared series publication documentation.

### 🇨🇳 中文更新日志

- 首次公开发行：独立盔甲、原版饰品及受支持模组时装栏可见性，保存角色/装备配置偏好及有界所有者外观同步。
- 可选双功能盔甲：基础属性、特殊效果及独立原生套装计算，保留原生条件及明确排除。
- 可选功能性时装饰品效果与词缀收益，原版/模组独立栏位限额、翅膀/多翅膀/鞋靴权限及物品排除。
- 标准选择性执行及可选完整功能模式，独立额外模组回调及已验证重叠提供者归属策略。
- 原生本地/服务端设置、房主保护、46 项只读统计、原生状态 Buff、实际生效装备提示及可选 LMC/SBM 联动。
- 双语原生配置、Icon v3、精选截图及系列统一发行文档。

## Historical development / 历史开发记录

# 0.1.0 - Phase VII-A scaffold

- Establish identity, palette, project metadata and pinned shared-standard import.
- Record approved scope and source research agenda.
- No gameplay implementation, target compilation, runtime acceptance or release authorization.
