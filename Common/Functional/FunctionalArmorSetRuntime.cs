using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ModLoader;
using EquipmentVanitySwitch.Common.Diagnostics;

namespace EquipmentVanitySwitch.Common.Functional;

// Antisocial-style second native pass: after the ordinary equipment pass,
// swap the two armor triples, then call Player.UpdateArmorSets with vanity
// armor in rows 0..2. No custom recognition or reward deduplication.
internal static class FunctionalArmorSetRuntime
{
    [ThreadStatic] private static Player extraPassPlayer;
    [ThreadStatic] private static bool extraPassModCallbacks;
    [ThreadStatic] private static int modLoaderPasses;
    [ThreadStatic] private static bool running;

    internal readonly record struct TooltipSnapshot(ArmorItem<Item> Head, ArmorItem<Item> Body,
        ArmorItem<Item> Legs, string Description, bool ModCallbacksAllowed);
    private readonly record struct TooltipSample(Player Owner, ulong Tick, int Loadout,
        ArmorOptions Options, TooltipSnapshot Value, bool External = false);
    private static TooltipSample tooltipSample;

    private static Mod owner;
    private static bool suspended, fullFailed;
    private static readonly HashSet<string> reported = new(StringComparer.Ordinal);

    // Cosmetic slot identity must not be evaluated during the temporary extra set pass.
    internal static bool IsExtraPass(Player player) => running && ReferenceEquals(extraPassPlayer, player);

    internal static bool IsSuspended => ModContent.GetInstance<EVSServerConfig>()?.EnableFullFunctionalityMode == true ? fullFailed : suspended;
    internal static bool Ready(ArmorOptions options) => ArmorSetFrameworkBridge.Active
        ? options.ModCallbacks : NativeArmorSetHooks.Ready || (options.FullFunctionality && options.ModCallbacks);

    internal static void Initialize(Mod mod)
    {
        ClearWorld();
        owner = mod;
        ArmorSetFrameworkBridge.Load(mod);
    }

    // ItemLoader.UpdateArmorSet is called by the native UpdateArmorSets pass.
    // Only suppress it during the extra vanity pass when the EVS Mod-callback
    // switch is off; the ordinary functional pass always remains untouched.
    internal static void AroundLoader(NativeArmorSetHooks.OrigLoader orig,
        Player player, Item head, Item body, Item legs)
    {
        if (running && ReferenceEquals(extraPassPlayer, player))
        {
            // The native checks have finished. Restore before callbacks so
            // later changes by another mod remain authoritative.
            player.GetModPlayer<FunctionalArmorSetPlayer>().SetProgress.EndExtra(player);
            if (!extraPassModCallbacks) return;
            modLoaderPasses++;
        }
        orig(player, head, body, legs);
    }

    private static void ClearTooltipSample(Player player)
    {
        if (EquipmentDiagnostics.TryLocalPlayer(out var local) && ReferenceEquals(local, player))
            tooltipSample = default;
    }

    private static TooltipSnapshot Capture(Player p, string text, bool modCallbacks) =>
        new(FunctionalArmorRuntime.Describe(p.armor[10]), FunctionalArmorRuntime.Describe(p.armor[11]),
            FunctionalArmorRuntime.Describe(p.armor[12]), text, modCallbacks);

    private static bool SameArmor(Player p, TooltipSample sample) =>
        p.CurrentLoadoutIndex == sample.Loadout && p.armor != null && p.armor.Length >= 13 &&
        ArmorSetTooltipPolicy.SameStamp(sample.Value.Head, FunctionalArmorRuntime.Describe(p.armor[10])) &&
        ArmorSetTooltipPolicy.SameStamp(sample.Value.Body, FunctionalArmorRuntime.Describe(p.armor[11])) &&
        ArmorSetTooltipPolicy.SameStamp(sample.Value.Legs, FunctionalArmorRuntime.Describe(p.armor[12]));

    // ATS caches its description until the next equipment update. An inventory
    // click can already have changed a different piece before this frame's hover.
    internal static bool StaleExternalSet(Player p) =>
        tooltipSample.External && ReferenceEquals(tooltipSample.Owner, p) && !SameArmor(p, tooltipSample);

    internal static bool TryGetTooltip(Player player, out TooltipSnapshot snapshot)
    {
        snapshot = default;
        if (player == null || IsSuspended || running ||
            Main.dedServ || Main.gameMenu || !FunctionalArmorRuntime.Context(player) ||
            !EquipmentDiagnostics.TryLocalPlayer(out var local) || !ReferenceEquals(local, player))
            return false;

        var sample = tooltipSample;
        if (sample.External || !ReferenceEquals(sample.Owner, player) || Main.GameUpdateCount < sample.Tick ||
            Main.GameUpdateCount - sample.Tick > 6 || !SameArmor(player, sample))
            return false;

        var config = ModContent.GetInstance<EVSServerConfig>();
        if (config == null || config.ExcludedArmor == null || !Ready(config.ArmorOptions) ||
            !ArmorSetTooltipPolicy.MatchesSample(sample.Options, config.ArmorOptions,
                FunctionalProviderCoverage.TryReadArmor(out bool foreignOwner), foreignOwner))
            return false;

        for (int part = 0; part < 3; part++)
        {
            var item = player.armor[10 + part];
            var stamp = FunctionalArmorRuntime.Describe(item);
            if (item == null || FunctionalArmorRuntime.Excluded(config, item) ||
                (!config.EnableFullFunctionalityMode && !ArmorSetTooltipPolicy.CurrentPartAllowed(stamp, part,
                    !stamp.Present || player.IsItemSlotUnlockedAndUsable(10 + part), false)))
                return false;
        }

        snapshot = sample.Value;
        return !string.IsNullOrWhiteSpace(snapshot.Description);
    }

    internal static void PostUpdateEquips(Player player)
    {
        if (running) return;
        ClearTooltipSample(player);
        EquipmentDiagnostics.BeginSets(player);
        if (player == null || player.armor == null || player.armor.Length < 13) return;
        bool full = false;

        try
        {
            var config = ModContent.GetInstance<EVSServerConfig>();
            if (config == null || config.ExcludedArmor == null) return;
            var options = config.ArmorOptions;
            full = options.FullFunctionality;
            if (full)
            {
                if (EquipmentDiagnostics.TryLocalPlayer(out var activeLocal) && ReferenceEquals(activeLocal,player)) fullFailed = false;
            }
            else if (suspended) return;
            if (!FunctionalProviderCoverage.TryReadArmor(out bool foreignOwner))
            {
                Notice("provider-coverage-unavailable");
                return;
            }
            if (foreignOwner)
            {
                if (!ArmorSetFrameworkBridge.Active && EquipmentDiagnostics.TryLocalPlayer(out var wearer) &&
                    ReferenceEquals(wearer, player))
                    tooltipSample = new(player, Main.GameUpdateCount, player.CurrentLoadoutIndex, options,
                        Capture(player, null, true), External: true);
                EquipmentDiagnostics.ObserveSets(player,options,0,null,null,true);
                Notice("external-armor-owner");
                return;
            }

            if (!options.WantsSets || !Ready(options) ||
                (!options.FullFunctionality && !FunctionalArmorRuntime.Context(player))) return;

            if (ArmorSetFrameworkBridge.Active)
            {
                // Already applied in UpdateEquips. Reading its cache here must
                // neither swap armor nor claim a native or ItemLoader pass.
                if (EquipmentDiagnostics.TryLocalPlayer(out var current) && ReferenceEquals(current, player))
                {
                    string text = player.GetModPlayer<FunctionalArmorSetPlayer>().Framework?.Description(player, false);
                    EquipmentDiagnostics.ObserveSets(player, options, 0, 0, text);
                    if (!string.IsNullOrWhiteSpace(text))
                        tooltipSample = new(player, Main.GameUpdateCount, player.CurrentLoadoutIndex, options,
                            Capture(player, text, options.ModCallbacks));
                }
                return;
            }

            Item[] vanity = { player.armor[10], player.armor[11], player.armor[12] };
            var vanityHead = FunctionalArmorRuntime.Describe(vanity[0]);
            var vanityBody = FunctionalArmorRuntime.Describe(vanity[1]);
            var vanityLegs = FunctionalArmorRuntime.Describe(vanity[2]);
            bool hasVanityArmor = false;
            for (int part = 0; part < 3; part++)
            {
                Item item = vanity[part];
                if (item == null) return;
                var stamp = part switch { 0 => vanityHead, 1 => vanityBody, _ => vanityLegs };
                if (!stamp.Present) continue;
                if (FunctionalArmorRuntime.Excluded(config, item) ||
                    (!options.FullFunctionality && (!stamp.Matches(part) || !player.IsItemSlotUnlockedAndUsable(10 + part))))
                {
                    Notice("vanity-set-candidate-unavailable");
                    return;
                }
                hasVanityArmor = true;
            }

            if (!options.FullFunctionality && !ArmorSetPolicy.ShouldReplay(options, true, false, hasVanityArmor))
            {
                EquipmentDiagnostics.ObserveSets(player, options, 0, 0, string.Empty);
                return;
            }

            Item[] armor = player.armor;
            Item[] ordinary = { armor[0], armor[1], armor[2] };
            int originalHead = player.head;
            int originalBody = player.body;
            int originalLegs = player.legs;
            string originalSetBonus = player.setBonus;
            string vanitySetBonus = string.Empty;
            int? modPasses = null;
            bool completed = false;

            running = true;
            extraPassPlayer = player;
            extraPassModCallbacks = options.ModCallbacks;
            modLoaderPasses = 0;
            try
            {
                armor[0] = vanity[0];
                armor[1] = vanity[1];
                armor[2] = vanity[2];
                armor[10] = ordinary[0];
                armor[11] = ordinary[1];
                armor[12] = ordinary[2];
                player.head = armor[0].headSlot;
                player.body = armor[1].bodySlot;
                player.legs = armor[2].legSlot;

                // Standard isolates description; Full Functionality preserves ATS's
                // exact initial setBonus for native/foreign callbacks. An unchanged
                // reference cannot distinguish an identical write from no write.
                if (!options.FullFunctionality) player.setBonus = string.Empty;
                RunExtraSet(player);
                if (options.ModCallbacks) CatalystArmor.EnsureSet(player);
                vanitySetBonus = options.FullFunctionality && ReferenceEquals(player.setBonus, originalSetBonus)
                    ? null : player.setBonus ?? string.Empty;
                completed = true;
            }
            finally
            {
                modPasses = NativeArmorSetHooks.Ready ? modLoaderPasses : null;

                // Restore exact references and derived appearance indices even
                // if a third-party set callback throws or mutates the arrays.
                player.armor = armor;
                armor[0] = ordinary[0];
                armor[1] = ordinary[1];
                armor[2] = ordinary[2];
                armor[10] = vanity[0];
                armor[11] = vanity[1];
                armor[12] = vanity[2];
                player.head = options.FullFunctionality && completed ? armor[0].headSlot : originalHead;
                player.body = options.FullFunctionality && completed ? armor[1].bodySlot : originalBody;
                player.legs = options.FullFunctionality && completed ? armor[2].legSlot : originalLegs;
                player.setBonus = originalSetBonus;
                ClearExtraPass();
            }

            if (completed)
            {
                EquipmentDiagnostics.ObserveSets(player, options, 1, modPasses, vanitySetBonus);
                if (EquipmentDiagnostics.TryLocalPlayer(out var local) && ReferenceEquals(local, player))
                {
                    tooltipSample = new(player, Main.GameUpdateCount, player.CurrentLoadoutIndex, options,
                        new(vanityHead, vanityBody, vanityLegs, vanitySetBonus, options.ModCallbacks));
                }
                if (!Main.dedServ && ModContent.GetInstance<EVSClientConfig>().DebugMode && Main.GameUpdateCount % 30 == 0 &&
                    EquipmentDiagnostics.TryLocalPlayer(out var debugPlayer) && ReferenceEquals(debugPlayer, player))
                    Notice("dispatch-completed | native-pass=1 mod-loader-passes=" + (modPasses?.ToString() ?? "unobserved"));
            }
        }
        catch (Exception ex)
        {
            if (full)
            {
                if (EquipmentDiagnostics.TryLocalPlayer(out var local) && ReferenceEquals(local, player)) fullFailed = true;
                owner?.Logger.Warn("[EVS][ARMOR-SET][FAILED] mode=full exception=" + ex.GetType().Name);
                throw;
            }
            Suspend("vanity-set-pass", ex);
        }
    }

    private static void RunExtraSet(Player player)
    {
        ref var progress = ref player.GetModPlayer<FunctionalArmorSetPlayer>().SetProgress;
        progress.BeginExtra(player);
        try
        {
            player.UpdateArmorSets(player.whoAmI);
        }
        finally
        {
            // Full mode may run without the optional ItemLoader gate.
            progress.EndExtra(player);
        }
    }

    internal static string ApplyCase(Player player, Item[] pieces) =>
        ApplyTriple(player, pieces[0], pieces[1], pieces[2], false);

    internal static string ApplyTriple(Player player, Item head, Item body, Item legs, bool modSetOnly)
    {
        if (running || player.armor is not { Length: >= 3 } armor) return null;
        var original = (armor[0], armor[1], armor[2]);
        var appearance = (player.head, player.body, player.legs);
        string description = player.setBonus;
        running = extraPassModCallbacks = true;
        extraPassPlayer = player;
        try
        {
            (armor[0], armor[1], armor[2]) = (head, body, legs);
            (player.head, player.body, player.legs) = (head.headSlot, body.bodySlot, legs.legSlot);
            player.setBonus = string.Empty;
            if (modSetOnly) ItemLoader.UpdateArmorSet(player, head, body, legs);
            else RunExtraSet(player);
            CatalystArmor.EnsureSet(player);
            return player.setBonus;
        }
        finally
        {
            player.armor = armor;
            (armor[0], armor[1], armor[2]) = original;
            (player.head, player.body, player.legs) = appearance;
            player.setBonus = description;
            ClearExtraPass();
        }
    }

    private static void ClearExtraPass()
    {
        running = false;
        extraPassPlayer = null;
        extraPassModCallbacks = false;
        modLoaderPasses = 0;
    }

    private static void Notice(string detail)
    {
        if (reported.Count < 64 && reported.Add(detail))
            owner?.Logger.Info("[EVS][ARMOR-SET] " + detail);
    }

    private static void Suspend(string reason, Exception ex)
    {
        if (suspended) return;
        suspended = true;
        owner?.Logger.Warn("[EVS][ARMOR-SET] SUSPENDED | " + reason +
            (ex == null ? string.Empty : " | " + ex.GetType().Name + ": " + ex.Message));
    }

    internal static void ClearWorld()
    {
        ClearExtraPass();
        tooltipSample = default;
        FunctionalArmorSetTooltipGlobalItem.ClearHover();
        suspended = fullFailed = false;
        reported.Clear();
    }

    internal static void Unload()
    {
        ClearWorld();
        ArmorSetFrameworkBridge.Unload();
        owner = null;
    }
}
