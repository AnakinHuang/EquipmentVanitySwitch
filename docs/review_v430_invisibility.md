# EVS v4.3.0 development review · 隐身人物控制审查

Reviewed the EVS changes since `2be2f80` through the joint build `f97e9e1` and the subsequent master switch and cache fix in this change. OTC review covers the integration with `097255c` and the matching changes in its development branch. The author accepted 16/16 in the joint build before these changes.

本轮重点审查 EVS 相对正式版的隐身绘制、配置、UI 及与现有装备系统的边界。OTC 只复核本轮增量和双装交互。作者已签收上一轮联合实机测试 16/16，新增开关与缓存修复另行验证。

## Findings · 发现与处理

- **Outline cache.** Reproduced missing outlines in a simulated texture test after either 512 sources or 8,388,608 cached alpha pixels. The old cache rejected all newcomers until world unload. Both renderers now reclaim entries unused for 60 ticks under pressure, scanning at most once per 30 ticks. Active textures remained cached and new textures produced outlines in all four cases. The four-read limit per update and existing memory limits remain.
- **描边缓存。** 模拟测试复现了两种容量耗尽后新装备无法生成描边的问题。两端现在仅在容量不足时清理至少 60 刻未使用的条目，每 30 刻最多扫描一次。复测确认新装备恢复描边，活跃纹理不重复读取。保留原有容量和每刻读取上限。
- **Draw ownership.** Resolve the selected master before clearing the potion flag, correcting QoT or arming either armor pass. A disabled source leaves native and third-party drawing intact. Explicit OTC off and EVS ownership have distinct meanings. The final pass runs after OTC equipment adjustments. Both cross-mod delegates are released on unload.
- **绘制归属。** 在处理药水、QoT 或套装潜行之前判断当前开关。选中 OTC 后关闭人物控制不会切回 EVS。关闭 OTC 整体总开关或取消选择 OTC 时，双装恢复由 EVS 管理。人物设置与地图头像、装备批量开关分离。
- **Scope.** Reviewed the local-player and head/shadow guards, armor branch matching, nested draw restoration, native controls, LMC registration, equipment dispatch boundaries, server permissions and cosmetic sync. Character controls remain client-side. The patch leaves equipment grants, anti-duplication policy, packets, character save schema and statistics IDs unchanged.
- **范围。** 核对了本地角色与头像、残影的区分，套装分支、嵌套绘制恢复、原生控件、LMC 注册、装备效果调用边界、服务端权限与外观同步。人物控制仅在本地生效，装备效果、网络协议、角色存档结构和统计接口保持不变。

## Verification · 验证

Both repositories passed their development checks and native builds. EVS and OTC each passed 100 invisible appearance tests including cache pressure. Additional checks used the target tML serializer for old settings and save/load, the actual armor IL hooks, and simulated renderer callbacks for seven single/dual, load-order and fallback cases. Package inspection confirmed internal names, bilingual config resources and development-file exclusions. Build metadata remains at the published versions until release preparation.

两端均已通过开发检查和原生打包，隐身专项各 100 项通过。另用目标 tML 的序列化器验证旧配置和读写，验证真实套装绘制挂钩，并模拟七种单装、双装、加载顺序及回退组合。试包核对了内部名称、双语配置与开发文件排除。正式版本号留待发行准备阶段更新。

Remaining visual checks cover live switching while stealthed, retained RGB/opacity and map independence. Custom render targets, oversized textures and draw layers outside the mask budget can still lack an outline. The simulated tests do not establish GPU performance or third-party visual compatibility.

实机复核重点是潜行中切换开关、保留颜色与不透明度、地图头像互不影响。自定义渲染目标、过大纹理及超出遮罩预算的图层仍可能缺少描边。模拟测试未测量显卡表现，也未覆盖所有第三方绘制效果。
