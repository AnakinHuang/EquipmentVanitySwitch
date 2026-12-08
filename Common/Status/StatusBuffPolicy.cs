namespace EquipmentVanitySwitch.Common.Status;

internal enum StatusBuffAction { None, Add, Refresh, Remove }

// Native capacity policy: allow the last free slot, never force insertion
// into a full array. An existing status follows native overflow rules.
internal static class StatusBuffPolicy
{
    internal const int Duration = 180;
    internal const int RefreshThreshold = 60;
    internal const ulong RetryTicks = 30;
    internal const ulong PublishTicks = 6;

    internal static StatusBuffAction Decide(bool enabled, bool alive, int ownIndex, int free, int timeLeft, bool retryDue)
    {
        if (ownIndex >= 0)
        {
            if (!enabled || !alive) return StatusBuffAction.Remove;
            return timeLeft <= RefreshThreshold ? StatusBuffAction.Refresh : StatusBuffAction.None;
        }
        return enabled && alive && free >= 1 && retryDue ? StatusBuffAction.Add : StatusBuffAction.None;
    }

    internal static bool Due(bool attempted, ulong last, ulong now, ulong interval) =>
        !attempted || now < last || now - last >= interval;
}
