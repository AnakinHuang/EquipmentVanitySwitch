using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ModLoader;
using Terraria.ModLoader.Default;
using EquipmentVanitySwitch.Common.Diagnostics;
using EquipmentVanitySwitch.Common.Vanity;

namespace EquipmentVanitySwitch.Common.Functional;

// Behavioral reference: Antisocial 1.7 (JavidPack, c5966d9).
// Only EVS's explicit feature choices restrict this direct native route.
// Observational identity and visibility hook readiness are not admission gates.
internal static class FullFunctionalityRuntime
{
    private const ArmorGrant WholeArmor = ArmorGrant.BaseStats | ArmorGrant.Special | ArmorGrant.ModCallbacks;
    private static Mod owner;
    private static string lastAudit;
    private static ulong lastAuditTick;
    private static bool audited;
    [ThreadStatic] private static bool running;
    internal static bool AccessoryFailed { get; private set; }
    internal static bool ArmorFailed { get; private set; }

    internal static bool AccessoryReady(AccessoryOptions options) =>
        !options.Effects || options.ModCallbacks || NativeAccessoryGrantHooks.Ready;
    internal static bool ArmorReady(ArmorOptions options) =>
        options.Grants == ArmorGrant.None || options.Grants == WholeArmor || NativeArmorPieceHooks.Ready;

    internal static void Initialize(Mod mod) { ClearWorld(); owner = mod; }
    internal static void ClearWorld() { running = false; AccessoryFailed = ArmorFailed = false; lastAudit = null; lastAuditTick = 0; audited = false; }
    internal static void Unload() { ClearWorld(); owner = null; }

    internal static void UpdateEquips(Player p, EVSServerConfig config)
    {
        if (running || p == null || p.armor == null || p.armor.Length < 20) return;
        running = true;
        try
        {
            EquipmentDiagnostics.BeginArmor(p);
            EquipmentDiagnostics.BeginAccessories(p);
            FunctionalArmorRuntime.ClearTooltip(p);
            FunctionalAccessoryRuntime.ClearTooltip(p);
            if (!config.EnableFunctionalVanity) return;
            // One native lifecycle; no per-tick grant budget or baseline completeness veto.
            bool wingBefore = p.wingsLogic > 0;
            bool local = EquipmentDiagnostics.TryLocalPlayer(out var me) && ReferenceEquals(me,p);
            if (local) AccessoryFailed = ArmorFailed = false;
            // Report actual errors, then leave native exception handling to tML.
            // Do not create a new per-world restriction or retry another phase.
            try { Armor(p, config); }
            catch (Exception ex)
            {
                if (local) ArmorFailed = true;
                owner?.Logger.Warn("[EVS][ARMOR][FAILED] mode=full exception=" + ex.GetType().Name);
                throw;
            }
            try { Accessories(p, config, wingBefore); }
            catch (Exception ex)
            {
                if (local) AccessoryFailed = true;
                owner?.Logger.Warn("[EVS][ACCESSORY][FAILED] mode=full exception=" + ex.GetType().Name);
                throw;
            }
        }
        finally { running = false; }
    }

    private static void Armor(Player p, EVSServerConfig config)
    {
        var options = config.ArmorOptions;
        if (options.Grants == ArmorGrant.None || config.ExcludedArmor == null ||
            !FunctionalProviderCoverage.TryReadArmor(out bool foreign)) return;
        if (foreign)
        {
            EquipmentDiagnostics.ObserveArmor(p,options,Array.Empty<ArmorPlanRow<Item>>(),0,true);
            return;
        }
        bool direct = options.Grants == WholeArmor;
        if (!direct && (!NativeArmorPieceHooks.Ready || !NativeAccessoryGrantHooks.CheckCurrentHooks())) return;
        bool local = EquipmentDiagnostics.TryLocalPlayer(out var me) && ReferenceEquals(me,p);
        var rows = local ? new ArmorPlanRow<Item>[3] : null;
        int pieces = 0;
        for (int part = 0; part < 3; part++)
        {
            int index = 10 + part;
            Item item = p.armor[index];
            bool present = item != null && !item.IsAir;
            bool unlocked = present && p.IsItemSlotUnlockedAndUsable(index);
            bool difficulty = present && NativeAccessoryEligibility.DifficultyAllowed(item);
            bool excluded = FunctionalArmorRuntime.Excluded(config,item);
            var stamp = FunctionalArmorRuntime.Describe(item);
            var candidate = new ArmorCandidate<Item>(part, stamp, unlocked, difficulty, excluded);
            var decision = !options.Allows(part) ? ArmorDecision.Disabled :
                !present ? ArmorDecision.Empty :
                !unlocked ? ArmorDecision.Locked : !difficulty ? ArmorDecision.Difficulty :
                excluded ? ArmorDecision.Excluded : ArmorDecision.Accepted;
            ArmorGrant grants = decision == ArmorDecision.Accepted ? options.Grants : ArmorGrant.None;
            if (grants != ArmorGrant.None)
            {
                if (config.EnableAccessoryPrefixes && item.accessory) p.GrantPrefixBenefits(item);
                else if (!item.accessory && (grants & ArmorGrant.BaseStats) != 0) ArmorSlots.Grant(p, item);
                if (direct) p.GrantArmorBenefits(item);
                else ArmorPieceExecution<Player,Item>.InvokeSelective(p,item,grants,() => p.GrantArmorBenefits(item));
                if ((grants & ArmorGrant.BaseStats) != 0) p.statDefense += CatalystArmor.Defense(item);
                pieces++;
            }
            if (local) rows[part] = new(candidate, decision, grants);
        }
        if (local)
        {
            EquipmentDiagnostics.ObserveArmor(p, options, rows, pieces);
            FunctionalArmorRuntime.PublishFull(p, options, rows);
        }
    }

    private static void ReportAudit(AccessoryPlanRow<Item>[] plan,int phases)
    {
        if (!ModContent.GetInstance<EVSClientConfig>().DebugMode) { audited = false; lastAudit = null; return; }
        ulong now = Main.GameUpdateCount;
        if (audited && now >= lastAuditTick && now - lastAuditTick < 30) return;
        audited = true; lastAuditTick = now;
        var rows = new System.Text.StringBuilder();
        foreach (var row in plan)
            if (row.Candidate.Key.Kind == VanitySlotKind.Native && row.Candidate.Item.Present)
                rows.Append(FormattableString.Invariant($"slot={row.Candidate.Key.NativeRow},type={row.Candidate.Item.Type},prefix={row.Candidate.Item.Item.prefix},grants={row.Grants};"));
        string detail = "mode=full phases=" + phases.ToString(System.Globalization.CultureInfo.InvariantCulture) + " nativePrefixAudit=" + rows;
        if (detail == lastAudit) return;
        lastAudit = detail;
        owner?.Logger.Info("[EVS][ACCESSORY][AUDIT] " + detail);
    }

    private static void Accessories(Player p, EVSServerConfig config, bool wingBefore)
    {
        var options = config.Options;
        if (options.Grants == AccessoryGrant.None || !options.LimitsValid ||
            !options.HasAvailableDomain || config.ExcludedAccessories == null ||
            !FunctionalProviderCoverage.TryRead(out var coverage)) return;
        bool effects = options.Effects && (options.ModCallbacks ||
            (NativeAccessoryGrantHooks.Ready && NativeAccessoryGrantHooks.CheckCurrentHooks()));
        bool local = EquipmentDiagnostics.TryLocalPlayer(out var me) && ReferenceEquals(me,p);
        var rows = local ? new List<AccessoryPlanRow<Item>>() : null;
        var nativeRows = new AccessoryPlanRow<Item>[7];
        int phases = 0, acceptedMod = 0;
        int end = options.UnlimitedNative ? 20 : 13 + options.NativeLimit;
        bool Allowed(Item item, out AccessoryItem<Item> stamp, out AccessoryDecision decision)
        {
            stamp = NativeAccessoryEligibility.Describe(item);
            decision = item == null ? AccessoryDecision.Empty :
                FunctionalAccessoryRuntime.Excluded(config,item) ? AccessoryDecision.Excluded :
                (stamp.IsWing && !options.AllowWings) || (stamp.Shoes && !options.AllowShoes) ? AccessoryDecision.CategoryDisabled :
                stamp.IsWing && wingBefore && !options.AllowMultipleWings ? AccessoryDecision.WingStackingDisabled :
                AccessoryDecision.Accepted;
            return decision == AccessoryDecision.Accepted;
        }
        void Equip(Item item)
        {
            if (options.ModCallbacks) p.GrantArmorBenefits(item);
            else AccessoryExecution<Player,Item>.InvokeSelective(p,item,AccessoryPhase.Equip,
                AccessoryGrant.Effects,() => p.GrantArmorBenefits(item));
        }
        void Functional(Item item, bool hide)
        {
            if (options.ModCallbacks) p.ApplyEquipFunctional(item,hide);
            else AccessoryExecution<Player,Item>.InvokeSelective(p,item,AccessoryPhase.Functional,
                AccessoryGrant.Functional,() => p.ApplyEquipFunctional(item,hide));
        }
        AccessoryGrant Bits(AccessoryGrant bits) =>
            bits != AccessoryGrant.None && options.ModCallbacks && (bits & (AccessoryGrant.Effects | AccessoryGrant.Functional)) != 0
                ? bits | AccessoryGrant.ModEquipmentCallbacks : bits;

        // ATS native first pass: prefix and equip per physical row.
        for (int index = 13; index < end; index++)
        {
            Item item = p.armor[index];
            VanitySlotKey.TryNativeVanityIndex(p.CurrentLoadoutIndex,index,out var key);
            bool allowed = Allowed(item,out var stamp,out var decision);
            bool unlocked = item != null && !item.IsAir && p.IsItemSlotUnlockedAndUsable(index);
            bool difficulty = NativeAccessoryEligibility.DifficultyAllowed(item);
            var candidate = new AccessoryCandidate<Item>(key,index-10,stamp,true,item != null && item.accessory,
                unlocked,difficulty,decision == AccessoryDecision.Excluded);
            AccessoryGrant grants = AccessoryGrant.None;
            if (coverage.Claims(key)) decision = AccessoryDecision.ExternalOwner;
            else if (allowed && unlocked && difficulty)
            {
                if (options.Prefixes && item.accessory) { p.GrantPrefixBenefits(item); grants |= AccessoryGrant.Prefix; phases++; }
                if (effects) { Equip(item); grants |= AccessoryGrant.Effects; phases++; }
            }
            else if (allowed) decision = stamp.Present ? (unlocked ? AccessoryDecision.NoApplicableGrant : AccessoryDecision.Locked) : AccessoryDecision.Empty;
            nativeRows[index-13] = new(candidate,decision,Bits(grants));
        }
        // ATS native second pass: native unlock condition, including empty slots.
        for (int index = 13; index < end; index++)
        {
            Item item = p.armor[index];
            var prior = nativeRows[index-13];
            if (!coverage.Claims(prior.Candidate.Key) && effects && p.IsItemSlotUnlockedAndUsable(index) &&
                Allowed(item,out var stamp,out var decision))
            {
                Functional(item,p.hideVisibleAccessory[index-10]);
                if (stamp.Present)
                {
                    phases++;
                    var candidate = prior.Candidate with { Item = stamp, Unlocked = true, Accessory = item.accessory,
                        DifficultyAllowed = NativeAccessoryEligibility.DifficultyAllowed(item), Excluded = false };
                    // Never attribute an earlier call on a replaced item to its successor.
                    var grants = prior.Candidate.Item == stamp ? prior.Grants : AccessoryGrant.None;
                    nativeRows[index-13] = new(candidate,AccessoryDecision.Accepted,Bits(grants | AccessoryGrant.Functional));
                }
            }
        }
        if (local)
            for (int i = 0; i < end-13; i++)
            {
                var row = nativeRows[i];
                if (row.Grants == AccessoryGrant.None && row.Decision == AccessoryDecision.Accepted)
                    row = row with { Decision = AccessoryDecision.NoApplicableGrant };
                else if (row.Grants != AccessoryGrant.None) row = row with { Decision = AccessoryDecision.Accepted };
                rows.Add(row);
            }
        // ATS Mod pass: all phases per native enabled slot. No custom override or shared conflict veto.
        if (options.ModSlots && (options.UnlimitedMod || options.ModLimit > 0))
        {
            var loader = LoaderManager.Get<AccessorySlotLoader>();
            var slots = p.GetModPlayer<ModAccessorySlotPlayer>();
            for (int i = 0; i < slots.SlotCount; i++)
            {
                if (!loader.ModdedIsItemSlotUnlockedAndUsable(i,p)) continue;
                var slot = loader.Get(i,p);
                Item item = slot.VanityItem;
                bool allowed = Allowed(item,out var stamp,out var decision);
                AccessoryGrant grants = AccessoryGrant.None;
                if (coverage.Loaded && coverage.Verified && coverage.ModSlots) decision = AccessoryDecision.ExternalOwner;
                else if (!options.UnlimitedMod && acceptedMod >= options.ModLimit) decision = AccessoryDecision.LimitReached;
                else if (allowed)
                {
                    if (options.Prefixes && item.accessory) { p.GrantPrefixBenefits(item); grants |= AccessoryGrant.Prefix; if (stamp.Present) phases++; }
                    if (effects)
                    {
                        Equip(item); Functional(item,slot.HideVisuals);
                        grants |= AccessoryGrant.Effects | AccessoryGrant.Functional;
                        if (stamp.Present) phases += 2;
                    }
                    if (stamp.Present && grants != AccessoryGrant.None) acceptedMod++;
                }
                if (local && stamp.Present)
                {
                    // Observe identity only after native calls; a missing registry
                    // or replaced item cannot alter gameplay or invent a tooltip.
                    VanitySlotKey key = default;
                    try
                    {
                        if (NativeVanitySlotIdentity.TryModVanity(p,i+slots.SlotCount,out var resolved,out var observedKey) &&
                            ReferenceEquals(resolved.VanityItem,item)) key = observedKey;
                    }
                    catch (Exception) { key = default; }
                    var candidate = new AccessoryCandidate<Item>(key,i,stamp,true,item.accessory,true,true,
                        decision == AccessoryDecision.Excluded);
                    rows.Add(new(candidate,grants != AccessoryGrant.None ? AccessoryDecision.Accepted :
                        decision == AccessoryDecision.Accepted ? AccessoryDecision.NoApplicableGrant : decision,Bits(grants)));
                }
            }
        }
        if (local)
        {
            var plan = rows.ToArray();
            EquipmentDiagnostics.ObserveAccessories(p,options,plan,null,phases,coverage);
            FunctionalAccessoryRuntime.PublishFull(p,options,plan);
            try { ReportAudit(plan,phases); } catch (Exception) { audited = false; }
        }
    }
}
