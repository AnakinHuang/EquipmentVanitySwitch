using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace EquipmentVanitySwitch.Common;

internal sealed class WelcomePlayer : ModPlayer
{
    private static string L(string key) => Language.GetTextValue("Mods.EquipmentVanitySwitch.Welcome." + key);

    public override void OnEnterWorld()
    {
        if (Main.dedServ || Main.netMode == NetmodeID.Server || Player.whoAmI != Main.myPlayer ||
            !ModContent.GetInstance<EVSClientConfig>().ShowWelcomeMessage)
            return;
        // Do not advertise planned visibility, statistics or functional features.
        Main.NewText($"{L("Title")} v{Mod.Version} · {L("Greeting")}{L("Settings")}{L("End")}", Color.White);
    }
}
