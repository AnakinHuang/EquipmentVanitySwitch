using System;
using System.Reflection;
using MonoMod.RuntimeDetour;
using Terraria;
using Terraria.ModLoader;

namespace EquipmentVanitySwitch.Common.Functional;

// The native callback gate wraps ItemLoader.UpdateArmorSet.
// Player.UpdateArmorSets itself is called through its public native API
// from FunctionalArmorSetPlayer.PostUpdateEquips; no native IL is rewritten.
internal static class NativeArmorSetHooks
{
    internal delegate void OrigLoader(Player player, Item head, Item body, Item legs);
    private delegate void LoaderDetour(OrigLoader orig, Player player, Item head, Item body, Item legs);

    private const BindingFlags Methods = BindingFlags.Public | BindingFlags.NonPublic |
        BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    private static Hook loaderHook, socialHook;
    private delegate void OrigSocial(ModPlayer self);
    private delegate void SocialDetour(OrigSocial orig, ModPlayer self);

    internal static bool Ready { get; private set; }

    internal static void Install(Mod mod)
    {
        Uninstall(mod);
        try
        {
            MethodInfo set = typeof(Player).GetMethod("UpdateArmorSets", Methods, null,
                new[] { typeof(int) }, null);
            MethodInfo loader = typeof(ItemLoader).GetMethod("UpdateArmorSet", Methods, null,
                new[] { typeof(Player), typeof(Item), typeof(Item), typeof(Item) }, null);

            if (set == null || set.IsStatic || set.ReturnType != typeof(void) ||
                set.ContainsGenericParameters || set.GetMethodBody() == null)
                throw new InvalidOperationException("Native Player.UpdateArmorSets identity mismatch");
            if (loader == null || !loader.IsStatic || loader.ReturnType != typeof(void) ||
                loader.ContainsGenericParameters || loader.GetMethodBody() == null)
                throw new InvalidOperationException("Native ItemLoader.UpdateArmorSet identity mismatch");

            // Do not reject other mods' existing detours. MonoMod chains the
            // narrow wrapper around the current target and preserves orig.
            loaderHook = new Hook(loader, (LoaderDetour)FunctionalArmorSetRuntime.AroundLoader);
            Ready = true;
            mod.Logger.Info("[EVS] VII-D2 set dispatch: INSTALLED | public native second pass; Mod callback gate");
        }
        catch (Exception ex)
        {
            Uninstall(mod);
            mod.Logger.Warn("[EVS] VII-D2 set dispatch: UNAVAILABLE | " +
                ex.GetType().Name + ": " + ex.Message);
        }

        // ATS swaps the vanity triple and calls the same native method
        // before EVS's PostUpdateEquips. Scope only that provider's call.
        if (ArmorSetFrameworkBridge.Active || !ModLoader.TryGetMod("Antisocial", out var ats)) return;
        try
        {
            var type = ats.Code.GetType("Antisocial.AntisocialPlayer", true);
            var method = type.GetMethod(nameof(ModPlayer.PostUpdateEquips), Methods, null, Type.EmptyTypes, null);
            if (!typeof(ModPlayer).IsAssignableFrom(type) || method == null || method.IsStatic ||
                method.ReturnType != typeof(void) || method.GetBaseDefinition().DeclaringType != typeof(ModPlayer))
                throw new MissingMethodException(type.FullName, nameof(ModPlayer.PostUpdateEquips));
            socialHook = new Hook(method, (SocialDetour)AroundSocial);
        }
        catch (Exception ex)
        {
            mod.Logger.Warn("[EVS] Antisocial set progress unavailable: " + ex.GetType().Name);
        }
    }

    private static void AroundSocial(OrigSocial orig, ModPlayer self)
    {
        if (!FunctionalProviderCoverage.TryReadArmor(out bool ownsArmor) || !ownsArmor)
        {
            orig(self);
            return;
        }

        var player = self.Player;
        ref var progress = ref player.GetModPlayer<FunctionalArmorSetPlayer>().SetProgress;
        progress.BeginExtra(player);
        try { orig(self); }
        finally { progress.EndExtra(player); }
    }

    internal static void Uninstall(Mod mod)
    {
        Ready = false;
        try { socialHook?.Dispose(); }
        catch (Exception ex) { mod.Logger.Warn("[EVS] Antisocial set hook disposal: " + ex.Message); }
        socialHook = null;
        if (loaderHook == null) return;
        try
        {
            loaderHook.Dispose();
            loaderHook = null;
        }
        catch (Exception ex)
        {
            mod.Logger.Warn("[EVS] set callback hook disposal: " + ex.Message);
        }
    }
}
