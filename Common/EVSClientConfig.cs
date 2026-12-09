using System.ComponentModel;
using Terraria.ModLoader.Config;

namespace EquipmentVanitySwitch.Common;

[BackgroundColor(73, 44, 57, 216)]
public sealed class EVSClientConfig : ModConfig
{
    public override ConfigScope Mode => ConfigScope.ClientSide;

    [Header("General")]
    [DefaultValue(true)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool ShowWelcomeMessage = true;

    [DefaultValue(true)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool EnableVanityVisibility = true;

    [Header("Appearance")]
    [DefaultValue(true)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool ControlArmorVanity = true;

    [DefaultValue(true)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool ControlAccessoryVanity = true;

    [DefaultValue(true)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool ControlModSlotVanity = true;

    [Header("StatusDisplay")]
    [DefaultValue(true)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool ShowStatusBuff = true;

    [DefaultValue(true)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool ShowSourceMod = true;

    [Header("Diagnostics")]
    [DefaultValue(false)]
    [BackgroundColor(102, 59, 75, 224)]
    public bool DebugMode;
}
