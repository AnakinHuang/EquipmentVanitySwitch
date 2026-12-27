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
    private static Func<ModConfig> getConfig;
    private static PropertyInfo nativeCount, modSlots, socialArmor;

    internal static void Initialize(Mod owner)
    {
        Clear();
        // Additional functional slots use the normal tML slot API. Only a
        // provider that also grants vanity rows needs an ownership check.
        if (!ModLoader.TryGetMod("Antisocial", out antisocial)) return;
        try
        {
            var config = antisocial.GetConfig("ServerConfig");
            if (config?.Mod != antisocial || config.Mode != ConfigScope.ServerSide)
                throw new MissingMemberException("Antisocial server config");
            var configType = config.GetType();
            nativeCount = configType.GetProperty("SocialAccessories", BindingFlags.Instance | BindingFlags.Public);
            modSlots = configType.GetProperty("ModdedAccessorySlots", BindingFlags.Instance | BindingFlags.Public);
            socialArmor = configType.GetProperty("SocialArmor", BindingFlags.Instance | BindingFlags.Public);
            static bool Readable(PropertyInfo property, Type type) =>
                property?.PropertyType == type && property.GetMethod is { IsPublic: true, IsStatic: false } &&
                property.GetIndexParameters().Length == 0;
            if (!Readable(nativeCount, typeof(int)) || !Readable(modSlots, typeof(bool)))
            {
                nativeCount = modSlots = null;
                owner.Logger.Warn("[EVS] Cannot determine Antisocial accessory ownership");
            }
            if (!Readable(socialArmor, typeof(bool)))
            {
                socialArmor = null;
                owner.Logger.Warn("[EVS] Cannot determine Antisocial armor ownership");
            }
            // Bind the same live ModContent instance that owns the vanity slots.
            // Resolve the config type once, never cache a pending edit or old values.
            getConfig = typeof(ModContent).GetMethod(nameof(ModContent.GetInstance), Type.EmptyTypes)
                .MakeGenericMethod(configType).CreateDelegate<Func<ModConfig>>();
        }
        catch (Exception ex)
        {
            getConfig = null;
            owner.Logger.Warn("[EVS] VII-C3 Antisocial config reader unavailable | " + ex.GetType().Name);
        }
    }

    internal static bool TryRead(out AntisocialCoverage coverage)
    {
        coverage = new(antisocial != null, false, 0, false);
        if (antisocial == null) return true;
        if (getConfig == null || nativeCount == null || modSlots == null) return false;
        try
        {
            ModConfig config = getConfig();
            if (config == null || config.Mod != antisocial || config.Mode != ConfigScope.ServerSide ||
                !nativeCount.DeclaringType.IsInstanceOfType(config)) return false;
            int count = (int)nativeCount.GetValue(config);
            if (count < -1 || count > 7) return false;
            coverage = new(true, true, count, (bool)modSlots.GetValue(config));
            return true;
        }
        catch { return false; }
    }

    internal static bool TryReadArmor(out bool owned)
    {
        owned = false;
        if (antisocial == null) return true;
        if (getConfig == null || socialArmor?.PropertyType != typeof(bool)) return false;
        try
        {
            var config = getConfig();
            if (config == null || config.Mod != antisocial || config.Mode != ConfigScope.ServerSide ||
                !socialArmor.DeclaringType.IsInstanceOfType(config)) return false;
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
    }
}
