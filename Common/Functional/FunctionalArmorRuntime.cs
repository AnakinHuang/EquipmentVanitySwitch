using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.ModLoader;

namespace EquipmentVanitySwitch.Common.Functional;

// Independent armor capture within the existing pre-derived native
// equipment lifecycle. No accessory options required for armor grants.
internal static class FunctionalArmorRuntime
{
    private static Mod owner;
    private static bool suspended;
    internal static bool IsSuspended => suspended;
    private static readonly HashSet<string> reported = new(StringComparer.Ordinal);
    private static readonly Dictionary<int,ulong> lastDispatch = new();
    [ThreadStatic] private static Player capture;
    [ThreadStatic] private static EVSServerConfig capturedConfig;
    [ThreadStatic] private static ArmorOptions options;
    [ThreadStatic] private static int loadout;
    [ThreadStatic] private static ulong tick;
    [ThreadStatic] private static bool committing;
    [ThreadStatic] private static Dictionary<Item,ArmorItem<Item>> observed;

    internal static void Initialize(Mod mod) { ClearWorld(); owner = mod; }
    internal static bool Context(Player p) => !Main.gameMenu && NativeAccessoryEligibility.HasWearerContext(p) &&
        p.whoAmI >= 0 && p.whoAmI < Main.maxPlayers && p.whoAmI < Main.player.Length &&
        ReferenceEquals(Main.player[p.whoAmI],p) && p.armor != null && p.armor.Length >= 13;
    internal static ArmorItem<Item> Describe(Item item) => item == null || item.IsAir ? default :
        new(item,item.type,item.netID,item.prefix,item.headSlot,item.bodySlot,item.legSlot,item.accessory);
    private static bool IsArmor(ArmorItem<Item> item) => item.Matches(0) || item.Matches(1) || item.Matches(2);
    internal static bool Excluded(EVSServerConfig config, Item item) =>
        item != null && !item.IsAir && config.ExcludedArmor != null &&
        config.ExcludedArmor.Any(d => d != null && !d.IsUnloaded && d.Type == item.type);

    internal static void Begin(Player p)
    {
        if (committing) return;
        EquipmentVanitySwitch.Common.Diagnostics.EquipmentDiagnostics.BeginArmor(p);
        FunctionalArmorSetRuntime.Disarm(p);
        bool nested = capture != null && tick == Main.GameUpdateCount;
        ClearCapture();
        try
        {
            if (nested || suspended || !NativeArmorPieceHooks.Ready || !Context(p)) return;
            var config = ModContent.GetInstance<EVSServerConfig>();
            if (config == null || config.ExcludedArmor == null || (config.ArmorOptions.Grants == ArmorGrant.None &&
                    !(config.ArmorOptions.WantsSets && NativeArmorSetHooks.Ready &&
                        (NativeArmorSetHooks.HasNativeRegions || config.ArmorOptions.ModCallbacks))) ||
                !NativeAccessoryGrantHooks.CheckCurrentHooks()) return;
            if (lastDispatch.TryGetValue(p.whoAmI,out ulong previous) && previous == Main.GameUpdateCount) return;
            capture = p;
            capturedConfig = config;
            options = config.ArmorOptions;
            loadout = p.CurrentLoadoutIndex;
            tick = Main.GameUpdateCount;
            observed ??= new(ReferenceEqualityComparer.Instance);
        }
        catch (Exception ex) { ClearCapture(); Suspend("begin",ex); }
    }

    internal static void Observe(Player p, Item item)
    {
        if (capture == null || !ReferenceEquals(p,capture) || committing) return;
        try
        {
            var stamp = Describe(item);
            if (!IsArmor(stamp)) return;
            if (observed.TryGetValue(item,out var prior) && prior != stamp)
            { ClearCapture(); return; }
            observed[item] = stamp;
        }
        catch (Exception ex) { ClearCapture(); Suspend("observe",ex); }
    }

    internal static void Commit(Player p)
    {
        if (capture == null || !ReferenceEquals(p,capture) || committing) return;
        committing = true;
        try
        {
            bool Current() => NativeArmorPieceHooks.Ready && Context(p) &&
                tick == Main.GameUpdateCount && p.CurrentLoadoutIndex == loadout &&
                ReferenceEquals(ModContent.GetInstance<EVSServerConfig>(),capturedConfig) &&
                capturedConfig.ArmorOptions == options && capturedConfig.ExcludedArmor != null;
            if (!Current()) return;
            if (!FunctionalProviderCoverage.TryReadArmor(out bool foreignArmor))
            { Notice("provider-coverage-unavailable"); return; }
            if (foreignArmor) { Notice("external-armor-owner"); return; }
            var baseline = observed.Values.ToArray();
            if (baseline.Any(x => Describe(x.Item) != x)) return;
            // Native functional armor must be observed where it is
            // eligible; absence is not permission to double-grant.
            for (int i = 0; i < 3; i++)
            {
                var item = p.armor[i];
                if (Describe(item).Matches(i) && p.IsItemSlotUnlockedAndUsable(i) &&
                    NativeAccessoryEligibility.DifficultyAllowed(item) && !observed.ContainsKey(item))
                { Notice("native-armor-occupancy-missing"); return; }
            }
            // Preserve the ordinary slot reference as well as each
            // observed item stamp. A foreign callback can replace a row
            // without mutating the old Item instance.
            var functionalItems = p.armor.Take(3).ToArray();
            var functionalStamps = functionalItems.Select(Describe).ToArray();
            bool FunctionalUnchanged()
            {
                for (int i = 0; i < 3; i++)
                    if (!ReferenceEquals(p.armor[i],functionalItems[i]) ||
                        Describe(p.armor[i]) != functionalStamps[i]) return false;
                return true;
            }
            var candidates = new ArmorCandidate<Item>[3];
            for (int i = 0; i < 3; i++)
            {
                Item item = p.armor[10+i];
                if (item == null) return;
                candidates[i] = new(i,Describe(item),
                    p.IsItemSlotUnlockedAndUsable(i) && p.IsItemSlotUnlockedAndUsable(10+i),
                    NativeAccessoryEligibility.DifficultyAllowed(item),Excluded(capturedConfig,item));
            }
            if (!FunctionalArmorPolicy.TryPlan(options,true,false,baseline,candidates,out var plan)) return;
            bool Valid(ArmorCandidate<Item> c) => Current() &&
                FunctionalProviderCoverage.TryReadArmor(out bool owned) && !owned &&
                ReferenceEquals(p.armor[10+c.Part],c.Item.Item) && Describe(c.Item.Item) == c.Item &&
                !Excluded(capturedConfig,c.Item.Item) && p.IsItemSlotUnlockedAndUsable(c.Part) &&
                p.IsItemSlotUnlockedAndUsable(10+c.Part) && NativeAccessoryEligibility.DifficultyAllowed(c.Item.Item) &&
                FunctionalUnchanged() && baseline.All(x => Describe(x.Item) == x);

            bool setQualified=ArmorSetPolicy.TryTriple(options,true,false,baseline,candidates,out var triple);
            lastDispatch[p.whoAmI] = tick;
            var result = ArmorPieceExecution<Player,Item>.Run(p,plan,options.Grants,Valid,
                (wearer,item) => wearer.GrantArmorBenefits(item),out int entered,out var failure);
            if (result == AccessoryExecutionResult.Completed)
                EquipmentVanitySwitch.Common.Diagnostics.EquipmentDiagnostics.ObserveArmor(p,options,plan,entered,setQualified);
            if (result == AccessoryExecutionResult.Failed || (result != AccessoryExecutionResult.Completed && entered > 0))
                Suspend("dispatch-" + result,failure);
            else if (result == AccessoryExecutionResult.Completed && entered > 0)
                Notice("dispatch-completed grants=" + options.Grants + " pieces=" + entered);
            if (result==AccessoryExecutionResult.Completed && setQualified && triple.All(Valid))
                FunctionalArmorSetRuntime.Arm(p,capturedConfig,options,baseline,functionalItems,functionalStamps,triple);
        }
        catch (Exception ex) { Suspend("qualification-or-dispatch",ex); }
        finally { ClearCapture(); committing = false; }
    }

    internal static void End(Player p)
    {
        if (!committing && ReferenceEquals(capture,p)) ClearCapture();
    }
    private static void Notice(string detail)
    {
        if (reported.Count < 64 && reported.Add(detail)) owner?.Logger.Info("[EVS][ARMOR] " + detail);
    }
    private static void Suspend(string reason, Exception ex)
    {
        if (suspended) return;
        suspended = true;
        owner?.Logger.Warn("[EVS][ARMOR] SUSPENDED | " + reason +
            (ex == null ? "" : " | " + ex.GetType().Name + ": " + ex.Message));
    }
    private static void ClearCapture()
    {
        capture = null;
        capturedConfig = null;
        options = default;
        observed?.Clear();
    }
    internal static void ClearWorld()
    {
        ClearCapture(); suspended = false; committing = false; reported.Clear(); lastDispatch.Clear();
    }
    internal static void Unload() { ClearWorld(); owner = null; }
}
