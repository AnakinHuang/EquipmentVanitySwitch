# EVS public interfaces - V1

Read up to 47 equipment stats and check whether the statistics window is visible. Call on the game thread with the exact names and argument counts below. The API returns copies. It cannot equip items, change server permissions or open another mod's UI.

可读取 47 项装备统计并查询窗口是否可见。在游戏主线程使用表中的名称和参数。接口只返回数据副本，不能更换装备、修改权限或打开其他模组的窗口。

| Call | Return |
| --- | --- |
| GetStatisticsApiVersion | int 1 |
| GetStatisticsRowsV1 | copied string[][], 47 stable five-string rows in a living local world; empty array outside valid local context |
| GetHudApiVersion | int 1 |
| GetHudSurfaceIdsV1 | copied string[] containing Statistics |
| GetHudStateV1, "Statistics" | Unavailable / Hidden / Suspended / Visible; Visible needs a recent actual committed draw |
| GetServerConfigGuestEditV1, "EVSServerConfig" | existing read-only accepted guest policy; not authority |

## Interpreting the rows / 读懂统计

Unknown or malformed calls return null. Match by stable ID. The original 45 E.2 IDs keep their order relative to each other. `State.ExecutionMode` and the v4.2.0 `Visibility.FunctionalArmor` bring the total to 47. The other four fields use the active language. [Statistics V2](api_statistics_v2.md) adds a typed state to the same five fields and has been available since v4.1.1.

Counts track completed equipment passes, groups and callbacks. A selected mode cannot prove an effect ran or tell you its exact contribution to a stat. Only nonempty, evaluated slots count toward rejections. Distinguish zero, disabled and unavailable. An unobserved loader count stays unavailable.

统计按稳定 ID 读取。v4.2.0 增加盔甲显示设置后共 47 项。统计记录哪些效果执行过，不能用执行次数推算属性加成。关闭、暂时读不到和数值为零是三种不同情况。

EVS bounds the extra set description and leaves the ordinary description alone. Full Functionality Mode passes in the original `setBonus`. If the returned string is the same reference, EVS cannot attribute it to the extra set and marks that description unavailable.

## Optional integrations / 可选联动

SBM uses V1 panel registration with pin enabled and preferred index 4. Publish copies every six ticks while the panel is open. If registration is missing or rejected, keep the local window, shortcut and normal right-click behavior. Registration alone cannot confirm a visible cell. Hover uses the same EVS summary, optional source attribution and Garnet Rose accent as the standalone buff. The right-click panel is separate. The 30px icon uses the usual game drawing code.

LMC can show a read-only panel for either configuration page. The EVS appearance batch control is separate from this data panel. It grants no server permissions. LMC and SBM can use V2 states for consistent colors. Statistics do not change equipment behavior or guarantee identical results with Antisocial.
