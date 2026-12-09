using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using EquipmentVanitySwitch.Common.Vanity;

namespace EquipmentVanitySwitch.Common.Functional;

internal static class NativeAccessoryEligibility
{
    internal static AccessoryItem<Item> Describe(Item item)
    {
        if (item == null || item.IsAir) return default;
        ContentSamples.ItemsByType.TryGetValue(item.type, out var sample);
        return new(item, item.type, item.netID, item.wingSlot,
            sample != null && sample.wingSlot > 0,
            item.shoeSlot > 0 || (sample != null && sample.shoeSlot > 0));
    }

    internal static bool HasWearerContext(Player player) =>
        player != null && player.active && !player.dead &&
        ReferenceEquals(Main.CurrentPlayer, player) &&
        VanitySlotKey.ValidLoadout(player.CurrentLoadoutIndex);

    // Match Antisocial 1.7's expert-mode item condition without adding
    // a separate higher-tier world-mode veto.
    internal static bool DifficultyAllowed(Item item) => item != null &&
        (!item.expertOnly || Main.expertMode);

    // ATS iterates the native vanity rows directly. Do not require the
    // corresponding functional row to be unlocked and do not ask native
    // equip-compatibility predicates to suppress duplicate/stacked items.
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
            player.IsItemSlotUnlockedAndUsable(vanityIndex),
            DifficultyAllowed(item), excluded);
        return true;
    }
}
