using System.Collections.Generic;

namespace EquipmentVanitySwitch.Common.Vanity;

// Alpha masks are borrowed from equipment textures. Keep recent layers warm
// across animation frames, but allow a long session to change outfits.
internal sealed class InvisibleOutlineCache<TKey>(int maxSources, int maxPixels)
{
    private sealed class Entry(byte[] alpha, ulong tick)
    {
        internal readonly byte[] Alpha = alpha;
        internal ulong LastUsed = tick;
    }

    private readonly Dictionary<TKey, Entry> entries = new();
    private int pixels;
    private ulong nextSweep;

    internal bool TryGet(TKey key, ulong tick, out byte[] alpha)
    {
        if (entries.TryGetValue(key, out var entry))
        {
            entry.LastUsed = tick;
            alpha = entry.Alpha;
            return true;
        }

        alpha = null;
        return false;
    }

    private bool Fits(int count) => entries.Count < maxSources && count <= maxPixels - pixels;

    internal bool MakeRoom(int count, ulong tick)
    {
        if (count <= 0 || count > maxPixels)
            return false;
        if (Fits(count))
            return true;
        if (tick < nextSweep)
            return false;

        // Under pressure only, at most once per 30 ticks. Dictionary.Remove
        // during enumeration is supported on the target .NET runtime.
        nextSweep = tick + 30;
        foreach (var (key, entry) in entries)
        {
            if (tick - entry.LastUsed < 60)
                continue;

            pixels -= entry.Alpha?.Length ?? 0;
            entries.Remove(key);
        }
        return Fits(count);
    }

    internal void Add(TKey key, byte[] alpha, ulong tick)
    {
        int count = alpha?.Length ?? 0;
        if (!Fits(count))
            return;
        entries.Add(key, new Entry(alpha, tick));
        pixels += count;
    }
}
