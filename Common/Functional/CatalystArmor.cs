using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using EquipmentVanitySwitch.Common.Vanity;
using Microsoft.Xna.Framework.Graphics;
using MonoMod.RuntimeDetour;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;
using Terraria.Localization;

namespace EquipmentVanitySwitch.Common.Functional;

// Catalyst 1.1.8 stores both versions on one Calamity item type. Never infer
// an upgrade from a name, prefix, recipe or a different item of the same type.
internal sealed class CatalystArmor : ModSystem
{
    private readonly record struct Piece(int Slot, int Defense, FieldInfo Visual, int Appearance, DamageClass Class, string Job);
    private delegate void OriginalDraw(ModPlayer self, ref PlayerDrawSet draw);
    private delegate void DrawHook(OriginalDraw original, ModPlayer self, ref PlayerDrawSet draw);
    private delegate void OriginalRing(ModPlayer self, ModPlayer state, PlayerDrawSet draw, bool front);
    private delegate void RingHook(OriginalRing original, ModPlayer self, ModPlayer state, PlayerDrawSet draw, bool front);
    private delegate void OriginalOrbit(ModProjectile self, SpriteBatch batch, ModPlayer cal, bool top);
    private delegate void OrbitHook(OriginalOrbit original, ModProjectile self, SpriteBatch batch, ModPlayer cal, bool top);
    private static Hook drawHook, ringHook, orbitHook;
    private static int cape;
    private static Dictionary<int, Piece> pieces;
    private static GlobalItem instance, augments;
    private static ModPlayer visuals;
    private static ModPlayer effects, calamityPlayer;
    private static FieldInfo augmented, activeSet, page, shiftHeld, ringAlpha, hideRings, rogueArmor, rockData;
    private static Func<Player, bool> usingTool;

    public override bool IsLoadingEnabled(Mod mod) =>
        ModLoader.HasMod("CatalystMod") && ModLoader.HasMod("CalamityMod");

    public override void PostSetupContent()
    {
        var catalyst = ModLoader.GetMod("CatalystMod");
        try
        {
            var calamity = ModLoader.GetMod("CalamityMod");
            instance = catalyst.Find<GlobalItem>("CatalystItem");
            augments = catalyst.Find<GlobalItem>("ItemAugments");
            visuals = catalyst.Find<ModPlayer>("AugmentPlayer");
            augmented = instance.GetType().GetField("augmented");
            if (augmented is not { IsStatic: false } || augmented.FieldType != typeof(bool) ||
                augments.GetType().GetProperty("Augments")?.GetValue(null) is not IDictionary table)
                throw new MissingMemberException("Catalyst augment metadata");

            var map = new Dictionary<int, Piece>();
            void Add(string name, string visual, int slot, DamageClass damage = null)
            {
                int type = calamity.Find<ModItem>("AuricTesla" + name).Type;
                object info = table[type];
                var flag = visuals.GetType().GetField("AugAuric" + visual);
                if (flag is not { IsStatic: false } || flag.FieldType != typeof(bool) ||
                    info?.GetType().GetField("Defense")?.GetValue(info) is not int bonus || bonus < 0)
                    throw new MissingMemberException(name);
                var kind = slot == 0 ? EquipType.Head : slot == 1 ? EquipType.Body : EquipType.Legs;
                int look = Main.dedServ ? -1 : EquipLoader.GetEquipSlot(catalyst, "Auric" + visual, kind);
                map.Add(type, new(slot, bonus, flag, look, damage, slot == 0 ? name.Substring(4) : null));
            }
            Add("HeadMelee", "HeadMelee", 0, DamageClass.Melee);
            Add("HeadRanged", "HeadRanged", 0, DamageClass.Ranged);
            Add("HeadMagic", "HeadMage", 0, DamageClass.Magic);
            Add("HeadSummon", "HeadSummon", 0, DamageClass.Summon);
            Add("HeadRogue", "HeadRogue", 0, calamity.Find<DamageClass>("RogueDamageClass"));
            Add("BodyArmor", "Body", 1);
            Add("Cuisses", "Legs", 2);
            effects = catalyst.Find<ModPlayer>("CatalystPlayer");
            activeSet = effects.GetType().GetField("intergelacticSet");
            if (activeSet is not { IsStatic: false } || activeSet.FieldType != typeof(Item)) activeSet = null;
            var body = calamity.Find<ModItem>("AuricTeslaBodyArmor").GetType();
            page = body.GetField("setBonusTooltipNumber");
            shiftHeld = body.GetField("holdingShift");
            if (shiftHeld?.FieldType != typeof(bool) || !shiftHeld.IsStatic) shiftHeld = null;
            if (page?.FieldType != typeof(int) || !page.IsStatic) page = null;
            pieces = map;
            if (!Main.dedServ)
            {
                cape = EquipLoader.GetEquipSlot(catalyst, "AuricCape", EquipType.Back);
                try { BindRingVisibility(); }
                catch (Exception e) { Mod.Logger.Warn("[EVS][Catalyst] Ring visibility unavailable: " + e.Message); }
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

        // Frameworks can cache incomplete global hooks. Check the wearer's
        // actual effect instead of assuming that a cached callback ran.
        EnsureSet(player);
    }

    // Call only inside an enabled armor pass while its own triple occupies
    // slots 0..2. The ordinary Calamity set has already run. Never replay it.
    internal static void EnsureSet(Player player)
    {
        if (activeSet == null || player.armor is not { Length: >= 3 } armor ||
            !Complete(armor[0], armor[1], armor[2]) ||
            !player.TryGetModPlayer(effects, out var state)) return;
        Item head = armor[0];
        var piece = pieces[head.type];
        bool Applied() => activeSet.GetValue(state) is Item current && current.type == head.type &&
            current.DamageType == piece.Class && IsPlus(current);
        if (Applied()) return;
        string key = augments.IsArmorSet(head, armor[1], armor[2]);
        if (string.IsNullOrEmpty(key)) return;
        augments.UpdateArmorSet(player, key);
        if (Applied()) return;

        // 1.1.8 catches keybind lookup failures before assigning the ring
        // source. Restore the missing source only, leaving Catalyst in charge
        // of spawning, damage, ownership, stealth strikes and cleanup.
        Item source = head.Clone();
        source.DamageType = piece.Class;
        activeSet.SetValue(state, source);
        player.setBonus = Language.GetTextValue("Mods.CatalystMod.AuricTeslaPlusSet." +
            (piece.Job == "Summon" ? "Summoner" : piece.Job),
            Language.GetTextValue("Mods.CatalystMod.Common.UnboundKey"));
    }

    // Calamity hardcodes Tarragon on page one and forwards chest/legs
    // hovers to the primary helmet. Use this set's own helmet and the same
    // Shift latch. Only invoke its tooltip formatter, never its equip code.
    internal static string Describe(Item[] armor, int start, string summary)
    {
        if (page == null || string.IsNullOrWhiteSpace(summary) ||
            armor == null || armor.Length < start + 3 ||
            !Complete(armor[start], armor[start + 1], armor[start + 2])) return summary;
        bool pressed = Main.keyState.PressingShift();
        if (!pressed && shiftHeld != null && !(bool)shiftHeld.GetValue(null)) return summary;
        var head = armor[start];
        var lines = new List<TooltipLine>(1) { new(augments.Mod, "SetBonus", summary) };
        try { head.ModItem.ModifyTooltips(lines); }
        catch (FormatException) { return summary; }
        if (!pressed || lines.Count == 0) return summary;
        if ((int)page.GetValue(null) != 1) return lines[0].Text;

        // Only describe effects granted by Auric+. Equipping the base
        // Intergelactic set also grants stats that the upgrade does not.
        const string root = "Mods.EquipmentVanitySwitch.SetTooltip.";
        var job = pieces[head.type].Job;
        string header = Language.GetTextValue(root + "Intergelactic");
        string rings = Language.GetTextValue(root + (job == "Melee" ? "MeleeRings" : "Rings"));
        string detail = job == "Melee" ? "" : "\n" + Language.GetTextValue(root + job);
        return header + "\n" + rings + detail;
    }

    private static void BindRingVisibility()
    {
        calamityPlayer = ModLoader.GetMod("CalamityMod").Find<ModPlayer>("CalamityPlayer");
        rogueArmor = calamityPlayer.GetType().GetField("wearingRogueArmor");
        var render = effects.Mod.Find<ModPlayer>("RenderPlayer").GetType();
        ringAlpha = render.GetField("intergelacticRenderAlpha");
        rockData = render.GetField("astralRockRenderData");
        hideRings = effects.GetType().GetField("HideAsteroids");
        const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic;
        var check = render.GetMethod("IsHoldingAnItemWhichRequiresThemToSeeNearbyTiles", flags | BindingFlags.Static);
        var draw = render.GetMethod("RenderIntergelacticRocks", flags | BindingFlags.Instance);
        if (check?.ReturnType != typeof(bool) || rogueArmor?.FieldType != typeof(bool) ||
            ringAlpha?.FieldType != typeof(float) || hideRings?.FieldType != typeof(bool) ||
            rockData == null || draw == null || activeSet == null) return;
        usingTool = check.CreateDelegate<Func<Player, bool>>();
        ringHook = new Hook(draw, (RingHook)DrawRing);
        var minions = effects.Mod.Find<ModProjectile>("IntergelacticMinionOrbitingRocks");
        var orbit = minions.GetType().GetMethod("DrawRocks", flags | BindingFlags.Instance);
        if (orbit != null) orbitHook = new Hook(orbit, (OrbitHook)DrawOrbit);
    }

    // The glow has a non-zero floor even at zero alpha. Skip both halves
    // of a hidden ring and never touch the damaging projectile itself.
    private static void DrawRing(OriginalRing original, ModPlayer self, ModPlayer state, PlayerDrawSet draw, bool front)
    {
        var player = self.Player;
        if (activeSet.GetValue(state) is not Item head || !TryPiece(head, out var piece) || piece.Slot != 0)
        {
            original(self, state, draw, front);
            return;
        }

        // A helmet swap can precede the next projectile AI tick. A melee
        // ring indexes 48 entries, while the other four classes supply 16.
        int expected = head.DamageType.CountsAsClass(DamageClass.Melee) ? 48 : 16;
        if (rockData.GetValue(self) is not IList data || data.Count != expected) return;
        if (player.whoAmI != Main.myPlayer)
        {
            original(self, state, draw, front);
            return;
        }
        if ((bool)hideRings.GetValue(state)) return;

        // A secondary rogue set must not erase a different helmet's ring.
        // Use Catalyst's tool fade and the same visibility floor for local
        // rogue stealth. Restore its original alpha after this draw only.
        if (!player.TryGetModPlayer(calamityPlayer, out var cal) || !(bool)rogueArmor.GetValue(cal))
        {
            original(self, state, draw, front);
            return;
        }
        float prior = (float)ringAlpha.GetValue(self);
        float opacity = piece.Job == "Rogue" && float.IsFinite(prior) ? Math.Clamp(prior, 0.3f, 1f) : 1f;
        if ((uint)player.selectedItem < player.inventory.Length && usingTool(player))
        {
            float reach = player.width + (player.blockRange + player.HeldItem.tileBoost) * 16f + 128f;
            float fade = Math.Clamp(((Main.MouseWorld - player.Center).Length() - reach) / 120f, 0.3f, 1f);
            opacity = Math.Min(opacity, fade);
        }
        ringAlpha.SetValue(self, opacity);
        try { original(self, state, draw, front); }
        finally { ringAlpha.SetValue(self, prior); }
    }

    // Catalyst draws satellites around minions separately from the player.
    // Its own key controls both visuals for Auric+, never shots or other players.
    private static void DrawOrbit(OriginalOrbit original, ModProjectile self, SpriteBatch batch, ModPlayer cal, bool top)
    {
        if (cal.Player.whoAmI == Main.myPlayer && cal.Player.TryGetModPlayer(effects, out var state) &&
            (bool)hideRings.GetValue(state) && activeSet.GetValue(state) is Item head && IsPlus(head)) return;
        original(self, batch, cal, top);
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
        orbitHook?.Dispose();
        ringHook?.Dispose();
        drawHook?.Dispose();
        drawHook = ringHook = orbitHook = null;
        cape = -1;
        pieces = null;
        instance = augments = null;
        visuals = effects = calamityPlayer = null;
        augmented = activeSet = page = shiftHeld = ringAlpha = hideRings = rogueArmor = rockData = null;
        usingTool = null;
    }

    public override void Unload() => Clear();
}
