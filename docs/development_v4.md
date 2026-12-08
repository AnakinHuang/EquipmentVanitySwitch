# EVS development — v4.1.0 to v4.1.1

Current: VII-A native evidence review and product design complete (14/14 + 16/16 evidence checks); VII-A-r1 shared foundation source candidate committed, VII-B ready for implementation. See native_target_evidence_vii_a1.md, native_target_evidence_vii_a2.md, product_contract.md and acceptance_contract_vii.md. Exact hook and effect feasibility are phase gates; no equipment runtime or target build yet. Existing four core feature baselines remain frozen; shared foundation changes are scoped candidates.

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

## VII-A maintainer clarification (2026-12-08)

Native duplicate/mutual-exclusion and effective set identity rules are now explicit; native reuse prioritized over a new balance engine. Server-side protection option default on, host/operator-controlled, may permit trusted guest ordinary edits when off. Shared welcome format awaits approval; cross-series implementation not started. See product_contract.md and acceptance_contract_vii.md. No runtime edits, no new tests or release authorization.

## Shared convenience approval and slot-provider expansion

Maintainer approved the welcome format and the default-on server protection contract, with discretion to choose simpler evidence-backed implementation. Extra Accessory Slot and More Accessories added to reference and controlled compatibility matrix; Antisocial coexistence must not double grant. Shared runtime changes and canonical DS synchronization are a separate scoped series gate, not a VII-A feature acceptance.

## VII-A-r1 — shared foundation source candidate

The approved default-on local welcome and native server permission pages are now implemented as scoped foundation only. No visibility, equipment effects, statistics, HUD or packet behavior is advertised. Welcome currently points only to existing native settings; add truthful actual inputs when VII-B/E implements them. Read-only GetServerConfigGuestEditV1 is the shared series editor capability, not an equipment/statistics API. This is a source candidate; target build, native localization, permission and joint acceptance remain pending.

Canonical five-mod DS b3524bf71b317dd1cb01977d52721b456a51c1da synchronized; historical standard restored in EVS. Shared checker and bootstrap pins updated; latest actual target acceptance remains pending.

## VII-B1 — pure slot identity and hidden-only preference model

Start implementation with no Terraria-dependent hooks or calls. Native vanity indices 10–19 map to logical rows 0–9 within one of three loadouts. Mod slots use exact ordinal FullName plus shared (-1) or per-loadout identity; no persisted dynamic slot index. Unknown valid Mod names survive save restoration; actual provider availability/eligibility is a later native-boundary decision. Default visible; hide/show affects only its key. Snapshot copies are deterministic; restore validates schema, three masks, legal low ten bits, Mod keys, duplicate identity and bounded persisted input before replacing state. Bounds (512 name characters, 4096 persisted Mod keys) protect malformed data, not a gameplay slot count. Do not silently truncate state; integrate safe save handling in VII-B2. Pure model does not serialize to TagCompound, inject UI, change appearance, send packets or grant effects yet.

Added an independent .NET 8 console test project under docs/tests, linked directly to the actual policy source (not a Python reimplementation), excluded from the mod project and runtime package. 31 named assertions, pending execution on the target development machine: `dotnet run --project docs/tests/VanitySlotPolicyTests.csproj`. No target build or runtime acceptance. Next: actual native ModAccessorySlot identity/storage and validated UI/appearance hook preflight against VII-A1/A2 evidence; then per-character TagCompound and scoped cosmetic sync. No forced broad detours or item-array swap.

## VII-A-r1 / VII-B1 acceptance and VII-B2a candidate (2026-12-08)

Maintainer sign-off: scoped runtime checklist 29/29, Build + Reload 5/5. R2 Sync actual tests: 12 normalizer + 4 bootstrap + 31 C# policy = 47/47; five checkers and pinned DS/HEAD verified. Final Export archive VII_A_r1_B1_r2_20261208_174722_764303_export_20261208_180404_079529.zip, SHA256 71522119f9438417efa803857f8053fcdc8ca5830aab5ca2cae311b205e1f4d3, CRC valid. Export strict REVIEW_REQUIRED: 0/10 raw HJSON identity, all ten actual diffs manually reviewed (CRLF, redundant punctuation quotes, SBM blank lines); no semantic changes observed. Five DS exact, only HJSON dirty. Actual client log includes completed loads and local package selection; not globally clean (SurgeProtector obsolete hook, Wikithis call errors, series and other unload/asset warnings). No assembly hash attestation or dedicated-server test evidence. SBM welcome right-click correction, series colors/status integration and final ten-file raw idempotence remain scoped follow-ups. Only EVS's two reviewed HJSON canonical forms are adopted in this commit (LF repository storage); no other repository changes or repeat of prior accepted tests.

VII-B2a uses public native identity at the actual player boundary: reviewed tML source fbc5776fd3a0bb1072bfb51c5d3e4da3a9ea5832, ModType.FullName is Mod/Name, ModAccessorySlotPlayer.SlotCount includes unloaded slots, LoadedSlotCount excludes them, vanity offset uses actual total, HasEquipmentLoadoutSupport is a reload-only property. Do not persist loader index. Native resolver is identity only; eligibility/PreDraw/shared conflict decisions remain in reviewed native branches in B2b/B3. No new slot scanning, private Hook, packet, setting, UI or effect grant. Target build and callsite validation remain pending; property exceptions or incompatible custom provider handling must fail closed at future callsite. Native cached shared semantics and actual target API compatibility need targeted confirmation where needed, not a fresh broad IL probe.

Character ModPlayer stores versioned hidden-only native int[3] masks plus bounded list of stable names/loadout keys using native TagCompound. Missing data is visible, unsupported/invalid payload is preserved opaque and read-only (no silent overwrite); strict shapes, full signed masks, duplicate validation and copied state. 4096 bound applies to hidden Mod preferences only, not slot availability; write/read count consistent, deletion frees capacity, native masks independent. Deep clone avoids sharing a mutable reference between characters. No item array writes. Candidate pure test suite now 44 named assertions (31 existing + 13 new), pending actual execution. Actual TagCompound serialization and character lifecycle/identity need separate native acceptance once a real toggle exists; no temporary fake UI or fabricated test claims. Next B2b native-boundary preflight / B3 scoped input and visibility; verify slot-level native eligibility and safe cosmetic owner sync before enabling functionality.

## VII-B2a scoped acceptance — 2026-12-08

Accepted source: 55e750a2bb6662110a5c57554054f333ce175f73. Maintainer confirmed all six scoped scenarios (Sync, EVS Build + Reload, world entry, save/reentry, three loadouts, unchanged native/Mod equipment/appearance). Actual Sync: normalizer and checker pass, 12 normalizer tests + 4 bootstrap tests + 44 C# policy assertions = 60/60. Both ZIP CRC checks passed; Sync report identical in both archives. Sync archive VII_B2a_20261208_181615_322684.zip SHA256 e40942e989d71d2e84cca381905639a7d99f12a38ad14c1b7758262ee3bf09ef. Export archive VII_B2a_20261208_181615_322684_export_20261208_182000_430952.zip SHA256 0ba7dd182740cb1f72d7433a8a1c2c9db6ad93151d8e0bca7208c04e746958bf. Export PASS_RAW_IDENTITY: both HJSON files and DS byte-identical before/after; tracked worktree clean, pinned HEAD unchanged. Both historical local HJSON files classified PINNED_TARGET_MATCH during sync, no recovery authorization required. Client log SHA256 61f0e74cc0353a6c7cb4bcc7e3bc4b3bc62978b4fe155003bab5d59850f634be independently matched archived bytes; log records EVS build, packaging and reload. Not an assembly hash attestation, actual nonempty preference storage roundtrip, native hook, multiplayer or final five-mod release acceptance.

Maintainer clarification: SurgeProtector obsolete-hook and Wikithis call errors are known external-mod issues, previously attributed, not EVS or series regression evidence by themselves. Keep original logs and investigate new attributable failures; do not claim globally clean logs. Series assembly unload warnings remain distinct from these known third-party issues. Missing icon_small.png and other planned visual assets are deferred to final coordinated artwork phase at maintainer request; do not insert placeholder visuals or block the current feature milestone on artwork alone.

Localization Integrity V2: canonical DS b3524bf71b317dd1cb01977d52721b456a51c1da already defines the governing policy in sections 4 and 9. Development acceptance separates source integrity, semantic localization integrity and raw byte evidence. Treat demonstrated equivalent native formatting as FORMAT_ONLY and accepted; no repeat build, corrective revision or restoration loop solely to force bytes identical. If equivalence has not been established, preserve before/after evidence and review actual diffs; accept reviewed native output in a scoped localization-only commit (no blanket git add or reset). Block unexpected semantic/key/translation/placeholder/rich-text changes and malformed/colliding keys. Prefer native tML as canonical output; a full LocalizationLoader recreation is not required. A target-compatible semantic comparator and AcceptLocalization automation remain planned, not implemented/validated by this run. Until then use explicit human review, not an unverified regex parser or automatic semantic PASS. Final ten-file Strict and native idempotence remain release-only requirements (or explicit diagnostics). Existing shared DS requires no new revision for this clarification. No rebuild for this documentation-only record.

Next VII-B2b: native eligibility and scoped hook preflight using reviewed A1/A2 evidence, then B3 actual native visibility/dye contribution and owner cosmetic synchronization. Do not repeat broad research, already accepted B2a tests, or other four providers' builds without a relevant source change. Actual nonempty TagCompound persistence, character separation, absent/reinstalled Mod slot, shared/per-loadout and custom-slot behavior remain planned native acceptance scenarios.
