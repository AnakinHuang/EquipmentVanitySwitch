using Terraria;
using Terraria.ModLoader;
using Terraria.ModLoader.Default;

namespace EquipmentVanitySwitch.Common.Vanity;

// Identity only. The calling native UI/effect branch must already establish
// its own eligibility, current-player context and custom drawing permission.
// No inventory edits, foreign effect callbacks or per-frame scans here.
internal static class NativeVanitySlotIdentity
{
    internal static bool TryNative(Player player, int vanityIndex, out VanitySlotKey key)
    {
        key = default;
        return player != null && player.armor != null &&
            vanityIndex >= 0 && vanityIndex < player.armor.Length &&
            VanitySlotKey.TryNativeVanityIndex(player.CurrentLoadoutIndex, vanityIndex, out key);
    }

    internal static bool TryModVanity(Player player, int vanityIndex, out VanitySlotKey key)
    {
        key = default;
        if (player == null || !VanitySlotKey.ValidLoadout(player.CurrentLoadoutIndex) ||
            !player.TryGetModPlayer(out ModAccessorySlotPlayer slots) ||
            !VanitySlotKey.TryModVanityType(slots.SlotCount, slots.LoadedSlotCount, vanityIndex, out int type))
            return false;

        // Loaded bound excludes the synthetic unloaded-slot fallback. The
        // supported public registration property is reload-only in tML.
        ModAccessorySlot slot = LoaderManager.Get<AccessorySlotLoader>().Get(type, player);
        if (slot == null || slot.Type != type || slot.Mod == null)
            return false;

        return VanitySlotKey.TryMod(player.CurrentLoadoutIndex,
            !slot.HasEquipmentLoadoutSupport, slot.FullName, out key);
    }
}
