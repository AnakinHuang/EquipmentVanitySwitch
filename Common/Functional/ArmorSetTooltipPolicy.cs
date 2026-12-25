namespace EquipmentVanitySwitch.Common.Functional;

internal static class ArmorSetTooltipPolicy
{
    internal static bool ShouldShowBonus(bool exactHoveredVanityArmor, string description) =>
        exactHoveredVanityArmor && !string.IsNullOrWhiteSpace(description);

    internal static bool MatchesSample(ArmorOptions captured, ArmorOptions current,
        bool providerKnown, bool foreignOwner) =>
        captured.WantsSets && current == captured && providerKnown && !foreignOwner;

    internal static bool SameStamp<T>(ArmorItem<T> captured, ArmorItem<T> current) where T : class =>
        System.Object.ReferenceEquals(captured.Item, current.Item) && captured == current;

    internal static bool CurrentPartAllowed<T>(ArmorItem<T> current, int part,
        bool unlocked, bool excluded) where T : class =>
        part >= 0 && part < 3 && (!current.Present ||
            (current.Matches(part) && unlocked && !excluded));

    internal static bool ExactHover<T>(T capturedPlayer, T currentPlayer, int capturedLoadout,
        int currentLoadout, ulong capturedTick, ulong currentTick, bool exactArray,
        int slot, bool originalReference, bool cloneReference, bool sameMetadata, int firstSlot = 10) where T : class =>
        capturedPlayer != null && System.Object.ReferenceEquals(capturedPlayer, currentPlayer) &&
        capturedLoadout == currentLoadout && capturedTick == currentTick && exactArray &&
        firstSlot is 0 or 10 && slot >= firstSlot && slot < firstSlot + 3 &&
        originalReference && cloneReference && sameMetadata;

    internal static bool ShouldShowSourceMod(bool enabled, string source) =>
        enabled && !string.IsNullOrWhiteSpace(source);
}

// A green row means completed piece dispatch or an observed nonempty set
// description for the current triple, not an inferred per-piece stat delta.
internal enum ArmorSlotTooltipState : byte { Effective, Disabled, NotEffective, Error, ExternalOwner }

internal static class ArmorSlotTooltipPolicy
{
    internal static ArmorSlotTooltipState Resolve(ArmorOptions options, int part,
        bool providerKnown, bool foreignOwner, bool pieceFailed, bool setFailed,
        bool eligible, bool pieceObserved, bool setObserved)
    {
        bool piece = options.Grants != ArmorGrant.None && options.Allows(part);
        bool set = options.WantsSets;
        if (providerKnown && foreignOwner) return ArmorSlotTooltipState.ExternalOwner;
        if (!piece && !set) return ArmorSlotTooltipState.Disabled;
        if ((piece && pieceFailed) || (set && setFailed)) return ArmorSlotTooltipState.Error;
        if (!providerKnown || !eligible) return ArmorSlotTooltipState.NotEffective;
        return (piece && pieceObserved) || (set && setObserved)
            ? ArmorSlotTooltipState.Effective : ArmorSlotTooltipState.NotEffective;
    }

    internal static string Color(ArmorSlotTooltipState state) => state switch
    {
        ArmorSlotTooltipState.Effective => "7DDC9B",
        ArmorSlotTooltipState.Disabled or ArmorSlotTooltipState.ExternalOwner => "AAAAAA",
        ArmorSlotTooltipState.Error => "FF6E6E",
        _ => "F0A66E"
    };

    internal static string Label(ArmorSlotTooltipState state, ArmorOptions options, int part,
        bool piece, bool set, bool excluded, bool unlocked, bool difficulty, bool known)
    {
        if (state == ArmorSlotTooltipState.Effective)
            return piece && set ? "PieceAndSet" : set ? "SetOnly" : "PieceOnly";
        if (state == ArmorSlotTooltipState.Disabled && options.Grants != ArmorGrant.None && !options.Allows(part))
            return "PartOff";
        if (state != ArmorSlotTooltipState.NotEffective) return state.ToString();
        if (excluded) return "Excluded";
        if (!unlocked) return "Locked";
        if (!known) return "Unconfirmed";
        if (options.Grants != ArmorGrant.None && options.Allows(part) && !difficulty) return "Difficulty";
        if (options.WantsSets && (options.Grants == ArmorGrant.None || !options.Allows(part))) return "NoSet";
        return "Unconfirmed";
    }
}

internal sealed class ArmorPieceTooltipSnapshot<TPlayer,TItem> where TPlayer : class where TItem : class
{
    private TPlayer owner;
    private ulong tick;
    private int loadout;
    private ArmorOptions options;
    private ArmorPlanRow<TItem>[] rows;

    internal void Clear() { owner = null; rows = null; }

    // Called only after the whole existing piece dispatcher completes.
    internal void Publish(TPlayer player, ulong now, int currentLoadout,
        ArmorOptions currentOptions, ArmorPlanRow<TItem>[] plan)
    {
        Clear();
        if (player == null || plan == null || plan.Length != 3) return;
        rows = (ArmorPlanRow<TItem>[])plan.Clone();
        owner = player; tick = now; loadout = currentLoadout; options = currentOptions;
    }

    internal bool Completed(TPlayer player, ulong now, int currentLoadout,
        ArmorOptions currentOptions, int part, ArmorItem<TItem> current,
        bool unlocked, bool difficultyAllowed, bool excluded)
    {
        if (owner == null || !System.Object.ReferenceEquals(owner, player) ||
            now < tick || now - tick > 6 || loadout != currentLoadout || options != currentOptions ||
            rows == null || part < 0 || part >= rows.Length) return false;
        var row = rows[part];
        return row.Candidate.Part == part && row.Decision == ArmorDecision.Accepted &&
            row.Grants != ArmorGrant.None && current.Present &&
            ArmorSetTooltipPolicy.SameStamp(row.Candidate.Item, current) &&
            row.Candidate.Unlocked == unlocked && unlocked &&
            row.Candidate.DifficultyAllowed == difficultyAllowed && difficultyAllowed &&
            row.Candidate.Excluded == excluded && !excluded;
    }
}
