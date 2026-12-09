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
        ArmorOptions Options, TooltipSnapshot Value);
    private static TooltipSample tooltipSample;

    private static Mod owner;
    private static bool suspended;
    private static readonly HashSet<string> reported = new(StringComparer.Ordinal);

    internal static bool IsSuspended => suspended;

    internal static void Initialize(Mod mod)
    {
        ClearWorld();
        owner = mod;
    }

    // ItemLoader.UpdateArmorSet is called by the native UpdateArmorSets pass.
    // Only suppress it during the extra vanity pass when the EVS Mod-callback
    // switch is off; the ordinary functional pass always remains untouched.
    internal static void AroundLoader(NativeArmorSetHooks.OrigLoader orig,
        Player player, Item head, Item body, Item legs)
    {
        if (running && ReferenceEquals(extraPassPlayer, player))
        {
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

    internal static bool TryGetTooltip(Player player, out TooltipSnapshot snapshot)
    {
        snapshot = default;
        if (player == null || suspended || running || !NativeArmorSetHooks.Ready ||
            Main.dedServ || Main.gameMenu || !FunctionalArmorRuntime.Context(player) ||
            !EquipmentDiagnostics.TryLocalPlayer(out var local) || !ReferenceEquals(local, player))
            return false;

        var sample = tooltipSample;
        if (!ReferenceEquals(sample.Owner, player) || Main.GameUpdateCount < sample.Tick ||
            Main.GameUpdateCount - sample.Tick > 6 || player.CurrentLoadoutIndex != sample.Loadout ||
            player.armor == null || player.armor.Length < 13)
            return false;

        var config = ModContent.GetInstance<EVSServerConfig>();
        if (config == null || config.ExcludedArmor == null ||
            !ArmorSetTooltipPolicy.MatchesSample(sample.Options, config.ArmorOptions,
                FunctionalProviderCoverage.TryReadArmor(out bool foreignOwner), foreignOwner))
            return false;

        for (int part = 0; part < 3; part++)
        {
            var item = player.armor[10 + part];
            var stamp = FunctionalArmorRuntime.Describe(item);
            if (item == null || !ArmorSetTooltipPolicy.CurrentPartAllowed(stamp, part,
                    !stamp.Present || player.IsItemSlotUnlockedAndUsable(10 + part),
                    FunctionalArmorRuntime.Excluded(config, item)))
                return false;
        }

        if (!ArmorSetTooltipPolicy.SameStamp(sample.Value.Head, FunctionalArmorRuntime.Describe(player.armor[10])) ||
            !ArmorSetTooltipPolicy.SameStamp(sample.Value.Body, FunctionalArmorRuntime.Describe(player.armor[11])) ||
            !ArmorSetTooltipPolicy.SameStamp(sample.Value.Legs, FunctionalArmorRuntime.Describe(player.armor[12])))
            return false;

        snapshot = sample.Value;
        return !string.IsNullOrWhiteSpace(snapshot.Description);
    }

    internal static void PostUpdateEquips(Player player)
    {
        if (running) return;
        ClearTooltipSample(player);
        if (suspended || !NativeArmorSetHooks.Ready ||
            !FunctionalArmorRuntime.Context(player))
            return;

        try
        {
            var config = ModContent.GetInstance<EVSServerConfig>();
            if (config == null || config.ExcludedArmor == null) return;
            var options = config.ArmorOptions;
            if (!options.WantsSets) return;

            if (!FunctionalProviderCoverage.TryReadArmor(out bool foreignOwner))
            {
                Notice("provider-coverage-unavailable");
                return;
            }
            if (foreignOwner)
            {
                Notice("external-armor-owner");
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
                if (!stamp.Matches(part) || !player.IsItemSlotUnlockedAndUsable(10 + part) ||
                    FunctionalArmorRuntime.Excluded(config, item))
                {
                    Notice("vanity-set-candidate-unavailable");
                    return;
                }
                hasVanityArmor = true;
            }

            if (!ArmorSetPolicy.ShouldReplay(options, true, false, hasVanityArmor))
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
            int modPasses = 0;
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

                // Isolate the description, not gameplay effects. Never inherit
                // ordinary equipment text when the vanity pass writes no text.
                player.setBonus = string.Empty;
                player.UpdateArmorSets(player.whoAmI);
                vanitySetBonus = player.setBonus ?? string.Empty;
                completed = true;
            }
            finally
            {
                modPasses = modLoaderPasses;

                // Restore exact references and derived appearance indices even
                // if a third-party set callback throws or mutates the arrays.
                player.armor = armor;
                armor[0] = ordinary[0];
                armor[1] = ordinary[1];
                armor[2] = ordinary[2];
                armor[10] = vanity[0];
                armor[11] = vanity[1];
                armor[12] = vanity[2];
                player.head = originalHead;
                player.body = originalBody;
                player.legs = originalLegs;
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
                Notice("dispatch-completed | native-pass=1 mod-loader-passes=" + modPasses);
            }
        }
        catch (Exception ex)
        {
            Suspend("vanity-set-pass", ex);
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
        suspended = false;
        reported.Clear();
    }

    internal static void Unload()
    {
        ClearWorld();
        owner = null;
    }
}
