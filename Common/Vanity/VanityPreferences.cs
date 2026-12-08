using System;
using System.Collections.Generic;
using System.Linq;

namespace EquipmentVanitySwitch.Common.Vanity;

// Pure hidden-only state. No native inventory mutation, packets or hooks.
internal sealed class VanityPreferences
{
    internal const int SaveSchema = 1;
    internal const int NativeMask = (1 << VanitySlotKey.NativeRowCount) - 1;
    // Defensive persisted-data bound, not a runtime accessory-slot cap.
    internal const int MaxSavedModKeys = 4096;

    private readonly HashSet<VanitySlotKey> hidden = new();

    internal bool IsHidden(VanitySlotKey key) => key.IsValid && hidden.Contains(key);

    internal bool SetHidden(VanitySlotKey key, bool value)
    {
        if (!key.IsValid)
            return false;
        return value ? hidden.Add(key) : hidden.Remove(key);
    }

    internal void Clear() => hidden.Clear();

    internal ushort[] CaptureNativeMasks()
    {
        var masks = new ushort[VanitySlotKey.LoadoutCount];
        foreach (VanitySlotKey key in hidden)
            if (key.Kind == VanitySlotKind.Native)
                masks[key.Loadout] |= (ushort)(1 << key.NativeRow);
        return masks;
    }

    internal VanitySlotKey[] CaptureModKeys() =>
        hidden.Where(key => key.Kind == VanitySlotKind.Mod)
            .OrderBy(key => key.Loadout)
            .ThenBy(key => key.ModSlotFullName, StringComparer.Ordinal)
            .ToArray();

    // Validate the entire save before replacement. Absent Mod providers do
    // not invalidate a stable key; ownership/eligibility is checked later
    // at the actual native slot boundary, not in this persistence model.
    internal bool TryRestore(int schema, IReadOnlyList<ushort> masks, IEnumerable<VanitySlotKey> modKeys)
    {
        if (schema != SaveSchema || masks == null || masks.Count != VanitySlotKey.LoadoutCount || modKeys == null)
            return false;

        var next = new HashSet<VanitySlotKey>();
        for (int loadout = 0; loadout < masks.Count; loadout++)
        {
            int mask = masks[loadout];
            if ((mask & ~NativeMask) != 0)
                return false;
            for (int row = 0; row < VanitySlotKey.NativeRowCount; row++)
                if ((mask & (1 << row)) != 0 && VanitySlotKey.TryNativeRow(loadout, row, out VanitySlotKey key))
                    next.Add(key);
        }

        int count = 0;
        foreach (VanitySlotKey key in modKeys)
        {
            if (++count > MaxSavedModKeys || key.Kind != VanitySlotKind.Mod || !key.IsValid || !next.Add(key))
                return false;
        }

        hidden.Clear();
        hidden.UnionWith(next);
        return true;
    }
}
