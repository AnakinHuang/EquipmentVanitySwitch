using System;
using System.Collections.Generic;
using System.Linq;

namespace EquipmentVanitySwitch.Common.Vanity;

// Pure hidden-only state. No native inventory mutation, packets or hooks.
internal sealed class VanityPreferences
{
    internal const int SaveSchema = 2;
    internal const int LegacySaveSchema = 1;
    internal const int LegacyNativeMask = (1 << VanitySlotKey.NativeRowCount) - 1;
    internal const int NativeMask = (1 << VanitySlotKey.NativePreferenceRowCount) - 1;
    internal static bool SupportsSchema(int schema) => schema is LegacySaveSchema or SaveSchema;
    private static int MaskForSchema(int schema) => schema == LegacySaveSchema ? LegacyNativeMask : NativeMask;
    // Defensive persisted-data bound, not a runtime accessory-slot cap.
    internal const int MaxSavedModKeys = 4096;

    private readonly HashSet<VanitySlotKey> hidden = new();
    private int hiddenModCount;

    internal bool HasHidden => hidden.Count != 0;

    internal bool IsHidden(VanitySlotKey key) => key.IsValid && hidden.Contains(key);

    internal bool SetHidden(VanitySlotKey key, bool value)
    {
        if (!key.IsValid)
            return false;
        if (!value)
        {
            if (!hidden.Remove(key))
                return false;
            if (key.Kind == VanitySlotKind.Mod)
                hiddenModCount--;
            return true;
        }

        // Never create a snapshot that our own reader must reject. This
        // bounds stored hidden preferences, not the player's usable slots.
        if (key.Kind == VanitySlotKind.Mod && hiddenModCount >= MaxSavedModKeys)
            return false;
        if (!hidden.Add(key))
            return false;
        if (key.Kind == VanitySlotKind.Mod)
            hiddenModCount++;
        return true;
    }

    internal void Clear()
    {
        hidden.Clear();
        hiddenModCount = 0;
    }

    internal VanityPreferences Copy()
    {
        var copy = new VanityPreferences();
        copy.hidden.UnionWith(hidden);
        copy.hiddenModCount = hiddenModCount;
        return copy;
    }

    // NBT supports int[] directly. Check full-width signed values before
    // narrowing them; a malformed high bit must never become a valid mask.
    internal bool TryRestoreSaved(int schema, IReadOnlyList<int> masks, IEnumerable<VanitySlotKey> modKeys)
    {
        if (!SupportsSchema(schema) || masks == null || masks.Count != VanitySlotKey.LoadoutCount)
            return false;
        var validated = new ushort[VanitySlotKey.LoadoutCount];
        for (int i = 0; i < masks.Count; i++)
        {
            if (masks[i] < 0 || masks[i] > MaskForSchema(schema))
                return false;
            validated[i] = (ushort)masks[i];
        }
        return TryRestore(schema, validated, modKeys);
    }

    internal ushort[] CaptureNativeMasks()
    {
        var masks = new ushort[VanitySlotKey.LoadoutCount];
        foreach (VanitySlotKey key in hidden)
            if (key.Kind is VanitySlotKind.Native or VanitySlotKind.FunctionalArmor)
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
        if (!SupportsSchema(schema) || masks == null || masks.Count != VanitySlotKey.LoadoutCount || modKeys == null)
            return false;

        var next = new HashSet<VanitySlotKey>();
        for (int loadout = 0; loadout < masks.Count; loadout++)
        {
            int mask = masks[loadout];
            if ((mask & ~MaskForSchema(schema)) != 0)
                return false;
            for (int row = 0; row < VanitySlotKey.NativePreferenceRowCount; row++)
                if ((mask & (1 << row)) != 0 && VanitySlotKey.TryPreferenceRow(loadout, row, out VanitySlotKey key))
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
        hiddenModCount = count;
        return true;
    }
}
