# Native research — VII-A initial findings and required probes

> Historical record. The versions, defaults and test status below apply to that stage. For current behavior, see the [player guide](../README.md), [release notes](../RELEASE_NOTES.md) and [development standard](development_standard.md).
>
> 以下记录保留了当时的版本、默认值和测试进度。当前行为和开发要求请以上面的使用说明、发行说明和开发规范为准。

## Design decision — Antisocial-style native dual equipment (2026-12-09)

The Antisocial 1.7 implementation is the accepted behavioral reference for the dual-equipment feature. EVS independently implements the same native behavior: vanity armor piece grants use native grant APIs, and the vanity armor set is evaluated by a second Player.UpdateArmorSets call from ModPlayer.PostUpdateEquips after swapping armor[0..2] with armor[10..12] so vanity armor occupies the functional rows. Exact equipment references, head/body/legs and setBonus are restored in finally. The native method and its ModItem/GlobalItem loader decide which effects run.

Do not retain the superseded VII-D design that selected one of 54 IL groups, rejected same-region or identical sets, or deduplicated callback identities. The only overlapping-provider guard is to avoid running EVS vanity armor effects when Antisocial's SocialArmor option already owns that capability. EVS exclusions, server authority, the Mod callback gate and D1's independent piece-effect controls remain. The Antisocial repository has no declared license; EVS does not copy its source and independently implements the behavior against tModLoader APIs. This current decision supersedes earlier research notes below where they disagree.

## VII-D2c — native set-bonus tooltip presentation (2026-12-09)

Pinned tML source fbc5776fd3a0bb1072bfb51c5d3e4da3a9ea5832 confirms the supported path: Main.MouseText_DrawItemTooltip_GetLinesInfo appends Terraria's SetBonus line from player.setBonus for item.wornArmor; ItemLoader.ModifyTooltips then converts the full list into native TooltipLine entries. EVS preserves the ordinary player.setBonus and appends a separate GlobalItem.ModifyTooltips line for the captured second-pass description. No Main detour, setBonus concatenation, or repeated set callback is needed.

The presentation sample is local-only and bound to the exact player, loadout, current vanity armor item stamps, current server options and a short freshness window. It is published only after the native second pass completes and cleared when that pass is unavailable, disabled, stale, or the world unloads. The Mod hint reports whether EVS permits the ItemLoader ModItem/GlobalItem callback dispatch; it does not claim that a particular callback actually ran. The optional gold Source Mod footer lists the owning Mods of the displayed vanity armor pieces (or Terraria vanilla content), preserving their native display-name Rich Text. Client-local ShowSourceMod defaults on under Appearance and hides only that footer, never the description or callback hint.

This is a scoped tooltip aggregation surface; EVS's statistics API remains a provider surface.

This is a research record, not an approved hook design. Prior source reads use exact Git references; the actual installed tML assembly still needs identity and IL verification before any private hook. Target tML 1.4.4 Stable, previous reviewed source reference fbc5776fd3a0bb1072bfb51c5d3e4da3a9ea5832.

## Pinned native evidence

- [Player.cs.patch](https://github.com/tModLoader/tModLoader/blob/fbc5776fd3a0bb1072bfb51c5d3e4da3a9ea5832/patches/tModLoader/Terraria/Player.cs.patch), blob 792c0b6c516a343c90afdb66f5d1bbf9449de69e. Native functional accessory loop calls ApplyEquipFunctional, followed by PlayerLoader.UpdateEquips. GrantArmorBenefits ends in ItemLoader.UpdateEquip; ApplyEquipVanity ends in ItemLoader.UpdateVanity. UpdateArmorSets calls ItemLoader.UpdateArmorSet using the functional armor triple. Thus armor base/special/Mod effect toggles cannot be assumed independently separable by simply calling these methods. ApplyEquipFunctional rejects inappropriate expert/master items; earlier grants must also respect native eligibility. The visibility pipeline has distinct functional and vanity passes.
- [ModAccessorySlotPlayer.cs](https://github.com/tModLoader/tModLoader/blob/fbc5776fd3a0bb1072bfb51c5d3e4da3a9ea5832/patches/tModLoader/Terraria/ModLoader/Default/ModAccessorySlotPlayer.cs), blob 3d25a12606faf6bf8d1e59fb22cb2e7eae7ee33f. Separate functional/vanity visibility, dye passes and per-slot usability. Verify loadout-specific conflicts and player context; slot loader properties can depend on current player.
- [ModAccessorySlot.cs](https://github.com/tModLoader/tModLoader/blob/fbc5776fd3a0bb1072bfb51c5d3e4da3a9ea5832/patches/tModLoader/Terraria/ModLoader/ModAccessorySlot.cs), blob 3e60839782c09c35d20b055c8183b09a35ce5cef. Separate FunctionalItem, VanityItem, DyeItem; default ApplyEquipEffects handles functional benefits plus vanilla vanity processing. Do not call entire slot callback twice to activate vanity. Review custom overrides and skip unsupported contexts.
- Stable API: https://docs.tmodloader.net/docs/stable/class_player.html ; https://docs.tmodloader.net/docs/stable/class_mod_accessory_slot.html ; https://docs.tmodloader.net/docs/stable/class_accessory_slot_loader.html ; https://docs.tmodloader.net/docs/stable/class_item_loader.html . Public reference pages are useful but not installed assembly proof.

## Mature mod research (reference only)

- [Antisocial 1.7](https://github.com/JavidPack/Antisocial/blob/c5966d985123e0beeb80da4a9c6c94adb15ad277/Antisocial.cs), blob 8032a1f7050490ba72aefe200843622611e08ade. Behavioral reference for native grant calls and the second native UpdateArmorSets pass. Current EVS implementation uses the same player-visible behavior with exact reference restoration, EVS exclusions/configuration, a Mod callback gate and diagnostics; it does not copy or redistribute Antisocial source.
- [HiddenVanity](https://github.com/direwolf420/HiddenVanity/blob/3032bc59abc57a6d4d5d3123ac3df2775635f8b5/HiddenVanity.cs), blob a408a93fc8909d0972e0524670ff5c9da4346cdd. Native appearance state restoration and multiple hooks; useful reference, not target-compatible implementation proof.
- [ArmorSocial](https://github.com/doombubbles/ArmorSocial/blob/ff11661bae74386be58c2636e948a1a5108f71b9/ArmorSocialPlayer.cs), blob 1b5534fdde761ed1780e7c0299261c89e056c8f1. Old interface, category split reference only.
- Hideable Vanity Accessory Slots: behavioral reference; actual source not verified. No third-party runtime code copied; license audit needed for reuse.

## Before VII-B/C/D implementation

1. Record exact target tML identity and inspect native ItemSlot draw/hitbox/input, hover, vanilla/mod slot contexts, loadout switching and dye mapping. Verify native eye texture/frame/sound/input and no overlap with scrolling, trash, gamepad, storage or mod inventory.
2. Determine correct appearance-suppression entry points, functional restoration, armor frame/shaders/vanity sets, transformations and special visual layers; preserve native order and other-player/PvP semantics. Define local display versus shared appearance and persistence (character/loadout/stable mod slot keys), migration and absent slots.
3. Trace ResetEffects, armor defense/base stats, GrantArmorBenefits, prefix and ApplyEquipFunctional, ItemLoader/GlobalItem hooks, post-equip derived effects, network ownership, difficulty and slot eligibility. Map independent effect toggles to actual native boundaries. Verify no replay or double callbacks; prove exclusions at the entry point.
4. Trace full-set recognition and native/mod set callbacks, same set and different sets, display text, exact armor references, direct foreign reads and side effects. Prefer supported APIs; if a narrowly scoped hook is needed require verified signature/IL and fallback. No blanket foreign set emulation.
5. Review exact custom accessory slot provider semantics, other functional-vanity/visibility mods and Calamity/The Stars Above. Only activate supported paths; log bounded fallback. Source mod bugs are out of scope; do not knowingly add an EVS-caused duplicate path.

No new hooks, packets or public API have been implemented. The first target probe will be read-only and tied to verified assembly identities.

## VII-A1 — source-level slot UI / equipment pipeline (2026-12-08)

Source baseline remains fbc5776fd3a0bb1072bfb51c5d3e4da3a9ea5832, not a claim of exact installed binary equivalence.

- AccessorySlotLoader.cs blob fb8776da3b8a9507b27801c0316ea7fa675392a3, lines 226–260 and 308–377: DrawVisibility uses InventoryTickOn/Off, yLoc-2, xLoc+34, native texture bounds, IgnoreMouseInterface, mouseInterface, mouseLeftRelease, SoundEngine.PlaySound(12), Lang.inter[59/60]. Vanilla functional context 10 has built-in NetMessage 4; mod functional context -10 uses its own visual sync. Do not call this unchanged for EVS vanity flags if it sends native functional state. DrawSlot consumes slotDrawLoopCounter to position columns (47px step); skipCheck protects slot interaction when the visibility button consumes mouse. Reuse native assets and actual slot geometry; no fixed global screen position, extra counter increment, second item draw, or click-through. Native/mod vanity contexts 11/-11; armor vanity must separately inspect Main.DrawInventory. ItemSlot.cs.patch blob 0e8960a0f50b5712ee419a42bbe5800bea9dd811 confirms mod contexts -10/-11/-12. Main.cs.patch blob 4caee16cc5ff13d708ec27fae988047237f1552b line 4986 calls DrawAccSlots.
- ModAccessorySlot.cs lines 39–57 and 106–159: DrawVanitySlot, CustomLocation, HasEquipmentLoadoutSupport (shared or per-loadout), PreDraw/PostDraw, IsHidden and IsEnabled are distinct. Never infer enabled from drawn. A custom slot may replace ApplyEquipEffects entirely; do not invoke the whole callback a second time. Default native order is prefix, GrantArmorBenefits, ApplyEquipFunctional, ApplyEquipVanity. Respect actual eligibility and preserve original slot ownership.
- ModAccessorySlotPlayer.cs lines 151–208: separate functional and vanity passes, vanity uses ModdedIsSpecificItemSlotUnlockedAndUsable(... vanity:true), ItemIsVisuallyIncompatible and UpdateVisibleAccessory; UpdateDyes(bool socialSlots) separately covers social dye pass, including player selection. Native Player.cs.patch lines 5709–5740 shows functional vanilla -> functional mod -> vanity vanilla -> vanity mod. Candidate approach: suppress the selected vanity contribution at its actual appearance entry points, preserve native underlying priority. A final transparency override or late field reset is not equivalent. ApplyEquipVanity also has visual side effects and foreign UpdateVanity; separate its contribution from actual equipment grants. No inventory substitution or raw index-only policy.
- ModAccessorySlotPlayer.cs lines 88–129, 230–320, 371–433: stable FullName slot identities, saved unloaded entries, separate loaded/actual counts for network mapping, active loadout swaps and shared-slot exceptions. EVS preference keys should use character + actual loadout + native logical slot, or full ModAccessorySlot identity plus shared/per-loadout mode. Default visible. Do not change native hideVisibleAccessory/exHideAccessory arrays. Proposed appearance sync: wearer's appearance is shown to peers with EVS, using separately validated cosmetic state, no effect authority; exact protocol and absent-client behavior remain design/target gates.
- Player.cs.patch lines 3099–3174: GrantArmorBenefits ends in ItemLoader.UpdateEquip; GrantPrefixBenefits ends in PrefixLoader.ApplyAccessoryEffects. Base defense, native effects, prefix callbacks, mod item and global callbacks must be mapped at their actual call sites. Mod item origin is not the same as GlobalItem callback owner. Do not promise arbitrary internal separation of foreign callbacks; no subtracting guessed statistics. Native difficulty/slot eligibility before any grant. No custom duplicate balance engine, but no EVS-induced duplicate calls.
- Source inspection only: target IL, armor inventory layout, complete native appearance/dye order and armor-set recognition still pending. Read-only VII-A1 probe captures actual target assembly SHA/MVID and method IL. It does not load the game, patch assemblies, or prove functional compatibility. Review evidence before choosing hook design. The initial project remains inert; no config/packet/API/runtime code added.

## VII-A1 evidence accepted (2026-12-08)

Actual 14/14 installed-target probe, matching prior OTC SHA/MVID, independently reconciled. See [native_target_evidence_vii_a1.md](native_target_evidence_vii_a1.md) for observed tokens/anchors, appearance/effect/set/loadout candidates and targeted helper gaps. Initial coverage is not complete transitive IL analysis. A2 supplement is limited to missing helper bodies and direct draw references; no repeat broad probe or runtime test required. No hook implementation yet.

## VII-A2–A6 disposition (2026-12-08)

Supplemental 16/16 evidence accepted; total 30 evidence checks, not runtime tests. See [native_target_evidence_vii_a2.md](native_target_evidence_vii_a2.md). Product and acceptance contracts set for VII-B; exact scoped hook feasibility and actual set/foreign behavior remain implementation gates. No further broad probe required. No runtime implementation yet.

## Additional slot-provider references (2026-12-08)

- [Extra Accessory Slot](https://steamcommunity.com/sharedfiles/filedetails/?id=2984386500): Workshop description documents additional accessory slots (up to 160 in the cited description). Actual installed version and source implementation not yet inspected.
- [More Accessory Slots (More Accessories)](https://steamcommunity.com/sharedfiles/filedetails/?id=2825583251), internal name MoreAccessories: published description documents configurable extra slots (up to 50), vanity-only slots and optional loadout support. Changelog 1.4.1 fixed duplicated effects in modded slots; 1.5.0 added HasEquipmentLoadoutSupport and removed the previous ExtraAccSlots incompatibility check. Author documents some Calamity accessories behaving differently in loadout-shared slots. Public description is not source evidence or an EVS compatibility pass.
- Our Team reports Antisocial, Extra Accessory Slot and More Accessories coexist in their current setup. Treat as a representative target matrix, not proof of universal compatibility. Prefer native ModAccessorySlot ownership/eligibility and stable FullName; do not impose a new small slot-count limit or interpret pure vanity-only slots as nonexistent functional counterparts. Verify actual semantics before granting effects. No new dependencies, no assumption of source license, and no redundant full probe.

## VII-B2b — actual native UI and shared-state boundary

Pinned source fbc5776fd3a0bb1072bfb51c5d3e4da3a9ea5832:
- Main.cs.patch blob 4caee16cc5ff13d708ec27fae988047237f1552b: native main vanity loop is patched to 10..12; accessory rows move to AccessorySlotLoader.DrawAccSlots. Verify the installed loop before injecting (A1 recorded the logical wider vanity range).
- AccessorySlotLoader.cs blob fb8776da3b8a9507b27801c0316ea7fa675392a3, lines 173–256 and 351–412: Draw has independent accessoryConflict/vanityConflict and DrawVanitySlot; DrawSlot consumes input before DrawRedirect's virtual PreDraw. The input gate must carry the original vanity-specific conflict, not infer from flag3 alone. Use inherited PreDraw only for current supported control injection; custom PreDraw override may veto after input, so neither control nor effective hiding is offered without a reviewed alternative; retain stored preferences. Actual coordinates/counter/scroll remain native.
- ModAccessorySlotPlayer.cs blob 3d25a12606faf6bf8d1e59fb22cb2e7eae7ee33f, lines 55–79 and 348–368: native per-player sharedLoadoutSlotTypes is initialized once using HasEquipmentLoadoutSupport; IsSharedSlot returns the cached decision. Scoped read-only binding is preferable to repeating a foreign getter. LoadedSlotCount excludes unloaded identities; raw vanity offset uses SlotCount. Native eligibility for vanity contributions is distinct from functional eligibility.
- ModAccessorySlot.cs blob 3e60839782c09c35d20b055c8183b09a35ce5cef: VanityItem accesses current player's actual storage. Main.TML.cs blob c491caab30595b0b0c44c17631f83a2fbbb14e19 defines CurrentPlayer and its scoped native override. Do not substitute Main.LocalPlayer for actual wearer or invoke a foreign update.
- The B2b preflight is read-only original metadata/IL evidence on the actual target, not a new probe or an installed patch. A1/A2 reviewed target is unchanged; B3 validates incoming IL before an atomic install and preserves native fallback if any required anchor cannot be established.

## VII-B3b — mature mod comparison and local package evidence request

Reopened [Antisocial source](https://github.com/JavidPack/Antisocial/blob/c5966d985123e0beeb80da4a9c6c94adb15ad277/Antisocial.cs) blob 8032a1f7050490ba72aefe200843622611e08ade: native grant calls and real dynamic Mod slot data; old Mod eligibility uses ModdedIsItemSlotUnlockedAndUsable rather than separate vanity conflict check, and extra armor set handling swaps armor/replays UpdateArmorSets. Reference for VII-C/D only, not a safe copied implementation. Reopened [HiddenVanity source](https://github.com/direwolf420/HiddenVanity/blob/3032bc59abc57a6d4d5d3123ac3df2775635f8b5/HiddenVanity.cs) blob a408a93fc8909d0972e0524670ff5c9da4346cdd: wraps UpdateVisibleAccessory and ApplyEquipVanity, restores selected player visual fields after original call; also wraps PlayerFrame, paused update and armor sound/dust. Useful for visual coverage, not proof that late field restoration or all custom callbacks are safe. EVS uses scoped native contribution gates rather than copying the restore implementation.

[Extra Accessory Slot](https://steamcommunity.com/sharedfiles/filedetails/?id=2984386500) public description: 160 additional slots and hotkey display toggle; [More Accessories](https://steamcommunity.com/workshop/filedetails/?id=2825583251) describes up to 50, vanity-only slots, optional loadout support, history of effect duplication fix and removed ExtraAccSlots incompatibility block; no verified public implementation found for either. [Hidable Vanity Accessory Slots](https://steamcommunity.com/sharedfiles/filedetails/?id=3169047479), internal HideVanityAccessories, public description is directly relevant to per-vanity toggle; no actual source obtained. User reports coexistence of Antisocial and two expanders in own environment; not EVS validation. Request actual installed package copies only, inspect read-only archive format and managed IL with hashes; no need to install additional mods or circumvent source protection, no redistribution/dependency/foreign code copying. Pinned tML TmodFile.cs blob ad9f9eefc09486f2d353682c786a3c1dc7f40a2e defines TMOD header, hash, version, entry lengths and DeflateStream. Original retained A1/A2 archives useful for exact incoming IL shape review; no new broad native probe required.

## VII-B3c actual installed reference assemblies (2026-12-08)

Reference ZIP SHA256 2c3763989ca14d851485eef2af7d3321dd60424bedabb1464c2944276b37d7ef. All ten package payload hashes matched. Static ECMA-335 metadata/method body inspection (no execution) plus B2b actual selection log:
- Antisocial 1.7, DLL SHA256 a1de9333366f95932154334d64faf5d3446a9bb91fca1d25412fb813a0845381: UpdateEquips invokes native GrantPrefixBenefits/GrantArmorBenefits/ApplyEquipFunctional for ordinary vanity and Mod slot VanityItem after ModdedIsItemSlotUnlockedAndUsable. PostUpdateEquips swaps actual armor entries, replays UpdateArmorSets then restores; no safe generic second grant path. Its extra functional appearance can remain even when EVS suppresses the native vanity contribution; investigate in C/D without suppressing gameplay or modifying foreign code.
- ExtraAccSlot 0.2.0, DLL SHA256 e5f0499fe7fbba0df20d7137520ccb5077f797f2fa10434d43749488a405b89a: no ModAccessorySlot subclass; EASPlayer.Initialize creates Item[400], ResetEffects reads config count, own SaveData/LoadData, UpdateEquips invokes ApplyEquipFunctional(item,true), GrantPrefixBenefits, GrantArmorBenefits. AllItemsMenu.DrawUpdateExtraAccessories uses a single-slot array, ItemSlot context 10 and independent ModifyInterfaceLayers. Independent functional-only custom slots are not EVS vanity identities. Preserve external native behavior; coexistence validation, no adapter needed for nonexistent vanity.
- MoreAccessories 1.5.1, DLL SHA256 8287104efec81ab223b924fde684ec5fc6d01a7dc25fac6a8f655657c0459b35: MoreAccessoriesSlot inherits ModAccessorySlot, constructs stable Name/FullName from InstanceId, overrides IsEnabled, DrawFunctionalSlot, DrawVanitySlot (true), DrawDyeSlot (true), HasEquipmentLoadoutSupport; no PreDraw or ApplyEquipEffects override. VanityOnly allows an empty functional item. Uses actual native registry, no hardcoded EVS count or provider dependency. Actual log preloads 50. Source-level compatibility rationale only, test actual UI/scrolling/loadout and mixed providers.
- Actual B2b Export copies match previous hash records and contain no A1/A2 original IL. Native incoming hook shape verification remains a real gate; targeted local original method evidence may be collected in the consolidated runner if needed.

### VII-B3-r1 original-body evidence

B3_original_methods.txt from actual target MVID, SHA256 1f7747937774f6585dffd99736e239f19d254a1899cef509140eac5e121a8dd3. GetHatStacks V_1 assignment IL_0052/0054, vanity type read IL_0071, mismatch IL_0077 to IL_00a3, stack reads IL_0086/009c; functional comparison IL_0026 joins IL_0052. Accessory Draw functional conflict IL_0034/0039 direct join IL_003f; vanity IL_0041/0046 joins IL_008c via IL_004d. Review remaining original B3 methods against matchers (incoming IL may differ). No change to native fingerprint gate.

### VII-B3-r2 physical parameter evidence

Same original IL SHA256 1f7747937774f6585dffd99736e239f19d254a1899cef509140eac5e121a8dd3. DrawSlot IL_002f ldarg.s skipCheck; IL_0169..016c ldarg.0..3; IL_016d ldloc.1; IL_016f ldarg.s yLoc; IL_0172 Vector2 ctor; IL_0177 ldloc.2; IL_0178 DrawRedirect. Original receiver is implicit; detour clones may use explicit receiver. Use Cecil actual method signature for physical mapping, not assumption or raw patch offset. Raw target and synthetic static receiver fixture tests accompany the repair. Latest incoming failure had no detailed operand dump, so exact clone representation remains to be verified by target installation.

### VII-B3-r3 appearance triage

Actual r2 IL UpdateVisibleAccessory has separate face/faceHead/faceFlower and leinforsHair (item type 3929) writes; no generic native headSlot/bodySlot/legSlot assignment there. ModAccessorySlotPlayer.UpdateVisibleVanityAccessories original IL_0013 eligibility and IL_0031 visual compatibility precede IL_0048 visible call. MoreAccessories 1.5.1 AnyAccessorySocial.GlobalItem.SetDefaults IL_0012 sets hasVanityEffects on all accessories, not actual visual content. Preserve native order and callbacks; a selected visible accessory may still be natively incompatible or lack a draw contribution. Explicit trace observes the original predicate result without replacing or repeating it and records those actual results, not inferred missing visuals or arbitrary foreign-layer state.
Pinned upstream ArmorIDs.cs.patch defines Face.Sets.PreventHairDraw as native hair suppression; PlayerDrawSet.cs.patch calls GetHairSettings(out fullHair, out hatHair, out hideHair, out backHairDraw, out drawsBackHairWithoutHeadgear). Record native face flag and one actual draw-info observation during explicit trace; no blanket hair override, and later foreign draw callbacks may still alter presentation. LeinforsHair is its own special visual flag, not a general hair-hidden indicator.

## VII-C1 — native functional qualification review

Pinned tML ItemSlot.TML.cs blob c5896c6ea7e4ab0fe0259dca42a49be10d81219a: AccCheck_ForPlayer is a placement/swap operation, checks equip lock, target slot short-circuit, native and Mod functional/vanity ranges, wings, explicit-player pair hook, duplicate across collection and destination veto. Direct invocation over live arrays containing the candidate would conflate existing vanity placement with extra functional eligibility (including self/other vanity duplicates). Instead use native-equivalent duplicate (Item.cs.patch IsTheSameAs: netID and type) and wing rules against actual functional occupancy, and native public ItemLoader.CanAccessoryBeEquippedWith(Player, Item, Item) (performs both directions internally), CanEquipAccessory(Player, Item, int, bool). Never double-call pair in reverse. Need verified native isEquipLocked binding before execution. Native qualification is not visual ItemIsVisuallyIncompatible.

AccessorySlotLoader explicit CanPlayerAcceptItem and ModdedIsSpecificItemSlotUnlockedAndUsable distinguish functional/vanity shared conflicts; ModAccessorySlot.ApplyEquipEffects base grants functional prefix, armor benefits, ApplyEquipFunctional and ApplyEquipVanity. Mod provider qualification/occupancy must not repeat entire ApplyEquipEffects or infer functional eligibility from DrawFunctionalSlot/DrawVanitySlot. Custom slot effect overrides require reviewed scope. MoreAccessories native provider and ExtraAccSlot separate Item array from prior installed DLL review; external functional occupancy must be included or no extra plan if incomplete. Need actual enabled count and active item identity for ExtraAccSlot in C3, not allocated array length or Workshop advertised capacity.

Antisocial pinned source blob 8032a1f7050490ba72aefe200843622611e08ade: SocialAccessories -1 means all native vanity 13..19, otherwise clamped end; ModdedAccessorySlots independently grants in its Mod path; SocialArmor separate. Both effects/prefix paths overlap; no EVS extra grant to a claimed slot even when only one category enabled. If its exact loaded config cannot be read reliably, conservative no overlapping extras, no foreign config mutation. Even disjoint EVS candidates need complete foreign occupancy baseline to avoid duplicates/wings across providers. Do not claim C1 is already a live compatibility adapter.

## VII-C2 — reviewed effect boundaries

Pinned Player.cs.patch lines 2775–3100, 3102–3174, 3214–3335; A1 actual UpdateEquips 0x0a11 IL_01d6 PlayerLoader.UpdateEquips before derived calculation, GrantArmorBenefits 0x0a12 IL_2183 ItemLoader.UpdateEquip, RefreshInfoAccsFromItemType(Item) A2 IL_000e ItemLoader.UpdateInfoAccessory, ApplyEquipFunctional 0x0a1c IL_2056 ItemLoader.UpdateAccessory followed by native owner-only tail. GrantPrefixBenefits 0x0a13 includes PrefixLoader.ApplyAccessoryEffects independently. PlayerLoader.UpdateEquips iterates ModPlayers, so C3 should insert after that call rather than assume EVS ModPlayer registration order. C2 retains both native equip phases and prefix order, never calls Player.UpdateEquips or ApplyEquipVanity again. Actual native tail contains owner check, ApplyWilsonBeard, music-box recording with SetDefaults, ApplyMusicBox; avoid added owner-only presentation/mutation replay while preserving original ordinary paths. Exact incoming hook composition and tail validation remain target acceptance gates. Unlike cosmetic ownership, gameplay direct-hook admission is fail-closed until a specific direct grant/lock hook has been reviewed: inspect actual DetourManager applied entries, log owner/method, leave ordinary ModItem/GlobalItem/ModPrefix loader callbacks intact. C3 handles installation lifecycle/late changes and any demonstrated target-specific coexistence. No clone, swap, guessed stat subtraction or global callback suppression.

### VII-C3 actual provider boundary

R3 client log 21:23:06.399 CalamityMod GrantPrefixBenefits detour, 21:23:07.465 ApplyEquipFunctional IL hook, actual v2.2.4. Reviewed public Calamity [scopes source](https://github.com/CalamityTeam/CalamityModPublic/blob/1a8cebd27ec5615316b78f71973446b5528d2b78/ILEditing/MechanicILChanges.cs) and [historical prefix source](https://github.com/CalamityTeam/CalamityModPublic/blob/1d59e93758b785e295d2b79c52928a82633a947b/ILEditing/BalancingILChanges.cs). Both exact class/method names; no generic allowlist, installed version and actual entry identity checked, source versions not installed binary attestation. Antisocial Config.cs actual properties SocialAccessories and ModdedAccessorySlots, native ServerSide; exact read-only ConfigManager.GetConfig(Mod,string) binding. Observe actual native grant calls during original UpdateEquips including ModPlayer execution; no reflection of ExtraAccSlot private inventory and no rerun of provider callbacks. Retain original C1/C2 and actual hook diagnostics; verify initial target signatures and incoming shapes before extra grants.
C3 actual-Cecil fixture checks original UpdateEquips signature/order, three callback anchors, owner tail, equip lock, base Mod phase order and native Mod eligibility; raw methods collected for target review. Original fixture success is not incoming hook composition proof.

## v5.1.0 - Fargo's Souls and Calamity

> Historical diagnosis for 5.1.0. The exact-version check described here was retired in 5.1.2. See the current tests at the end of this page.

### What failed

With functional vanity enabled, EVS 5.0.2 rejected a direct detour on `Player.GrantPrefixBenefits`. The shared grant group stayed unavailable. A synthetic wearer with an Iron Helmet and Warding Obsidian Skull had 7 defense and fire-walk protection in equipment, then 0 and no protection in vanity. The accessory row returned `Error` (饰品栏异常) and the helmet row returned `NotEffective`. Souls alone was sufficient to trigger this gate. The same case passed with Calamity alone.

### Reviewed entry

The static method `FargowiltasSouls.Content.Items.EModeGlobalItem.EModePrefixChanges` in Souls 2.0.0.9, module `83211c96-6118-402b-82c3-554a0aaea9ed`, accepts the original delegate, the player and the item. The reviewed method invokes the original once before its Eternity checks and changes defense, endurance and attack speed. EVS 5.1.0 admitted this exact entry at its existing direct-detour check. Original dispatch order, Calamity's prefix handling, alternate grant policies and the runtime chain comparison remain intact. An unrelated test assembly with the same method name and signature still failed the gate.

### Reproduction and regression

Use an isolated tML 1.4.4.9 / 2026.10.3.1 profile. To run the [test companion](tests/FargoProbe.cs.txt), copy the file to `AQoLFargoProbe/Probe.cs` in disposable ModSources. Give it the following build properties.

```txt
displayName = AQoLFargoProbe
author = QA
version = 0.1
modReferences = EquipmentVanitySwitch
sortAfter = FargowiltasSouls, FargowiltasCrossmod, ProjectZenith, LiveModConfig, SummonBuffManager, MovementSpeedLimiter, ProjectileEffectOpacity
```

Use a new `-server -nosteam` process per case. The companion temporarily sets up a synthetic local wearer with the normally client-only Farce achievement and restores touched settings after the run. The test must run after the Souls recipe phase initializes enchantment arrays. Look for `[LAB] CONTROL reproduced` on the affected EVS build and `[LAB] END` on the patched one. A world selection prompt alone does not verify the probe.

- Compare EVS alone, Calamity 2.2.4, Souls 2.0.0.9, both, then both with Calamity - Fargo's Souls DLC 1.3. Include their required dependencies. Use new profiles for each.
- Compare a clean accessory plus prefixes 62–65 and 77–80 between equipped and vanity rows with the Eternity and Hardmode flags in all four combinations. Check both attack-speed channels, defense, endurance, fire-walk protection and tooltip state. Check the master and prefix switches separately.
- Check ordinary and full functionality, the Mutant's Pact slot enabled and locked, mod slots disabled, and effect ownership for Shadewood Enchantment and the DLC's Wulfrum Enchantment. Verify Zenith armor bonuses and removal with all three pieces together.
- For the optional six-mod logic run only, use private test copies of LMC and OTC with `side = Both` so their logic loads on a headless server. Keep the normal client-only builds for distribution. The DLC test redirected its development data directory into the isolated profile to avoid a persistent user setting. No gameplay code was changed in the dependencies.
- The native hover clone and EVS tooltip builder produced red `饰品栏异常` on 5.0.2 and green `饰品栏已生效` on the 5.0.3 test build. On 5.1.0 the Warding test item shows the combined effects and prefix label. The compact HUD and vanity drawing hooks were attached and disposed without rendering. Treat real inventory layout, hovering, on-screen graphics and a live client/server session as separate checks.

### 中文复查要点

开启时装栏功能化、时装饰品效果与词缀加成后，在装备栏与时装栏之间移动同一件饰品。两边的属性应一致，受测的护佑饰品应显示“已计入饰品效果和词缀”。在永恒模式下，分别验证肉山前后数值，切换完整功能模式，再检查专属栏位解锁、锁定及关闭模组栏位后的表现。测试代码仅用于临时环境。

### EVS 5.1.0 equipment and hover regression

- The equipment tests call the native hover clone with a disposable player. In each mode, test a Warding Obsidian Skull, its unmodified counterpart, a changed prefix, a temporary exclusion, a one-slot limit with an empty first slot and a zero-slot limit. Check the color, localized text, defense and item references. With Souls loaded, repeat with Shadewood Enchantment and modded equipment effects disabled.
- The standard route counts accepted rows. With a limit of one, leaving the first slot empty permits the next eligible row. Full Functionality Mode visits only the first physical row under that limit. Both modes preserve the native phases and avoid replaying effects on hover.
- The 11 C# suites ran 668 checks on .NET 8. An additional comparison against the 5.0.3 test build used seed 510 across 20,000 combinations of loadouts, order, exclusions, wing priority, shared slots, duplicate items, provider coverage and limits. The accepted and skipped rows matched, as did 263,051 phase calls, including their order and item identity. Invalid armor keys supplied as accessories are now rejected before dispatch.
- For the allocation sample, run Release builds of the managed planner and dispatcher with all phases enabled, fresh result storage, static no-op callbacks and prebuilt candidates. After 2,000 warm-up iterations, measure 12,000 iterations with GC.GetAllocatedBytesForCurrentThread. With seven vanilla candidates the average fell from 4,608 to 1,088 bytes per iteration. With four additional modded candidates it fell from 8,376 to 2,720. This sample excludes Terraria rendering, native callbacks, mod hooks and other game logic.

## v5.1.2 - Vanity accessory compatibility

### Shared equipment paths

[Antisocial](https://github.com/JavidPack/Antisocial/blob/c5966d985123e0beeb80da4a9c6c94adb15ad277/Antisocial.cs) passes vanity items to the player's equipment methods during the equipment update. EVS calls the same methods and also lets players enable prefixes, base effects and mod callbacks separately. EVS 5.1.0 inspected third-party detours on the shared chain. Updating Souls to 2.0.0.15 caused the whole group to be rejected before the first item could grant a bonus.

EVS 5.1.2 calls `Player.GrantPrefixBenefits` once for each eligible row with prefixes enabled. Mods can forward, change or replace the prefix calculation. EVS does not inspect the prefix method body or identify individual wrappers. The regular route still validates the signatures, callbacks, phase order and visual boundary it uses. Its runtime check covers the four hooks it owns. Suppression of a repeated native equip or accessory body is scoped to one wearer, item reference and phase of the current EVS row.

Read Antisocial ownership from its live server config. Leave a covered slot to its owner. If ownership cannot be determined, skip the affected domain to avoid double grants. Other optional bridges check the relevant method signatures, data layouts or callback ownership before use. A real API change can still require an adapter update.

### Regression checks

- Use the companion and build settings above. Set `EVS_EXPECT_RED=1` only for the broken 5.1.0 + Souls 2.0.0.15 control. Clear it before testing the candidate. With effects and prefixes enabled, a Violent Shackle gave 1 defense and 2% generic attack speed in equipment and zero bonuses in vanity on the control. Both slots matched on 5.1.2. Mutant alone gave the same bonus in both slots even on the control.
- Run the same candidate against Souls 2.0.0.9 and 2.0.0.15. Test the nine prefix cases with Eternity on and off at three stages (pre-Hardmode, Hardmode before Moon Lord and after Moon Lord). Compare against the equipped result at each stage. In Eternity, total defense with the Iron Helmet and Warding Obsidian Skull was 5/7/7 and 5/6/7 respectively. The matching vanity totals track the change in Souls. These are observations from the test profiles, never eligibility rules.
- Exercise a previously unknown wrapper and a hook added and removed after loading. Check ordinary and full modes with Antisocial handling all, one or no native accessory slots. Verify the actual stats and owner as well as the hover result.
- The isolated probe covers the native hover and equipment paths on a synthetic wearer. Check rendering and multiplayer separately in a client.

### 中文复查要点

启用饰品效果和词缀后，把同一件暴力脚镣从装备栏移到时装栏，比较实际防御、攻速与悬停提示。改变难度或进度时，以当时装备栏的实测值为准。分别关闭词缀和饰品效果，检查两项开关互不影响。与 Antisocial 共用时，检查不同接管范围内的饰品都只结算一次。

## v5.1.3 - Fresh and saved settings

tModLoader omits default values from saved settings. Before v5.1.3 an omitted vanity switch meant off and an omitted column count meant zero. EVS consults a legacy file only for the live config. The private FunctionalDefaults marker distinguishes newer saves and network payloads. A fresh profile and Reset to Defaults both use the field initializers and DefaultValue attributes. Keep the marker out of the settings menu.

On tModLoader 2026.10.3.1 we ran the following probes on disposable dedicated profiles. Compile each text fixture in docs/tests as a separate test mod with its namespace as the internal name and sort it after EVS and the content mods. Keep these companions out of the release.

- DefaultSettingsProbe.cs.txt checks the live config, a populated clone, a reset, a sparse JSON sync and a restore. Set EVS_TEST_PROFILE to new (no file), empty (an old empty object), old (functional vanity, accessory prefixes and PocketSetsOnly on, PocketDefense 80), saved (FunctionalDefaults true, EnableModEquipmentEffects false, ExtraArmorColumns 0) or custom (all legacy core and balance switches on, four columns, 100 defense, 0 mobility, host protection off).
- ArmorCaseProbe.cs.txt checks a full iron set in the first column and a pocket before changing settings. It then exercises disabled and independent configurations. All 88 checks passed.
- FargoProbe.cs.txt with EVS_TEST_PROFILE=new compares an Iron Helmet and Violent Shackle in regular and vanity slots before changing any switches. The English Souls profile passed 389 checks. The Chinese Calamity, Souls, Crossmod and Wing Slot Extra profile passed 393. Two Fargo Mutant AddStat errors and one missing SeaFood key also occurred in a control profile without EVS or the probes.
- These tests use synthetic players and config serialization. They do not cover client rendering or a live multiplayer connection.

### 中文复查要点

新配置下直接把铁头盔和暴力脚镣移入时装栏，比较两处的防御、攻速和悬停提示。额外盔甲栏默认一列，袋内盔甲提供单件和套装效果。旧配置中原先关闭的选项应保持关闭。恢复服务端整页默认值后，检查多翅膀叠加和两项灾厄平衡开关仍然关闭。

## v5.2.0 / Miscellaneous equipment / 杂项重铸

Use [MiscProbe.cs.txt](tests/MiscProbe.cs.txt) as a separate disposable mod named MiscProbe. Run it under tModLoader with a fresh test profile per combination. Test EVS, Project Zenith and Equipment Reforge alone, in pairs and together. Equipment Reforge has first priority. With just EVS and Project Zenith, EVS owns both the price and the equipment pass. Disabling the EVS switch must never activate the other provider.

为 [MiscProbe.cs.txt](tests/MiscProbe.cs.txt) 建立独立测试模组 MiscProbe。EVS、天顶计划和 Equipment Reforge 的七种启用组合分别使用新测试目录。启用 Equipment Reforge 时由它接管。仅有 EVS 和天顶计划时，由 EVS 统一计价和结算，关闭基础重铸后不应切换到另一套规则。

The 159 vanilla items matched the reference in both pricing modes. The five-slot test granted 20 defense from five Warding items. The suite also checks both styles of modded accessory modifier, a wrong slot, difficulty, removing an item and restoring a save. For [FargoProbe.cs.txt](tests/FargoProbe.cs.txt), follow its build order so that the enchantment tables exist before the simulated accessory pass.

两种计价方式下，159 件原版物品均与对照结果一致。五件护佑装备合计增加 20 点防御。另测两种模组词缀实现、放错栏位、难度限制、卸下装备和存档读回。使用 [FargoProbe.cs.txt](tests/FargoProbe.cs.txt) 时请遵循文件开头的加载顺序，等法狗注册完魔石后再模拟饰品结算。
