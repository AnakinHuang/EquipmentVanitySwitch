using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace EquipmentVanitySwitch.Common.Vanity;

// Intermediate B3a/B3b: only singleplayer. B3c adds wearer snapshots.
internal static class VanityVisibilityRuntime
{
    private static bool LocalSingleplayer(Player player) =>
        !Main.dedServ && !Main.gameMenu && Main.netMode == NetmodeID.SinglePlayer &&
        player != null && player.active && ReferenceEquals(player, Main.LocalPlayer);

    private static bool Allowed(VanitySlotKey key)
    {
        var config = ModContent.GetInstance<EVSClientConfig>();
        return VanityVisibilityPolicy.Allows(key, config.EnableVanityVisibility,
            ArmorVanityHooks.Active && config.ControlArmorVanity,
            AccessoryVanityHooks.Active && config.ControlAccessoryVanity,
            AccessoryVanityHooks.Active && config.ControlModSlotVanity);
    }

    private static bool CanControl(Player player, out VanityPreferencePlayer state)
    {
        state = null;
        return LocalSingleplayer(player) && !player.dead &&
            player.TryGetModPlayer(out state) && state.CanEdit;
    }

    internal static bool ArmorControlsAvailable(Player player) =>
        CanControl(player, out _) && VanitySlotKey.TryNativeRow(player.CurrentLoadoutIndex, 0, out var key) &&
        Allowed(key);

    internal static bool AccessoryControlsAvailable(Player player)
    {
        if (!CanControl(player, out _) || !AccessoryVanityHooks.Active)
            return false;
        var config = ModContent.GetInstance<EVSClientConfig>();
        // The welcome only advertises a category with native rows available.
        return config.EnableVanityVisibility && config.ControlAccessoryVanity;
    }

    internal static bool TryArmorControl(int slot, int context, out Player player,
        out VanityPreferencePlayer preferences, out VanitySlotKey key)
    {
        player = null;
        preferences = null;
        key = default;
        if (context != 9 || Main.dedServ || Main.gameMenu || Main.netMode != NetmodeID.SinglePlayer)
            return false;
        Player local = Main.LocalPlayer;
        if (!CanControl(local, out preferences) ||
            !NativeVanitySlotBoundary.TryResolveInventory(local, local.armor, context, slot, true, out key) ||
            !Allowed(key))
            return false;
        player = local;
        return true;
    }

    internal static bool TryAccessoryControl(Item[] items, int context, int slot, bool nativeAccepted,
        out Player player, out VanityPreferencePlayer preferences, out VanitySlotKey key)
    {
        player = null;
        preferences = null;
        key = default;
        if ((context != 11 && context != -11) || !nativeAccepted ||
            !AccessoryVanityHooks.Active || Main.dedServ || Main.gameMenu ||
            Main.netMode != NetmodeID.SinglePlayer)
            return false;
        Player local = Main.LocalPlayer;
        if (!CanControl(local, out preferences) ||
            !NativeVanitySlotBoundary.TryResolveInventory(local, items, context, slot, true, out key) ||
            !Allowed(key))
            return false;
        player = local;
        return true;
    }

    private static bool Hidden(Player player, VanitySlotKey key) =>
        LocalSingleplayer(player) && Allowed(key) &&
        player.TryGetModPlayer(out VanityPreferencePlayer state) && state.IsHidden(key);

    internal static bool ShouldHideArmor(Player player, int slot) =>
        ArmorVanityHooks.Active && slot >= 10 && slot <= 12 &&
        LocalSingleplayer(player) && NativeVanitySlotIdentity.TryNative(player, slot, out var key) &&
        Hidden(player, key);

    internal static bool ShouldHideNativeDye(Player player, int slot)
    {
        if (slot >= 10 && slot <= 12)
            return ShouldHideArmor(player, slot);
        return AccessoryVanityHooks.Active && slot >= 13 && slot <= 19 &&
            LocalSingleplayer(player) && NativeVanitySlotIdentity.TryNative(player, slot, out var key) &&
            Hidden(player, key);
    }

    internal static bool ShouldHideAccessory(Player player, int index, Item item, bool modded) =>
        AccessoryVanityHooks.Active && LocalSingleplayer(player) &&
        (modded || (index >= 13 && index <= 19)) &&
        NativeVanitySlotBoundary.TryResolveContribution(player, index, item, modded, true, out var key) &&
        Hidden(player, key);

    // Called only at the native Mod dye loop, with the exact evaluated item
    // and its index. The native method has already checked vanity eligibility.
    internal static bool ShouldHideModDye(Player player, int index, Item item, bool socialSlots) =>
        socialSlots && ShouldHideAccessory(player, index, item, true);
}
