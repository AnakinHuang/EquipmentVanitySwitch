# EVS VII — Controlled acceptance contract

2026-12-08. Planned tests only, none executed. Counts will derive from actual test code. Test the pinned candidate, native target identity and exact loaded mod matrix. Use a disposable character/world and restore settings; no ordinary-play substitute. Each phase includes negative, boundary and lifecycle cases before freeze.

| Phase / case | Setup and action | Required observable |
| --- | --- | --- |
| B: vanilla UI | Inventory, ordinary/reduced UI scale; armor and accessory vanity, empty/filled, click at button and adjacent slot | Exact native texture/sound/geometry; one toggle per click; no item movement or mouse leak; disabled slots no misleading active control |
| B: custom UI | Additional Mod slots, scrolling/custom position, PreDraw veto, gamepad | Native layout and input preserved; unsupported custom paths do not expose a broken control |
| B: appearance | Distinct functional/vanity item each row, hide/show, functional accessory hide combination | Native underlying appearance restored; other rows unchanged; actual items unchanged |
| B: exceptional visuals | Stacked hats, boots, wings, visible sets, dyes, transforms, armor dust/sound, head portrait, OTC | No hidden vanity contribution for supported paths; row dye retained; native functional visuals and actual flight unchanged; map uses correct head; no claim foreign draw layers universally supported |
| B: existing nonvisual | Music box, bobber, native tile and other ordinary vanity behavior, foreign UpdateVanity | Native unrelated effects not removed or repeated; mixed/unsupported visual behavior documented |
| B: persistence | Three loadouts, empty slot then item, save/reload, uninstall/reinstall Mod slot, shared slot | Hidden-only preferences stable; default visible; actual slot identity not numeric load order; no native save corruption |
| B: networking | Host+guest, own toggle, switch loadout, disable master, reconnect, malformed/oversized/spoof request | Only sender's effective cosmetic snapshot changes; valid peers see correct wearer's appearance; rejected packets have no effect; native fallback before snapshot; no stat grants |
| C: native eligibility | Locked expert/master rows, air, wrong kind, disabled master/category, excluded item | No extra grant; existing functional item untouched; correct eligible item grants only permitted phases |
| C: accessory effect/prefix | Four combinations of independent effect and prefix toggles; vanilla/Mod prefix | Each native phase once, correct derived attributes, no extra callback from disabled category |
| C/D: Mod callbacks | Native item with GlobalItem, Mod item, both in native/Mod slots; Mod gates independent | Category + callback + slot conditions enforced; foreign callbacks dispatched only in scope; no claims of splitting callback internals |
| C/D: slot ownership | Default/overridden Mod slot, disabled/shared/conflicted slot, loadout swap | No whole-slot replay, unsupported custom override no extra grant; native callback retained |
| D: base/special armor | Matching slot, direct defense/lifeRegen, special item, independent toggles and exclusions | Direct stats and actual special effect boundaries; normal armor unchanged; no leaked context |
| D: extra armor set | Real functional set plus full eligible vanity set; different and identical combinations; incomplete/excluded; vanilla/Mod | Native functional pass retained, extra valid set dispatch once, no fake mixed set, correct description and supported effects; no inventory swaps or custom balance policy |
| D: interactions | Wings/shoes, damage/regen/defense, MSL, equipment-produced Buff/entity, SBM | Native order and owner guard; no EVS duplicate execution or separate companion handling |
| B–D: compatibility | Antisocial/Hidden Vanity/similar overlapping capability, Calamity and The Stars Above representative items, unsupported tML | Specific coexistence or documented fallback, no double grants; no target mismatch partial hooks; reload/unload clears state |
| E: shared presentation | EN/ZH, actual two pages, native and LMC, debug off/on, standalone HUD/status, full buff slots | DS order/icons/colors, safe controls/permissions, truthful rows, local title no redundant subtitle/self-footer, native action and SBM panel integration as applicable |
| F: joint target | Actual supported target, client/server, host/guest, dedicated and reconnect, current 5-repo pins | Builds, applicable tests, logs, raw pre/post HJSON, verified scope; inherited r2e/r2f evidence debt remains separate until completed |

Phase-specific pure-policy tests should cover native key mapping, shared/per-loadout names, default-visible fallback, malformed and bounded save/snapshot data, eligibility precedence, exclusion, independent effect plan and dispatch identity, reentry prevention, hook preflight/rollback, missing mod state and cache invalidation. Target compile and integration tests are separate. Use the existing DS Sync/Build + Reload/controlled manual/Export workflow with pinned HEAD and actual suite counts; no new probe for already reviewed IL unless implementation exposes a specific missing anchor. No new release authorization.

VII-A acceptance is the evidence and design gate, not the functional gate. No C# runtime source has been implemented or validated in this phase.
