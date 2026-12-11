using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using EquipmentVanitySwitch.Common.Vanity;
using EquipmentVanitySwitch.Common.Status;
using EquipmentVanitySwitch.Common.Diagnostics;

namespace EquipmentVanitySwitch.Common;

internal sealed class WelcomePlayer : ModPlayer
{
    private static string L(string key, params object[] args) =>
        Language.GetTextValue("Mods.EquipmentVanitySwitch.Welcome." + key, args);

    private static void AddBinding(List<string> hints, ModKeybind binding, string key)
    {
        if (binding == null) return;
        // The EVS statistics UI does not accept gamepad input.
        string[] keys = binding.GetAssignedKeys()
            .Where(value => !string.IsNullOrWhiteSpace(value)).Distinct().ToArray();
        if (keys.Length > 0) hints.Add(L(key, string.Join(" / ", keys)));
    }
    private const int WelcomeDelayTicks = 30;
    private int pendingTicks;
    private static WelcomePlayer pendingOwner;

    internal static void ClearPending()
    {
        if (pendingOwner != null) pendingOwner.pendingTicks = 0;
        pendingOwner = null;
    }

    public override void OnEnterWorld()
    {
        if (Main.dedServ || Main.netMode == NetmodeID.Server || Player.whoAmI != Main.myPlayer)
            return;
        ClearPending();
        if (!ModContent.GetInstance<EVSClientConfig>().ShowWelcomeMessage) return;
        pendingOwner = this;
        pendingTicks = WelcomeDelayTicks;
    }

    public override void PlayerDisconnect()
    {
        if (ReferenceEquals(pendingOwner, this)) ClearPending();
    }

    public override void PostUpdate()
    {
        if (pendingTicks <= 0 || !ReferenceEquals(pendingOwner, this)) return;
        if (Main.dedServ || Main.gameMenu || Main.netMode == NetmodeID.Server ||
            Player.whoAmI != Main.myPlayer || !Player.active || !ReferenceEquals(Player, Main.LocalPlayer) ||
            !ModContent.GetInstance<EVSClientConfig>().ShowWelcomeMessage)
        {
            ClearPending();
            return;
        }
        if (--pendingTicks != 0) return;
        ClearPending();
        var hints = new List<string>();
        if (VanityVisibilityRuntime.FunctionalArmorControlsAvailable(Player))
            hints.Add(L("FunctionalArmorVisibility"));
        if (VanityVisibilityRuntime.ArmorControlsAvailable(Player))
            hints.Add(L("ArmorVisibility"));
        if (VanityVisibilityRuntime.AccessoryControlsAvailable(Player))
            hints.Add(L("AccessoryVisibility"));
        int status = Player.FindBuffIndex(ModContent.BuffType<EquipmentStatusBuff>());
        if (ModContent.GetInstance<EVSClientConfig>().ShowStatusBuff && !Player.dead && status >= 0 &&
            status < Player.buffTime.Length && Player.buffTime[status] > 0)
            hints.Add(L("Status"));
        AddBinding(hints, EquipmentStatisticsUISystem.ToggleKey, "Toggle");
        AddBinding(hints, EquipmentStatisticsUISystem.PrintKey, "Print");
        hints.Add(L("Settings"));
        Main.NewText($"{L("Title")} [c/AAAAAA:- v{Mod.Version}]\n[c/E3C989:{L("Greeting")}]\n{string.Join("\n", hints)}",
            new Color(242, 154, 174));
    }
}

internal sealed class WelcomeLifecycle : ModSystem
{
    public override void OnWorldUnload() => WelcomePlayer.ClearPending();
    public override void Unload() => WelcomePlayer.ClearPending();
}
