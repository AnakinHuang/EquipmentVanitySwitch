using System;
using System.Collections.Generic;
using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.UI;
using EquipmentVanitySwitch.Common.Diagnostics;
using EquipmentVanitySwitch.Common.UI;

namespace EquipmentVanitySwitch.Common.Functional;

internal sealed class FunctionalArmorSetTooltipGlobalItem : GlobalItem
{
    private static Item hoveredClone;
    private static Item hoveredOriginal;
    private static Item[] hoveredInventory;
    private static Player hoveredOwner;
    private static int hoveredSlot, hoveredLoadout;
    private static ArmorItem<Item> hoveredStamp;
    private static ulong hoveredTick;
    private static bool hookInstalled;
    private static int hoveredColumn = -1;
    private static bool primary;

    private static string L(string key) =>
        Language.GetTextValue("Mods.EquipmentVanitySwitch.SetTooltip." + key);

    public override void Load()
    {
        if (Main.dedServ || hookInstalled) return;
        On_ItemSlot.MouseHover_ItemArray_int_int += MouseHover;
        hookInstalled = true;
    }

    public override void Unload()
    {
        if (hookInstalled)
            On_ItemSlot.MouseHover_ItemArray_int_int -= MouseHover;
        hookInstalled = false;
        ClearHover();
    }

    internal static void ClearHover()
    {
        hoveredClone = hoveredOriginal = null;
        hoveredInventory = null;
        hoveredOwner = null;
        hoveredSlot = hoveredLoadout = hoveredColumn = -1;
        primary = false;
        hoveredStamp = default;
        hoveredTick = 0;
    }

    internal static void TrackColumn(ExtraArmorPlayer rack, int column, int row)
    {
        ClearHover();
        hoveredColumn = column;
        Track(rack.Player, rack.Columns[column], row);
    }

    private static void Track(Player player, Item[] inventory, int slot)
    {
        hoveredClone = Main.HoverItem;
        hoveredOriginal = inventory[slot];
        hoveredInventory = inventory;
        hoveredOwner = player;
        hoveredSlot = slot;
        hoveredLoadout = player.CurrentLoadoutIndex;
        hoveredStamp = FunctionalArmorRuntime.Describe(hoveredOriginal);
        hoveredTick = Main.GameUpdateCount;
    }

    private static void MouseHover(On_ItemSlot.orig_MouseHover_ItemArray_int_int orig,
        Item[] inventory, int context, int slot)
    {
        ClearHover();
        Item prior = Main.HoverItem;
        orig(inventory, context, slot);
        try
        {
            primary = context == ItemSlot.Context.EquipArmor && slot is >= 0 and <= 2;
            bool vanity = context == ItemSlot.Context.EquipArmorVanity && slot is >= 10 and <= 12;
            if (Main.dedServ || Main.gameMenu || !(primary || vanity) ||
                !EquipmentDiagnostics.TryLocalPlayer(out var player) || player.armor == null ||
                !ReferenceEquals(inventory, player.armor) ||
                slot >= inventory.Length || ReferenceEquals(prior, Main.HoverItem) ||
                !SameItem(inventory[slot], Main.HoverItem))
                return;

            Track(player, inventory, slot);
            if (primary || !hoveredStamp.Present) return;
            // Preserve the established native hover-clone behavior only.
            if (FunctionalArmorSetRuntime.TryGetTooltip(player, out var sample) &&
                ArmorSetTooltipPolicy.SameStamp(slot switch { 10 => sample.Head, 11 => sample.Body, _ => sample.Legs }, hoveredStamp))
                Main.HoverItem.social = false;
        }
        catch (Exception) { ClearHover(); }
    }

    private static bool SameItem(Item a, Item b) => a != null && b != null && !a.IsAir && !b.IsAir &&
        a.type == b.type && a.netID == b.netID && a.prefix == b.prefix && a.stack == b.stack &&
        a.headSlot == b.headSlot && a.bodySlot == b.bodySlot && a.legSlot == b.legSlot;

    public override void ModifyTooltips(Item item, List<TooltipLine> tooltips)
    {
        try
        {
            if (item == null || Main.dedServ || Main.gameMenu ||
                !ReferenceEquals(item, hoveredClone) || !ReferenceEquals(Main.HoverItem, hoveredClone) ||
                !EquipmentDiagnostics.TryLocalPlayer(out var player) || hoveredInventory == null ||
                hoveredSlot < 0 || hoveredSlot >= hoveredInventory.Length)
                return;

            bool column = hoveredColumn >= 0;
            var rack = column ? player.GetModPlayer<ExtraArmorPlayer>() : null;
            var inventory = column ? rack.Columns[hoveredColumn] : player.armor;
            int part = column || primary ? hoveredSlot : hoveredSlot - 10;
            if (!ArmorSetTooltipPolicy.ExactHover(hoveredOwner, player, hoveredLoadout, player.CurrentLoadoutIndex,
                    hoveredTick, Main.GameUpdateCount, ReferenceEquals(hoveredInventory, inventory),
                    hoveredSlot, ReferenceEquals(hoveredInventory[hoveredSlot], hoveredOriginal),
                    ReferenceEquals(item, hoveredClone), SameItem(hoveredOriginal, item) &&
                    ArmorSetTooltipPolicy.SameStamp(hoveredStamp, FunctionalArmorRuntime.Describe(hoveredOriginal)),
                    firstSlot: column || primary ? 0 : 10))
                return;

            var extra = new List<TooltipLine>(4);
            string text;
            FunctionalArmorSetRuntime.TooltipSnapshot sample = default;
            ArmorSlotTooltipState state = default;
            string statusLabel = null;
            if (primary)
            {
                var native = tooltips.Find(line => line.Mod == "Terraria" && line.Name == "SetBonus");
                text = native == null ? player.setBonus : WithoutTitle(native.Text);
            }
            else if (column)
            {
                state = rack.Tooltip(hoveredColumn, part, out text);
                if (!string.IsNullOrWhiteSpace(text))
                    sample = new(FunctionalArmorRuntime.Describe(inventory[0]),
                        FunctionalArmorRuntime.Describe(inventory[1]),
                        FunctionalArmorRuntime.Describe(inventory[2]), text, true);
            }
            else
            {
                state = FunctionalArmorRuntime.TooltipStateAndLabel(player, part, hoveredOriginal, out statusLabel);
                text = VanityDescription(player, state, tooltips, out sample);
            }

            text = CatalystArmor.Describe(inventory, column || primary ? 0 : 10, text);
            ArmorBonusText.Append(Mod, extra, text);
            if (!string.IsNullOrWhiteSpace(sample.Description) && !string.IsNullOrWhiteSpace(text))
                AppendDetails(sample, extra, column);
            // Only replace a proven armor hover. Keep ATS's separate stats message.
            tooltips.RemoveAll(t => t.Name == "SetBonus" && (t.Mod == "Terraria" ||
                t.Mod == ArmorSetFrameworkBridge.ModName) || AtsBonus(t));
            if (!primary)
            {
                string label = Language.GetTextValue("Mods.EquipmentVanitySwitch.ArmorTooltip." +
                    (statusLabel ?? state.ToString()));
                tooltips.Insert(0, new TooltipLine(Mod, "ArmorSlotState",
                    "[c/" + ArmorSlotTooltipPolicy.Color(state) + ":［" + label + "］]"));
            }
            tooltips.AddRange(extra);
        }
        catch (Exception) { ClearHover(); }
    }

    private static bool AtsBonus(TooltipLine line) =>
        line.Mod == "Antisocial" && line.Name == "SocialArmorSetCheat";

    private static string WithoutTitle(string text)
    {
        string title = Lang.tip[48].Value;
        return text != null && text.StartsWith(title, StringComparison.Ordinal)
            ? text.Substring(title.Length).TrimStart() : text;
    }

    private string VanityDescription(Player player, ArmorSlotTooltipState state,
        List<TooltipLine> lines, out FunctionalArmorSetRuntime.TooltipSnapshot sample)
    {
        sample = default;
        if (state == ArmorSlotTooltipState.ExternalOwner)
        {
            if (FunctionalArmorSetRuntime.StaleExternalSet(player)) return null;
            return ArmorSetFrameworkBridge.Active
                ? player.GetModPlayer<FunctionalArmorSetPlayer>().Framework?.Description(player, true)
                : WithoutTitle(lines.Find(AtsBonus)?.Text);
        }
        if (!FunctionalArmorSetRuntime.TryGetTooltip(player, out sample) ||
            !ArmorSetTooltipPolicy.ShouldShowBonus(true, sample.Description)) return null;
        var captured = hoveredSlot switch { 10 => sample.Head, 11 => sample.Body, _ => sample.Legs };
        if (!ArmorSetTooltipPolicy.SameStamp(captured, hoveredStamp)) return null;

        return sample.Description;
    }

    private void AppendDetails(FunctionalArmorSetRuntime.TooltipSnapshot sample, List<TooltipLine> extra, bool column)
    {
        var client = ModContent.GetInstance<EVSClientConfig>();
        if (!column && client.DebugMode)
        {
            extra.Add(new TooltipLine(Mod, "VanitySetModCallbacks",
                "[c/AAAAAA:" + L(sample.ModCallbacksAllowed ? "ModCallbacksAllowed" : "ModCallbacksDisabled") + "]"));
            if (!sample.ModCallbacksAllowed)
                HudTooltipText.AppendNativeLines(Mod, extra, "VanitySetModCallbacksHint",
                    L("ModCallbacksHint"), full: true, color: "AAAAAA");
        }
        if (client.ShowSourceMod)
        {
            string sources = SourceMods(sample);
            if (ArmorSetTooltipPolicy.ShouldShowSourceMod(true, sources))
                SourceModTooltip.AppendLines(Mod, extra, "VanitySetSourceMod", sources);
        }
    }

    private string SourceMods(FunctionalArmorSetRuntime.TooltipSnapshot sample)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var names = new List<string>(3);
        Add(sample.Head);
        Add(sample.Body);
        Add(sample.Legs);
        return string.Join("\n", names);

        void Add(ArmorItem<Item> armor)
        {
            if (!armor.Present) return;
            Mod source = armor.Item.ModItem?.Mod;
            string identity = source?.Name ?? "Terraria";
            if (!seen.Add(identity)) return;
            string footer = SourceModTooltip.Format(Mod, source, L("SourceMod"), L("VanillaSource"));
            if (!string.IsNullOrEmpty(footer)) names.Add(footer);
        }
    }
}
