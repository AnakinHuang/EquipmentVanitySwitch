# Statistics V2 - additive public contract

The normative schema, exact arity, bounds, palette, legacy negotiation, and ownership are in development_standard.md Section 6.4. No core gameplay or persistence change. Introduced during Joint II and shipped in the v4.1.1 series; v4.2.0 retains this contract. / v4.2.0 保留此契约。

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

For older providers that throw on an unknown capability, isolate that probe and try the existing V1 capability. Do not fall back after an advertised V2 returns malformed data. Empty V2 is valid unavailable data, not a malformed response or a reason to invoke another API. Use actual provider internal identity for ordinary accents and explicit ValueState for semantic colors. Strings are localized except ID and ValueState. Do not parse displayed values for arithmetic or interpret provider markup. All calls on normal tML lifecycle/game thread; no worker-thread contract. Consumers do not need to install other series mods. Native game-side authority and all other V1 domains unchanged.

Current full row counts (valid unavailable contexts may return empty arrays): LMC 24, SBM 15, MSL 76, OTC 42, EVS 46. Native action (LMC) uses no status rows. MSL/OTC/EVS status publication uses versioned rows with the existing V1 registration. Legacy named MSL unavailable row stays in V1 only.

Historical Joint III-F core evidence and its limits are documented in the [Core Freeze receipt](https://github.com/AnakinHuang/SummonBuffManager/blob/5c032bc99497c95d462da96e9368b3db2d48c607/docs/core_freeze_v4.1.0_20261210.md). See [current release notes](../RELEASE_NOTES.md) for package-specific acceptance and publication status. The API description is not a claim of universal provider compatibility.

The v4.2.0 catalog adds `Visibility.FunctionalArmor`; all 46 previous IDs and the V2 row schema remain intact. Enumerate rows rather than assuming a fixed count. / v4.2.0 新增原盔甲可见性控制统计，保留原有 46 个 ID 与 V2 字段结构，请枚举实际统计行。
