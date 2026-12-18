using System;
using System.Collections.Generic;
using EquipmentVanitySwitch.Common.Functional;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.UI;

namespace EquipmentVanitySwitch.Common.UI;

[Autoload(Side = ModSide.Client)]
internal sealed class ExtraArmorUI : ModSystem
{
    private const int Pitch = 46, Size = 44;
    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
    {
        int inventory = layers.FindIndex(layer => layer.Name == "Vanilla: Inventory");
        if (inventory >= 0)
            layers.Insert(inventory, new LegacyGameInterfaceLayer("EquipmentVanitySwitch: Extra armor", Draw, InterfaceScaleType.UI));
    }

    private static bool Draw()
    {
        if (!Main.playerInventory || Main.gameMenu || Main.EquipPage != 0 || Main.InGameUI.IsVisible || Main.ingameOptionsWindow ||
            Main.LocalPlayer.dead || Main.LocalPlayer.ghost)
            return true;
        var rack = Main.LocalPlayer.GetModPlayer<ExtraArmorPlayer>();
        int count = ExtraArmorPlayer.Count, visible = count;
        for (int c = count; c < ExtraArmorPlayer.Maximum; c++)
            foreach (Item piece in rack.Columns[c])
                if (!piece.IsAir) visible = c + 1;
        if (visible == 0) return true;
        var cfg = ModContent.GetInstance<EVSClientConfig>();
        // Both mods anchor their first column at the same position. Keep
        // the original accessible while moving equipment between them.
        int reserved = ModLoader.HasMod("armor") ? Pitch : 0;
        int first = Math.Clamp(Main.screenWidth + cfg.ArmorOffsetX - reserved, (visible - 1) * Pitch, Main.screenWidth - Size);
        int top = Math.Clamp(cfg.ArmorOffsetY, 0, Main.screenHeight - Pitch * 3);
        float scale = Main.inventoryScale;
        try
        {
            Main.inventoryScale = 0.85f;
            for (int c = 0; c < visible; ++c)
                for (int r = 0; r < 3; ++r)
                {
                    if (c >= count && rack.Columns[c][r].IsAir) continue;
                    var box = new Rectangle(first - c * Pitch, top + r * Pitch, Size, Size);
                    // The array overload passes the actual row to the native
                    // armor renderer, including its empty-slot silhouette.
                    ItemSlot.Draw(Main.spriteBatch, rack.Columns[c], ItemSlot.Context.EquipArmor,
                        r, new Vector2(box.X, box.Y), c < count ? Color.White : Color.Gray);
                    if (!PlayerInput.IgnoreMouseInterface && box.Contains(Main.mouseX, Main.mouseY))
                        Hover(rack, c, r, c < count);
                }
        }
        finally { Main.inventoryScale = scale; }
        return true;
    }

    private static void Hover(ExtraArmorPlayer rack, int column, int row, bool enabled)
    {
        var player = Main.LocalPlayer;
        player.mouseInterface = true;
        bool left = Main.mouseLeft && Main.mouseLeftRelease;
        bool right = Main.mouseRight && Main.mouseRightRelease;
        if (left) Main.mouseLeftRelease = false;
        if (right) Main.mouseRightRelease = false;
        if ((left || right && Main.mouseItem.IsAir) && !player.HasLockedInventory() &&
            rack.Exchange(column, row, ref Main.mouseItem))
        {
            SoundEngine.PlaySound(SoundID.Grab);
            Recipe.FindRecipes();
        }
        var piece = rack.Columns[column][row];
        if (!piece.IsAir) Main.HoverItem = piece.Clone();
        Main.hoverItemName = piece.IsAir ? Language.GetTextValue("LegacyInterface." + (12 + row)) : piece.Name;
        if (!enabled)
            Main.hoverItemName += " (" + Language.GetTextValue("Mods.EquipmentVanitySwitch.ArmorCases.Withdraw") + ")";
    }
}
