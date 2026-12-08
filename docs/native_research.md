# Native research — VII-A initial findings and required probes

This is a research record, not an approved hook design. Prior source reads use exact Git references; the actual installed tML assembly still needs identity and IL verification before any private hook. Target tML 1.4.4 Stable, previous reviewed source reference fbc5776fd3a0bb1072bfb51c5d3e4da3a9ea5832.

## Pinned native evidence

- [Player.cs.patch](https://github.com/tModLoader/tModLoader/blob/fbc5776fd3a0bb1072bfb51c5d3e4da3a9ea5832/patches/tModLoader/Terraria/Player.cs.patch), blob 792c0b6c516a343c90afdb66f5d1bbf9449de69e. Native functional accessory loop calls ApplyEquipFunctional, followed by PlayerLoader.UpdateEquips. GrantArmorBenefits ends in ItemLoader.UpdateEquip; ApplyEquipVanity ends in ItemLoader.UpdateVanity. UpdateArmorSets calls ItemLoader.UpdateArmorSet using the functional armor triple. Thus armor base/special/Mod effect toggles cannot be assumed independently separable by simply calling these methods. ApplyEquipFunctional rejects inappropriate expert/master items; earlier grants must also respect native eligibility. The visibility pipeline has distinct functional and vanity passes.
- [ModAccessorySlotPlayer.cs](https://github.com/tModLoader/tModLoader/blob/fbc5776fd3a0bb1072bfb51c5d3e4da3a9ea5832/patches/tModLoader/Terraria/ModLoader/Default/ModAccessorySlotPlayer.cs), blob 3d25a12606faf6bf8d1e59fb22cb2e7eae7ee33f. Separate functional/vanity visibility, dye passes and per-slot usability. Verify loadout-specific conflicts and player context; slot loader properties can depend on current player.
- [ModAccessorySlot.cs](https://github.com/tModLoader/tModLoader/blob/fbc5776fd3a0bb1072bfb51c5d3e4da3a9ea5832/patches/tModLoader/Terraria/ModLoader/ModAccessorySlot.cs), blob 3e60839782c09c35d20b055c8183b09a35ce5cef. Separate FunctionalItem, VanityItem, DyeItem; default ApplyEquipEffects handles functional benefits plus vanilla vanity processing. Do not call entire slot callback twice to activate vanity. Review custom overrides and skip unsupported contexts.
- Stable API: https://docs.tmodloader.net/docs/stable/class_player.html ; https://docs.tmodloader.net/docs/stable/class_mod_accessory_slot.html ; https://docs.tmodloader.net/docs/stable/class_accessory_slot_loader.html ; https://docs.tmodloader.net/docs/stable/class_item_loader.html . Public reference pages are useful but not installed assembly proof.

## Mature mod research (reference only)

- [Antisocial](https://github.com/JavidPack/Antisocial/blob/c5966d985123e0beeb80da4a9c6c94adb15ad277/Antisocial.cs), blob 8032a1f7050490ba72aefe200843622611e08ade. Uses UpdateEquips with native grant calls, server configuration, and a temporary armor swap for second set bonuses. Source notes limitations with special armor. Do not copy blind swaps or assume callbacks are side-effect free.
- [HiddenVanity](https://github.com/direwolf420/HiddenVanity/blob/3032bc59abc57a6d4d5d3123ac3df2775635f8b5/HiddenVanity.cs), blob a408a93fc8909d0972e0524670ff5c9da4346cdd. Native appearance state restoration and multiple hooks; useful reference, not target-compatible implementation proof.
- [ArmorSocial](https://github.com/doombubbles/ArmorSocial/blob/ff11661bae74386be58c2636e948a1a5108f71b9/ArmorSocialPlayer.cs), blob 1b5534fdde761ed1780e7c0299261c89e056c8f1. Old interface, category split reference only.
- Hideable Vanity Accessory Slots: behavioral reference; actual source not verified. No third-party runtime code copied; license audit needed for reuse.

## Before VII-B/C/D implementation

1. Record exact target tML identity and inspect native ItemSlot draw/hitbox/input, hover, vanilla/mod slot contexts, loadout switching and dye mapping. Verify native eye texture/frame/sound/input and no overlap with scrolling, trash, gamepad, storage or mod inventory.
2. Determine correct appearance-suppression entry points, functional restoration, armor frame/shaders/vanity sets, transformations and special visual layers; preserve native order and other-player/PvP semantics. Define local display versus shared appearance and persistence (character/loadout/stable mod slot keys), migration and absent slots.
3. Trace ResetEffects, armor defense/base stats, GrantArmorBenefits, prefix and ApplyEquipFunctional, ItemLoader/GlobalItem hooks, post-equip derived effects, network ownership, difficulty and slot eligibility. Map independent effect toggles to actual native boundaries. Verify no replay or double callbacks; prove exclusions at the entry point.
4. Trace full-set recognition and native/mod set callbacks, same set and different sets, display text, exact armor references, direct foreign reads and side effects. Prefer supported APIs; if a narrowly scoped hook is needed require verified signature/IL and fallback. No blanket foreign set emulation.
5. Review exact custom accessory slot provider semantics, other functional-vanity/visibility mods and Calamity/The Stars Above. Only activate supported paths; log bounded fallback. Source mod bugs are out of scope; do not knowingly add an EVM-caused duplicate path.

No new hooks, packets or public API have been implemented. The first target probe will be read-only and tied to verified assembly identities.
