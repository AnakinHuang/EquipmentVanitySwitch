namespace EquipmentVanitySwitch.Common.Vanity;

// The group readiness/owner/effective snapshot are checked by the caller.
// Visibility policy never participates in functional equipment eligibility.
internal static class VanityVisibilityPolicy
{
    internal static bool Allows(VanitySlotKey key, bool master, bool armor, bool accessory, bool mod)
    {
        if (!master || !key.IsValid)
            return false;
        return key.Kind switch
        {
            VanitySlotKind.Native => key.NativeRow < 3 ? armor : accessory,
            VanitySlotKind.Mod => mod,
            _ => false
        };
    }
}
