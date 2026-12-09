using Terraria.ModLoader;

namespace EquipmentVanitySwitch.Common.Functional;

// PostUpdateEquips runs after the ordinary native equipment and set pass.
// This is the same lifecycle point used by the established dual-equipment
// approach, while keeping EVS's server config, exclusions and diagnostics.
internal sealed class FunctionalArmorSetPlayer : ModPlayer
{
    public override void UpdateEquips()
    {
        var config = ModContent.GetInstance<EVSServerConfig>();
        if (config == null) return;
        if (config.EnableFullFunctionalityMode)
            FullFunctionalityRuntime.UpdateEquips(Player, config);
        else
        {
            FunctionalArmorRuntime.Commit(Player);
            FunctionalAccessoryRuntime.Commit(Player);
        }
    }

    public override void PostUpdateEquips() =>
        FunctionalArmorSetRuntime.PostUpdateEquips(Player);
}
