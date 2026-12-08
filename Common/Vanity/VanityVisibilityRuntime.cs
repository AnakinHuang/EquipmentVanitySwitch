using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace EquipmentVanitySwitch.Common.Vanity;

// B3a/B3b intermediate candidates deliberately expose only singleplayer
// controls. B3c owns multiplayer effective snapshots, not observer config.
internal static class VanityVisibilityRuntime
{
    private static bool LocalSingleplayer(Player player) =>
        !Main.dedServ && !Main.gameMenu && Main.netMode == NetmodeID.SinglePlayer &&
        player != null && player.active && ReferenceEquals(player, Main.LocalPlayer);

    internal static bool ArmorControlsAvailable(Player player)
    {
        if (!ArmorVanityHooks.Active || !LocalSingleplayer(player) || player.dead ||
            !player.TryGetModPlayer(out VanityPreferencePlayer state) || !state.CanEdit)
            return false;
        var config = ModContent.GetInstance<EVSClientConfig>();
        return config.EnableVanityVisibility && config.ControlArmorVanity;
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
        if (!ArmorControlsAvailable(local) ||
            !NativeVanitySlotBoundary.TryResolveInventory(local, local.armor, context, slot,
                true, out key) || !local.TryGetModPlayer(out preferences))
            return false;
        player = local;
        return true;
    }

    internal static bool ShouldHideArmor(Player player, int slot)
    {
        if (!ArmorVanityHooks.Active || slot < 10 || slot > 12 ||
            !LocalSingleplayer(player) ||
            !NativeVanitySlotIdentity.TryNative(player, slot, out VanitySlotKey key) ||
            !player.TryGetModPlayer(out VanityPreferencePlayer state))
            return false;
        var config = ModContent.GetInstance<EVSClientConfig>();
        return VanityVisibilityPolicy.Allows(key, config.EnableVanityVisibility,
            config.ControlArmorVanity, false, false) && state.IsHidden(key);
    }
}
