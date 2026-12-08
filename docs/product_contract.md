# EVS — Phase VII-A product contract

Status: maintainer-approved scope; VII-A target evidence accepted, design contract set below for implementation. Exact hook feasibility and functional acceptance remain phase gates.

## Identity and authority

Equipment & Vanity Switch / 装备与时装切换器 (EVS); internal identity EquipmentVanitySwitch, Both. Garnet Rose: native page #492C39 alpha 216, ordinary row #663B4B alpha 224, accent #F29AAE alpha 255; shared gold #E3C989, window #172238, border #BE9B4B, risk styles from canonical DS. Version 0.1.0 is the initial package, not collection milestone 4.1.0 or final release 4.1.1.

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
| Duplicate/compatibility policy | Native-equivalent functional eligibility: retain native duplicate and mutually exclusive accessory checks (including wings), existing functional slots take priority, extra candidates follow native order. Reuse native checks where applicable; keep conflicting items in their vanity slots and skip extra functional grants. Do not add a custom balance engine or repair foreign code. Identical effective armor sets must not grant a second set bonus; independent eligible sets may use reviewed native recognition/dispatch. |
| Out of scope | No independent pet, light pet, minion, sentry or special-entity feature. Entities produced by ordinary eligible equipment callbacks are observed as integration side effects, not separately manipulated. |

All effect-granting switches default off; visible vanity default follows native; visibility and effect enablement are independent. ClientSide appearance/UI and ServerSide gameplay policy; singleplayer/server authorization, host/guest changes and unmodded compatibility must be validated. Follow the owner cosmetic / server policy contract below. Do not rewrite actual equipment inventory to fake a functional slot. If a required effect category cannot be safely separated, document concrete limitations and obtain a scope decision before implementation; do not fabricate equivalent behavior by subtracting guessed stats.

## Two-page layout and intended serialized keys

Client: General [i:509], Appearance [i:289], armor/accessory/Mod-slot visibility, appearance compatibility, Status display [i:395] (default-on native status once implemented), Diagnostics [i:3099] (default off). Feature-specific sections and icons to be checked against native assets and DS; omit redundant sections.

Server: General, armor base/effects/set bonuses, accessories and prefix, Mod item/slot compatibility, armor/accessory exclusions, authority/compatibility. Group parent switches before children. Keep risky effect-enabling options clearly described; no diagnostics switch here. Preserve native configuration save/reset, valid definitions and LMC permission filters.

## Shared presentation

Read current DS before implementation; reference MSL dual settings/permissions/statistics, OTC appearance classification/exclusions, SBM native HUD/Status Buff, LMC tooltip/controls. Use own accent for values, gold suffix, localized Status Buff title, cached compact summary with no redundant subtitle/self footer. SBM owns optional external source/warnings; known-provider tooltip capability and status index 4 proposed for integration. LMC read-only panel, safe config discovery, stable V1 schemas planned; V2 joint milestone. Explicit print and normal HUD independent of Debug Mode. No fake stats, API or Buff in scaffold.


## VII-A6 — implementation contract (2026-12-08)

These are intended configuration IDs, not implemented or advertised capabilities. Keep the parent/child gates explicit in both languages. All fields use native config, not private serialized duplicate state. Config page names EVSClientConfig (ClientSide), EVSServerConfig (ServerSide). General [i:509], Appearance [i:289], StatusDisplay [i:395], Diagnostics [i:3099]. Feature-specific icons selected from actual target native assets during UI implementation; no guessed IDs. Server options that grant additional effects are gameplay/balance choices, not automatically experimental risk; actual unsafe/experimental paths must use DS warning style or remain unsupported.

| Client ID | Default | Contract |
| --- | --- | --- |
| EnableVanityVisibility | true | Master for owner's native/Mod vanity visibility controls and effective hiding; off restores native appearance, retains preferences. |
| ControlArmorVanity | true | Armor vanity controls and hiding, head/body/legs independent. |
| ControlAccessoryVanity | true | Native vanity accessory controls and hiding. |
| ControlModSlotVanity | true | Supported Mod vanity controls and hiding. |
| ShowStatusBuff | true | Later VII-E native real slot, local only, independent of gameplay switch. |
| DebugMode | false | Local final Diagnostics, bounded change/fallback summaries in chat and client.log; explicit stats independent. |

Client order: General (master), Appearance (three domain switches), StatusDisplay, Diagnostics. Window layout remains separately stored following MSL/OTC; no external source toggle because EVS is provider not aggregator. Native checkbox per actual slot; no list of individual slots in config. Visible by default, empty-slot preference retained; disabled/unavailable controls do not consume native input. Local appearance controls do not disable rendering of another wearer's synchronized state.

| Server ID | Default | Contract |
| --- | --- | --- |
| RestrictServerConfigChanges | true | Host-only remote changes when enabled; trusted active guests may request ordinary changes when disabled; protection itself remains host/operator-controlled. |
| EnableFunctionalVanity | false | Master, off means zero EVS extra grants; native effects untouched. |
| EnableArmorBaseStats | false | Direct Item.defense and Item.lifeRegen only, native or Mod armor in matching eligible slot. |
| EnableArmorSpecialEffects | false | Additional per-piece native special effects, with Mod equip/info callbacks only if EnableModEquipmentEffects. |
| EnableArmorSetBonuses | false | Extra eligible full vanity triple, native recognition; Mod set callbacks additionally gated by EnableModEquipmentEffects. No fake mixed set. |
| EnableAccessoryEffects | false | Native accessory equip+functional effect phases (including accessory direct stats), Mod equip/info/accessory callbacks only if EnableModEquipmentEffects. |
| EnableAccessoryPrefixes | false | Independent native and Mod prefix callbacks via native prefix path; does not depend on accessory effects. |
| EnableModEquipmentEffects | false | Modifier to enabled armor special, armor set and accessory effect categories. Allows ModItem and GlobalItem equipment callbacks for those extra grants, including GlobalItem on vanilla items; no arbitrary splitting inside a callback. Does not gate Mod prefix effects, native stats, existing normal equipment or ordinary UpdateVanity. |
| EnableModSlotEffects | false | Independent additional permission for functional grants in supported Mod vanity slots, regardless of item origin. Category/prefix gates still required. |
| ExcludedArmor | empty | ItemDefinition list, stable identity, no extra grants from listed armor and no extra set containing excluded piece. |
| ExcludedAccessories | empty | ItemDefinition list, no extra equip/prefix grants from listed accessory. |

Server order: General (protection, master), ArmorEffects (3), AccessoryEffects (2), ModCompatibility (2), Exclusions (2). Add RestrictServerConfigChanges (ServerSide, default true) in General before the effect master. Enabled restricts remote changes to the recognized host; disabled allows active authenticated guests to request ordinary changes through native server validation. Only the host or offline server operator may change this protection itself; inspect the current accepted policy, never the proposed flag as authority. No direct client mutation or bypass of reload/validation rules. LMC must not bypass safe discovery or server permissions; exclusions use native complex controls unless actually supported. Preserve disabled child values and unresolved item definitions. Master/category/slot gates precede all extra effect calls. Visual state never grants or denies gameplay stats; pass effective vanity hide to additional functional path only for actual visual semantics, not invent a stat effect from a cosmetic preference. Some native/Mod accessory callbacks mix hideVisual with other effects; record behavior and retain native semantics rather than force universal visibility-independent callback behavior.

## Native integration and persistence

- Separate visibility subsystem, effect eligibility/dispatch, persistence/networking, diagnostics/statistics and integration; no dependency on four other mods. Start with pure slot keys and policy tests. Target-specific patches validate exact assembly identity, method signature and all required anchors before activation. Install/undo groups atomically for each coherent capability, no partially enabled UI that promises failed appearance. Revert hooks and clear transient state on unload. Avoid arbitrary global detours. No repeated native update or foreign callback on hover.
- Save per-character hidden-only preferences: 3 loadouts of 10 logical native rows (armor 0..2/accessory 3..9), Mod full slot name plus shared/per-loadout key. Map slot index only at native boundary. Default visible, retain absent Mod keys, validate lengths/types and loadout; version save schema. No inventory, original hide array, equipment loadout or item data rewrites. Apply changes at next native update; no forced whole-player update.
- Cosmetic sync: owner sends effective current loadout hidden native mask and bounded known Mod slot identities, never arbitrary player identity or item/effect data. Server derives player from sender, validates player/session/slot ownership, sizes/counts/schema, rate-limits and relays only accepted snapshot. Initial join/reconnect/loadout switch/master/domain change and actual preference change trigger snapshot; no per-tick packets. Receiving peers store per-player remote snapshot, clear on disconnect/world/unload; before valid state, use native visible fallback. No remote persistence. Exact packet IDs and native join/send order to be verified during VII-B; no custom stat sync or client request to grant effects. Both-side requirement follows tML loader negotiation; no promise that uninstalled clients can join. ServerSide ModConfig governs extra effects under normal Terraria simulation ownership.
- Functional additions: ordinary armor 10..12 and accessories 13..19 mapped to native logical counterparts; validate actual slot and item eligibility/difficulty; custom Mod slots that replace base effects only receive supported, explicitly reviewed paths, otherwise no EVS grants. Reuse native accessory eligibility and mutual exclusion, including duplicate types and wing restrictions, before extra equip/prefix grants; functional slots have priority, then deterministic native vanity ordering. Do not move or destroy items or add extra balance rules. EVS must not dispatch the same logical slot+phase twice. A reliable native recognition identity is preferred for identical set bonuses; do not guess Mod set identity from display text or build a catalogue of armor effects. Follow native order and owner checks; exclude before dispatch; maintain normal functional slots unchanged. Other functional-vanity mods: do not automatically stack; identify actual overlapping capability and choose documented no-extra-grant fallback if unsafe. Other visibility mods: conflicting group disabled, not broad unload of foreign hooks.
- Native set plan and mixed visual limitations in native_target_evidence_vii_a2.md. A required category that cannot be safely supported is an explicit implementation blocker, not a silently omitted option. Final implementation can adjust field names/section placement before first serialization if documented with exact evidence. No balance engine, no independent summon/pet effects.

## Shared integration

Use DS stable five-string rows, copied cached snapshots, requested/effective/unsupported distinct; do not invent row counts yet. Planned EVS Panel Mode index 4, exact reviewed local tooltip capability only after SBM integration audit; EVM/EVS not currently admitted by existing SBM known-provider palette/tooltip mapping. Future scoped joint change adds EVS accent/identity and native tooltip admission, never a broad whitelist. LMC read-only attachment and safe scalar configs under native authority; standalone HUD and native status remain independent. Public V1 schema frozen in VII-E, V2 only joint. Official icons later from fixed masters. Canonical four-mod DS remains unmodified until planned five-mod reconciliation.

## VII-A refinement — native equivalence and shared convenience (2026-12-08)

Maintainer clarified duplicate/wing/set behavior: native functional constraints, not unlimited effect stacking. Prefer mature-mod implementation patterns and native methods, with scoped gates only where necessary. Antisocial's direct grant calls are a reference; its temporary armor swap and full UpdateArmorSets replay are not accepted as inherently safe. VII-D must first investigate reusing native set recognition and effect branches; identical effective set bonus runs once, and a distinct eligible vanity set can use native semantics if separable. Do not reproduce a hardcoded per-armor effect catalogue. Native restrictions apply to extra functional eligibility, not vanity placement or appearance. When a native constraint cannot be safely evaluated for a foreign/custom slot, document fallback rather than inventing permissive behavior. The planned shared server configuration protection also applies to existing Both-side mods and future applicable mods; cross-repository implementation and LMC allowlisted policy-aware UI require scoped joint review, including dedicated server operator access. Welcome format approved: one local chat message per mod per entry, [MOD] and current-language title prefix in its accent, gold title suffix, actual Mod.Version, brief welcome and truthful useful feature/tool hint. ShowWelcomeMessage is client-local default-on under General, independent of Debug; no server broadcast. EVS adopts it when the shared presentation is implemented; do not advertise unimplemented tools. Not implemented or accepted yet. Canonical DS remains pinned until the scoped cross-series implementation and synchronized standards update are verified.

## VII-A-r1 adoption

ShowWelcomeMessage (ClientSide General, default true) and RestrictServerConfigChanges (ServerSide General, default true) are foundation source candidates. All other keys above remain planned until their owning phases implement them; the welcome must not list unavailable features. The final entry-guide order is left click, right click, other mouse action, functional binding, print binding, ordinary commands, settings. Native GetAssignedKeys supplies real bindings; no hardcoded defaults. Suppress disabled/unbound/unimplemented entries, not merely temporarily hidden surfaces. The permission capability does not supersede native server validation. No target acceptance yet.
