using System;
using System.Collections.Generic;
using System.Reflection;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.Default;

namespace EquipmentVanitySwitch.Common.Vanity;

// Native callers supply the result of their existing eligibility branch.
// Never re-run IsEnabled, SharedSlotHasLoadoutConflict, PreDraw or other
// foreign callbacks just to decide whether to expose a cosmetic control.
internal static class NativeVanitySlotBoundary
{
    private static readonly Dictionary<Type, bool> supportedSlotPath = new();

    internal static void Clear() => supportedSlotPath.Clear();

    internal static bool TryResolveInventory(Player player, Item[] items, int context, int index,
        bool nativeAccepted, out VanitySlotKey key)
    {
        key = default;
        // Input is local-owner-only. Empty vanity slots are legitimate keys.
        if (!nativeAccepted || Main.gameMenu || Main.dedServ || Main.netMode == NetmodeID.Server ||
            player == null || !player.active || player.dead || Main.myPlayer < 0 ||
            Main.myPlayer >= Main.maxPlayers || !ReferenceEquals(player, Main.LocalPlayer) ||
            items == null || index < 0 || index >= items.Length)
            return false;

        bool modded = context == -11;
        if (!modded)
        {
            if ((context != 8 && context != 9 && context != 11) || !ReferenceEquals(items, player.armor))
                return false;
        }
        else if (!player.TryGetModPlayer(out ModAccessorySlotPlayer slots) ||
            items.Length % 2 != 0 || items.Length / 2 != slots.SlotCount)
            return false;

        // The new functional domain is never passed to the existing vanity
        // contribution or gameplay eligibility resolvers.
        if (context == 8)
            return NativeVanityTarget.Ready && items[index] != null &&
                VanitySlotKey.TryFunctionalArmor(player.CurrentLoadoutIndex, index, out key);

        if (!TryResolve(player, index, items[index], modded, nativeAccepted, out var resolved) ||
            !resolved.MatchesInventoryContext(context))
            return false;

        key = resolved;
        return true;
    }

    // Appearance is evaluated for the actual wearer, not the observing
    // local player. The caller still owns effective local/remote policy.
    internal static bool TryResolveContribution(Player player, int index, Item item,
        bool modded, bool nativeAccepted, out VanitySlotKey key) =>
        TryResolve(player, index, item, modded, nativeAccepted, out key);

    private static bool TryResolve(Player player, int index, Item item, bool modded,
        bool nativeAccepted, out VanitySlotKey key)
    {
        key = default;
        if (!NativeVanityTarget.Ready || !nativeAccepted || player == null || item == null)
            return false;

        if (!modded)
        {
            if (!NativeVanitySlotIdentity.TryNative(player, index, out var nativeKey) ||
                !ReferenceEquals(player.armor[index], item))
                return false;
            key = nativeKey;
            return true;
        }

        // ModAccessorySlot.VanityItem is a nonvirtual accessor to the
        // current player's array. Never redirect the foreign player context.
        if (!ReferenceEquals(Main.CurrentPlayer, player) ||
            !NativeVanitySlotIdentity.TryModVanity(player, index, out var candidate, out var modKey))
            return false;
        try
        {
            // A custom PreDraw or whole-slot effect override cannot be
            // assumed to follow our native entry points. UI and appearance
            // use the same conservative support gate. MoreAccessories 1.5.1
            // inherits both methods; ExtraAccSlot is not a ModAccessorySlot.
            if (!UsesSupportedPath(candidate.GetType()) ||
                !ReferenceEquals(candidate.VanityItem, item))
                return false;
            key = modKey;
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static bool UsesSupportedPath(Type type)
    {
        if (supportedSlotPath.TryGetValue(type, out bool known))
            return known;
        bool result = false;
        try
        {
            MethodInfo method = type.GetMethod(nameof(ModAccessorySlot.PreDraw),
                BindingFlags.Public | BindingFlags.Instance, null,
                new[] { typeof(AccessorySlotType), typeof(Item), typeof(Vector2), typeof(bool) }, null);
            MethodInfo effects = type.GetMethod(nameof(ModAccessorySlot.ApplyEquipEffects),
                BindingFlags.Public | BindingFlags.Instance, null, Type.EmptyTypes, null);
            result = method?.DeclaringType == typeof(ModAccessorySlot) &&
                effects?.DeclaringType == typeof(ModAccessorySlot);
        }
        catch (Exception)
        {
            // Unknown draw behavior: no control, leave native UI alone.
        }
        supportedSlotPath[type] = result;
        return result;
    }
}
