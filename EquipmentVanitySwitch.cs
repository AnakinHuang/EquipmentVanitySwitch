using System.IO;
using Terraria.ModLoader;
using EquipmentVanitySwitch.Common.Vanity;
using EquipmentVanitySwitch.Common;

namespace EquipmentVanitySwitch;

// Public authority capability and the private cosmetic snapshot protocol.
public sealed class EquipmentVanitySwitchMod : Mod
{
    public override void HandlePacket(BinaryReader reader, int whoAmI) =>
        VanityCosmeticSync.Receive(reader, whoAmI);

    public override object Call(params object[] args)
    {
        if (args is { Length: 2 } && args[0] is "GetServerConfigGuestEditV1" &&
            args[1] is nameof(EVSServerConfig))
            return EVSServerConfig.GuestEditsAllowed;
        return null;
    }
}
