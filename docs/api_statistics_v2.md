# Statistics V2 - additive public contract

The normative schema, exact arity, bounds, palette, legacy negotiation, and ownership are in development_standard.md Section 6.4. No core gameplay or persistence change. This is the Joint II source candidate, not a runtime acceptance claim.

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

Expected current row counts: LMC 24, SBM 15, MSL 76, OTC 42, EVS 46. Native action (LMC) uses no status rows. MSL/OTC/EVS status publication uses versioned rows with the existing V1 registration. Legacy named MSL unavailable row stays in V1 only.

Release acceptance is pending actual tests, target Build + Reload, cross-version and cross-mod behavior, strict native localization and final resource gates.
