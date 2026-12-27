using EquipmentVanitySwitch.Common.UI;
using System.ComponentModel;
using System.Runtime.Serialization;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.IO;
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
    [DefaultValue(true)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool EnableFunctionalVanity = true;

    [Header("ArmorReforge")]
    [DefaultValue(true), BackgroundColor(102, 59, 75, 224)]
    public bool ArmorEnabled = true;

    [DefaultValue(true), BackgroundColor(102, 59, 75, 224)]
    public bool ArmorModdedPrefixes = true;

    [DefaultValue(100), Range(0, 300), Increment(10)]
    [BackgroundColor(102, 59, 75, 224), CustomModConfigItem(typeof(IntegerPrecisionElement))]
    public int ArmorBaseCost = 100;

    [DefaultValue(false), BackgroundColor(102, 59, 75, 224)]
    public bool ArmorLegacyPricing;

    [Header("MiscReforge")]
    [DefaultValue(true), BackgroundColor(102, 59, 75, 224)]
    public bool MiscEnabled = true;

    [DefaultValue(true), BackgroundColor(102, 59, 75, 224)]
    public bool MiscModdedPrefixes = true;

    [DefaultValue(100), Range(0, 300), Increment(10)]
    [BackgroundColor(102, 59, 75, 224), CustomModConfigItem(typeof(IntegerPrecisionElement))]
    public int MiscCost = 100;

    [DefaultValue(false), BackgroundColor(102, 59, 75, 224)]
    public bool MiscLegacyPricing;

    [Header("ArmorEffects")]
    [DefaultValue(true)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool EnableArmorBaseStats = true;

    [DefaultValue(true)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool EnableArmorSpecialEffects = true;

    [DefaultValue(true)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool EnableArmorSetBonuses = true;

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
    [DefaultValue(1)]
    [BackgroundColor(102, 59, 75, 224)]
    [Range(0, 4), Increment(1)]
    [CustomModConfigItem(typeof(IntegerPrecisionElement))]
    public int ExtraArmorColumns = 1;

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
    [DefaultValue(true)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool EnableArmorCases = true;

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
    [DefaultValue(true)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool EnableAccessoryEffects = true;

    [DefaultValue(true)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool EnableAccessoryPrefixes = true;

    [Header("ModCompatibility")]
    [DefaultValue(true)]
    [BackgroundColor(116, 46, 53)]
    public bool EnableModEquipmentEffects = true;

    [DefaultValue(true)]
    [BackgroundColor(116, 46, 53)]
    public bool EnableFullFunctionalityMode = true;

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
    [DefaultValue(true)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool EnableModSlotEffects = true;

    [DefaultValue(true)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool UnlimitedModAccessorySlots = true;

    [DefaultValue(AccessoryOptions.ModMaximum), Range(0, AccessoryOptions.ModMaximum), Increment(1)]
    [BackgroundColor(102, 59, 75, 224)]
    [SliderColor(242, 154, 174)]
    [CustomModConfigItem(typeof(IntegerPrecisionElement))]
    public int ModAccessoryLimit = AccessoryOptions.ModMaximum;

    [Header("AccessoryCategories")]
    [DefaultValue(true)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool AllowVanityWings = true;

    [DefaultValue(false)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool AllowMultipleWings;

    [DefaultValue(true)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool AllowVanityShoes = true;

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

    // tML omits defaults from both disk and network JSON. An old file with
    // no entry for a switch meant false. Mark every new save, clone and sync
    // so a deliberately sparse new config cannot be mistaken for an old one.
    private bool hasCurrentDefaults;
    [JsonProperty("FunctionalDefaults", DefaultValueHandling = DefaultValueHandling.Include)]
    private bool FunctionalDefaults { get => true; set => hasCurrentDefaults = value; }

    [OnDeserializing]
    private void BeginLoad(StreamingContext context)
    {
        legacySetsOnly = null;
        hasCurrentDefaults = false;
    }

    // Native Reset and LMC both populate a *copy* from "{}". Only resolve
    // the on-disk legacy defaults on the live configuration, never on copies.
    public override void OnLoaded() => PreserveSavedChoices();
    public override void OnChanged()
    {
        PreserveSavedChoices();
        ArmorBaseCost = AnakinsQoL.Internal.IntegerPrecisionPolicy.Normalize(ArmorBaseCost, 0, 300, 10);
        MiscCost = AnakinsQoL.Internal.IntegerPrecisionPolicy.Normalize(MiscCost, 0, 300, 10);
    }

    private void PreserveSavedChoices()
    {
        if (hasCurrentDefaults || Mod == null) return;
        hasCurrentDefaults = true;
        string path = Path.Combine(ConfigManager.ModConfigPath, $"{Mod.Name}_{Name}.json");
        if (!File.Exists(path)) return;

        try
        {
            var saved = JObject.Parse(File.ReadAllText(path));
            if (saved.ContainsKey(nameof(FunctionalDefaults))) return;
            bool Present(string key) => saved.TryGetValue(key, System.StringComparison.OrdinalIgnoreCase, out _);
            if (!Present(nameof(EnableFunctionalVanity))) EnableFunctionalVanity = false;
            if (!Present(nameof(EnableArmorBaseStats))) EnableArmorBaseStats = false;
            if (!Present(nameof(EnableArmorSpecialEffects))) EnableArmorSpecialEffects = false;
            if (!Present(nameof(EnableArmorSetBonuses))) EnableArmorSetBonuses = false;
            if (!Present(nameof(EnableAccessoryEffects))) EnableAccessoryEffects = false;
            if (!Present(nameof(EnableAccessoryPrefixes))) EnableAccessoryPrefixes = false;
            if (!Present(nameof(EnableModEquipmentEffects))) EnableModEquipmentEffects = false;
            if (!Present(nameof(EnableFullFunctionalityMode))) EnableFullFunctionalityMode = false;
            if (!Present(nameof(EnableModSlotEffects))) EnableModSlotEffects = false;
            if (!Present(nameof(AllowVanityWings))) AllowVanityWings = false;
            if (!Present(nameof(AllowVanityShoes))) AllowVanityShoes = false;
            if (!Present(nameof(EnableArmorCases))) EnableArmorCases = false;
            if (!Present(nameof(ExtraArmorColumns))) ExtraArmorColumns = 0;
        }
        catch (System.Exception ex) when (ex is IOException or System.UnauthorizedAccessException or JsonException)
        {
            Mod.Logger.Warn($"[EVS] Could not inspect the previous settings. Keeping tModLoader values. {ex.Message}");
        }
    }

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
                if (pending.ArmorBaseCost is < 0 or > 300 || pending.ArmorBaseCost % 10 != 0 ||
                    pending.MiscCost is < 0 or > 300 || pending.MiscCost % 10 != 0)
                {
                    message = NetworkText.FromKey("Mods.EquipmentVanitySwitch.Authority.InvalidMiscCost");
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
