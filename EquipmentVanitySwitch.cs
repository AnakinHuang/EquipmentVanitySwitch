using Terraria.ModLoader;
using EquipmentVanitySwitch.Common;

namespace EquipmentVanitySwitch;

// Shared foundation only. No equipment hooks or statistics API yet.
public sealed class EquipmentVanitySwitchMod : Mod
{
    public override object Call(params object[] args)
    {
        if (args is { Length: 2 } && args[0] is "GetServerConfigGuestEditV1" &&
            args[1] is nameof(EVSServerConfig))
            return EVSServerConfig.GuestEditsAllowed;
        return null;
    }
}
