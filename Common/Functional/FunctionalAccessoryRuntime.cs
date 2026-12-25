using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.Default;
using EquipmentVanitySwitch.Common.Vanity;

namespace EquipmentVanitySwitch.Common.Functional;

// Actual native grant occupancy, including calls made by ModPlayers
// (Antisocial and ExtraAccSlot). Do not enumerate foreign private arrays
// or execute a provider's effect callback again.
internal static class FunctionalAccessoryRuntime
{
    private static Mod owner;
    private static bool suspended;
    private static readonly AccessoryTooltipSnapshot<Player,Item> tooltip = new();
    internal static bool IsSuspended => suspended;
    private static readonly Dictionary<Type, bool> supported = new();
    private static readonly HashSet<string> reported = new(StringComparer.Ordinal);
    private static readonly Dictionary<int, ulong> lastDispatch = new();
    [ThreadStatic] private static Player capturePlayer;
    [ThreadStatic] private static AccessoryOccupancy<Item> observed;
    [ThreadStatic] private static bool committing;
    [ThreadStatic] private static ulong captureTick;
    [ThreadStatic] private static AccessoryOptions captureOptions;
    [ThreadStatic] private static int captureLoadout;

    internal static void Initialize(Mod mod)
    {
        ClearWorld();
        owner = mod;
        supported.Clear();
        FunctionalProviderCoverage.Initialize(mod);
        FullFunctionalityRuntime.Initialize(mod);
    }

    private static bool Context(Player player) =>
        !Main.gameMenu && NativeAccessoryEligibility.HasWearerContext(player) &&
        player.whoAmI >= 0 && player.whoAmI < Main.maxPlayers && player.whoAmI < Main.player.Length &&
        ReferenceEquals(Main.player[player.whoAmI], player);

    internal static void Begin(Player player)
    {
        try { BeginCore(player); }
        catch (Exception ex)
        {
            ClearCapture();
            Suspend("observation-begin", ex);
        }
    }

    private static void BeginCore(Player player)
    {
        if (committing || ArmorPieceExecution<Player,Item>.Running) return;
        EquipmentVanitySwitch.Common.Diagnostics.EquipmentDiagnostics.BeginAccessories(player);
        if (EquipmentVanitySwitch.Common.Diagnostics.EquipmentDiagnostics.TryLocalPlayer(out var local) &&
            ReferenceEquals(player, local)) tooltip.Clear();
        // Stale/recursive capture can never become a valid plan.
        bool nested = capturePlayer != null && captureTick == Main.GameUpdateCount;
        ClearCapture();
        if (nested || suspended || !NativeAccessoryGrantHooks.Ready || !Context(player)) return;
        var config = ModContent.GetInstance<EVSServerConfig>();
        if (config == null) return;
        var options = config.Options;
        if (options.FullFunctionality || options.Grants == AccessoryGrant.None) return;
        if (!options.LimitsValid)
        {
            Notice("invalid-effective-slot-limits");
            return;
        }
        if (!options.HasAvailableDomain || !NativeAccessoryGrantHooks.CheckCurrentHooks()) return;
        if (lastDispatch.TryGetValue(player.whoAmI, out ulong previous) && previous == Main.GameUpdateCount) return;
        capturePlayer = player;
        captureTick = Main.GameUpdateCount;
        captureLoadout = player.CurrentLoadoutIndex;
        captureOptions = options;
        observed ??= new();
    }

    internal static void Observe(Player player, Item item)
    {
        if (ArmorPieceExecution<Player,Item>.Running || !ReferenceEquals(capturePlayer, player) || capturePlayer == null ||
            item == null || item.IsAir || !item.accessory) return;
        try { observed.Observe(NativeAccessoryEligibility.Describe(item)); }
        catch (Exception ex)
        {
            ClearCapture();
            Suspend("observation-entry", ex);
        }
    }

    private static bool BaseEffects(ModAccessorySlot slot)
    {
        Type type = slot.GetType();
        if (!supported.TryGetValue(type, out bool ok))
        {
            ok = type.GetMethod(nameof(ModAccessorySlot.ApplyEquipEffects), Type.EmptyTypes)?.DeclaringType == typeof(ModAccessorySlot);
            supported[type] = ok;
        }
        return ok;
    }

    internal static bool Excluded(EVSServerConfig config, Item item)
    {
        // Read the live list on every validation, including edits made in
        // place. No cached definitions or captured predicate per equipment phase.
        if (item == null || item.IsAir || config.ExcludedAccessories == null) return false;
        foreach (var definition in config.ExcludedAccessories)
            if (definition != null && !definition.IsUnloaded && definition.Type == item.type)
                return true;
        return false;
    }

    internal static void Commit(Player player)
    {
        if (capturePlayer == null || !ReferenceEquals(capturePlayer, player) || committing) return;
        committing = true;
        try
        {
            var config = ModContent.GetInstance<EVSServerConfig>();
            if (!Context(player) || captureTick != Main.GameUpdateCount ||
                player.CurrentLoadoutIndex != captureLoadout || config == null || config.Options != captureOptions ||
                config.ExcludedAccessories == null || !NativeAccessoryGrantHooks.Ready)
                return;
            if (!FunctionalProviderCoverage.TryRead(out var coverage))
            {
                Notice("provider-coverage-unavailable");
                return;
            }
            // Snapshot before closing observation: later EVS calls are
            // not part of the existing native/foreign occupancy.
            bool baselineKnown = observed.TrySnapshot(NativeAccessoryEligibility.Describe, out var baseline);
            capturePlayer = null;
            // Occupancy is diagnostic, not a prerequisite for extra equipment.
            if (player.armor == null || player.armor.Length < 20) return;
            var candidates = new List<AccessoryCandidate<Item>>(7);
            var prefixStamps = new Dictionary<Item, int>(7, ReferenceEqualityComparer.Instance);
            for (int index = 13; index <= 19; index++)
            {
                if (!NativeAccessoryEligibility.TryNativeCandidate(player, index,
                    Excluded(config, player.armor[index]), out var candidate)) return;
                candidates.Add(candidate);
                if (candidate.Item.Present) prefixStamps[candidate.Item.Item] = candidate.Item.Item.prefix;
            }

            if (!player.TryGetModPlayer(out ModAccessorySlotPlayer slots) ||
                slots.LoadedSlotCount < 0 || slots.SlotCount < slots.LoadedSlotCount) return;
            var loader = LoaderManager.Get<AccessorySlotLoader>();
            for (int type = 0; type < slots.LoadedSlotCount; type++)
            {
                var nativeSlot = loader.Get(type, player);
                if (!Context(player) || nativeSlot == null || nativeSlot.Type != type ||
                    !ReferenceEquals(nativeSlot.ModSlotPlayer, slots)) return;
                // Unknown custom functional implementation may grant
                // effects without using any of the observed native calls.
                // Preserve it; do not assume complete conflict occupancy.
                // Unknown ordinary effects do not veto unrelated vanity grants.
                // Wing priority is derived from the wearer's native state.
                if (!captureOptions.ModSlots) continue;
                int index = type + slots.SlotCount;
                // The public nonvirtual accessor reads the actual wearer's native storage.
                // Do not access the internal array or substitute a local player.
                Item item = nativeSlot.VanityItem;
                if (item == null) return;
                if (item.IsAir) continue;
                if (!NativeVanitySlotIdentity.TryModVanity(player, index, out var slot, out var key) ||
                    !ReferenceEquals(slot, nativeSlot) || !ReferenceEquals(slot.VanityItem, item)) return;
                bool supportedSlot = BaseEffects(slot);
                bool unlocked = supportedSlot && loader.ModdedIsSpecificItemSlotUnlockedAndUsable(type, player, true);
                candidates.Add(new(key, type, NativeAccessoryEligibility.Describe(item),
                    supportedSlot, item.accessory, unlocked, true, Excluded(config, item)));
                prefixStamps[item] = item.prefix;
            }

            bool existingWingActive = player.wingsLogic > 0 || (baselineKnown && baseline.Any(i => i.IsWing));
            if (!FunctionalAccessoryPolicy.TryPlan(captureLoadout, captureOptions, coverage, true,
                existingWingActive, candidates, out var plan)) { Notice("qualification-plan-unavailable"); return; }
            if (baselineKnown && baseline.Any(i => NativeAccessoryEligibility.Describe(i.Item) != i)) baselineKnown = false;

            bool Valid(AccessoryCandidate<Item> candidate)
            {
                if (!Context(player) || player.CurrentLoadoutIndex != captureLoadout ||
                    !ReferenceEquals(ModContent.GetInstance<EVSServerConfig>(), config) ||
                    config.Options != captureOptions || Excluded(config,candidate.Item.Item) ||
                    NativeAccessoryEligibility.Describe(candidate.Item.Item) != candidate.Item ||
                    !prefixStamps.TryGetValue(candidate.Item.Item,out int prefix) || prefix != candidate.Item.Item.prefix)
                    return false;
                if (candidate.Key.Kind == VanitySlotKind.Native)
                    return ReferenceEquals(player.armor[candidate.Key.NativeRow + 10],candidate.Item.Item);
                int index = candidate.Order + slots.SlotCount;
                return NativeVanitySlotIdentity.TryModVanity(player,index,out var slot,out var key) &&
                    key == candidate.Key && ReferenceEquals(slot.VanityItem,candidate.Item.Item);
            }

            // ATS functional argument, independent of EVS cosmetic preferences.
            bool Hide(AccessoryCandidate<Item> candidate) =>
                candidate.Key.Kind == VanitySlotKind.Native
                    ? player.hideVisibleAccessory[candidate.Key.NativeRow]
                    : loader.Get(candidate.Order, player).HideVisuals;

            // Record the actual native call window, not a per-packet or
            // per-draw effect. A failed entered phase must never retry.
            lastDispatch[player.whoAmI] = captureTick;
            var result = NativeAccessoryGrantDispatcher.Execute(player,captureLoadout,plan,captureOptions.Grants,
                Valid,Hide,out int entered,out var failure);
            if (result == AccessoryExecutionResult.Completed)
            {
                EquipmentVanitySwitch.Common.Diagnostics.EquipmentDiagnostics.ObserveAccessories(player,captureOptions,plan,baselineKnown ? baseline.Length : null,entered,coverage);
                if (EquipmentVanitySwitch.Common.Diagnostics.EquipmentDiagnostics.TryLocalPlayer(out var local) &&
                    ReferenceEquals(player, local))
                {
                    // Tooltip failure must not suspend the already completed native grants.
                    try { tooltip.Publish(player, captureTick, captureLoadout, captureOptions, plan,
                        item => prefixStamps[item]); }
                    catch (Exception) { tooltip.Clear(); }
                }
            }
            if (result == AccessoryExecutionResult.Failed || (result != AccessoryExecutionResult.Completed && entered > 0))
                Suspend("dispatch-" + result, failure);
            else if (result == AccessoryExecutionResult.Completed && entered > 0 &&
                !Main.dedServ && EquipmentVanitySwitch.Common.Diagnostics.EquipmentDiagnostics.TryLocalPlayer(out var debugPlayer) &&
                ReferenceEquals(player, debugPlayer) && ModContent.GetInstance<EVSClientConfig>().DebugMode &&
                Main.GameUpdateCount % 30 == 0)
            {
                string domain = plan.Any(row => row.Grants != AccessoryGrant.None && row.Candidate.Key.Kind == VanitySlotKind.Mod)
                    ? "native-or-mod" : "native-only";
                int acceptedNative = plan.Count(row => row.Grants != AccessoryGrant.None && row.Candidate.Key.Kind == VanitySlotKind.Native);
                int acceptedMod = plan.Count(row => row.Grants != AccessoryGrant.None && row.Candidate.Key.Kind == VanitySlotKind.Mod);
                int prefixCalls = plan.Count(row => (row.Grants & AccessoryGrant.Prefix) != 0);
                int equipCalls = plan.Count(row => (row.Grants & AccessoryGrant.Effects) != 0);
                int functionalCalls = plan.Count(row => (row.Grants & AccessoryGrant.Functional) != 0);
                string nativePrefixAudit = string.Join(";", plan
                    .Where(row => row.Candidate.Key.Kind == VanitySlotKind.Native && row.Candidate.Item.Present)
                    .Select(row =>
                    {
                        Item item = row.Candidate.Item.Item;
                        return "slot=" + row.Candidate.Key.NativeRow + ",type=" + item.type +
                            ",prefix=" + item.prefix + ",accessory=" + row.Candidate.Accessory +
                            ",grant=" + ((row.Grants & AccessoryGrant.Prefix) != 0);
                    }));
                Notice("native-prefix-audit " + (string.IsNullOrEmpty(nativePrefixAudit) ? "none" : nativePrefixAudit));
                Notice("dispatch-completed " + domain + " grants=" + captureOptions.Grants +
                    " candidates-native=" + plan.Count(row => row.Candidate.Key.Kind == VanitySlotKind.Native) +
                    " accepted-native=" + acceptedNative + " accepted-mod=" + acceptedMod +
                    " prefix=" + prefixCalls + " equip=" + equipCalls + " functional=" + functionalCalls +
                    " baseline=" + baseline.Length + " phases=" + entered +
                    " multiple-wings=" + captureOptions.AllowMultipleWings + " existing-wing=" + existingWingActive +
                    " antisocial-native=" + coverage.NativeCount + " antisocial-mod=" + coverage.ModSlots);
            }
        }
        catch (Exception ex) { Suspend("qualification-or-dispatch-exception",ex); }
        finally { ClearCapture(); committing = false; }
    }

    internal static AccessoryTooltipState TooltipState(Player player, VanitySlotKey key, Item item) =>
        TooltipBadge(player, key, item).State;

    internal static AccessoryBadge TooltipBadge(Player player, VanitySlotKey key, Item item)
    {
        var config = ModContent.GetInstance<EVSServerConfig>();
        if (config?.ExcludedAccessories == null) return new(AccessoryTooltipState.Error);
        var options = config.Options;
        var described = NativeAccessoryEligibility.Describe(item);
        bool failed = options.FullFunctionality ? FullFunctionalityRuntime.AccessoryFailed ||
            !FullFunctionalityRuntime.AccessoryReady(options) : suspended || !NativeAccessoryGrantHooks.Ready;
        bool excluded = Excluded(config, item);
        bool difficulty = NativeAccessoryEligibility.DifficultyAllowed(item);
        bool found = tooltip.TryRead(player, Main.GameUpdateCount, player.CurrentLoadoutIndex, options,
            key, described, item.prefix, excluded, out var row) &&
            (key.Kind != VanitySlotKind.Native || row.Candidate.DifficultyAllowed == difficulty) &&
            row.Candidate.Accessory == item.accessory;
        return AccessoryTooltipPolicy.Describe(options, key, described.IsWing, described.Shoes, failed,
            found ? row.Decision : null, found ? row.Grants : AccessoryGrant.None, item.prefix,
            item.ModItem != null, difficulty, excluded);
    }

    internal static void ClearTooltip(Player player)
    {
        if (EquipmentVanitySwitch.Common.Diagnostics.EquipmentDiagnostics.TryLocalPlayer(out var local) && ReferenceEquals(local, player)) tooltip.Clear();
    }

    internal static void PublishFull(Player player, AccessoryOptions options, AccessoryPlanRow<Item>[] rows)
    {
        if (EquipmentVanitySwitch.Common.Diagnostics.EquipmentDiagnostics.TryLocalPlayer(out var local) && ReferenceEquals(local, player))
            try { tooltip.Publish(player, Main.GameUpdateCount, player.CurrentLoadoutIndex, options, rows, item => item.prefix); }
            catch (Exception) { tooltip.Clear(); }
    }

    internal static void End(Player player)
    {
        if (ReferenceEquals(capturePlayer,player)) ClearCapture();
    }

    private static void Notice(string detail)
    {
        // Bounded distinct diagnostics; no per-frame logging.
        if (reported.Count < 64 && reported.Add(detail))
            owner?.Logger.Info("[EVS][FUNCTIONAL] " + detail);
    }

    internal static void Suspend(string reason, Exception ex)
    {
        if (suspended) return;
        suspended = true;
        owner?.Logger.Warn("[EVS][FUNCTIONAL] SUSPENDED | " + reason + (ex == null ? "" : " | " + ex.GetType().Name + ": " + ex.Message));
    }

    private static void ClearCapture()
    {
        capturePlayer = null;
        observed?.Clear();
        captureOptions = default;
    }

    internal static void ClearWorld()
    {
        ClearCapture();
        suspended = false;
        committing = false;
        reported.Clear();
        lastDispatch.Clear();
        tooltip.Clear();
        FunctionalAccessoryTooltipGlobalItem.ClearHover();
    }

    internal static void Unload()
    {
        ClearWorld();
        supported.Clear();
        FunctionalProviderCoverage.Clear();
        owner = null;
    }
}

internal sealed class FunctionalAccessorySystem : ModSystem
{
    public override void PostSetupContent()
    {
        FunctionalAccessoryRuntime.Initialize(Mod);
        FunctionalArmorRuntime.Initialize(Mod);
        FunctionalArmorSetRuntime.Initialize(Mod);
        NativeAccessoryGrantHooks.Install(Mod);
        NativeArmorSetHooks.Install(Mod);
    }
    public override void ClearWorld()
    {
        FunctionalAccessoryRuntime.ClearWorld();
        FunctionalArmorRuntime.ClearWorld();
        FunctionalArmorSetRuntime.ClearWorld();
        FullFunctionalityRuntime.ClearWorld();
    }
    public override void OnWorldUnload() => ClearWorld();
    public override void Unload()
    {
        NativeArmorSetHooks.Uninstall(Mod);
        NativeAccessoryGrantHooks.Uninstall(Mod);
        FunctionalAccessoryRuntime.Unload();
        FunctionalArmorRuntime.Unload();
        FunctionalArmorSetRuntime.Unload();
        FullFunctionalityRuntime.Unload();
    }
}
