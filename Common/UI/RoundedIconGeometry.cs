using System;

namespace AnakinsQoL.Internal;

// Pure pixel geometry shared byte-for-byte by overlays that draw icons.
internal static class RoundedIconGeometry
{
    internal static int Radius(int width, int height)
    {
        int size = Math.Max(0, Math.Min(width, height));
        return Math.Min(size / 2, (size + 4) / 8);
    }

    // Symmetric pixel-center sampling of a quarter circle. All intervals
    // are half-open; the middle remains a single rectangular band.
    internal static int Cut(int width, int height, int radius, int y)
    {
        int distance = Math.Min(y, height - 1 - y);
        if (radius <= 0 || distance >= radius) return 0;
        double dy = radius - distance - 0.5;
        return Math.Clamp((int)Math.Ceiling(radius -
            Math.Sqrt(radius * (double)radius - dy * dy) - 0.5), 0, width / 2);
    }

    internal static int NextBand(int width, int height, int radius, int start)
    {
        int cut = Cut(width, height, radius, start);
        int end = start + 1;
        while (end < height && Cut(width, height, radius, end) == cut) end++;
        return end;
    }

    // Quantize each shared source edge once. Adjacent strips cannot overlap
    // or leave a seam from independent rounding of their heights.
    internal static int MapEdge(int edge, int logicalExtent, int sourceExtent) =>
        (int)(((long)edge * sourceExtent + logicalExtent / 2) / logicalExtent);

    // InnerCut = -1 means the entire outer interval is border.
    internal static (int OuterCut, int InnerCut) RingRow(int width, int height, int radius, int y)
    {
        int cut = Cut(width, height, radius, y);
        if (width <= 2 || height <= 2 || y == 0 || y == height - 1)
            return (cut, -1);
        int inner = 1 + Cut(width - 2, height - 2, Math.Max(0, radius - 1), y - 1);
        return (cut, inner);
    }
}
