using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.DataStructures;
using Terraria.Localization;
using Terraria.ModLoader;

namespace EquipmentVanitySwitch.Common.Vanity;

// Explicit short-lived local diagnostic only. No automatic trace, no
// save/network/config mutation, no extra native or foreign callback.
internal static class VanityVisualTrace
{
    private const int MaxRows = 512;
    private static readonly HashSet<(int Index, int Type, bool Modded, string Stage)> seen = new();
    private static Mod owner;
    private static Player wearer;
    private static ulong expires;
    private static int rows;
    private static bool active;
    private static bool drawRecorded;

    internal static bool IsActive() => active;

    internal static void Begin(Mod mod, Player player)
    {
        Clear();
        if (Main.dedServ || Main.gameMenu || Main.netMode == NetmodeID.Server ||
            player == null || !player.active || !ReferenceEquals(player, Main.LocalPlayer))
            return;
        owner = mod;
        wearer = player;
        expires = Main.GameUpdateCount + 120UL;
        active = true;
        var config = ModContent.GetInstance<EVSClientConfig>();
        owner.Logger.Info("[EVS][VISUAL] BEGIN | loadout=" + player.CurrentLoadoutIndex +
            " master=" + config.EnableVanityVisibility + " armor=" + config.ControlArmorVanity +
            " accessory=" + config.ControlAccessoryVanity + " mod=" + config.ControlModSlotVanity +
            " installed=" + AccessoryVanityHooks.Active);
        Main.NewText(Language.GetTextValue("Mods.EquipmentVanitySwitch.VisualTrace.Start"), new Color(242, 154, 174));
    }

    internal static void Record(Player player, Item item, int index, bool modded, string stage)
    {
        if (!active || !ReferenceEquals(player, wearer) || item == null || item.IsAir || rows >= MaxRows)
            return;
        try
        {
            if (!seen.Add((index, item.type, modded, stage))) return;
            rows++;
            string identity = modded && NativeVanitySlotIdentity.TryModVanity(player, index, out _, out var key)
                ? key.ModSlotFullName : index.ToString();
            owner.Logger.Info("[EVS][VISUAL] " + stage + " | domain=" + (modded ? "mod" : "native") +
                " slot=" + identity + " index=" + index + " item=" + (item.ModItem?.FullName ?? "Terraria/" + item.type) +
                " type=" + item.type + " hasVanityEffects=" + item.hasVanityEffects +
                " equip(head/body/leg/face/back/wing)=" + item.headSlot + "/" + item.bodySlot + "/" + item.legSlot +
                "/" + item.faceSlot + "/" + item.backSlot + "/" + item.wingSlot +
                " nativeFacePreventsHair=" + PreventsHair(item.faceSlot) +
                " player(head/body/legs/face/faceHead/faceFlower/wings/leinforsHair)=" +
                player.head + "/" + player.body + "/" + player.legs + "/" + player.face + "/" +
                player.faceHead + "/" + player.faceFlower + "/" + player.wings + "/" + player.leinforsHair);
        }
        catch (Exception)
        {
            // Evidence must not interfere with the accepted visual path.
            Clear();
        }
    }

    private static bool PreventsHair(int face) =>
        face >= 0 && face < ArmorIDs.Face.Sets.PreventHairDraw.Length &&
        ArmorIDs.Face.Sets.PreventHairDraw[face];

    // One actual native draw-info observation per trace. Other ModPlayer
    // callbacks may run later; this is not a final GPU/layer attestation.
    internal static void DrawInfo(PlayerDrawSet info)
    {
        if (!active || drawRecorded || !ReferenceEquals(info.drawPlayer, wearer)) return;
        try
        {
            drawRecorded = true;
            owner.Logger.Info("[EVS][VISUAL] draw-info | head=" + wearer.head +
                " face=" + wearer.face + " faceHead=" + wearer.faceHead + " faceFlower=" + wearer.faceFlower +
                " facePreventsHair=" + PreventsHair(wearer.face) +
                " faceHeadPreventsHair=" + PreventsHair(wearer.faceHead) +
                " fullHair=" + info.fullHair + " hatHair=" + info.hatHair + " hideHair=" + info.hideHair +
                " backHairDraw=" + info.backHairDraw);
        }
        catch (Exception) { Clear(); }
    }

    internal static void Update()
    {
        if (!active) return;
        if (Main.gameMenu || wearer == null || !wearer.active || !ReferenceEquals(wearer, Main.LocalPlayer))
        {
            Clear();
            return;
        }
        if (Main.GameUpdateCount < expires) return;
        try { owner.Logger.Info("[EVS][VISUAL] END | rows=" + rows + " bounded=" + (rows >= MaxRows)); }
        finally { Clear(); }
    }

    internal static void Clear()
    {
        active = false;
        drawRecorded = false;
        owner = null;
        wearer = null;
        expires = 0;
        rows = 0;
        seen.Clear();
    }
}

internal sealed class VanityVisualTracePlayer : ModPlayer
{
    public override void ModifyDrawInfo(ref PlayerDrawSet drawInfo) =>
        VanityVisualTrace.DrawInfo(drawInfo);
}

internal sealed class VanityVisualTraceSystem : ModSystem
{
    public override void PostUpdateEverything() => VanityVisualTrace.Update();
    public override void OnWorldUnload() => VanityVisualTrace.Clear();
    public override void Unload() => VanityVisualTrace.Clear();
}

public sealed class VanityVisualTraceCommand : ModCommand
{
    public override string Command => "evsvisual";
    public override CommandType Type => CommandType.Chat;
    public override string Usage => "/evsvisual";
    public override string Description => Language.GetTextValue("Mods.EquipmentVanitySwitch.VisualTrace.Description");

    public override void Action(CommandCaller caller, string input, string[] args) =>
        VanityVisualTrace.Begin(Mod, caller.Player);
}
