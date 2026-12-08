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
    internal ReadOnlySection(string text)
    {
        Width.Set(0, 1);
        Height.Set(34, 0);
        IgnoresMouseInteraction = true;
        var heading = new UIText(text, 1f) { TextColor = new Color(227, 201, 137), IgnoresMouseInteraction = true };
        heading.Left.Set(8, 0);
        heading.Top.Set(4, 0);
        heading.Width.Set(-16, 1);
        heading.Height.Set(28, 0);
        Append(heading);
    }

    protected override void DrawSelf(SpriteBatch batch)
    {
        var bounds = GetDimensions().ToRectangle();
        if (bounds.Width < 8 || bounds.Height < 4) return;
        var pixel = TextureAssets.MagicPixel.Value;
        batch.Draw(pixel, bounds, new Color(23, 34, 56) * .85f);
        batch.Draw(pixel, new Rectangle(bounds.X, bounds.Y, 2, bounds.Height), new Color(227, 201, 137));
        batch.Draw(pixel, new Rectangle(bounds.X, bounds.Bottom - 1, bounds.Width, 1), new Color(227, 201, 137) * .8f);
    }
}
