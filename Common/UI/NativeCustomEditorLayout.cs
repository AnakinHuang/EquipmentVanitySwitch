using System;

namespace EquipmentVanitySwitch.Common.UI;

// Series-owned custom rows only; match LMC's two-band metrics, without
// changing stock tML controls or their native RGB slider implementation.
internal static class NativeCustomEditorLayout
{
    internal const int HeaderTop = 14, LabelBandHeight = 22, BandGap = 4;
    internal const int HeaderHeight = HeaderTop + LabelBandHeight + BandGap;
    internal const int BottomInset = 4, TextInset = 2, TextOpticalOffset = 2;
    internal const int InputBandHeight = 26, ChannelHeight = 66;
    internal const float TextScale = 0.76f;

    // Match the series' nominal scale, expanding only if the actual font
    // requires more space (including frame, glyph shadow and optical inset).
    internal static int RequiredNameHeight(float lineHeight, int border) =>
        Math.Max(InputBandHeight, (int)Math.Ceiling(lineHeight * TextScale) +
            2 * (TextInset + border + 1));
}
