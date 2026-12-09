namespace EquipmentVanitySwitch.Common.Functional;

internal static class ArmorSetTooltipPolicy
{
    internal static bool ShouldShowBonus(bool wornArmor, string description) =>
        wornArmor && !string.IsNullOrWhiteSpace(description);

    internal static bool ShouldShowSourceMod(bool showSourceMod, string sourceMods) =>
        showSourceMod && !string.IsNullOrWhiteSpace(sourceMods);
}
