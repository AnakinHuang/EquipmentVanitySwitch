# EVS development — v4.1.0 to v4.1.1

Current: VII-A1 target evidence accepted (14/14), VII-A2–A5 mechanism review in progress; core implementation not started. See native_target_evidence_vii_a1.md. A targeted native helper supplement precedes final A6 contract. EVS identity approved by maintainer; development branch dev/v3.0.1. See native_research.md for target evidence gate. Existing four repositories remain frozen at shared_baseline.json. No change to their refs, release metadata or DS.

| Phase | Gate |
| --- | --- |
| VII-A | Native mechanisms, product contracts, exact target evidence, independent switches, persistence and authority; finalize configuration keys and acceptance before coding. |
| VII-B | Native per-slot vanity visibility, dyes, loadouts, native/mod slot UI and restoration. |
| VII-C | Functional vanity accessories/prefix, eligible slots, exclusions and permissions. |
| VII-D | Armor base/special/set effects and Mod item/slot compatibility. No standalone companions. |
| VII-E | Stats/HUD/Debug, Status Buff, SBM/LMC optional integration, bilingual config and API V1. |
| VII-F | Pinned automated checks, target Build + Reload and controlled manual/compatibility evidence. |
| VII-G | Source and cross-series review, evidence reconciliation and scoped core freeze. |
| Joint | SBM own status, all five providers, API V2 preserving V1, full DS reconciliation, release assets and final v4.1.1 gate. |

## Planned acceptance matrix (not executed)

| Scenario | Required observable |
| --- | --- |
| Master off / empty vanity | Native behavior unchanged; no new effect dispatch. |
| Each armor/accessory/Mod slot | Native button/hitbox; hidden vanity restores correct functional appearance, respects native hide setting, colors and dyes. |
| Three loadouts, save/reload | Stable per-slot persistence, absent/disabled slots and shared mod slots handled safely. |
| Equipment types and origin | Native and mod items in native and mod slots; switches and exclusions independent; native eligibility/difficulty honored. |
| Prefix/base/special/set | Isolated off/on and combinations; no EVS double-dispatch; exact unsupported cases reported. |
| Duplicate/互斥 | Native policy preserved; no custom dedup/rebalance; inspect duplicate callbacks and existing mod restrictions. |
| Wings/shoes/dyes | Native priority, correct restored visual state, no dye drift. |
| Equipment-generated Buff/projectile/entity | Ordinary eligible callback behavior, no additional EVS entity control, no repeat invocation; SBM integration check. |
| Calamity / The Stars Above | Representative armor/set/accessory effects, no universal compatibility promise. |
| Antisocial / Hidden Vanity / similar | Avoid double application; explicit supported coexistence or fallback. |
| OTC / MSL / SBM / LMC | Actual appearance then opacity, motion adjustment ordering, true Buff capacity and stats, server policy and trusted editor. |
| Host/guest/dedicated server | Unauthorized changes rejected; no client-only grant; reconnect, death, world and reload lifecycle. |
| Shared UI | EN/ZH, reduced UI scale, native icons, title/section/value colors, optional external attribution and warnings, standalone and API behavior. |
| Debug and evidence | Default off, bounded metadata, explicit diagnostics independent; current run logs, build and HJSON evidence, no ordinary-play substitute. |

All test counts remain unspecified until actual test source exists. Import canonical DS, adopt shared tools, then prepare phase-specific runner and checklist. Before final release resolve inherited r2e/r2f verification debt and native HJSON semantics/idempotence, preserve all five provider identities and assets. No release authorization.
