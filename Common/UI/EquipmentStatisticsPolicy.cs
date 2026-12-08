using System;
using System.Globalization;
using System.Text;

namespace EquipmentVanitySwitch.Common.UI;

internal static class EquipmentStatisticsPolicy
{
    internal const ulong RefreshTicks = 6;
    internal static bool RefreshDue(ulong last, ulong now) => now < last || now - last >= RefreshTicks;
    internal static int Opacity(int opacity) => Math.Clamp(opacity, 10, 100);
    internal static float StoredPosition(float value) => float.IsFinite(value) ? Math.Clamp(value, -1, 10000) : -1;
    internal static bool Fits(float width, float height) => float.IsFinite(width) && float.IsFinite(height) && width >= 380 && height >= 200;
    internal static (float X, float Y, float Width, float Height) Bounds(float width, float height, float x, float y)
    {
        width = float.IsFinite(width) ? Math.Max(1, width) : 1;
        height = float.IsFinite(height) ? Math.Max(1, height) : 1;
        float w = Math.Min(480, width), h = Math.Min(520, height);
        x = StoredPosition(x); y = StoredPosition(y);
        return (Math.Clamp(x < 0 ? width - w - 30 : x, 0, width - w),
            Math.Clamp(y < 0 ? 100 : y, 0, height - h), w, h);
    }

    // Preserve a readable prefix and whole text elements; full text is in the tooltip.
    internal static string FitText(string text, float width, Func<string, float> measure)
    {
        if (string.IsNullOrEmpty(text) || width <= 0) return "";
        if (measure(text) <= width) return text;
        const string suffix = "...";
        if (measure(suffix) > width) return "";
        var result = new StringBuilder();
        var elements = StringInfo.GetTextElementEnumerator(text);
        while (elements.MoveNext())
        {
            string element = elements.GetTextElement();
            if (measure(result.ToString() + element + suffix) > width) break;
            result.Append(element);
        }
        return result.ToString() + suffix;
    }

    internal static bool Recent(bool valid, ulong tick, ulong now) =>
        valid && now >= tick && now - tick <= 2UL;

    internal static string HudState(bool enabled, bool visible, bool suspended) =>
        !enabled ? "Disabled" : visible ? "Visible" : suspended ? "Suspended" : "Hidden";

    internal static bool NeedsRowsRefresh(bool cached, ulong last, ulong now, bool sameCulture,
        bool cachedFresh, bool currentFresh) =>
        !cached || RefreshDue(last, now) || !sameCulture || cachedFresh != currentFresh;
}
