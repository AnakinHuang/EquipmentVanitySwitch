using System;
using System.Linq;
using Terraria.UI;

namespace AnakinsQoL.Internal;

// Full read-only statistics layout, shared source (not a shared assembly).
internal static class ReadOnlyStatisticsLayout
{
    internal static string[][] GroupRows(string[][] rows) =>
        rows.GroupBy(row => row[1], StringComparer.Ordinal).SelectMany(group => group).ToArray();

    // UIList supplies the normal 4px gap. An extra 4px before a
    // subsequent header yields 8px between actual section bands.
    internal static UIElement Section(UIElement heading, bool afterGroup)
    {
        if (!afterGroup) return heading;
        var wrapper = new UIElement();
        wrapper.Width.Set(0, 1);
        wrapper.Height.Set(38, 0);
        heading.Top.Set(4, 0);
        wrapper.Append(heading);
        return wrapper;
    }

    internal static UIElement Band(UIElement text, float top, float height)
    {
        var band = new UIElement { IgnoresMouseInteraction = true };
        band.Width.Set(0, 1);
        band.Height.Set(height, 0);
        band.Top.Set(top, 0);
        text.VAlign = .5f;
        band.Append(text);
        return band;
    }
}
