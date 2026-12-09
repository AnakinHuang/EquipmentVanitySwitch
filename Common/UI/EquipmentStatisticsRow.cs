using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;

namespace EquipmentVanitySwitch.Common.UI;

internal sealed class EquipmentStatisticsRow : UIElement
{
    private readonly UIText name = new("", 1f) { IgnoresMouseInteraction = true };
    private readonly UIText value = new("", 1f) { IgnoresMouseInteraction = true, TextColor = new Color(242, 154, 174) };
    private string label = "", formatted = "", tip = "";
    private float lastWidth = -1;

    internal EquipmentStatisticsRow()
    {
        Width.Set(0, 1);
        Height.Set(54, 0);
        value.Top.Set(27, 0);
        Append(name);
        Append(value);
    }

    internal void SetRow(string[] row)
    {
        if (label == row[2] && formatted == row[3] && tip == row[4]) return;
        label = row[2]; formatted = row[3]; tip = row[4];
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
        if (IsMouseHovering) HudTooltipText.Show("[c/E3C989:" + Plain(label) + "]\n[c/F29AAE:" + Plain(formatted) + "]" + (string.IsNullOrEmpty(tip) ? "" : "\n" + Plain(tip)));
    }
}
