using System;
using Terraria;
using Terraria.ModLoader;
using Terraria.ModLoader.Default;

namespace EquipmentVanitySwitch.Common.Vanity;

// Identity only. The caller must use the actual native eligibility branch.
internal static class NativeVanitySlotIdentity
{
    internal static bool TryNative(Player player, int vanityIndex, out VanitySlotKey key)
    {
        key = default;
        return player != null && player.armor != null &&
            vanityIndex >= 0 && vanityIndex < player.armor.Length &&
            VanitySlotKey.TryNativeVanityIndex(player.CurrentLoadoutIndex, vanityIndex, out key);
    }

    internal static bool TryModVanity(Player player, int vanityIndex, out ModAccessorySlot slot, out VanitySlotKey key)
    {
        slot = null;
        key = default;
        if (player == null || !VanitySlotKey.ValidLoadout(player.CurrentLoadoutIndex) ||
            !player.TryGetModPlayer(out ModAccessorySlotPlayer slots) ||
            !VanitySlotKey.TryModVanityType(slots.SlotCount, slots.LoadedSlotCount, vanityIndex, out int type))
            return false;

        // Read tML's cached, per-player shared-slot state, not the virtual
        // HasEquipmentLoadoutSupport getter again in a draw/update path.
        if (!NativeVanityTarget.TryReadShared(slots, type, out bool shared))
            return false;

        try
        {
            ModAccessorySlot candidate = LoaderManager.Get<AccessorySlotLoader>().Get(type, player);
            if (candidate == null || candidate.Type != type || candidate.Mod == null ||
                !VanityCosmeticSync.TryRegisteredName(type, candidate, out string fullName) ||
                !VanitySlotKey.TryMod(player.CurrentLoadoutIndex, shared, fullName, out key))
                return false;
            slot = candidate;
            return true;
        }
        catch (Exception)
        {
            key = default;
            return false;
        }
    }
}
