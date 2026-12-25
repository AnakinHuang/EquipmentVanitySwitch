using System;
using System.Collections.Generic;
using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.Default;
using Terraria.UI;
using EquipmentVanitySwitch.Common.Diagnostics;
using EquipmentVanitySwitch.Common.Vanity;
using EquipmentVanitySwitch.Common.UI;

namespace EquipmentVanitySwitch.Common.Functional;

// Keep native item tooltip drawing. MouseHover supplies the exact slot;
// ModifyTooltips receives the native hover clone, not the equipment Item.
internal sealed class FunctionalAccessoryTooltipGlobalItem : GlobalItem
{
    private static Item[] inventory;
    private static int context, index, loadout;
    private static Item original, clone;
    private static Player owner;
    private static ulong tick;
    private static bool installed;

    public override void Load()
    {
        if (Main.dedServ || installed) return;
        On_ItemSlot.MouseHover_ItemArray_int_int += MouseHover;
        installed = true;
    }

    public override void Unload()
    {
        if (installed) On_ItemSlot.MouseHover_ItemArray_int_int -= MouseHover;
        installed = false;
        ClearHover();
    }

    internal static void ClearHover()
    {
        inventory = null;
        original = clone = null;
        owner = null;
    }

    private static bool SameItem(Item a, Item b) => a != null && b != null && !a.IsAir && !b.IsAir &&
        a.type == b.type && a.netID == b.netID && a.prefix == b.prefix && a.stack == b.stack;

    private static bool TryResolve(Player player, Item[] items, int slotContext, int slotIndex,
        out VanitySlotKey key, out bool vanity)
    {
        key = default;
        vanity = Math.Abs(slotContext) == ItemSlot.Context.EquipAccessoryVanity;
        if (!vanity && Math.Abs(slotContext) != ItemSlot.Context.EquipAccessory) return false;
        if (items == null || slotIndex < 0 || slotIndex >= items.Length || items[slotIndex] == null ||
            items[slotIndex].IsAir || !VanitySlotKey.ValidLoadout(player.CurrentLoadoutIndex)) return false;
        if (ReferenceEquals(items, player.armor))
        {
            int row = vanity ? slotIndex - 10 : slotIndex;
            return slotContext > 0 && row >= 3 && row <= 9 &&
                VanitySlotKey.TryNativeRow(player.CurrentLoadoutIndex, row, out key);
        }

        // AccessorySlotLoader.DrawSlot calls MouseHover with Math.Abs(context).
        // Use storage shape and the actual player's slot item, not context sign alone.
        if (!player.TryGetModPlayer(out ModAccessorySlotPlayer slots) ||
            items.Length % 2 != 0 || items.Length / 2 != slots.SlotCount ||
            !ReferenceEquals(Main.CurrentPlayer, player)) return false;
        int vanityIndex = vanity ? slotIndex : slotIndex + slots.SlotCount;
        if ((!vanity && slotIndex >= slots.LoadedSlotCount) ||
            !NativeVanitySlotIdentity.TryModVanity(player, vanityIndex, out var slot, out key) ||
            !ReferenceEquals(slot.ModSlotPlayer, slots)) return false;
        return ReferenceEquals(vanity ? slot.VanityItem : slot.FunctionalItem, items[slotIndex]);
    }

    private static void MouseHover(On_ItemSlot.orig_MouseHover_ItemArray_int_int orig,
        Item[] items, int slotContext, int slotIndex)
    {
        ClearHover();
        Item prior = Main.HoverItem;
        orig(items, slotContext, slotIndex);
        try
        {
            if (!EquipmentDiagnostics.TryLocalPlayer(out var player) ||
                !TryResolve(player, items, slotContext, slotIndex, out _, out _) ||
                ReferenceEquals(prior, Main.HoverItem) || !SameItem(items[slotIndex], Main.HoverItem))
                return;
            inventory = items;
            context = slotContext;
            index = slotIndex;
            original = items[slotIndex];
            clone = Main.HoverItem;
            owner = player;
            loadout = player.CurrentLoadoutIndex;
            tick = Main.GameUpdateCount;
        }
        catch (Exception) { ClearHover(); }
    }

    public override void ModifyTooltips(Item item, List<TooltipLine> tooltips)
    {
        try
        {
            if (!ReferenceEquals(item, clone) || !ReferenceEquals(Main.HoverItem, clone) ||
                tick != Main.GameUpdateCount || !EquipmentDiagnostics.TryLocalPlayer(out var player) ||
                !ReferenceEquals(owner, player) || loadout != player.CurrentLoadoutIndex ||
                !TryResolve(player, inventory, context, index, out var key, out bool vanity) ||
                !ReferenceEquals(inventory[index], original) || !SameItem(original, item)) return;
            if (vanity)
            {
                var badge = FunctionalAccessoryRuntime.TooltipBadge(player, key, original);
                string path = "Mods.EquipmentVanitySwitch.AccessoryTooltip." + badge.Label;
                string label = badge.Limit is int limit ? Language.GetTextValue(path, limit) : Language.GetTextValue(path);
                tooltips.Insert(0, new TooltipLine(Mod, "AccessorySlotState",
                    "[c/" + AccessoryTooltipPolicy.Color(badge.State) + ":［" + label + "］]"));
            }

            var client = ModContent.GetInstance<EVSClientConfig>();
            Mod source = original.ModItem?.Mod;
            if (client?.ShowSourceMod == true)
                SourceModTooltip.AppendLines(Mod, tooltips, "AccessorySourceMod",
                    SourceModTooltip.Format(Mod, source,
                        Language.GetTextValue("Mods.EquipmentVanitySwitch.AccessoryTooltip.SourceMod"),
                        Language.GetTextValue("Mods.EquipmentVanitySwitch.AccessoryTooltip.VanillaSource")));
        }
        catch (Exception) { ClearHover(); } // Presentation failure must preserve the native tooltip.
    }
}
