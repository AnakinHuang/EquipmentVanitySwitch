using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria.GameContent;

namespace AnakinsQoL.Internal;

// Shared rounded 22px checkbox/swatch contract. Two-pixel outline,
// opaque neutral border and clipped alpha checker; no texture allocation.
internal static class ConfigControlFrame
{
    internal const int Size = 22, Border = 2;

    internal static void Draw(SpriteBatch batch, Rectangle bounds, Color border, Color fill, bool checker = false)
    {
        if (bounds.Width <= 2 * Border || bounds.Height <= 2 * Border) return;
        var pixel = TextureAssets.MagicPixel.Value;
        int radius = RoundedIconGeometry.Radius(bounds.Width, bounds.Height);
        Fill(batch, pixel, bounds, radius, border, false);
        bounds.Inflate(-Border, -Border);
        radius = Math.Max(0, radius - Border);
        if (checker) Fill(batch, pixel, bounds, radius, Color.White, true);
        Fill(batch, pixel, bounds, radius,
            checker ? new Color(fill.R, fill.G, fill.B) * (fill.A / 255f) : fill, false);
    }

    private static void Fill(SpriteBatch batch, Texture2D pixel, Rectangle r, int radius, Color color, bool checker)
    {
        for (int y = 0; y < r.Height;)
        {
            int cut = RoundedIconGeometry.Cut(r.Width, r.Height, radius, y);
            int next = checker ? y + 1 : RoundedIconGeometry.NextBand(r.Width, r.Height, radius, y);
            if (checker)
            {
                for (int x = cut; x < r.Width - cut;)
                {
                    int end = Math.Min(r.Width - cut, (x / 5 + 1) * 5);
                    batch.Draw(pixel, new Rectangle(r.X + x, r.Y + y, end - x, 1),
                        (x / 5 + y / 5) % 2 == 0 ? Color.White : Color.Gray);
                    x = end;
                }
            }
            else if (r.Width > 2 * cut)
                batch.Draw(pixel, new Rectangle(r.X + cut, r.Y + y, r.Width - 2 * cut, next - y), color);
            y = next;
        }
    }
}
