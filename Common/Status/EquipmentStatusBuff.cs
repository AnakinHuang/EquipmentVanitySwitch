using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using EquipmentVanitySwitch.Common.Diagnostics;

namespace EquipmentVanitySwitch.Common.Status;

// Real native, presentation-only Buff. Temporary native texture until the
// approved EVS fixed-master icon is supplied in the collection asset pass.
// Native ModifyBuffText owns hover content in both standalone and SBM Panel Mode.
public sealed class EquipmentStatusBuff : ModBuff
{
    // Local presentation capability, not a public Mod.Call API version.
    internal const int SeriesTooltipContract = 1;
    public override string Texture => "Terraria/Images/Buff_" + BuffID.Ironskin;

    public override void SetStaticDefaults()
    {
        Main.buffNoSave[Type] = true;
        Main.buffNoTimeDisplay[Type] = true;
        Main.debuff[Type] = false;
        Main.vanityPet[Type] = false;
        Main.lightPet[Type] = false;
    }

    public override void ModifyBuffText(ref string buffName, ref string tip, ref int rare)
    {
        if (!EquipmentDiagnostics.TryLocalPlayer(out _)) return;
        string summary = EquipmentDiagnostics.BuffSummary();
        if (!string.IsNullOrEmpty(summary))
            tip = summary + (string.IsNullOrEmpty(tip) ? "" : "\n[c/AAAAAA:" + tip + "]");
    }

    // Keep native drawing inherited: SBM rejects unreviewed PreDraw/PostDraw
    // overrides even if they are passive diagnostics or disabled at runtime.

    public override bool RightClick(int buffIndex)
    {
        // SBM handles its own committed status cells; native RightClick is
        // the standalone/fallback path. Do not guess from global HUD state.
        if (EquipmentStatisticsUISystem.CanUseKeys() &&
            EquipmentDiagnostics.TryLocalPlayer(out Player p) &&
            ModContent.GetInstance<EVSClientConfig>().ShowStatusBuff &&
            buffIndex >= 0 && buffIndex < p.buffType.Length && buffIndex < p.buffTime.Length &&
            p.buffType[buffIndex] == Type && p.buffTime[buffIndex] > 0)
            ModContent.GetInstance<EquipmentStatisticsUISystem>().Toggle();
        return false;
    }
}
