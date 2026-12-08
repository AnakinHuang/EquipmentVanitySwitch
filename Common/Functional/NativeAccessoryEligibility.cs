using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using EquipmentVanitySwitch.Common.Vanity;

namespace EquipmentVanitySwitch.Common.Functional;

// Read-only native adapter for the later grant dispatcher. This batch
// does not register a hook or invoke these queries from a world update.
internal static class NativeAccessoryEligibility
{
    internal static AccessoryItem<Item> Describe(Item item)
    {
        if (item == null || item.IsAir) return default;
        // Actual metadata plus the native content sample. No provider name,
        // private field, item mutation, or foreign registration call.
        // Keep the actual wingSlot in the identity stamp; the sample also
        // identifies a wing whose current metadata was temporarily changed.
        ContentSamples.ItemsByType.TryGetValue(item.type, out var sample);
        return new(item, item.type, item.netID, item.wingSlot,
            sample != null && sample.wingSlot > 0,
            item.shoeSlot > 0 || (sample != null && sample.shoeSlot > 0));
    }

    internal static bool HasWearerContext(Player player) =>
        player != null && player.active && !player.dead &&
        ReferenceEquals(Main.CurrentPlayer, player) &&
        VanitySlotKey.ValidLoadout(player.CurrentLoadoutIndex);

    internal static bool DifficultyAllowed(Item item) => item != null &&
        (!item.expertOnly || Main.expertMode) && (!item.masterOnly || Main.masterMode);

    // Actual original armor array item; do not ask visual compatibility,
    // read client config, or substitute an item into the functional row.
    internal static bool TryNativeCandidate(Player player, int vanityIndex, bool excluded,
        out AccessoryCandidate<Item> candidate)
    {
        candidate = default;
        if (!HasWearerContext(player) || vanityIndex < 13 || vanityIndex > 19 ||
            !NativeVanitySlotIdentity.TryNative(player, vanityIndex, out var key))
            return false;
        int row = vanityIndex - 10;
        Item item = player.armor[vanityIndex];
        candidate = new(key, row, Describe(item), true, item != null && item.accessory,
            player.IsItemSlotUnlockedAndUsable(vanityIndex) && player.IsItemSlotUnlockedAndUsable(row),
            DifficultyAllowed(item), excluded);
        return true;
    }

    // Public explicit-player overload performs both native directions;
    // do not call it twice with swapped items or use local-player overloads.
    internal static bool CanCoexist(Player player, Item existing, Item candidate) =>
        HasWearerContext(player) && ItemLoader.CanAccessoryBeEquippedWith(player, existing, candidate);

    // A separate reviewed native equip-lock query must be bound by the
    // next stage. A missing query is not permission. Do not use the UI
    // insertion AccCheck on real arrays containing the candidate itself.
    internal static bool CanEquipNative(Player player, AccessoryCandidate<Item> candidate,
        Func<int, bool> isEquipLocked)
    {
        if (!HasWearerContext(player) || isEquipLocked == null ||
            candidate.Key.Kind != VanitySlotKind.Native || candidate.Key.Loadout != player.CurrentLoadoutIndex ||
            candidate.Key.NativeRow < 3 || candidate.Key.NativeRow > 9 ||
            player.armor == null || player.armor.Length <= candidate.Key.NativeRow + 10 ||
            !ReferenceEquals(player.armor[candidate.Key.NativeRow + 10], candidate.Item.Item) ||
            !candidate.Item.Present || isEquipLocked(candidate.Item.Type))
            return false;
        return ItemLoader.CanEquipAccessory(player, candidate.Item.Item, candidate.Key.NativeRow, false);
    }
}
