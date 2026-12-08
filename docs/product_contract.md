# EVM — Phase VII-A product contract

Status: scope approved by maintainer, exact native contracts and configuration IDs pending. No implementation acceptance.

## Identity and authority

Equipment & Vanity Manager / 装备与时装管理器 (EVM); internal identity EquipmentVanityManager, Both. Garnet Rose: native page #492C39 alpha 216, ordinary row #663B4B alpha 224, accent #F29AAE alpha 255; shared gold #E3C989, window #172238, border #BE9B4B, risk styles from canonical DS. Version 0.1.0 is the initial package, not collection milestone 4.1.0 or final release 4.1.1.

## Approved feature scope

| Contract | Planned behavior |
| --- | --- |
| Native armor vanity visibility | Individual head/body/legs buttons use native appearance, layout and input. Hidden vanity restores the native underlying appearance. |
| Native accessory vanity visibility | Independent per-slot control; respects native functional visibility and ordering, dye and visual compatibility. |
| Mod accessory vanity visibility | Per actual eligible slot, stable identity; no unsupported custom UI injection. |
| Functional vanity armor | Separate base attributes, special effects and additional set bonus controls. Exact native separability is a research gate. |
| Functional vanity accessories | Effects and prefix benefits independently configurable, using reviewed native paths. |
| Modded item effects | Separate control for Mod item effects; GlobalItem effects and native callbacks must be traced, not assumed separable. |
| Modded slot effects | Independent of item origin; use actual valid vanity slot, never infer from index alone. |
| Exclusions | Required specific armor and accessory item lists, preserving unloaded definitions; exclusion wins over opt-ins. Does not remove normal functional-slot effects. |
| Duplicate/compatibility policy | Native behavior, no EVM balance/dedup engine or repair of foreign code. Preserve native slot validity and original restrictions; prevent duplicate dispatch caused by EVM. Review explicit duplicates and mutually exclusive combinations. |
| Out of scope | No independent pet, light pet, minion, sentry or special-entity feature. Entities produced by ordinary eligible equipment callbacks are observed as integration side effects, not separately manipulated. |

All effect-granting switches default off; visible vanity default follows native; visibility and effect enablement are independent. ClientSide appearance/UI and ServerSide gameplay policy; singleplayer/server authorization, host/guest changes and unmodded compatibility must be validated. Do not invent client authority or packet protocol before source research. Do not rewrite actual equipment inventory to fake a functional slot. If a required effect category cannot be safely separated, document concrete limitations and obtain a scope decision before implementation; do not fabricate equivalent behavior by subtracting guessed stats.

## Proposed two-page layout (not serialized keys)

Client: General [i:509], Appearance [i:289], armor/accessory/Mod-slot visibility, appearance compatibility, Status display [i:395] (default-on native status once implemented), Diagnostics [i:3099] (default off). Feature-specific sections and icons to be checked against native assets and DS; omit redundant sections.

Server: General, armor base/effects/set bonuses, accessories and prefix, Mod item/slot compatibility, armor/accessory exclusions, authority/compatibility. Group parent switches before children. Keep risky effect-enabling options clearly described; no diagnostics switch here. Preserve native configuration save/reset, valid definitions and LMC permission filters.

## Shared presentation

Read current DS before implementation; reference MSL dual settings/permissions/statistics, OTC appearance classification/exclusions, SBM native HUD/Status Buff, LMC tooltip/controls. Use own accent for values, gold suffix, localized Status Buff title, cached compact summary with no redundant subtitle/self footer. SBM owns optional external source/warnings; known-provider tooltip capability and status index 4 proposed for integration. LMC read-only panel, safe config discovery, stable V1 schemas planned; V2 joint milestone. Explicit print and normal HUD independent of Debug Mode. No fake stats, API or Buff in scaffold.
