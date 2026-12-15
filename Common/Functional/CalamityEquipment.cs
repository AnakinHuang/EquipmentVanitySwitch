using System;
using System.Collections.Generic;
using System.Reflection;
using MonoMod.RuntimeDetour;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace EquipmentVanitySwitch.Common.Functional;

// The optional integration binds only when Calamity is installed. Nothing here
// changes Calamity configuration, global balance constants or item defaults.
internal sealed class CalamityEquipment : ModSystem
{
    private delegate bool OriginalPenalty(Player player, Item held);
    private delegate bool PenaltyHook(OriginalPenalty orig, Player player, Item held);
    private static Hook summonHook;
    private static ModPlayer calamityPlayer;
    private static FieldInfo empyreanActive, gloveLevel;
    private static int mask, cloak, cuisses, wrath;
    private static bool otherGloveProvider;
    internal static int Elemental { get; private set; }
    internal static int Exodus { get; private set; }

    public override bool IsLoadingEnabled(Mod mod) => ModLoader.HasMod("CalamityMod");

    public override void PostSetupContent()
    {
        if (!ModLoader.TryGetMod("CalamityMod", out var calamity)) return;
        int ItemType(string name) => calamity.TryFind<ModItem>(name, out var item) ? item.Type : -1;
        Elemental = ItemType("ElementalGauntlet");
        Exodus = ItemType("ExodusWings");
        mask = ItemType("EmpyreanMask");
        cloak = ItemType("EmpyreanCloak");
        cuisses = ItemType("EmpyreanCuisses");
        wrath = calamity.TryFind<ModBuff>("EmpyreanWrath", out var buff) ? buff.Type : -1;
        calamity.TryFind("CalamityPlayer", out calamityPlayer);
        empyreanActive = calamityPlayer?.GetType().GetField("xerocSet");
        gloveLevel = calamityPlayer?.GetType().GetField("gloveLevel");
        otherGloveProvider = ModLoader.HasMod("CalamityFly");
        if (empyreanActive?.FieldType != typeof(bool) || Exodus < 1 || mask < 1 || cloak < 1 || cuisses < 1 || wrath < 1)
        {
            Exodus = -1;
            Mod.Logger.Warn("[EVS][Calamity] Exodus Wings integration unavailable");
        }
        if (gloveLevel?.FieldType != typeof(int))
            Mod.Logger.Warn("[EVS][Calamity] Unknown glove tier system, speed stacking unavailable");

        // Resolve the single eligibility check. Existing exemptions and all
        // damage calculations are untouched when this server option is off.
        try
        {
            var method = calamity.Code.GetType("CalamityMod.CalamityUtils")?.GetMethod(
                "ShouldTriggerSummonPenalty", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
                null, new[] { typeof(Player), typeof(Item) }, null);
            if (method?.ReturnType != typeof(bool))
                throw new MissingMethodException("ShouldTriggerSummonPenalty");
            summonHook = new Hook(method, (PenaltyHook)CheckPenalty);
        }
        catch (Exception ex)
        {
            Mod.Logger.Warn("[EVS][Calamity] Summon penalty option unavailable: " + ex.Message);
        }
        Mod.Logger.Info($"[EVS][Calamity] v{calamity.Version} | Exodus={Exodus > 0} gloveTiers={gloveLevel?.FieldType == typeof(int)} UnNerfs={otherGloveProvider} summonPenalty={summonHook != null}");
    }

    private static bool CheckPenalty(OriginalPenalty orig, Player player, Item held) =>
        ModContent.GetInstance<EVSServerConfig>()?.RemoveCalamitySummonPenalty != true && orig(player, held);

    internal static bool StackGloves => !otherGloveProvider && gloveLevel?.FieldType == typeof(int) &&
        ModContent.GetInstance<EVSServerConfig>()?.StackCalamityGloves == true;

    private static bool Empyrean(Item[] armor, int slot) =>
        armor[slot]?.type == mask && armor[slot + 1]?.type == cloak && armor[slot + 2]?.type == cuisses;

    internal static void Apply(FunctionalArmorSetPlayer wearer)
    {
        var gear = wearer.CalamityGear;
        wearer.CalamityGear = default;
        if (gear.ExtraPercent == 0 && !gear.Exodus) return;
        var player = wearer.Player;
        if (calamityPlayer == null || !player.TryGetModPlayer(calamityPlayer, out var cal)) return;
        if (gear.ExtraPercent > 0 && StackGloves && (int)gloveLevel.GetValue(cal) > 0)
            player.GetAttackSpeed(DamageClass.Melee) += gear.ExtraPercent / 100f;

        // Run after both owners have finished applying sets. The real armor
        // slots are already handled by ExodusWings.UpdateAccessory itself.
        if (!gear.Exodus || player.armor == null || player.armor.Length < 13 ||
            !Empyrean(player.armor, 10) || Empyrean(player.armor, 0) ||
            !(bool)empyreanActive.GetValue(cal) || !FunctionalProviderCoverage.TryReadArmor(out bool ats))
            return;

        if (ArmorSetFrameworkBridge.Active)
        {
            if (string.IsNullOrEmpty(wearer.Framework?.Description(player, ats))) return;
        }
        else if (!ats)
        {
            var config = ModContent.GetInstance<EVSServerConfig>();
            if (config == null || !config.ArmorOptions.WantsSets || !config.EnableModEquipmentEffects ||
                !FunctionalArmorSetRuntime.Ready(config.ArmorOptions) || FunctionalArmorSetRuntime.IsSuspended) return;
            for (int i = 10; i <= 12; i++)
                if (FunctionalArmorRuntime.Excluded(config, player.armor[i])) return;
        }
        player.AddBuff(wrath, 2);
    }

    public override void Unload()
    {
        summonHook?.Dispose();
        summonHook = null;
        calamityPlayer = null;
        empyreanActive = gloveLevel = null;
        Elemental = Exodus = mask = cloak = cuisses = wrath = 0;
        otherGloveProvider = false;
    }
}

// Observe actual accessory callbacks. An item sitting in inventory, a purely
// cosmetic slot, or a disabled wing must not contribute to either effect.
internal sealed class CalamityAccessoryObserver : GlobalItem
{
    public override bool IsLoadingEnabled(Mod mod) => ModLoader.HasMod("CalamityMod");

    private static GloveKind Kind(int type) => type switch
    {
        ItemID.FeralClaws => GloveKind.Claws,
        ItemID.PowerGlove => GloveKind.Power,
        ItemID.BerserkerGlove => GloveKind.Berserker,
        ItemID.MechanicalGlove => GloveKind.Mechanical,
        ItemID.FireGauntlet => GloveKind.Fire,
        _ => type == CalamityEquipment.Elemental ? GloveKind.Elemental : GloveKind.None
    };

    public override void UpdateAccessory(Item item, Player player, bool hideVisual)
    {
        bool wing = item.type == CalamityEquipment.Exodus;
        var glove = Kind(item.type);
        if (!wing && (glove == GloveKind.None || !CalamityEquipment.StackGloves)) return;
        if (!player.TryGetModPlayer(out FunctionalArmorSetPlayer wearer)) return;
        if (wing) wearer.CalamityGear.Exodus = true;
        else wearer.CalamityGear.Observe(glove);
    }

    public override void ModifyTooltips(Item item, List<TooltipLine> tooltips)
    {
        if (Kind(item.type) == GloveKind.None || !CalamityEquipment.StackGloves) return;
        tooltips.Add(new TooltipLine(Mod, "StackingGloves",
            Language.GetTextValue("Mods.EquipmentVanitySwitch.CalamityTooltips.Stacking")));
    }
}
