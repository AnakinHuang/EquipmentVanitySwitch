# Artwork archive / 美术素材索引

<div align="center">
<picture><source media="(prefers-reduced-motion: reduce)" srcset="collection/cover.png"><img src="collection/cover.gif" width="320" alt="Anakin's QoL Collection cover / 合集封面"></picture>
</div>

**Your game. Your control. / 你的游戏，由你掌控。**

[Anakin's QoL Collection / Anakin的自制模组合集](https://steamcommunity.com/sharedfiles/filedetails/?id=3850056975)

[Series guide / 系列指南](../collection.md) / [Mod artwork / 美术设计](../artwork.md)

## Approved artwork / 正式美术

| Mod | 30x30 | 80x80 | 512x512 | Layer sources / 分层素材 |
| --- | --- | --- | --- | --- |
| MSL | <img src="movement_speed_limiter/icon/small.png" width="30" height="30" alt="MSL small icon"> | <img src="movement_speed_limiter/icon.png" width="80" height="80" alt="MSL icon"> | [Workshop](movement_speed_limiter/icon/workshop.png) | [Source directory](movement_speed_limiter/) |
| LMC | <img src="live_mod_config/icon/small.png" width="30" height="30" alt="LMC small icon"> | <img src="live_mod_config/icon.png" width="80" height="80" alt="LMC icon"> | [Workshop](live_mod_config/icon/workshop.png) | [Source directory](live_mod_config/) |
| OTC | <img src="opacity_transparency_controller/icon/small.png" width="30" height="30" alt="OTC small icon"> | <img src="opacity_transparency_controller/icon.png" width="80" height="80" alt="OTC icon"> | [Workshop](opacity_transparency_controller/icon/workshop.png) | [Source directory](opacity_transparency_controller/) |
| SBM | <img src="summon_buff_manager/icon/small.png" width="30" height="30" alt="SBM small icon"> | <img src="summon_buff_manager/icon.png" width="80" height="80" alt="SBM icon"> | [Workshop](summon_buff_manager/icon/workshop.png) | [Source directory](summon_buff_manager/) |
| EVS | <img src="equipment_vanity_switch/icon/small.png" width="30" height="30" alt="EVS small icon"> | <img src="equipment_vanity_switch/icon.png" width="80" height="80" alt="EVS icon"> | [Workshop](equipment_vanity_switch/icon/workshop.png) | [Source directory](equipment_vanity_switch/) |
| PZ | <picture><source media="(prefers-reduced-motion: reduce)" srcset="project_zenith/icon/small.png"><img src="project_zenith/icon/small.gif" width="30" height="30" alt="PZ"></picture> | <picture><source media="(prefers-reduced-motion: reduce)" srcset="project_zenith/icon.png"><img src="project_zenith/icon.gif" width="80" height="80" alt="PZ"></picture> | [GIF](project_zenith/icon/workshop.gif) / [PNG](project_zenith/icon/workshop.png) | [Layers / 分层素材](https://github.com/AnakinHuang/ProjectZenith/blob/main/docs/assets/README.md) |

The five tools keep their original dashboard artwork. Project Zenith uses a cross-shaped visor at 30 and 80 pixels and six sword wings at 512. On GitHub, the visor and chest gem change together. In the game, the icon stays teal and gold.

五款工具沿用各自的表盘设计。天顶计划的 30 和 80 像素头像以十字镜片为中心，512 像素封面展示六剑升空。仓库头像的镜片和胸前晶石同步变色，游戏内沿用静态青金配色。

[Shared inventory / 共享清单](manifest.json) - 139 PNG, 11 GIF, 24 SVG and 5 data files. Collection cover 512x512, background 1920x1008. Earlier artwork is in the v4.2.1 source tag. / 合集封面 512x512，背景 1920x1008。旧版美术保留在 v4.2.1 源码标签中。

## Collection layers / 合集分层

[Cover GIF / 动态封面](collection/cover.gif) / [PNG / 静态封面](collection/cover.png) / [Background GIF / 动态背景](collection/background.gif) / [PNG / 静态背景](collection/background.png)

The Live Mod Config panel follows the angle of the thumb. The Zenith Helm sits on the back of the hand. Only the visor and chest crystal change color. Each silver_thumb_source.png preserves the original shape of the thumb socket for future edits.

拇指上的实时配置面板沿宝石槽倾斜，天顶战盔嵌在手背。只有镜片和胸晶会同步变色。两个尺寸的 silver_thumb_source.png 都保留了原银色宝石的轮廓，便于日后调整。

[Cover layers / 封面分层](collection/cover/body/) / [Background layers / 背景分层](collection/background/body/) / [Geometry / 槽位参数](data/gauntlet_geometry.json) / [80px body / 天顶动态本体](https://github.com/AnakinHuang/ProjectZenith/blob/main/docs/assets/project_zenith/icon/body.gif)

## Source structure / 素材结构

- [Cover / 封面](collection/cover/) and [background / 背景](collection/background/) contain the finished artwork and its layers.
- [Frames / 边框母版](frame/) are available at 30x30, [80x80](frame.png) and 512x512.
- [Dividers / 分隔线](divider/) / [Master divider / 通用分隔线](divider.png) / [Comparison / 图标对比](collection/comparison.png).
- [Engineering data / 美术工程数据](data/) and [SHA256 inventory / 素材校验清单](manifest.json).
- Each mod folder includes `icon.png`, `icon/small.png`, `icon/workshop.png` and their layers. Finished artwork sits next to a same-named layer folder. Full names use lowercase and underscores. Repeated types use folders instead of repeated filename prefixes. / 成品和同名的分层目录并列，采用小写全称和下划线，重复类型集中归类。
- LMC keeps its classic launcher references and composition tools in the [HUD archive / 快捷按钮素材](https://github.com/AnakinHuang/LiveModConfig/tree/main/docs/assets/hud).
- See [in-game screenshots / 实机截图](../screenshots/README.md) for examples of the controls in use.

The five tools share this inventory. Keep PNG and GIF copies byte-identical to the owning repository. Project Zenith keeps its small icon under [icon/small.png](project_zenith/icon/small.png). Its gameplay footage and production layers stay in its own repository.

五款工具共用这份清单。PNG 与 GIF 均保留对应模组的原始文件。天顶计划的小图标放在文档目录，实录和制作分层保留在天顶计划仓库。

## README typography / 首页标题与标语

The six mods use light and dark SVG pairs for titles and slogans. The lettering is drawn with paths. Keep the visible text and accessible names in sync. Titles support reduced motion.

六款模组的标题和标语各有明暗两版。字形由像素路径绘制，调整文案时需同时更新图形和替代文字。标题支持减少动态效果。

| Mod | Title / 标题 | Slogan / 标语 |
| --- | --- | --- |
| MovementSpeedLimiter | [Dark](movement_speed_limiter/title/dark.svg) / [Light](movement_speed_limiter/title/light.svg) | [Dark](movement_speed_limiter/slogan/dark.svg) / [Light](movement_speed_limiter/slogan/light.svg) |
| LiveModConfig | [Dark](live_mod_config/title/dark.svg) / [Light](live_mod_config/title/light.svg) | [Dark](live_mod_config/slogan/dark.svg) / [Light](live_mod_config/slogan/light.svg) |
| OpacityTransparencyController | [Dark](opacity_transparency_controller/title/dark.svg) / [Light](opacity_transparency_controller/title/light.svg) | [Dark](opacity_transparency_controller/slogan/dark.svg) / [Light](opacity_transparency_controller/slogan/light.svg) |
| SummonBuffManager | [Dark](summon_buff_manager/title/dark.svg) / [Light](summon_buff_manager/title/light.svg) | [Dark](summon_buff_manager/slogan/dark.svg) / [Light](summon_buff_manager/slogan/light.svg) |
| EquipmentVanitySwitch | [Dark](equipment_vanity_switch/title/dark.svg) / [Light](equipment_vanity_switch/title/light.svg) | [Dark](equipment_vanity_switch/slogan/dark.svg) / [Light](equipment_vanity_switch/slogan/light.svg) |
| ProjectZenith | [Dark](project_zenith/title/dark.svg) / [Light](project_zenith/title/light.svg) <br> List / 列表 [Dark](project_zenith/title/compact/dark.svg) / [Light](project_zenith/title/compact/light.svg) | [Dark](project_zenith/slogan/dark.svg) / [Light](project_zenith/slogan/light.svg) |

## Collection title assets / 合集标题素材

[English title](collection/cover/title/en.png) / [中文标题](collection/cover/title/zh.png) / [Slogan / 标语](collection/cover/title/slogan.png) / [Divider / 分隔线](divider/cover.png)

## License / 授权说明

**MIT Code + Reserved Artwork + Reserved Branding.**

Original artwork and branding are reserved only to the extent of the author's rights. Gameplay screenshots, videos, guides and ordinary development forks are welcome. Earlier valid grants and third-party rights are unchanged. See [Artwork & Branding Rights / 美术与品牌授权](../../ARTWORK_LICENSE.md).

作者保留自己拥有权利的原创美术及品牌权益，欢迎分享截图、视频、攻略及正常开发 Fork。已有有效授权和第三方权利保持不变。
