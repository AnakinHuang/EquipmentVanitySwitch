using System.ComponentModel;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;

namespace EquipmentVanitySwitch.Common;

[BackgroundColor(73, 44, 57, 216)]
public sealed class EVSServerConfig : ModConfig
{
    public override ConfigScope Mode => ConfigScope.ServerSide;

    [Header("General")]
    [DefaultValue(true)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool RestrictServerConfigChanges = true;

    internal static bool GuestEditsAllowed =>
        ModContent.GetInstance<EVSServerConfig>()?.RestrictServerConfigChanges == false;

    public override bool AcceptClientChanges(ModConfig pendingConfig, int whoAmI, ref NetworkText message)
    {
        if (Main.netMode == NetmodeID.Server && pendingConfig is EVSServerConfig pending &&
            whoAmI >= 0 && whoAmI < Main.maxPlayers && whoAmI < Main.player.Length &&
            Main.player[whoAmI].active)
        {
            bool host = whoAmI < Main.countsAsHostForGameplay.Length && Main.countsAsHostForGameplay[whoAmI];
            var current = ModContent.GetInstance<EVSServerConfig>();
            if (current != null && (host || (!current.RestrictServerConfigChanges &&
                pending.RestrictServerConfigChanges == current.RestrictServerConfigChanges)))
                return base.AcceptClientChanges(pendingConfig, whoAmI, ref message);
        }
        message = NetworkText.FromKey("Mods.EquipmentVanitySwitch.Authority.HostOnly");
        return false;
    }
}
