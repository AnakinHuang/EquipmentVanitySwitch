using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using EquipmentVanitySwitch.Common.Vanity;

namespace EquipmentVanitySwitch.Common;

internal sealed class WelcomePlayer : ModPlayer
{
    private static string L(string key) => Language.GetTextValue("Mods.EquipmentVanitySwitch.Welcome." + key);

    public override void OnEnterWorld()
    {
        if (Main.dedServ || Main.netMode == NetmodeID.Server || Player.whoAmI != Main.myPlayer ||
            !ModContent.GetInstance<EVSClientConfig>().ShowWelcomeMessage)
            return;
        string hint = VanityVisibilityRuntime.ArmorControlsAvailable(Player)
            ? L("ArmorVisibility") + L("Separator") : "";
        if (VanityVisibilityRuntime.AccessoryControlsAvailable(Player))
            hint += L("AccessoryVisibility") + L("Separator");
        Main.NewText($"{L("Title")} v{Mod.Version} · {L("Greeting")}{hint}{L("Settings")}{L("End")}", Color.White);
    }
}
