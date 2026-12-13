using System;

namespace EquipmentVanitySwitch.Common.Vanity;

// Local screen-space mask. Rasterize the union first so overlapping equipment
// does not produce internal seams. The outermost texel is a sampling guard.
internal sealed class InvisibleOutlineMask
{
    internal const int Size = 256;
    private readonly byte[] inside = new byte[Size * Size];
    internal readonly uint[] Pixels = new uint[Size * Size];
    private int left, top, right, bottom;

    internal InvisibleOutlineMask() => Clear();

    internal void Clear()
    {
        Array.Clear(inside);
        Array.Clear(Pixels);
        left = top = Size;
        right = bottom = 0;
    }

    internal void Add(byte[] alpha, int stride, int x, int y, int width, int height,
        float px, float py, float ox, float oy, float sx, float sy, float rotation, bool flipX, bool flipY)
    {
        if (stride <= 0 || x < 0 || y < 0 || width <= 0 || height <= 0 ||
            x > stride - width || y > alpha.Length / stride - height ||
            sx == 0f || sy == 0f || !float.IsFinite(sx) || !float.IsFinite(sy))
            return;

        (float sin, float cos) = MathF.SinCos(rotation);
        float dx = (width * 0.5f - ox) * sx;
        float dy = (height * 0.5f - oy) * sy;
        float cx = px + cos * dx - sin * dy;
        float cy = py + sin * dx + cos * dy;
        float rx = (MathF.Abs(cos * width * sx) + MathF.Abs(sin * height * sy)) * 0.5f;
        float ry = (MathF.Abs(sin * width * sx) + MathF.Abs(cos * height * sy)) * 0.5f;
        if (!float.IsFinite(cx + cy + rx + ry))
            return;

        int x0 = (int)Math.Clamp(MathF.Floor(cx - rx), 0, Size);
        int x1 = (int)Math.Clamp(MathF.Ceiling(cx + rx), 0, Size);
        int y0 = (int)Math.Clamp(MathF.Floor(cy - ry), 0, Size);
        int y1 = (int)Math.Clamp(MathF.Ceiling(cy + ry), 0, Size);
        if (x0 >= x1 || y0 >= y1)
            return;

        left = Math.Min(left, x0);
        right = Math.Max(right, x1);
        top = Math.Min(top, y0);
        bottom = Math.Max(bottom, y1);
        float ux = cos / sx, uy = sin / sx, vx = -sin / sy, vy = cos / sy;
        for (int row = y0; row < y1; row++)
        {
            float u0 = ox + (row + 0.5f - py) * uy;
            float v0 = oy + (row + 0.5f - py) * vy;
            for (int col = x0; col < x1; col++)
            {
                int index = row * Size + col;
                if (inside[index] != 0)
                    continue;

                float u = u0 + (col + 0.5f - px) * ux;
                float v = v0 + (col + 0.5f - px) * vx;
                if (!(u >= 0 && u < width && v >= 0 && v < height))
                    continue;

                int i = flipX ? width - 1 - (int)u : (int)u;
                int j = flipY ? height - 1 - (int)v : (int)v;
                if (alpha[(y + j) * stride + x + i] != 0)
                    inside[index] = 1;
            }
        }
    }

    internal bool BuildEdge()
    {
        bool any = false;
        int x0 = Math.Max(1, left - 1), x1 = Math.Min(Size - 1, right + 1);
        int y0 = Math.Max(1, top - 1), y1 = Math.Min(Size - 1, bottom + 1);
        for (int row = y0; row < y1; row++)
        {
            for (int i = row * Size + x0; i < row * Size + x1; i++)
            {
                if (inside[i] == 0 &&
                    (inside[i - Size - 1] | inside[i - Size] | inside[i - Size + 1] |
                     inside[i - 1] | inside[i + 1] |
                     inside[i + Size - 1] | inside[i + Size] | inside[i + Size + 1]) != 0)
                {
                    Pixels[i] = uint.MaxValue;
                    any = true;
                }
            }
        }

        return any;
    }
}
