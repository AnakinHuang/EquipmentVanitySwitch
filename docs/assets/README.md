# Artwork archive / 美术素材索引

<div align="center">
<img src="collection/cover.png" width="320" alt="Anakin's QoL Collection cover / 合集封面">
</div>

**Your game. Your control. / 你的游戏，由你掌控。**

[Anakin's QoL Collection / Anakin的自制模组合集](https://steamcommunity.com/sharedfiles/filedetails/?id=3850056975) | [Original collection background / 合集原始背景](collection/background.png)

## Approved artwork / 正式美术

| Mod | 30x30 | 80x80 | 512x512 | Layer sources / 分层素材 |
| --- | --- | --- | --- | --- |
| MSL | <img src="movement_speed_limiter/icon/small.png" width="30" height="30" alt="MSL small icon"> | <img src="movement_speed_limiter/icon.png" width="80" height="80" alt="MSL icon"> | [Workshop](movement_speed_limiter/icon/workshop.png) | [Source directory](movement_speed_limiter/) |
| LMC | <img src="live_mod_config/icon/small.png" width="30" height="30" alt="LMC small icon"> | <img src="live_mod_config/icon.png" width="80" height="80" alt="LMC icon"> | [Workshop](live_mod_config/icon/workshop.png) | [Source directory](live_mod_config/) |
| OTC | <img src="opacity_transparency_controller/icon/small.png" width="30" height="30" alt="OTC small icon"> | <img src="opacity_transparency_controller/icon.png" width="80" height="80" alt="OTC icon"> | [Workshop](opacity_transparency_controller/icon/workshop.png) | [Source directory](opacity_transparency_controller/) |
| SBM | <img src="summon_buff_manager/icon/small.png" width="30" height="30" alt="SBM small icon"> | <img src="summon_buff_manager/icon.png" width="80" height="80" alt="SBM icon"> | [Workshop](summon_buff_manager/icon/workshop.png) | [Source directory](summon_buff_manager/) |
| EVS | <img src="equipment_vanity_switch/icon/small.png" width="30" height="30" alt="EVS small icon"> | <img src="equipment_vanity_switch/icon.png" width="80" height="80" alt="EVS icon"> | [Workshop](equipment_vanity_switch/icon/workshop.png) | [Source directory](equipment_vanity_switch/) |

The collection cover is 512x512. The original background is 1920x1008. Steam may crop it differently. The 131 shared PNG files include all five mods' icons, the collection cover and background with their layers, the dividers, and three frame masters. The icons use Icon v3. The finished cover and background are unchanged. Earlier artwork remains in the v4.2.1 source tag.

Anakin的自制模组合集封面为 512x512，背景原图为 1920x1008。Steam 实际显示的裁剪范围可能不同。五个模组的图标、合集封面和背景及其分层素材、分隔线和 3 张边框母版，共 131 张共享 PNG。模组图标沿用 Icon v3，合集封面和背景成品不变。旧版素材可在 v4.2.1 的源码 Tag 中查阅。

## Source structure / 素材结构

- [Cover / 封面](collection/cover/) and [background / 背景](collection/background/) contain the finished artwork and its layers.
- [Frames / 边框母版](frame/) are available at 30x30, [80x80](frame.png) and 512x512.
- [Dividers / 分隔线](divider/) / [Master divider / 通用分隔线](divider.png) / [Comparison / 图标对比](collection/comparison.png).
- [Engineering data / 美术工程数据](data/) and [SHA256 inventory / 素材校验清单](manifest.json).
- Each mod folder includes `icon.png`, `icon/small.png`, `icon/workshop.png` and their layers. Finished artwork sits next to a same-named layer folder. Full names use lowercase and underscores. Repeated types use folders instead of repeated filename prefixes. / 成品和同名的分层目录并列，采用小写全称和下划线，重复类型集中归类。
- LMC keeps its classic launcher references and composition tools in the [HUD archive / 快捷按钮素材](https://github.com/AnakinHuang/LiveModConfig/tree/main/docs/assets/hud).
- See [in-game screenshots / 实机截图](../screenshots/README.md) for examples of the controls in use.

Use the icons in each mod's repository root as the originals. The copies here must match them byte for byte. All five repositories share the same paths and files. Preserve the original pixels and attribution when editing a page. This folder stays out of the game package.

各模组根目录的正式图标是原件，文档里的副本必须与原件逐字节一致。五个仓库的共享文件和路径保持一致。更新文案时保留原始像素和署名，不缩放、改色或重新压缩图片。本目录不会打进模组包。

## README typography / 首页标题与标语

Each mod supplies its light and dark title SVGs to all five repositories. The title respects reduced motion. Each mod's static pixel slogan uses its accent and the collection gold. All five repositories now share the 20 title and slogan SVGs. Its visible letters are pixel paths; changing the SVG title alone does not redraw them. Its English alt text and the Chinese text below it remain readable without a custom font.

每个模组各有一对明暗主题标题 SVG，五个仓库使用同一份文件。主标题动效遵循系统的减少动画设置。各模组的静态像素标语使用主题色和合集金色。五个仓库共用 20 个标题及标语 SVG。文字由像素路径绘制，只改 SVG 的标题不会改变画面。保留英文替代文本和下方可选中的中文标语，无需额外字体。

| Mod | Title / 标题 | Slogan / 标语 |
| --- | --- | --- |
| MovementSpeedLimiter | [Dark](movement_speed_limiter/title/dark.svg) / [Light](movement_speed_limiter/title/light.svg) | [Dark](movement_speed_limiter/slogan/dark.svg) / [Light](movement_speed_limiter/slogan/light.svg) |
| LiveModConfig | [Dark](live_mod_config/title/dark.svg) / [Light](live_mod_config/title/light.svg) | [Dark](live_mod_config/slogan/dark.svg) / [Light](live_mod_config/slogan/light.svg) |
| OpacityTransparencyController | [Dark](opacity_transparency_controller/title/dark.svg) / [Light](opacity_transparency_controller/title/light.svg) | [Dark](opacity_transparency_controller/slogan/dark.svg) / [Light](opacity_transparency_controller/slogan/light.svg) |
| EquipmentVanitySwitch | [Dark](equipment_vanity_switch/title/dark.svg) / [Light](equipment_vanity_switch/title/light.svg) | [Dark](equipment_vanity_switch/slogan/dark.svg) / [Light](equipment_vanity_switch/slogan/light.svg) |
| SummonBuffManager | [Dark](summon_buff_manager/title/dark.svg) / [Light](summon_buff_manager/title/light.svg) | [Dark](summon_buff_manager/slogan/dark.svg) / [Light](summon_buff_manager/slogan/light.svg) |

## Collection title assets / 合集标题素材

[English title](collection/cover/title/en.png) / [中文标题](collection/cover/title/zh.png) / [Slogan / 标语](collection/cover/title/slogan.png) / [Divider / 分隔线](divider/cover.png)

## License / 授权说明

**MIT Code + Reserved Artwork + Reserved Branding.**

Original artwork and branding are reserved only to the extent of the author's rights. Gameplay screenshots, videos, guides and ordinary development forks are welcome. Earlier valid grants and third-party rights are unchanged. See [Artwork & Branding Rights / 美术与品牌授权](../../ARTWORK_LICENSE.md).

作者保留自己拥有权利的原创美术及品牌权益，欢迎分享截图、视频、攻略及正常开发 Fork。已有有效授权和第三方权利保持不变。
