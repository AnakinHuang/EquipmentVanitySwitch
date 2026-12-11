# Artwork archive / 美术素材索引

<div align="center">
<img src="collection/cover/cover.png" width="320" alt="Anakin's QoL Collection cover / 合集封面">
</div>

**Your game. Your control. / 你的游戏，由你掌控。**

[Collection / 合集](https://steamcommunity.com/sharedfiles/filedetails/?id=3850056975) | [Original collection background / 合集原始背景](collection/background/background.png)

## Approved artwork / 正式美术

| Mod | 30x30 | 80x80 | 512x512 | Layer sources / 分层素材 |
| --- | --- | --- | --- | --- |
| MSL | <img src="movement_speed_limiter/icon_small.png" width="30" height="30" alt="MSL small icon"> | <img src="movement_speed_limiter/icon.png" width="80" height="80" alt="MSL icon"> | [Workshop](movement_speed_limiter/icon_workshop.png) | [Source directory](movement_speed_limiter/) |
| LMC | <img src="live_mod_config/icon_small.png" width="30" height="30" alt="LMC small icon"> | <img src="live_mod_config/icon.png" width="80" height="80" alt="LMC icon"> | [Workshop](live_mod_config/icon_workshop.png) | [Source directory](live_mod_config/) |
| OTC | <img src="opacity_transparency_controller/icon_small.png" width="30" height="30" alt="OTC small icon"> | <img src="opacity_transparency_controller/icon.png" width="80" height="80" alt="OTC icon"> | [Workshop](opacity_transparency_controller/icon_workshop.png) | [Source directory](opacity_transparency_controller/) |
| SBM | <img src="summon_buff_manager/icon_small.png" width="30" height="30" alt="SBM small icon"> | <img src="summon_buff_manager/icon.png" width="80" height="80" alt="SBM icon"> | [Workshop](summon_buff_manager/icon_workshop.png) | [Source directory](summon_buff_manager/) |
| EVS | <img src="equipment_vanity_switch/icon_small.png" width="30" height="30" alt="EVS small icon"> | <img src="equipment_vanity_switch/icon.png" width="80" height="80" alt="EVS icon"> | [Workshop](equipment_vanity_switch/icon_workshop.png) | [Source directory](equipment_vanity_switch/) |

The 82 shared PNG files include five sets of 13 mod artwork files, six collection cover assets, four collection background assets, four collection title assets and three fixed frames. The final cover and background are refreshed for v4.2.0; earlier component layers are retained as source artwork. Final icons retain the approved Icon v3 appearance. The collection cover is 512x512; the original collection background is 1920x1008, not a prescribed Steam banner crop.

82 张共享 PNG 包含五套各 13 张模组美术、六张合集封面素材、四张合集背景素材、四张合集标题素材及三张固定边框母版。v4.2.0 更新最终合集封面及背景，保留旧分层素材作为源文件。正式图标沿用 Icon v3。合集封面为 512x512，原始背景为 1920x1008，并非 Steam 横幅裁剪规格。

## Source structure / 素材结构

- [Collection cover](collection/cover/) and [background](collection/background/): original composites and component layers.
- [Fixed frame masters](frame/): 30x30, 80x80 and 512x512.
- Each mod directory: final `icon_small.png`, `icon.png`, `icon_workshop.png` and corresponding body, gems, no-frame and Workshop title layers.
- LMC additionally preserves its historical HUD references and composition tools in its own [HUD archive](https://github.com/AnakinHuang/LiveModConfig/tree/main/docs/assets/hud).
- [Real in-game screenshots / 真实实机截图](../screenshots/README.md) are separately indexed and not composited artwork.

Preserve original pixel data and provenance. The root icons are the runtime/publication authorities; their documentation copies must match. Shared artwork paths and bytes must match across all five repositories. Do not resize, recolor or recompress merely to update a page. This archive is excluded from runtime packaging.

保留原始像素及来源。根目录正式图标为发行基准，文档副本必须一致；五仓库共享素材路径与字节一致。不得仅因页面更新而缩放、改色或重新压缩。本目录不进入运行包。

## README typography / 首页标题与标语

Each mod owns its dark/light title SVG pair; the other repositories mirror those exact title assets. The owning README also uses a static, font-independent pixel slogan in the same accent and collection gold, with accessible English alt text and a readable Chinese slogan below. Animation is reserved for the main title and respects reduced-motion settings. / 各模组维护自己的明暗主题标题 SVG，其他仓库同步相同文件。首页另用模组主题色与合集金色的静态像素标语，不依赖外部字体；保留英文替代文本和下方可选中的中文标语。主标题动效遵循减少动画设置。

## Collection title assets / 合集标题素材

[English title](collection/title_en.png) / [中文标题](collection/title_zh.png) / [Slogan / 标语](collection/title_slogan.png) / [Divider / 分隔线](collection/title_divider.png)
