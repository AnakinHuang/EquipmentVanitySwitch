# EVS E.4 Full Functionality Mode — release-blocking target acceptance

> Historical record. The versions, defaults and test status below apply to that stage. For current behavior, see the [player guide](../README.md), [release notes](../RELEASE_NOTES.md) and [development standard](development_standard.md).
>
> 以下记录保留了当时的版本、默认值和测试进度。当前行为和开发要求请以上面的使用说明、发行说明和开发规范为准。

Status: source candidate only. No target test, actual numerical parity, build, package or publication is asserted. Canonical DS 3c607d630646b8a0c0f1929ae69d2d3446e83ad3 unchanged.

## Behavioral reference

JavidPack Antisocial 1.7, public source commit c5966d985123e0beeb80da4a9c6c94adb15ad277: Antisocial.cs, Config.cs, build.txt. Independent behavior-based implementation; upstream repository has no declared license, not redistribution of source. ATS has no cosmetic preference packet. Public tML 1.4.4 AccessorySlotLoader methods distinguish enabled-only (ATS) from specific shared-slot conflict check (Standard).

## A/B protocol

Use a disposable copy of the same character and world, exact same tML binary, dependencies, provider versions, configs, equipment, item prefixes, difficulty, loadout, buffs and reproducible environmental state. Run A with ATS only (SocialArmor=true, SocialAccessories=-1, ModdedAccessorySlots=true); B with EVS only (functional master and every matching effect/permission on, native/Mod unlimited, no exclusions, Full Functionality Mode on, extra Mod callbacks on). No concurrent ATS in equivalence comparison. Preserve normal tML load order; document differences in provider callback order caused by replacing a mod. If reproducible numerical differences remain, diagnose actual callback sequence and source instead of claiming equality. Do not compare uncontrolled random DPS as deterministic equality.

Collect identical observation point after native equip and set updates, using same trusted player inspector / explicit capture. Capture original/current character snapshots and stable per-damage-class modifiers (base, additive, multiplicative, flat or native totals), crit, speed, defense, life/mana, regen, minion/sentry limits, movement/jump/flight and any relevant Mod DamageClass / set flag. Compare deterministic integer and floating values exactly, except demonstrated representational error with justification. Record actual values, not invented examples. Preserve logs for native row prefix/item type, call ordering and counts; logs are not a substitute for measured stats.

## Required cases

| ID | Scenario | Acceptance |
| --- | --- | --- |
| P1 | Native-only full gear, prefixes, duplicate types/references in separate rows | Same deterministic attributes and native calls |
| P2 | Native finite 0,1,3,7; empty/locked/expert-only rows; full native unlimited | ATS first N physical rows, correct first/functional pass gates, no hidden cap |
| P3 | Mod slots including enabled, disabled, shared/conflicted and custom providers | Full uses native ATS enabled handler and per-slot phase order; no unsupported extra veto |
| P4 | Same and distinct armor sets, partial, empty, mixed items, Mod callback combinations | Whole native second pass; no duplicate rewards filtered; references and setBonus restored even on failure |
| P5 | Calamity full-endgame gear, vanilla prefix rewrite, Platinum/Chlorophyte and Mod classes | Attribute and behavior parity, no workaround hard-coded to inferred stats |
| P6 | Multiple wings/shoes and explicit EVS opt-outs | Enabled all: ATS parity; disabled categories/limits/exclusions honored independently |
| P7 | Selective-only requests with native target unsupported | Only requested available effects; no silent full grant; direct complete route still usable |
| P8 | Standard vs Full live transition; ordinary equipment and verified simultaneous ATS ownership | Exactly one EVS dispatcher; distinct ownership remains; no accidental double provider |
| P9 | Visibility on/off with unchanged equipment; native and Mod wings/boots/dyes, remote/host | Functional attribute invariant, independent visual behavior; document any native callback-dependent appearance limitation |
| P10 | Reconnect, loadout, player replacement, malformed cosmetic frame, host/guest/dedicated | Existing schema and native authority unchanged; no stale pending state or invalid array access |
| P11 | 46 V1 rows, standalone HUD/LMC/SBM Panel/native hover, full slots, localized text | Actual state, no fake zero, external ownership, selective unavailable, independent armor/set observations, native hover and right-click separate |
| P12 | Debug off/on, explicit Print, language switch, many slots | No automatic chat, bounded raw logs, no localization-driven fingerprint, actual failure preserved |
| P13 | Full unchanged set text reference and unavailable hook observation | No invented independent description/loader count; Standard retains full captured text; normal setBonus unchanged |
| P14 | Official icon, complete joint preflight/build/reload, localization normalization | Correct 30px asset, all five reviewed exact heads and DS, no publication before real evidence |

## Automation and evidence

Historical VII runner is pinned to a previous source chain and must not be used as a current gate. Current E.4 test manifest will be consumed by the joint runner, which verifies reviewed HEAD/parent, DS/checker and HJSON snapshots, runs exact source suites and native assembly fixtures, then exports actual target evidence. Historical accepted counts remain separate. Isolated C# stubs verify orchestration with fake native methods, not actual Terraria effects, IL compatibility, mod ordering or numerical parity. Real target binary and A/B are indispensable. No intermediate local build or publication required before LMC individual review.

## Known bounds

Standard remains the reviewed selective/guarded route; Full shares the public lifecycle entry and native calls, not Standard's plan/identity vetoes. Full calls with explicitly disabled Mod callbacks may need verified selective hooks. Full mode native callbacks may change items or gameplay state just as ATS does. The same unchanged string reference from a second pass is not proof of a new description; direct whole pass is not blocked when its observer cannot install. Cosmetic packets are unchanged, no new reliability manager. Official EVS icon pending.
