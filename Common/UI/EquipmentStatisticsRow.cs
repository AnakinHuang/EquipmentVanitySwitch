using AnakinsQoL.Internal;
using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;
using EquipmentVanitySwitch.Common.Diagnostics;

namespace EquipmentVanitySwitch.Common.UI;

internal sealed class EquipmentStatisticsRow : UIElement
{
    private readonly UIText name = new("", 1f) { IgnoresMouseInteraction = true };
    private readonly UIText value = new("", 1f) { IgnoresMouseInteraction = true, TextColor = new Color(242, 154, 174) };
    private string id = "", label = "", formatted = "", tip = "", valueColor = "F29AAE";
    private float lastWidth = -1;

    internal EquipmentStatisticsRow()
    {
        Width.Set(0, 1);
        Height.Set(64, 0);
        SetPadding(5);
        Append(AnakinsQoL.Internal.ReadOnlyStatisticsLayout.Band(name, 0, 27));
        Append(AnakinsQoL.Internal.ReadOnlyStatisticsLayout.Band(value, 27, 27));
    }

    internal void SetRow(string[] row)
    {
        string hex = StatisticsRows.Hex(row, "F29AAE");
        if (id == row[0] && label == row[2] && formatted == row[3] && tip == row[4] && valueColor == hex) return;
        id = row[0]; label = row[2]; formatted = row[3]; tip = row[4];
        valueColor = hex;
        int rgb = Convert.ToInt32(valueColor,16);
        value.TextColor = new Color((rgb>>16)&255,(rgb>>8)&255,rgb&255);
        RefreshText();
    }

    private void RefreshText()
    {
        lastWidth = GetInnerDimensions().Width;
        float width = Math.Max(1, lastWidth);
        float Measure(string text) => FontAssets.MouseText.Value.MeasureString(text).X;
        name.SetText(EquipmentStatisticsPolicy.FitText(label, width, Measure));
        value.SetText(EquipmentStatisticsPolicy.FitText(formatted, width, Measure));
    }

    public override void Update(GameTime gameTime)
    {
        base.Update(gameTime);
        if (lastWidth != GetInnerDimensions().Width) RefreshText();
    }

    private static string Plain(string text) => text.Replace('[', '［').Replace(']', '］');

    protected override void DrawSelf(SpriteBatch spriteBatch)
    {
        if (IsMouseHovering) HudTooltipText.Show("[c/E3C989:" + Plain(label) + "]\n[c/" + valueColor + ":" + Plain(formatted) + "]" + (string.IsNullOrEmpty(tip) ? "" : "\n" + Plain(tip)));
    }
}
