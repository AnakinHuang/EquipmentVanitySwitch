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
        int slot, bool originalReference, bool cloneReference, bool sameMetadata) where T : class =>
        capturedPlayer != null && System.Object.ReferenceEquals(capturedPlayer, currentPlayer) &&
        capturedLoadout == currentLoadout && capturedTick == currentTick && exactArray &&
        slot >= 10 && slot <= 12 && originalReference && cloneReference && sameMetadata;

    internal static bool ShouldShowSourceMod(bool enabled, string source) =>
        enabled && !string.IsNullOrWhiteSpace(source);
}
