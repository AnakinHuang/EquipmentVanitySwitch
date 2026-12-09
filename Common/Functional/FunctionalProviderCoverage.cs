using System;
using System.Reflection;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;

namespace EquipmentVanitySwitch.Common.Functional;

// Read the actual accepted server config, never a pending LMC edit or
// disk JSON. No hard dependency or foreign config mutation.
internal static class FunctionalProviderCoverage
{
    private static Mod antisocial;
    private static Func<Mod, string, ModConfig> getConfig;
    private static PropertyInfo nativeCount, modSlots, socialArmor;
    private static bool extraKnown;

    internal static void Initialize(Mod owner)
    {
        Clear();
        extraKnown = !ModLoader.TryGetMod("ExtraAccSlot", out var extra) ||
            (extra.Version.Major == 0 && extra.Version.Minor == 2 && extra.Version.Build == 0);
        if (!extraKnown)
            owner.Logger.Warn("[EVS] VII-C3 unreviewed ExtraAccSlot version; Standard accessory grants unavailable");
        if (!ModLoader.TryGetMod("Antisocial", out antisocial)) return;
        try
        {
            if (antisocial.Version.Major != 1 || antisocial.Version.Minor != 7) return;
            Type configType = antisocial.Code.GetType("Antisocial.ServerConfig", false);
            if (configType == null || !typeof(ModConfig).IsAssignableFrom(configType)) return;
            var manager = typeof(ModConfig).Assembly.GetType("Terraria.ModLoader.Config.ConfigManager", false);
            var reader = manager?.GetMethod("GetConfig", BindingFlags.Static | BindingFlags.NonPublic,
                null, new[] { typeof(Mod), typeof(string) }, null);
            if (reader == null || reader.ReturnType != typeof(ModConfig)) return;
            nativeCount = configType.GetProperty("SocialAccessories", BindingFlags.Instance | BindingFlags.Public);
            modSlots = configType.GetProperty("ModdedAccessorySlots", BindingFlags.Instance | BindingFlags.Public);
            socialArmor = configType.GetProperty("SocialArmor", BindingFlags.Instance | BindingFlags.Public);
            if (nativeCount?.PropertyType != typeof(int) || modSlots?.PropertyType != typeof(bool)) return;
            getConfig = (Func<Mod, string, ModConfig>)reader.CreateDelegate(typeof(Func<Mod, string, ModConfig>));
        }
        catch (Exception ex)
        {
            getConfig = null;
            owner.Logger.Warn("[EVS] VII-C3 Antisocial config reader unavailable | " + ex.GetType().Name);
        }
    }

    internal static bool TryRead(out AntisocialCoverage coverage, bool fullFunctionality = false)
    {
        coverage = new(antisocial != null, false, 0, false);
        if (!extraKnown && !fullFunctionality) return false;
        if (antisocial == null) return true;
        if (getConfig == null) return false;
        try
        {
            ModConfig config = getConfig(antisocial, "ServerConfig");
            if (config == null || config.Mod != antisocial || config.Mode != ConfigScope.ServerSide ||
                config.GetType() != nativeCount.DeclaringType) return false;
            int count = (int)nativeCount.GetValue(config);
            if (count < -1 || count > 7) return false;
            coverage = new(true, true, count, (bool)modSlots.GetValue(config));
            return true;
        }
        catch { return false; }
    }

    // Separate domain: unrelated ExtraAccSlot versions do not decide armor ownership.
    internal static bool TryReadArmor(out bool owned)
    {
        owned = false;
        if (antisocial == null) return true;
        if (getConfig == null || socialArmor?.PropertyType != typeof(bool)) return false;
        try
        {
            var config = getConfig(antisocial,"ServerConfig");
            if (config == null || config.Mod != antisocial || config.Mode != ConfigScope.ServerSide ||
                config.GetType() != socialArmor.DeclaringType) return false;
            owned = (bool)socialArmor.GetValue(config);
            return true;
        }
        catch { return false; }
    }

    internal static void Clear()
    {
        antisocial = null;
        getConfig = null;
        nativeCount = modSlots = socialArmor = null;
        extraKnown = false;
    }
}
