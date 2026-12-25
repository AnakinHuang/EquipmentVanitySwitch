using System;
using System.Collections.Generic;
using EquipmentVanitySwitch.Common.Vanity;

namespace EquipmentVanitySwitch.Common.Functional;

internal enum AccessoryTooltipState : byte { Effective, Disabled, NotEffective, Error, ExternalOwner }

internal readonly record struct AccessoryBadge(AccessoryTooltipState State, string Label, int? Limit = null)
{
    internal AccessoryBadge(AccessoryTooltipState state) : this(state, state.ToString()) { }
}

internal static class AccessoryTooltipPolicy
{
    internal static AccessoryTooltipState Resolve(AccessoryOptions options, VanitySlotKind kind,
        bool wing, bool shoes, bool runtimeFailed, AccessoryDecision? decision, AccessoryGrant grants)
    {
        if (options.Grants == AccessoryGrant.None || (kind == VanitySlotKind.Mod && !options.ModSlots))
            return AccessoryTooltipState.Disabled;
        if (decision == AccessoryDecision.ExternalOwner) return AccessoryTooltipState.ExternalOwner;
        if ((wing && !options.AllowWings) || (shoes && !options.AllowShoes))
            return AccessoryTooltipState.Disabled;
        if (runtimeFailed || !options.LimitsValid) return AccessoryTooltipState.Error;
        return decision switch
        {
            AccessoryDecision.Accepted when grants != AccessoryGrant.None => AccessoryTooltipState.Effective,
            AccessoryDecision.Disabled or AccessoryDecision.CategoryDisabled => AccessoryTooltipState.Disabled,
            _ => AccessoryTooltipState.NotEffective
        };
    }

    // Use a completed plan to explain what EVS ran. A successful call to
    // GrantPrefixBenefits with prefix 0 does not give the item a modifier.
    internal static AccessoryBadge Describe(AccessoryOptions options, VanitySlotKey key, bool wing, bool shoes,
        bool runtimeFailed, AccessoryDecision? decision, AccessoryGrant grants, int prefix, bool modded,
        bool difficultyAllowed, bool excluded)
    {
        var state = Resolve(options, key.Kind, wing, shoes, runtimeFailed, decision, grants);
        if (options.Grants == AccessoryGrant.None || state == AccessoryTooltipState.ExternalOwner)
            return new(state);
        bool native = key.Kind == VanitySlotKind.Native;
        if (!native && !options.ModSlots) return new(state, "ModSlotsOff");
        if (state == AccessoryTooltipState.Error) return new(state);
        if (wing && !options.AllowWings) return new(state, "WingsOff");
        if (shoes && !options.AllowShoes) return new(state, "ShoesOff");

        // Full mode visits the first N physical native slots. Standard
        // mode counts accepted rows, so never infer its limit from position.
        int limit = native ? options.NativeLimit : options.ModLimit;
        bool finite = native ? !options.UnlimitedNative : !options.UnlimitedMod;
        if (finite && (decision == AccessoryDecision.LimitReached ||
            (decision == null && (limit == 0 || (native && options.FullFunctionality && key.NativeRow - 3 >= limit)))))
            return new(AccessoryTooltipState.NotEffective,
                !native ? "ModLimit" : options.FullFunctionality && limit > 0 ? "FirstSlotsLimit" : "NativeLimit", limit);
        if (excluded || decision == AccessoryDecision.Excluded)
            return new(AccessoryTooltipState.NotEffective, "Excluded");
        if (decision == AccessoryDecision.UnsupportedSlot) return new(state, "Unsupported");
        if (decision == AccessoryDecision.Locked) return new(state, "Locked");
        if (decision == AccessoryDecision.WingStackingDisabled) return new(state, "WingPriority");
        if (!decision.HasValue) return new(state, "Unconfirmed");
        if (decision == AccessoryDecision.NoApplicableGrant && native && !difficultyAllowed)
            return new(state, "Difficulty");
        if (state != AccessoryTooltipState.Effective) return new(state);

        bool effects = (grants & (AccessoryGrant.Effects | AccessoryGrant.Functional)) != 0;
        bool hasPrefix = (grants & AccessoryGrant.Prefix) != 0 && prefix > 0;
        if (!effects)
            return hasPrefix ? new(state, "PrefixOnly") : new(AccessoryTooltipState.NotEffective, "NoPrefix");
        if (modded && (grants & AccessoryGrant.ModEquipmentCallbacks) == 0)
            return hasPrefix ? new(state, "PrefixModOff") : new(AccessoryTooltipState.Disabled, "ModEffectsOff");
        if (native && !difficultyAllowed) return new(state, "FunctionalOnly");
        return new(state, hasPrefix ? "EffectsAndPrefix" : "EffectsOnly");
    }

    internal static string Color(AccessoryTooltipState state) => state switch
    {
        AccessoryTooltipState.Effective => "7DDC9B",
        AccessoryTooltipState.Disabled or AccessoryTooltipState.ExternalOwner => "AAAAAA",
        AccessoryTooltipState.Error => "FF6E6E",
        _ => "F0A66E"
    };
}

// Presentation-only bounded local snapshot. A complete dispatch is the evidence;
// never infer success from configuration or rerun native/foreign callbacks on hover.
internal sealed class AccessoryTooltipSnapshot<TPlayer, TItem> where TPlayer : class where TItem : class
{
    private readonly Dictionary<VanitySlotKey, (AccessoryPlanRow<TItem> Row, int Prefix)> rows = new();
    private TPlayer owner;
    private ulong tick;
    private int loadout;
    private AccessoryOptions options;

    internal void Clear()
    {
        owner = null;
        rows.Clear();
    }

    internal void Publish(TPlayer player, ulong currentTick, int currentLoadout, AccessoryOptions currentOptions,
        IReadOnlyList<AccessoryPlanRow<TItem>> plan, Func<TItem,int> prefix)
    {
        Clear();
        foreach (var row in plan)
            if (row.Candidate.Item.Present && row.Candidate.Key.IsValid)
                rows.TryAdd(row.Candidate.Key, (row, prefix(row.Candidate.Item.Item)));
        owner = player;
        tick = currentTick;
        loadout = currentLoadout;
        options = currentOptions;
    }

    internal bool TryRead(TPlayer player, ulong currentTick, int currentLoadout, AccessoryOptions currentOptions,
        VanitySlotKey key, AccessoryItem<TItem> item, int prefix, bool excluded,
        out AccessoryPlanRow<TItem> row)
    {
        row = default;
        if (owner == null || !ReferenceEquals(owner, player) || currentTick < tick || currentTick - tick > 6 ||
            loadout != currentLoadout || options != currentOptions || !rows.TryGetValue(key, out var entry) ||
            !ReferenceEquals(entry.Row.Candidate.Item.Item, item.Item) || entry.Row.Candidate.Item != item ||
            entry.Prefix != prefix || entry.Row.Candidate.Excluded != excluded)
            return false;
        row = entry.Row;
        return true;
    }
}
