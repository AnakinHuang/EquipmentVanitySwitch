using System;
using System.Reflection;
using MonoMod.RuntimeDetour;
using Terraria;
using Terraria.ModLoader;

namespace EquipmentVanitySwitch.Common.Functional;

// The only D2 hook is a narrow gate around ItemLoader.UpdateArmorSet.
// Player.UpdateArmorSets itself is called through its public native API
// from FunctionalArmorSetPlayer.PostUpdateEquips; no native IL is rewritten.
internal static class NativeArmorSetHooks
{
    internal delegate void OrigLoader(Player player, Item head, Item body, Item legs);
    private delegate void LoaderDetour(OrigLoader orig, Player player, Item head, Item body, Item legs);

    private const string ReviewedMvid = "8805824b-0d0b-4ae4-a8c3-1512ad3fe91c";
    private const int SetMethodToken = 0x06000a1f;
    private const int LoaderMethodToken = 0x06001ef8;
    private const BindingFlags Methods = BindingFlags.Public | BindingFlags.NonPublic |
        BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    private static Hook loaderHook;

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
                set.MetadataToken != SetMethodToken || set.Module.ModuleVersionId != new Guid(ReviewedMvid))
                throw new InvalidOperationException("Native Player.UpdateArmorSets identity mismatch");
            if (loader == null || !loader.IsStatic || loader.ReturnType != typeof(void) ||
                loader.MetadataToken != LoaderMethodToken || loader.Module.ModuleVersionId != set.Module.ModuleVersionId)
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
    }

    internal static void Uninstall(Mod mod)
    {
        Ready = false;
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
