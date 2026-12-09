using System;
using System.Collections.Generic;
using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.UI;
using EquipmentVanitySwitch.Common.Diagnostics;

namespace EquipmentVanitySwitch.Common.Functional;

internal sealed class FunctionalArmorSetTooltipGlobalItem : GlobalItem
{
    private static Item hoveredVanityItem;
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
        hoveredVanityItem = null;
        hoveredTick = 0;
    }

    private static void MouseHover(On_ItemSlot.orig_MouseHover_ItemArray_int_int orig,
        Item[] inventory, int context, int slot)
    {
        orig(inventory, context, slot);
        ClearHover();

        if (Main.dedServ || Main.gameMenu || context != ItemSlot.Context.EquipArmorVanity ||
            !EquipmentDiagnostics.TryLocalPlayer(out var player) || player.armor == null ||
            !ReferenceEquals(inventory, player.armor) || slot < 10 || slot > 12 ||
            Main.HoverItem == null || Main.HoverItem.IsAir ||
            !FunctionalArmorSetRuntime.TryGetTooltip(player, out _))
            return;

        hoveredVanityItem = Main.HoverItem;
        hoveredTick = Main.GameUpdateCount;
        Main.HoverItem.social = false;
    }

    public override void ModifyTooltips(Item item, List<TooltipLine> tooltips)
    {
        if (item == null || Main.dedServ || Main.gameMenu ||
            !ReferenceEquals(item, hoveredVanityItem) || hoveredTick != Main.GameUpdateCount ||
            !EquipmentDiagnostics.TryLocalPlayer(out var player) ||
            !FunctionalArmorSetRuntime.TryGetTooltip(player, out var sample) ||
            !ArmorSetTooltipPolicy.ShouldShowBonus(true, sample.Description))
            return;

        tooltips.Add(new TooltipLine(Mod, "VanitySetBonus",
            "[c/F29AAE:" + L("VanitySetBonus") + "] " + sample.Description));
        tooltips.Add(new TooltipLine(Mod, "VanitySetModCallbacks",
            "[c/AAAAAA:" + L(sample.ModCallbacksAllowed ? "ModCallbacksAllowed" : "ModCallbacksDisabled") + "]"));
        if (!sample.ModCallbacksAllowed)
            tooltips.Add(new TooltipLine(Mod, "VanitySetModCallbacksHint",
                "[c/AAAAAA:" + L("ModCallbacksHint") + "]"));

        var client = ModContent.GetInstance<EVSClientConfig>();
        if (client != null && client.ShowSourceMod)
        {
            string sources = SourceMods(sample);
            if (ArmorSetTooltipPolicy.ShouldShowSourceMod(true, sources))
                tooltips.Add(new TooltipLine(Mod, "VanitySetSourceMod",
                    "[c/E3C989:" + L("SourceMod") + "] " + sources));
        }
    }

    private static string SourceMods(FunctionalArmorSetRuntime.TooltipSnapshot sample)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var names = new List<string>(3);
        Add(sample.Head);
        Add(sample.Body);
        Add(sample.Legs);
        return string.Join(", ", names);

        void Add(ArmorItem<Item> armor)
        {
            if (!armor.Present) return;
            Mod source = armor.Item.ModItem?.Mod;
            string identity = source?.Name ?? "Terraria";
            if (!seen.Add(identity)) return;
            string displayName = source == null
                ? L("VanillaSource")
                : string.IsNullOrWhiteSpace(source.DisplayName) ? source.Name : source.DisplayName;
            names.Add(displayName);
        }
    }
}
