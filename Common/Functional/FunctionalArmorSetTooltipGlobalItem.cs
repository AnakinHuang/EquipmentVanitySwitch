using System;
using System.Collections.Generic;
using Terraria;
using Terraria.Localization;
using Terraria.ModLoader;

namespace EquipmentVanitySwitch.Common.Functional;

// Adds the second native set description after Terraria's own SetBonus line.
// The original player.setBonus and native tooltip renderer remain untouched.
internal sealed class FunctionalArmorSetTooltipGlobalItem : GlobalItem
{
    private static string L(string key) =>
        Language.GetTextValue("Mods.EquipmentVanitySwitch.SetTooltip." + key);

    public override void ModifyTooltips(Item item, List<TooltipLine> tooltips)
    {
        if (item == null || !item.wornArmor || Main.dedServ || Main.gameMenu ||
            !FunctionalArmorSetRuntime.TryGetTooltip(Main.LocalPlayer, out var sample) ||
            !ArmorSetTooltipPolicy.ShouldShowBonus(item.wornArmor, sample.Description))
            return;

        tooltips.Add(new TooltipLine(Mod, "VanitySetBonus",
            "[c/F29AAE:" + L("VanitySetBonus") + "] " + sample.Description));

        tooltips.Add(new TooltipLine(Mod, "VanitySetModCallbacks",
            "[c/AAAAAA:" + L(sample.ModCallbacksAllowed ? "ModCallbacksAllowed" : "ModCallbacksDisabled") + "]"));
        if (!sample.ModCallbacksAllowed)
        {
            tooltips.Add(new TooltipLine(Mod, "VanitySetModCallbacksHint",
                "[c/AAAAAA:" + L("ModCallbacksHint") + "]"));
        }

        var client = ModContent.GetInstance<EVSClientConfig>();
        if (client != null && client.ShowSourceMod)
        {
            string sources = SourceMods(sample);
            if (ArmorSetTooltipPolicy.ShouldShowSourceMod(true, sources))
            {
                tooltips.Add(new TooltipLine(Mod, "VanitySetSourceMod",
                    "[c/E3C989:" + L("SourceMod") + "] " + sources));
            }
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
