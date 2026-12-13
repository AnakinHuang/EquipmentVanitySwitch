using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.GameContent.UI.Elements;
using Terraria.Localization;
using Terraria.ModLoader.Config.UI;
using Terraria.UI;
using Terraria.UI.Chat;

namespace EquipmentVanitySwitch.Common.UI;

// Native pending-config batch actions. No second persisted master, no
// serialization side effects and no direct active-instance edits.
public sealed class VisibilityBatchElement : ConfigElement<VisibilityControlState>
{
    private const string Key = "Mods.EquipmentVanitySwitch.Configs.VisibilityControlState.";
    public override void OnBind()
    {
        base.OnBind();
        DrawLabel = false;
        Height.Set(66f, 0f);
        AddButton(VisibilityControlState.AllOn, 0f);
        AddButton(VisibilityControlState.AllOff, 0.5f);
    }

    private void AddButton(VisibilityControlState state, float fraction)
    {
        var button = new UITextPanel<string>(Language.GetTextValue(Key + state + ".Label"), 0.8f);
        button.SetPadding(0f);
        // UITextPanel positions small text from the inner top. Center its
        // 16-unit line at 0.8 scale inside the existing 28-unit hit target.
        button.PaddingTop = 8f;
        button.BackgroundColor = new Color(102, 59, 75, 224);
        button.BorderColor = new Color(242, 154, 174, 180);
        button.Left.Set(4f, fraction);
        button.Top.Set(34f, 0f);
        button.Width.Set(-8f, 0.5f);
        button.Height.Set(28f, 0f);
        button.OnLeftClick += (_, _) =>
        {
            if (MemberInfo.CanWrite && Value != state) Value = state;
        };
        Append(button);
    }

    protected override void DrawSelf(SpriteBatch spriteBatch)
    {
        base.DrawSelf(spriteBatch);
        CalculatedStyle bounds = GetDimensions();
        string label = Language.GetTextValue("Mods.EquipmentVanitySwitch.Configs.EVSClientConfig.VisibilityControls.Label");
        string status = Language.GetTextValue(Key + Value + ".Label");
        string line = label + "  [c/" + (Value == VisibilityControlState.AllOff ? "AAAAAA" : Value == VisibilityControlState.Partial ? "E3C989" : "7DDC9B") + ":" + status + "]";
        var font = FontAssets.ItemStack.Value;
        float width = ChatManager.GetStringSize(font, line, Vector2.One, -1f).X;
        float scale = System.Math.Min(0.8f, System.Math.Max(0.1f, (bounds.Width - 16f) / System.Math.Max(1f, width)));
        ChatManager.DrawColorCodedStringWithShadow(spriteBatch, font, line,
            new Vector2(bounds.X + 8f, bounds.Y + 8f), Color.White, 0f, Vector2.Zero, new Vector2(scale), -1f, 2f);
    }
}
