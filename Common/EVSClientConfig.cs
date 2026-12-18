using System.ComponentModel;
using System.Runtime.Serialization;
using Microsoft.Xna.Framework;
using Newtonsoft.Json;
using Terraria.ModLoader.Config;
using EquipmentVanitySwitch.Common.UI;

namespace EquipmentVanitySwitch.Common;

public enum VisibilityControlState { AllOn = 0, Partial = 1, AllOff = 2 }

[BackgroundColor(73, 44, 57, 216)]
public sealed class EVSClientConfig : ModConfig
{
    public override ConfigScope Mode => ConfigScope.ClientSide;

    [Header("General")]
    [DefaultValue(true)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool ShowWelcomeMessage { get; set; } = true;

    // The batch control has no saved value; its state comes from the four
    // real settings. Native UI uses explicit All on / All off actions.
    [Header("Appearance")]
    [JsonIgnore]
    [ShowDespiteJsonIgnore]
    [BackgroundColor(102, 59, 75, 224)]
    [CustomModConfigItem(typeof(VisibilityBatchElement))]
    public VisibilityControlState VisibilityControls
    {
        get
        {
            int count = (ControlFunctionalArmor ? 1 : 0) + (ControlArmorVanity ? 1 : 0) +
                (ControlAccessoryVanity ? 1 : 0) + (ControlModSlotVanity ? 1 : 0);
            return count == 4 ? VisibilityControlState.AllOn :
                count == 0 ? VisibilityControlState.AllOff : VisibilityControlState.Partial;
        }
        set
        {
            if (value != VisibilityControlState.AllOn && value != VisibilityControlState.AllOff) return;
            bool on = value == VisibilityControlState.AllOn;
            ControlFunctionalArmor = ControlArmorVanity = ControlAccessoryVanity = ControlModSlotVanity = on;
        }
    }

    [DefaultValue(true)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool ControlFunctionalArmor { get; set; } = true;

    [DefaultValue(true)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool ControlArmorVanity { get; set; } = true;

    [DefaultValue(true)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool ControlAccessoryVanity { get; set; } = true;

    [DefaultValue(true)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool ControlModSlotVanity { get; set; } = true;

    [DefaultValue(true)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool EnableInvisibleSelf { get; set; } = true;

    [DefaultValue(65)]
    [Range(0, 200)]
    [Increment(5)]
    [SliderColor(242, 154, 174)]
    [CustomModConfigItem(typeof(IntegerPrecisionElement))]
    [BackgroundColor(102, 59, 75, 224)]
    public int InvisiblePlayerOpacity { get; set; } = 65;

    [DefaultValue(true)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool ShowInvisibleOutline { get; set; } = true;

    [DefaultValue(true)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool OutlineInvisibleWings { get; set; } = true;

    [DefaultValue(false)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool OutlineInvisibleWeapon { get; set; }

    [DefaultValue(typeof(Color), "242, 154, 174, 255")]
    [ColorNoAlpha]
    [CustomModConfigItem(typeof(OutlineColorElement))]
    [BackgroundColor(102, 59, 75, 224)]
    public Color InvisibleOutlineColor { get; set; } = new(242, 154, 174, 255);

    // Keep old explicit master-off behavior, independent of JSON field order.
    // New saves contain only the four real settings, not the legacy master.
    private bool? legacyMaster;
    // RC2 used absolute positions. Treat both its defaults and the native
    // large-map coordinates as zero, preserving deliberate displacements.
    private int? legacyX, legacyY;
    [JsonProperty("ArmorOffsetX", DefaultValueHandling = DefaultValueHandling.Include)]
    private int LegacyColumnX { set => legacyX = value; }
    [JsonProperty("ArmorOffsetY", DefaultValueHandling = DefaultValueHandling.Include)]
    private int LegacyColumnY { set => legacyY = value; }
    [JsonProperty("EnableVanityVisibility", DefaultValueHandling = DefaultValueHandling.Include)]
    private bool? LegacyMaster { set => legacyMaster = value; }
    [OnDeserializing]
    private void BeginMigration(StreamingContext context) => legacyMaster = null;
    [OnDeserialized]
    private void CompleteMigration(StreamingContext context)
    {
        if (legacyX is int x) ArmorColumnOffsetX = x == -265 ? 0 : System.Math.Clamp(x, -2000, 1767) + 233;
        if (legacyY is int y) ArmorColumnOffsetY = y == 456 ? 0 : System.Math.Clamp(y, 0, 2000) - 430;
        legacyX = legacyY = null;
        if (legacyMaster == false) VisibilityControls = VisibilityControlState.AllOff;
        legacyMaster = null;
    }
    [JsonIgnore]
    internal bool EnableVanityVisibility => VisibilityControls != VisibilityControlState.AllOff;

    [Header("ArmorColumns")]
    [DefaultValue(0)]
    [BackgroundColor(102, 59, 75, 224)]
    [Range(-2000, 2000), Increment(1)]
    [CustomModConfigItem(typeof(IntegerPrecisionElement))]
    public int ArmorColumnOffsetX { get; set; }

    [DefaultValue(0)]
    [BackgroundColor(102, 59, 75, 224)]
    [Range(-2000, 2000), Increment(1)]
    [CustomModConfigItem(typeof(IntegerPrecisionElement))]
    public int ArmorColumnOffsetY { get; set; }

    [Header("ArmorPockets")]
    [DefaultValue(false)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool CompactPockets { get; set; }

    [DefaultValue(false)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool HidePocketIcons { get; set; }

    [Header("StatusDisplay")]
    [DefaultValue(true)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool ShowStatusBuff { get; set; } = true;

    [DefaultValue(true)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool ShowSourceMod { get; set; } = true;

    [Header("Diagnostics")]
    [DefaultValue(false)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool DebugMode { get; set; }
}
