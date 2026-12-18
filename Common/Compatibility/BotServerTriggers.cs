using Terraria;
using Terraria.GameInput;
using Terraria.ModLoader;

namespace EquipmentVanitySwitch.Common.Compatibility;

// Bot equipment can run client-style callbacks on the dedicated server.
// ModKeybind indexes each set directly, even when no keyboard exists.
internal sealed class BotServerTriggers : ModSystem
{
    public override bool IsLoadingEnabled(Mod mod) => Main.dedServ &&
        (ModLoader.HasMod("TerraPlayerBot") || ModLoader.HasMod("ZenithArmor") ||
         ModLoader.HasMod("AccBag") || ModLoader.HasMod("PocketArmors") || ModLoader.HasMod("CatalystMod"));

    public override void PostSetupContent() => AddMissingKeys();
    public override void OnWorldLoad() => AddMissingKeys();

    private static void AddMissingKeys()
    {
        // SetupKeys clears its target. Never run it on a live trigger set.
        var keys = new TriggersSet();
        keys.SetupKeys();
        var triggers = PlayerInput.Triggers;
        foreach (string name in keys.KeyStatus.Keys)
        {
            if (!name.Contains('/')) continue;
            triggers.Current.KeyStatus.TryAdd(name, false);
            triggers.Old.KeyStatus.TryAdd(name, false);
            triggers.JustPressed.KeyStatus.TryAdd(name, false);
            triggers.JustReleased.KeyStatus.TryAdd(name, false);
            // GetAssignedKeys uses the profile, independently of JustPressed.
            foreach (var bindings in PlayerInput.CurrentProfile.InputModes.Values)
                if (!bindings.KeyStatus.ContainsKey(name)) bindings.KeyStatus.Add(name, new());
        }
    }
}
