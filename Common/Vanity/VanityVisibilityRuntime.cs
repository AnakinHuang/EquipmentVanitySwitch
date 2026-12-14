using EquipmentVanitySwitch.Common.Functional;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace EquipmentVanitySwitch.Common.Vanity;

// Owner policy and synchronized wearer appearance are separate.
internal static class VanityVisibilityRuntime
{
    private static bool Wearer(Player player) =>
        !Main.dedServ && !Main.gameMenu && Main.netMode != NetmodeID.Server &&
        player != null && player.active && player.whoAmI >= 0 && player.whoAmI < Main.maxPlayers &&
        ReferenceEquals(Main.player[player.whoAmI], player);

    private static bool LocalOwner(Player player) =>
        Wearer(player) && player.whoAmI == Main.myPlayer &&
        (Main.netMode == NetmodeID.SinglePlayer || VanityCosmeticSync.Ready);

    internal static byte OwnerCategories()
    {
        var config = ModContent.GetInstance<EVSClientConfig>();
        if (!config.EnableVanityVisibility)
            return 0;
        return (byte)((ArmorVanityHooks.Active && config.ControlArmorVanity ? 1 : 0) |
            (AccessoryVanityHooks.Active && config.ControlAccessoryVanity ? 2 : 0) |
            (AccessoryVanityHooks.Active && config.ControlModSlotVanity ? 4 : 0) |
            (ArmorVanityHooks.FunctionalActive && config.ControlFunctionalArmor ? 8 : 0));
    }

    private static bool DomainReady(VanitySlotKey key) => key.IsValid && (key.Kind switch
    {
        VanitySlotKind.FunctionalArmor => ArmorVanityHooks.FunctionalActive,
        VanitySlotKind.Native when key.NativeRow < 3 => ArmorVanityHooks.Active,
        _ => AccessoryVanityHooks.Active
    });

    private static bool Allowed(VanitySlotKey key)
    {
        var config = ModContent.GetInstance<EVSClientConfig>();
        return VanityVisibilityPolicy.Allows(key, config.EnableVanityVisibility,
            ArmorVanityHooks.Active && config.ControlArmorVanity,
            AccessoryVanityHooks.Active && config.ControlAccessoryVanity,
            AccessoryVanityHooks.Active && config.ControlModSlotVanity,
            ArmorVanityHooks.FunctionalActive && config.ControlFunctionalArmor);
    }

    private static bool CanControl(Player player, out VanityPreferencePlayer state)
    {
        state = null;
        return LocalOwner(player) && !player.dead &&
            player.TryGetModPlayer(out state) && state.CanEdit;
    }

    internal static bool ArmorControlsAvailable(Player player) =>
        CanControl(player, out _) && VanitySlotKey.TryNativeRow(player.CurrentLoadoutIndex, 0, out var key) &&
        Allowed(key);

    internal static bool FunctionalArmorControlsAvailable(Player player) =>
        CanControl(player, out _) && VanitySlotKey.TryFunctionalArmor(player.CurrentLoadoutIndex, 0, out var key) &&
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
        if ((context != 8 && context != 9) || Main.dedServ || Main.gameMenu || Main.netMode == NetmodeID.Server)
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
            Main.netMode == NetmodeID.Server)
            return false;
        Player local = Main.LocalPlayer;
        if (!CanControl(local, out preferences) ||
            !NativeVanitySlotBoundary.TryResolveInventory(local, items, context, slot, true, out key) ||
            !Allowed(key))
            return false;
        player = local;
        return true;
    }

    private static bool CanReadAppearance(Player player) =>
        Main.gameMenu ? CharacterListPreview.Matches(player) : Wearer(player);

    private static bool Hidden(Player player, VanitySlotKey key)
    {
        if (!DomainReady(key))
            return false;
        if (Main.gameMenu)
            return CharacterListPreview.Matches(player) && Allowed(key) &&
                player.TryGetModPlayer(out VanityPreferencePlayer preview) && preview.IsHidden(key);
        if (!Wearer(player))
            return false;
        if (player.whoAmI == Main.myPlayer)
            return LocalOwner(player) && Allowed(key) &&
                player.TryGetModPlayer(out VanityPreferencePlayer state) && state.IsHidden(key);
        // Observers' config never changes another wearer's synced state.
        return Main.netMode == NetmodeID.MultiplayerClient && VanityCosmeticSync.IsRemoteHidden(player, key);
    }

    internal static bool ShouldHideFunctionalArmor(Player player, int part) =>
        ArmorVanityHooks.FunctionalActive && CanReadAppearance(player) && player.armor != null &&
        part >= 0 && part < 3 && part < player.armor.Length &&
        !FunctionalArmorSetRuntime.IsExtraPass(player) &&
        VanitySlotKey.TryFunctionalArmor(player.CurrentLoadoutIndex, part, out var key) && Hidden(player, key);

    internal static bool ShouldHideArmor(Player player, int slot) => slot >= 0 && slot < 3
        ? ShouldHideFunctionalArmor(player, slot)
        : ArmorVanityHooks.Active && slot >= 10 && slot <= 12 &&
        CanReadAppearance(player) && NativeVanitySlotIdentity.TryNative(player, slot, out var key) &&
        Hidden(player, key);

    internal static bool ShouldHideNativeDye(Player player, int slot)
    {
        if (slot >= 10 && slot <= 12)
            return ShouldHideArmor(player, slot);
        return AccessoryVanityHooks.Active && slot >= 13 && slot <= 19 &&
            CanReadAppearance(player) && NativeVanitySlotIdentity.TryNative(player, slot, out var key) &&
            Hidden(player, key);
    }

    internal static bool ShouldHideAccessory(Player player, int index, Item item, bool modded) =>
        AccessoryVanityHooks.Active && CanReadAppearance(player) &&
        (modded || (index >= 13 && index <= 19)) &&
        NativeVanitySlotBoundary.TryResolveContribution(player, index, item, modded, true, out var key) &&
        Hidden(player, key);

    // Called only at the native Mod dye loop, with the exact evaluated item
    // and its index. The native method has already checked vanity eligibility.
    internal static bool ShouldHideModDye(Player player, int index, Item item, bool socialSlots) =>
        socialSlots && ShouldHideAccessory(player, index, item, true);
}
