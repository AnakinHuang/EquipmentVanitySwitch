using System.IO;
using Terraria.ModLoader;
using EquipmentVanitySwitch.Common.Vanity;
using EquipmentVanitySwitch.Common;
using EquipmentVanitySwitch.Common.Diagnostics;

namespace EquipmentVanitySwitch;

// Public authority capability and the private cosmetic snapshot protocol.
public sealed class EquipmentVanitySwitchMod : Mod
{
    public override void HandlePacket(BinaryReader reader, int whoAmI) =>
        VanityCosmeticSync.Receive(reader, whoAmI);

    public override object Call(params object[] args)
    {
        if (args is ["RegisterPrefixEquipEffects", ModPrefix prefix, System.Action<Terraria.Item, Terraria.Player> callback])
            return MiscPrefixCompat.Register(prefix, callback);
        if (args is { Length: 2 } && args[0] is "GetServerConfigGuestEditV1" &&
            args[1] is nameof(EVSServerConfig))
            return EVSServerConfig.GuestEditsAllowed;
        if (args is { Length: 1 } && args[0] is string call)
            return call switch
            {
                "ProvidesArmorReforgingV1" => true,
                "GetArmorReforgeRulesV1" => (System.Func<(bool, bool, int, bool)>)(() => ArmorSlots.Rules),
                "ProvidesMiscReforgingV1" => true,
                "GetMiscReforgeRulesV1" => (System.Func<(bool, bool, int, bool)>)(() =>
                    (MiscSlots.Enabled, MiscSlots.Modded, MiscSlots.Cost, MiscSlots.Classic)),
                "GetStatisticsApiVersion" or "GetHudApiVersion" => 1,
                "GetStatisticsApiVersionV2" => 2,
                "GetStatisticsRowsV2" => EquipmentDiagnostics.GetRowsV2(),
                "GetStatisticsRowsV1" => EquipmentDiagnostics.GetRows(),
                "GetHudSurfaceIdsV1" => new[] { "Statistics" },
                _ => null
            };
        if (args is { Length: 2 } && args[0] is "GetHudStateV1" && args[1] is "Statistics")
            return EquipmentDiagnostics.TryLocalPlayer(out _)
                ? ModContent.GetInstance<EquipmentStatisticsUISystem>().PublicState : "Unavailable";
        return null;
    }
}
