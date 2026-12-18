using EquipmentVanitySwitch.Common.UI;
using System.ComponentModel;
using System.Runtime.Serialization;
using Newtonsoft.Json;
using System.Collections.Generic;
using EquipmentVanitySwitch.Common.Functional;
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

    [Header("ServerSettings")]
    [DefaultValue(true)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool RestrictServerConfigChanges = true;

    [Header("General")]
    [DefaultValue(false)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool EnableFunctionalVanity;

    [Header("ArmorEffects")]
    [DefaultValue(false)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool EnableArmorBaseStats;

    [DefaultValue(false)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool EnableArmorSpecialEffects;

    [DefaultValue(false)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool EnableArmorSetBonuses;

    [DefaultValue(true)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool AllowVanityHead = true;

    [DefaultValue(true)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool AllowVanityBody = true;

    [DefaultValue(true)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool AllowVanityLegs = true;

    [Header("ArmorColumns")]
    [DefaultValue(0)]
    [BackgroundColor(102, 59, 75, 224)]
    [Range(0, 4), Increment(1)]
    [CustomModConfigItem(typeof(IntegerPrecisionElement))]
    public int ExtraArmorColumns;

    [DefaultValue(true)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool ColumnStats = true;

    [DefaultValue(true)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool ColumnDefense = true;

    [DefaultValue(true)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool ColumnSets = true;

    [Header("ArmorPockets")]
    [DefaultValue(false)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool EnableArmorCases;

    [DefaultValue(true)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool PocketStats = true;

    [DefaultValue(true)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool PocketBaseDefense = true;

    [DefaultValue(true)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool PocketSets = true;

    [DefaultValue(50)]
    [BackgroundColor(102, 59, 75, 224)]
    [Range(0, 100), Increment(10)]
    [CustomModConfigItem(typeof(IntegerPrecisionElement))]
    public int PocketDefense = 50;

    [DefaultValue(100)]
    [BackgroundColor(102, 59, 75, 224)]
    [Range(0, 100), Increment(10)]
    [CustomModConfigItem(typeof(IntegerPrecisionElement))]
    public int PocketMobility = 100;

    private bool? legacySetsOnly;
    [JsonProperty("PocketSetsOnly", DefaultValueHandling = DefaultValueHandling.Include)]
    private bool LegacySetsOnly { set => legacySetsOnly = value; }

    [OnDeserialized]
    private void MigratePocketOptions(StreamingContext context)
    {
        if (legacySetsOnly is bool only) PocketStats = !only;
        legacySetsOnly = null;
    }

    [Header("AccessoryEffects")]
    [DefaultValue(false)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool EnableAccessoryEffects;

    [DefaultValue(false)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool EnableAccessoryPrefixes;

    [Header("ModCompatibility")]
    [DefaultValue(false)]
    [BackgroundColor(116, 46, 53)]
    public bool EnableModEquipmentEffects;

    [DefaultValue(false)]
    [BackgroundColor(116, 46, 53)]
    public bool EnableFullFunctionalityMode;

    [Header("EffectiveSlots")]
    [DefaultValue(true)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool UnlimitedNativeAccessorySlots = true;

    [DefaultValue(AccessoryOptions.NativeMaximum), Range(0, AccessoryOptions.NativeMaximum), Increment(1)]
    [BackgroundColor(102, 59, 75, 224)]
    [SliderColor(242, 154, 174)]
    [CustomModConfigItem(typeof(IntegerPrecisionElement))]
    public int NativeAccessoryLimit = AccessoryOptions.NativeMaximum;

    [Header("ModEffectiveSlots")]
    [DefaultValue(false)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool EnableModSlotEffects;

    [DefaultValue(true)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool UnlimitedModAccessorySlots = true;

    [DefaultValue(AccessoryOptions.ModMaximum), Range(0, AccessoryOptions.ModMaximum), Increment(1)]
    [BackgroundColor(102, 59, 75, 224)]
    [SliderColor(242, 154, 174)]
    [CustomModConfigItem(typeof(IntegerPrecisionElement))]
    public int ModAccessoryLimit = AccessoryOptions.ModMaximum;

    [Header("AccessoryCategories")]
    [DefaultValue(false)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool AllowVanityWings;

    [DefaultValue(false)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool AllowMultipleWings;

    [DefaultValue(false)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool AllowVanityShoes;

    [Header("Calamity")]
    [DefaultValue(false)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool StackCalamityGloves;

    [DefaultValue(false)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool RemoveCalamitySummonPenalty;

    [Header("Exclusions")]
    [BackgroundColor(102, 59, 75, 224)]
    public List<ItemDefinition> ExcludedAccessories = new();

    [BackgroundColor(102, 59, 75, 224)]
    public List<ItemDefinition> ExcludedArmor = new();

    internal ArmorOptions ArmorOptions => new(EnableFunctionalVanity, EnableArmorBaseStats,
        EnableArmorSpecialEffects, EnableModEquipmentEffects, AllowVanityHead, AllowVanityBody, AllowVanityLegs,
        EnableArmorSetBonuses, EnableFullFunctionalityMode);

    internal AccessoryOptions Options => new(EnableFunctionalVanity, EnableAccessoryEffects,
        EnableAccessoryPrefixes, EnableModEquipmentEffects, EnableModSlotEffects,
        NativeAccessoryLimit, ModAccessoryLimit, UnlimitedModAccessorySlots,
        AllowVanityWings, AllowVanityShoes, UnlimitedNativeAccessorySlots, AllowMultipleWings, EnableFullFunctionalityMode);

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
            {
                // UI metadata is not a server validation boundary.
                if (!pending.Options.LimitsValid)
                {
                    message = NetworkText.FromKey("Mods.EquipmentVanitySwitch.Authority.InvalidSlotLimits");
                    return false;
                }
                if (pending.ExtraArmorColumns is < 0 or > 4 ||
                    pending.PocketDefense is < 0 or > 100 || pending.PocketDefense % 10 != 0 ||
                    pending.PocketMobility is < 0 or > 100 || pending.PocketMobility % 10 != 0)
                {
                    message = NetworkText.FromKey("Mods.EquipmentVanitySwitch.Authority.InvalidArmorSettings");
                    return false;
                }
                return base.AcceptClientChanges(pendingConfig, whoAmI, ref message);
            }
        }
        message = NetworkText.FromKey("Mods.EquipmentVanitySwitch.Authority.HostOnly");
        return false;
    }
}
