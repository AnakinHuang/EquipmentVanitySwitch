using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using EquipmentVanitySwitch.Common.Vanity;
using MonoMod.RuntimeDetour;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace EquipmentVanitySwitch.Common.Functional;

// Catalyst 1.1.8 stores both versions on one Calamity item type. Never infer
// an upgrade from a name, prefix, recipe or a different item of the same type.
internal sealed class CatalystArmor : ModSystem
{
    private readonly record struct Piece(int Slot, int Defense, FieldInfo Visual, int Appearance);
    private delegate void OriginalDraw(ModPlayer self, ref PlayerDrawSet draw);
    private delegate void DrawHook(OriginalDraw original, ModPlayer self, ref PlayerDrawSet draw);
    private static Hook drawHook;
    private static int cape;
    private static Dictionary<int, Piece> pieces;
    private static GlobalItem instance, augments;
    private static ModPlayer visuals;
    private static FieldInfo augmented, frameworkHooks;

    public override bool IsLoadingEnabled(Mod mod) =>
        ModLoader.HasMod("CatalystMod") && ModLoader.HasMod("CalamityMod");

    public override void PostSetupContent()
    {
        var catalyst = ModLoader.GetMod("CatalystMod");
        if (catalyst.Version != new Version(1, 1, 8)) return;
        try
        {
            var calamity = ModLoader.GetMod("CalamityMod");
            instance = catalyst.Find<GlobalItem>("CatalystItem");
            augments = catalyst.Find<GlobalItem>("ItemAugments");
            visuals = catalyst.Find<ModPlayer>("AugmentPlayer");
            augmented = instance.GetType().GetField("augmented");
            if (augmented?.FieldType != typeof(bool) ||
                augments.GetType().GetProperty("Augments")?.GetValue(null) is not IDictionary table)
                throw new MissingMemberException("Catalyst augment metadata");

            var map = new Dictionary<int, Piece>();
            void Add(string name, string visual, int slot)
            {
                int type = calamity.Find<ModItem>("AuricTesla" + name).Type;
                object info = table[type];
                var flag = visuals.GetType().GetField("AugAuric" + visual);
                if (flag?.FieldType != typeof(bool) ||
                    info?.GetType().GetField("Defense")?.GetValue(info) is not int bonus || bonus < 0)
                    throw new MissingMemberException(name);
                var kind = slot == 0 ? EquipType.Head : slot == 1 ? EquipType.Body : EquipType.Legs;
                int look = Main.dedServ ? -1 : EquipLoader.GetEquipSlot(catalyst, "Auric" + visual, kind);
                map.Add(type, new(slot, bonus, flag, look));
            }
            Add("HeadMelee", "HeadMelee", 0);
            Add("HeadRanged", "HeadRanged", 0);
            Add("HeadMagic", "HeadMage", 0);
            Add("HeadSummon", "HeadSummon", 0);
            Add("HeadRogue", "HeadRogue", 0);
            Add("BodyArmor", "Body", 1);
            Add("Cuisses", "Legs", 2);
            if (ModLoader.TryGetMod(ArmorSetFrameworkBridge.ModName, out var framework))
                frameworkHooks = framework.Code.GetType(framework.Name + ".护甲玩家")?
                    .GetField("HookUpdateArmorSet", BindingFlags.Static | BindingFlags.NonPublic);
            pieces = map;
            if (!Main.dedServ)
            {
                cape = EquipLoader.GetEquipSlot(catalyst, "AuricCape", EquipType.Back);
                try { InstallDrawHook(); }
                catch (Exception e) { Mod.Logger.Warn("[EVS][Catalyst] Visibility unavailable: " + e.Message); }
            }
        }
        catch (Exception ex)
        {
            Mod.Logger.Warn("[EVS][Catalyst] Auric integration unavailable: " + ex.Message);
            Clear();
        }
    }

    private static bool TryPiece(Item item, out Piece part)
    {
        part = default;
        return pieces != null && item != null && !item.IsAir && pieces.TryGetValue(item.type, out part) &&
            item.TryGetGlobalItem(instance, out var data) && (bool)augmented.GetValue(data);
    }

    internal static int Defense(Item item) => TryPiece(item, out var part) ? part.Defense : 0;
    internal static bool IsPlus(Item item) => TryPiece(item, out _);
    internal static bool Complete(Item head, Item body, Item legs) =>
        TryPiece(head, out var h) && h.Slot == 0 && TryPiece(body, out var b) && b.Slot == 1 &&
        TryPiece(legs, out var l) && l.Slot == 2;

    // The original UpdateEquip sets a cosmetic flag even for an extra piece.
    // Preserve the visible gear's flag without suppressing any other mod's effects.
    internal static void GrantExtra(Player p, Item item)
    {
        if (!TryPiece(item, out var part) || !p.armor[10 + part.Slot].IsAir ||
            !p.TryGetModPlayer(visuals, out var state))
        {
            p.GrantArmorBenefits(item);
            return;
        }
        object prior = part.Visual.GetValue(state);
        try { p.GrantArmorBenefits(item); }
        finally { part.Visual.SetValue(state, prior); }
    }

    internal static void CompleteNativeGrants(Player player)
    {
        if (pieces == null || player.armor is not { Length: >= 13 } armor) return;
        // Antisocial grants vanity pieces itself. Catalyst's later defense
        // pass visits only the three ordinary armor slots.
        if (FunctionalProviderCoverage.TryReadArmor(out bool external) && external)
            for (int i = 10; i <= 12; i++)
                if (player.IsItemSlotUnlockedAndUsable(i) && armor[i] != null &&
                    (!armor[i].expertOnly || Main.expertMode))
                    player.statDefense += Defense(armor[i]);

        // MASF 1.2.1 can cache an empty GlobalItem list during startup.
        // Supply only the missing Catalyst callback for the real primary set.
        if (!ArmorSetFrameworkBridge.Active || !Complete(armor[0], armor[1], armor[2]) ||
            frameworkHooks?.GetValue(null) is not GlobalItem[] hooks || Array.IndexOf(hooks, augments) >= 0)
            return;
        string key = augments.IsArmorSet(armor[0], armor[1], armor[2]);
        if (!string.IsNullOrEmpty(key)) augments.UpdateArmorSet(player, key);
    }

    private static void InstallDrawHook()
    {
        var method = visuals.GetType().GetMethod(nameof(ModPlayer.ModifyDrawInfo),
            new[] { typeof(PlayerDrawSet).MakeByRefType() });
        if (method?.DeclaringType == visuals.GetType())
            drawHook = new Hook(method, (DrawHook)RespectVisibility);
    }

    // Catalyst reads the real items again after PlayerFrame, bypassing hidden
    // slots. Keep the frame chosen by EVS for a hidden piece. When a hidden
    // vanity item covers a visible + piece, use its upgraded texture instead.
    private static void RespectVisibility(OriginalDraw original, ModPlayer self, ref PlayerDrawSet draw)
    {
        var p = self.Player;
        int head = p.head, body = p.body, legs = p.legs, back = p.cBack;
        original(self, ref draw);
        if (!ArmorVanityHooks.Active || p.armor is not { Length: >= 13 } armor) return;
        for (int i = 0; i < 3; ++i)
        {
            bool primary = TryPiece(armor[i], out var part);
            bool vanity = IsPlus(armor[10 + i]);
            if (!primary && !vanity) continue;
            bool empty = armor[10 + i].IsAir;
            if (!empty && !VanityVisibilityRuntime.ShouldHideArmor(p, 10 + i)) continue;
            bool hidden = VanityVisibilityRuntime.ShouldHideFunctionalArmor(p, i);
            if (empty && !hidden) continue;
            int frame = i == 0 ? head : i == 1 ? body : legs;
            int slot = i == 0 ? armor[i].headSlot : i == 1 ? armor[i].bodySlot : armor[i].legSlot;
            bool reveal = primary && !hidden && frame == slot && part.Appearance > 0;
            int visible = reveal ? part.Appearance : frame;
            if (i == 0) p.head = visible;
            else if (i == 1)
            {
                p.body = visible;
                p.cBack = reveal && cape > 0 ? cape : back;
            }
            else p.legs = visible;
        }
    }

    private static void Clear()
    {
        drawHook?.Dispose();
        drawHook = null;
        cape = -1;
        pieces = null;
        instance = augments = null;
        visuals = null;
        augmented = frameworkHooks = null;
    }

    public override void Unload() => Clear();
}
