# EVS public interfaces - V1

Current released contract (v4.1.1 series, retained for v4.1.3). See [Core Freeze evidence](https://github.com/AnakinHuang/SummonBuffManager/blob/5c032bc99497c95d462da96e9368b3db2d48c607/docs/core_freeze_v4.1.0_20261210.md) and [current release notes](../RELEASE_NOTES.md) for version-specific validation and publication status. Historical development stages below describe the evolution of this contract, not new changes.

Game/lifecycle thread only; no background polling, gameplay mutation, new packets or cross-mod UI ownership. Exact case and arity.

| Call | Return |
| --- | --- |
| GetStatisticsApiVersion | int 1 |
| GetStatisticsRowsV1 | copied string[][], 46 stable five-string rows in a living local world; empty array outside valid local context |
| GetHudApiVersion | int 1 |
| GetHudSurfaceIdsV1 | copied string[] containing Statistics |
| GetHudStateV1, "Statistics" | Unavailable / Hidden / Suspended / Visible; Visible needs a recent actual committed draw |
| GetServerConfigGuestEditV1, "EVSServerConfig" | existing read-only accepted guest policy; not authority |

Malformed/unknown calls return null. Row IDs are nonlocalized; the 45 actual E.2 IDs remain in original order and State.ExecutionMode is appended. Sections, labels, values and tips use active language. Observed counts are successfully completed extra native dispatch rows/phases/groups/callbacks, not stat deltas or complete third-party effect attribution. N/A and not observed distinct from disabled and measured zero. Only evaluated nonempty rows count in rejected categories. No raw mutable game objects. Native extra set description is bounded literal text; ordinary description unchanged. Full Functionality Mode preserves the original setBonus input; an unchanged string reference after the native pass cannot independently prove a description write and is unavailable rather than invented. Unobserved loader counts/occupancy remain unavailable. Configured mode is not evidence of completed dispatch.

SBM V1 panel mode registration pin true index 4. Only publish copied current rows while owned panel open; six-tick cadence. Missing/rejected provider uses native right click, independent keyboard and window. Registration is not committed draw proof. SBM uses the native Buff hover chain with the same EVS summary as standalone, optional external attribution and Garnet Rose owner color; its right-click panel is distinct from hover. No provider-specific row hover override. No SBM code changed. The native Status Buff uses the approved 30px series asset; no custom draw overrides. LMC V1 read-only panel registered for both existing config pages; no custom scalar or complex-list registration, no authority change. See [Statistics V2](api_statistics_v2.md) for additive typed states.

## Joint II
V1 remains unchanged, including five fields and 46 IDs. See [Statistics V2](api_statistics_v2.md). V2 maps actual equipment evidence, not translated text; standalone/print, LMC and SBM compact consumers share the typed palette. No equipment or ATS parity logic changes. The V2 contract shipped in the v4.1.1 series.
