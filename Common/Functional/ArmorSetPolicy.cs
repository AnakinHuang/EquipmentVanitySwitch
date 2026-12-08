namespace EquipmentVanitySwitch.Common.Functional;

// Set bonuses are an independent native pass. The policy deliberately has
// no set-ID, IL-region, duplicate-item or reward-identity comparison.
internal static class ArmorSetPolicy
{
    internal static bool ShouldReplay(ArmorOptions options, bool providerKnown,
        bool foreignArmorOwner, bool hasEligibleVanityArmor) =>
        options.WantsSets && providerKnown && !foreignArmorOwner && hasEligibleVanityArmor;
}
