using System.Collections.Generic;
using EquipmentVanitySwitch.Common.UI;
using Terraria.Localization;
using Terraria.ModLoader;

namespace EquipmentVanitySwitch.Common.Functional;

internal static class ArmorBonusText
{
    internal static void Append(Mod mod, List<TooltipLine> lines, string description)
    {
        const string root = "Mods.EquipmentVanitySwitch.";
        string title = Language.GetTextValue(root + "SetTooltip.VanitySetBonus");
        lines.Add(new TooltipLine(mod, "VanitySetBonus", "[c/F29AAE:" + title + "]"));
        if (string.IsNullOrWhiteSpace(description))
            lines.Add(new TooltipLine(mod, "VanitySetDescription0",
                "[c/AAAAAA:" + Language.GetTextValue(root + "Statistics.None") + "]"));
        else
            HudTooltipText.AppendNativeLines(mod, lines, "VanitySetDescription", description, full: true);
    }
}
