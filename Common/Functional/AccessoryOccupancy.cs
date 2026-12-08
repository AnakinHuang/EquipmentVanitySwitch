using System;
using System.Collections.Generic;

namespace EquipmentVanitySwitch.Common.Functional;

// One native equipment-update observation. Multiple phase entries for the
// same real item count once; different physical copies remain distinct.
// Never re-run a foreign callback to discover its effects.
internal sealed class AccessoryOccupancy<T> where T : class
{
    private readonly Dictionary<T, AccessoryItem<T>> entries = new(ReferenceEqualityComparer.Instance);
    private bool invalid;

    internal void Observe(AccessoryItem<T> item)
    {
        if (invalid || !item.Present) return;
        if (entries.TryGetValue(item.Item, out var prior) && prior != item) invalid = true;
        else entries[item.Item] = item;
    }

    internal bool TrySnapshot(Func<T, AccessoryItem<T>> current, out AccessoryItem<T>[] snapshot)
    {
        snapshot = Array.Empty<AccessoryItem<T>>();
        if (invalid || current == null) return false;
        foreach (var item in entries.Values)
            if (current(item.Item) != item) return false;
        snapshot = new AccessoryItem<T>[entries.Count];
        entries.Values.CopyTo(snapshot, 0);
        return true;
    }

    internal void Clear()
    {
        invalid = false;
        entries.Clear();
    }
}
