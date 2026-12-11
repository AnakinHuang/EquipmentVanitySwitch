using System;

namespace EquipmentVanitySwitch.Common.Vanity;

internal enum VanitySlotKind : byte
{
    Invalid,
    Native,
    Mod,
    FunctionalArmor
}

// Stable logical identity, never a persisted dynamic loader index.
internal readonly record struct VanitySlotKey
{
    internal const int LoadoutCount = 3;
    internal const int NativeRowCount = 10; // Existing vanity-only domain.
    internal const int NativePreferenceRowCount = 13;
    internal const int FirstVanityIndex = 10;
    internal const int SharedLoadout = -1;
    internal const int MaxModNameLength = 512;

    private VanitySlotKey(VanitySlotKind kind, int loadout, int nativeRow, string modSlotFullName)
    {
        Kind = kind;
        Loadout = loadout;
        NativeRow = nativeRow;
        ModSlotFullName = modSlotFullName;
    }

    internal VanitySlotKind Kind { get; }
    internal int Loadout { get; }
    internal int NativeRow { get; }
    internal string ModSlotFullName { get; }

    internal bool IsValid => Kind switch
    {
        VanitySlotKind.Native => ValidLoadout(Loadout) && NativeRow >= 0 && NativeRow < NativeRowCount &&
            ModSlotFullName == null,
        VanitySlotKind.FunctionalArmor => ValidLoadout(Loadout) && NativeRow >= NativeRowCount &&
            NativeRow < NativePreferenceRowCount && ModSlotFullName == null,
        VanitySlotKind.Mod => (Loadout == SharedLoadout || ValidLoadout(Loadout)) &&
            NativeRow == -1 && ValidModName(ModSlotFullName),
        _ => false
    };

    internal bool IsShared => Kind == VanitySlotKind.Mod && Loadout == SharedLoadout;

    // Native ItemSlot contexts, not absolute values. -11 is Mod vanity;
    // 11 is vanilla accessory vanity and 9 is vanilla armor vanity.
    internal bool MatchesInventoryContext(int context) => IsValid && (Kind switch
    {
        VanitySlotKind.Native => context == (NativeRow < 3 ? 9 : 11),
        VanitySlotKind.FunctionalArmor => context == 8,
        VanitySlotKind.Mod => context == -11,
        _ => false
    });

    internal static bool ValidLoadout(int loadout) => loadout >= 0 && loadout < LoadoutCount;

    internal static bool TryNativeRow(int loadout, int row, out VanitySlotKey key)
    {
        key = default;
        if (!ValidLoadout(loadout) || row < 0 || row >= NativeRowCount)
            return false;
        key = new(VanitySlotKind.Native, loadout, row, null);
        return true;
    }

    internal static bool TryFunctionalArmor(int loadout, int part, out VanitySlotKey key)
    {
        key = default;
        if (!ValidLoadout(loadout) || part < 0 || part >= 3)
            return false;
        key = new(VanitySlotKind.FunctionalArmor, loadout, NativeRowCount + part, null);
        return true;
    }

    internal static bool TryPreferenceRow(int loadout, int row, out VanitySlotKey key) =>
        row >= NativeRowCount ? TryFunctionalArmor(loadout, row - NativeRowCount, out key) :
            TryNativeRow(loadout, row, out key);

    internal static bool TryNativeVanityIndex(int loadout, int index, out VanitySlotKey key)
    {
        // Only the actual native vanity range, never functional/dye indices.
        if (index < FirstVanityIndex || index >= FirstVanityIndex + NativeRowCount)
        {
            key = default;
            return false;
        }
        return TryNativeRow(loadout, index - FirstVanityIndex, out key);
    }

    // Raw native vanity array indices are offset by the actual player's total
    // slot count, which includes unloaded slots. Never modulo an unchecked index.
    internal static bool TryModVanityType(int slotCount, int loadedCount, int index, out int type)
    {
        type = -1;
        if (slotCount <= 0 || loadedCount < 0 || loadedCount > slotCount || index < slotCount)
            return false;
        int candidate = index - slotCount;
        if (candidate >= loadedCount)
            return false;
        type = candidate;
        return true;
    }

    internal static bool TryMod(int activeLoadout, bool shared, string fullName, out VanitySlotKey key)
    {
        key = default;
        if (!ValidLoadout(activeLoadout))
            return false;
        return TryStoredMod(shared ? SharedLoadout : activeLoadout, fullName, out key);
    }

    internal static bool TryStoredMod(int storedLoadout, string fullName, out VanitySlotKey key)
    {
        key = default;
        if ((storedLoadout != SharedLoadout && !ValidLoadout(storedLoadout)) || !ValidModName(fullName))
            return false;
        key = new(VanitySlotKind.Mod, storedLoadout, -1, fullName);
        return true;
    }

    private static bool ValidModName(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > MaxModNameLength)
            return false;
        int slash = value.IndexOf('/');
        if (slash <= 0 || slash == value.Length - 1)
            return false;
        foreach (char ch in value)
            if (char.IsControl(ch))
                return false;
        // Exact ordinal full identity. Never trim, localize or guess a name.
        return true;
    }
}
