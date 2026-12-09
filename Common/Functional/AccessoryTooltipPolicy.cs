using System;
using System.Collections.Generic;
using EquipmentVanitySwitch.Common.Vanity;

namespace EquipmentVanitySwitch.Common.Functional;

internal enum AccessoryTooltipState : byte { Effective, Disabled, NotEffective, Error, ExternalOwner }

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
