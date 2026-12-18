using Terraria.ModLoader;

namespace EquipmentVanitySwitch.Common.Functional;

// PostUpdateEquips runs after the ordinary native equipment and set pass.
// This is the same lifecycle point used by the established dual-equipment
// approach, while keeping EVS's server config, exclusions and diagnostics.
internal sealed partial class FunctionalArmorSetPlayer : ModPlayer
{
    internal ArmorSetFrameworkBridge Framework { get; private set; }
    internal CalamityEquipmentState CalamityGear;
    internal NativeSetProgress SetProgress;

    public override void ResetEffects()
    {
        SetProgress = default;
        CalamityGear = default;
        if (cases == null) return;
        foreach (var pocket in cases) pocket.ObserveSet(null);
        cases.Clear();
    }

    // Runs before all UpdateEquips handlers, including the framework's cache rebuild.
    public override void PostUpdateBuffs()
    {
        if (ArmorSetFrameworkBridge.Active)
            (Framework ??= new ArmorSetFrameworkBridge()).Sync(Player);
    }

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
        ApplyCases(config);
        if (!ArmorSetFrameworkBridge.Active) SetProgress = new NativeSetProgress(Player);
    }

    public override void PostUpdateEquips()
    {
        CatalystArmor.CompleteNativeGrants(Player);
        Framework?.ApplyScoped(Player);
        FunctionalArmorSetRuntime.PostUpdateEquips(Player);
        ApplyCaseSets();
        SetProgress.Finish(Player);
        CalamityEquipment.Apply(this);
    }
}
