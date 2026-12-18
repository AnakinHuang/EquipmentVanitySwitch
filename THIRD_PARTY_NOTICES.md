# Third-party provenance

The initial package contains no third-party mod runtime source or artwork. The shared engineering files are authored by Yuesong Huang and imported unchanged from the pinned series repository. Antisocial 1.7 by JavidPack is a behavioral and architectural reference for the dual-equipment concept: https://github.com/JavidPack/Antisocial (reviewed source commit c5966d985123e0beeb80da4a9c6c94adb15ad277). Its repository does not declare a license. EVS does not copy or redistribute Antisocial source; the native execution path is independently implemented against tModLoader APIs. EVS expands the concept with per-slot appearance controls, independent effect policies, exclusions, statistics/HUD, Status Buff, SBM/LMC integration, bilingual configuration, diagnostics and shared engineering standards.

VII-E shared presentation source derived from the same-author MIT-licensed MovementSpeedLimiter repository at bcb2b3ad83b8280269d80505e73ac9823341c6b0 (Common/UI statistics window, row, section, tooltip and StepButton; Common/Diagnostics window system; Common/Status lifetime, native Buff and policy). EVS names/palette/data source/index adapted; no external mod runtime or artwork imported. Existing series MIT attribution retained; temporary native Terraria Buff texture is referenced, not copied.

## Extra armor and storage / 额外盔甲栏与收纳

The column layout follows [More Armor Slots](https://steamcommunity.com/sharedfiles/filedetails/?id=3691270845) 1.4 (SPJ). The equippable pocket follows [Armor Pockets](https://steamcommunity.com/sharedfiles/filedetails/?id=3241704749) 1.0 (cutiemolly), inspired by ginger's Armor Bag. These credits use the author names in the mod files. EVS implements its own storage and equipment handling. It uses the EVS dial for the pocket icon and draws the game's slot backgrounds at runtime.

额外盔甲栏的布局参考了 SPJ 的 More Armor Slots 1.4。把一套盔甲装进饰品的玩法参考了 cutiemolly 的 Armor Pockets 1.0，灵感源自 ginger 的 Armor Bag。作者名取自模组文件。EVS 单独实现了装备存取和效果计算。超级盔甲袋沿用 EVS 的表盘图标，栏位背景由游戏绘制。

## Artwork and third-party rights / 美术与第三方权利

Terraria and tModLoader game code, textures, names and other third-party material retain their respective ownership and applicable license terms. References to third-party mods, artwork, fonts or designs do not assert ownership or a right to relicense them. The AQoL artwork and branding policy covers only rights the author owns. See [Artwork & Branding Rights](ARTWORK_LICENSE.md).

泰拉瑞亚、tModLoader 原生代码、美术、名称及其他第三方内容保留各自权属和适用授权。引用其他模组、素材、字体或设计不代表作者拥有或可以重新授权这些内容。AQoL 美术与品牌说明仅适用于作者拥有的权利。详见[美术与品牌授权](ARTWORK_LICENSE.md)。
