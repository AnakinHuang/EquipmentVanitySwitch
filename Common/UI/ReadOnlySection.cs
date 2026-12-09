using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.GameContent.UI.Elements;
using Terraria.UI;

namespace EquipmentVanitySwitch.Common.UI;

// Passive read-only section band; independent of editable config geometry.
internal sealed class ReadOnlySection : UIElement
{
    private readonly string caption;
    private readonly UIText heading;
    private float lastWidth = -1;

    internal ReadOnlySection(string text)
    {
        Width.Set(0, 1);
        Height.Set(34, 0);
        caption = text.Replace('[', '［').Replace(']', '］');
        heading = new UIText("", 1f) { TextColor = new Color(227, 201, 137), IgnoresMouseInteraction = true };
        var band = AnakinsQoL.Internal.ReadOnlyStatisticsLayout.Band(heading, 4, 26);
        band.Left.Set(8, 0);
        band.Width.Set(-16, 1);
        Append(band);
    }

    public override void Update(GameTime gameTime)
    {
        base.Update(gameTime);
        float width = System.Math.Max(1, GetInnerDimensions().Width - 16);
        if (width == lastWidth) return;
        lastWidth = width;
        heading.SetText(EquipmentStatisticsPolicy.FitText(caption, width, text => FontAssets.MouseText.Value.MeasureString(text).X));
    }

    protected override void DrawSelf(SpriteBatch batch)
    {
        var bounds = GetDimensions().ToRectangle();
        if (bounds.Width < 8 || bounds.Height < 4) return;
        var pixel = TextureAssets.MagicPixel.Value;
        batch.Draw(pixel, bounds, new Color(23, 34, 56) * .85f);
        batch.Draw(pixel, new Rectangle(bounds.X, bounds.Y, 2, bounds.Height), new Color(227, 201, 137));
        batch.Draw(pixel, new Rectangle(bounds.X, bounds.Bottom - 1, bounds.Width, 1), new Color(227, 201, 137) * .8f);
        if (IsMouseHovering && caption.Length > 0) HudTooltipText.Show(caption);
    }
}
