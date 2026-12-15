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
    private static Item hoveredVanityItem;
    private static Item hoveredOriginal;
    private static Item[] hoveredInventory;
    private static Player hoveredOwner;
    private static int hoveredSlot, hoveredLoadout;
    private static ArmorItem<Item> hoveredStamp;
    private static ulong hoveredTick;
    private static bool hookInstalled;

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
        hoveredVanityItem = hoveredOriginal = null;
        hoveredInventory = null;
        hoveredOwner = null;
        hoveredSlot = hoveredLoadout = -1;
        hoveredStamp = default;
        hoveredTick = 0;
    }

    private static void MouseHover(On_ItemSlot.orig_MouseHover_ItemArray_int_int orig,
        Item[] inventory, int context, int slot)
    {
        ClearHover();
        Item prior = Main.HoverItem;
        orig(inventory, context, slot);
        try
        {
            if (Main.dedServ || Main.gameMenu || context != ItemSlot.Context.EquipArmorVanity ||
                !EquipmentDiagnostics.TryLocalPlayer(out var player) || player.armor == null ||
                !ReferenceEquals(inventory, player.armor) || slot < 10 || slot > 12 ||
                slot >= inventory.Length || ReferenceEquals(prior, Main.HoverItem) ||
                !SameItem(inventory[slot], Main.HoverItem))
                return;

            var stamp = FunctionalArmorRuntime.Describe(inventory[slot]);
            if (!stamp.Present) return;

            hoveredVanityItem = Main.HoverItem;
            hoveredOriginal = inventory[slot];
            hoveredInventory = inventory;
            hoveredOwner = player;
            hoveredSlot = slot;
            hoveredLoadout = player.CurrentLoadoutIndex;
            hoveredStamp = stamp;
            hoveredTick = Main.GameUpdateCount;
            // Preserve the established native hover-clone behavior only.
            if (FunctionalArmorSetRuntime.TryGetTooltip(player, out var sample) &&
                ArmorSetTooltipPolicy.SameStamp(slot switch { 10 => sample.Head, 11 => sample.Body, _ => sample.Legs }, stamp))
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
                !ReferenceEquals(item, hoveredVanityItem) || !ReferenceEquals(Main.HoverItem, hoveredVanityItem) ||
                !EquipmentDiagnostics.TryLocalPlayer(out var player) || hoveredInventory == null ||
                hoveredSlot < 10 || hoveredSlot > 12 || hoveredSlot >= hoveredInventory.Length ||
                !ArmorSetTooltipPolicy.ExactHover(hoveredOwner, player, hoveredLoadout, player.CurrentLoadoutIndex,
                    hoveredTick, Main.GameUpdateCount, ReferenceEquals(hoveredInventory, player.armor),
                    hoveredSlot, ReferenceEquals(hoveredInventory[hoveredSlot], hoveredOriginal),
                    ReferenceEquals(item, hoveredVanityItem), SameItem(hoveredOriginal, item) &&
                    ArmorSetTooltipPolicy.SameStamp(hoveredStamp, FunctionalArmorRuntime.Describe(hoveredOriginal))))
                return;

            CorrectSetLines(player, tooltips);
            var state = FunctionalArmorRuntime.TooltipState(player, hoveredSlot - 10, hoveredOriginal);
            string label = Language.GetTextValue("Mods.EquipmentVanitySwitch.ArmorTooltip." +
                ArmorSlotTooltipPolicy.Label(state));
            tooltips.Insert(0, new TooltipLine(Mod, "ArmorSlotState",
                "[c/" + ArmorSlotTooltipPolicy.Color(state) + ":［" + label + "］]"));

            // Status is independent of the optional set-description block.
            if (!FunctionalArmorSetRuntime.TryGetTooltip(player, out var sample) ||
                !ArmorSetTooltipPolicy.ShouldShowBonus(true, sample.Description))
                return;

            var captured = hoveredSlot switch { 10 => sample.Head, 11 => sample.Body, _ => sample.Legs };
            if (!ArmorSetTooltipPolicy.SameStamp(captured, hoveredStamp)) return;

            // Build atomically; a presentation error cannot leave a partial EVS block.
            var extra = new List<TooltipLine>();
            extra.Add(new TooltipLine(Mod, "VanitySetBonus", "[c/F29AAE:" + L("VanitySetBonus") + "]"));
            HudTooltipText.AppendNativeLines(Mod, extra, "VanitySetDescription", sample.Description, full: true);
            extra.Add(new TooltipLine(Mod, "VanitySetModCallbacks",
                "[c/AAAAAA:" + L(sample.ModCallbacksAllowed ? "ModCallbacksAllowed" : "ModCallbacksDisabled") + "]"));
            if (!sample.ModCallbacksAllowed)
                HudTooltipText.AppendNativeLines(Mod, extra, "VanitySetModCallbacksHint",
                    L("ModCallbacksHint"), full: true, color: "AAAAAA");

            var client = ModContent.GetInstance<EVSClientConfig>();
            if (client != null && client.ShowSourceMod)
            {
                string sources = SourceMods(sample);
                if (ArmorSetTooltipPolicy.ShouldShowSourceMod(true, sources))
                    SourceModTooltip.AppendLines(Mod, extra, "VanitySetSourceMod", sources);
            }
            tooltips.AddRange(extra);
        }
        catch (Exception) { ClearHover(); } // Preserve the native tooltip on failure.
    }

    // sortAfter ensures both providers have supplied their lines. Only the
    // exact vanity hover reaches here. Keep ATS's separate stats message.
    private void CorrectSetLines(Player player, List<TooltipLine> lines)
    {
        static bool AtsBonus(TooltipLine line) =>
            line.Mod == "Antisocial" && line.Name == "SocialArmorSetCheat";

        if (!ArmorSetFrameworkBridge.Active)
        {
            if (FunctionalArmorSetRuntime.StaleExternalSet(player)) lines.RemoveAll(AtsBonus);
            return;
        }

        // MASF leaves the primary text in player.setBonus, so ATS 1.7 can
        // cache that string even when the vanity set is incomplete.
        if (!FunctionalProviderCoverage.TryReadArmor(out bool foreign)) return;
        lines.RemoveAll(t => t.Mod == ArmorSetFrameworkBridge.ModName && t.Name == "SetBonus");
        int index = lines.FindIndex(AtsBonus);
        lines.RemoveAll(AtsBonus);
        if (!foreign) return;

        string text = player.GetModPlayer<FunctionalArmorSetPlayer>().Framework?.Description(player, true);
        if (string.IsNullOrWhiteSpace(text)) return;
        if (index < 0) index = lines.FindIndex(t => t.Mod == "Antisocial" && t.Name == "SocialCheat");
        lines.Insert(index < 0 ? lines.Count : index,
            new TooltipLine(Mod, "AntisocialVanitySetBonus", Lang.tip[48].Value + " " + text));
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
