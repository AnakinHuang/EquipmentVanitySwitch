namespace EquipmentVanitySwitch.Common.Functional;

internal static class ArmorSetTooltipPolicy
{
    internal static bool ShouldShowBonus(bool exactHoveredVanityArmor, string description) =>
        exactHoveredVanityArmor && !string.IsNullOrWhiteSpace(description);

    internal static bool ShouldShowSourceMod(bool enabled, string source) =>
        enabled && !string.IsNullOrWhiteSpace(source);
}
