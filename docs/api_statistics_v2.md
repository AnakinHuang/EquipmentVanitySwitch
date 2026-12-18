# Statistics V2 / 统计接口 V2

Call the provider on the game thread. Check `GetStatisticsApiVersionV2` before requesting rows. Version 2 adds a sixth string, `ValueState`, to each V1 display row. The V1 calls and the first five fields remain available. See [Development Standard, Section 6.4](development_standard.md#64-statistics-v2-and-panel-integration) for field limits, colors and ownership.

在游戏主线程调用，先查询版本，再读取统计行。V2 在 V1 的五个字符串字段后追加 `ValueState`，原有 V1 调用仍然可用。字段上限、颜色和数据归属见开发规范第 6.4 节。

## v5.0.0 catalog / 统计项

| Provider / 模组 | Rows / 项数 | Provider ID / 内部名称 |
| --- | ---: | --- |
| MSL | 81 | `MovementSpeedLimiter` |
| LMC | 24 | `LiveModConfig` |
| OTC | 46 | `ProjectileEffectOpacity` |
| SBM | 15 | `SummonBuffManager` |
| EVS | 47 | `EquipmentVanitySwitch` |

The five catalogs contain 213 entries. Match rows by ID and read the array the provider returns. A provider without a sample may return an empty array.

五个模组共 213 项。请按 ID 匹配实际返回的行。没有可用数据时，模组可能返回空数组。

EVS retains all 47 IDs, including `Visibility.FunctionalArmor`.

EVS 沿用原有 47 个 ID，包括 `Visibility.FunctionalArmor`。

## Reading rows / 读取统计

```csharp
if (provider.Call("GetStatisticsApiVersionV2") is int version && version == 2)
{
    // Exactly six string fields per row. Validate and copy before retaining.
    var rows = provider.Call("GetStatisticsRowsV2") as string[][];
}
else if (provider.Call("GetStatisticsApiVersion") is int legacy && legacy == 1)
{
    var rows = provider.Call("GetStatisticsRowsV1") as string[][];
}
```

Each row contains `ID`, `Section`, `Label`, `Value`, `Tooltip` and `ValueState`, in that order. Only ID and ValueState are language-independent. Use the provider's internal name for its accent and ValueState for status colors. Treat display text as text. Never parse it as a number or execute embedded markup.

字段顺序固定。只有 ID 和 ValueState 不随语言变化。主题色取决于模组内部名称，状态色取决于 ValueState。显示文本只供阅读，不能用于数值计算或执行其中的标记。

- Some older providers throw when probed for an unknown version. Catch that exception around the version probe and check V1. If a provider advertises V2 but sends malformed data, reject that response. An empty V2 result is valid and requires no retry through V1.
- The legacy named MSL V1 call keeps its unavailable status row. Common statistics calls return an empty array when unavailable.
- MSL, OTC and EVS still register with SBM through V1 and negotiate the status row version separately. LMC uses a native action to open its editor and publishes no status rows. Integrations are optional and grant no editing rights.

旧模组不认识版本查询时可能抛出异常，只在探测版本时捕获并尝试 V1。已声明支持 V2 却返回错误格式时，应拒绝这份结果。合法空数组表示暂无数据。MSL 旧版专用接口保留不可用提示行。MSL、OTC 和 EVS 仍通过 V1 注册，再单独协商状态行版本。LMC 的状态 Buff 打开编辑器，不发布面板行。联动不会改变权限。

V2 shipped with the v4.1.1 series. The [Core Freeze receipt](https://github.com/AnakinHuang/SummonBuffManager/blob/5c032bc99497c95d462da96e9368b3db2d48c607/docs/core_freeze_v4.1.0_20261210.md) describes earlier Joint III-F validation. See the [current release notes](../RELEASE_NOTES.md) for this version.
