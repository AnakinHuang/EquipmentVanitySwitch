using System;
using System.Reflection;
using Terraria;
using Terraria.ModLoader;

namespace EquipmentVanitySwitch.Common.Vanity;

// Read-only recognition of ImproveGame 1.8.3's outer DrawPlayerFull scope.
// If its contract changes, leave that draw to QoT instead of guessing.
internal static class InvisibleAppearanceCompatibility
{
    private static bool checkedContract;
    private static ModPlayer template;
    private static FieldInfo active;
    private static PropertyInfo instance;
    private static FieldInfo opacity;

    internal static bool TryGetActiveOpacity(Player player, out float value)
    {
        value = 1f;
        try
        {
            if (!checkedContract)
                Resolve();

            if (template == null || !player.TryGetModPlayer(template, out ModPlayer local) ||
                active.GetValue(local) is not true ||
                instance.GetValue(null) is not object config ||
                opacity.GetValue(config) is not float applied || !(applied >= 0.01f && applied <= 1f))
                return false;

            value = applied;
            return true;
        }
        catch (Exception)
        {
            template = null;
            return false;
        }
    }

    private static void Resolve()
    {
        checkedContract = true;
        if (!ModLoader.TryGetMod("ImproveGame", out Mod mod))
            return;

        Type config = mod.Code.GetType("ImproveGame.Common.Configs.UIConfigs");
        instance = config?.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static);
        opacity = config?.GetField("InvisibleTransparency", BindingFlags.Public | BindingFlags.Instance);
        if (config == null || instance?.PropertyType != config || opacity?.FieldType != typeof(float))
            return;

        foreach (ModPlayer candidate in mod.GetContent<ModPlayer>())
        {
            Type type = candidate.GetType();
            if (type.FullName != "ImproveGame.Content.Functions.MinorPatches+TranslucentInvisPotion")
                continue;

            active = type.GetField("_actuallyInvis", BindingFlags.NonPublic | BindingFlags.Instance);
            if (active?.FieldType == typeof(bool))
                template = candidate;
            break;
        }
    }

    internal static void Reset()
    {
        checkedContract = false;
        template = null;
        active = null;
        instance = null;
        opacity = null;
    }
}
