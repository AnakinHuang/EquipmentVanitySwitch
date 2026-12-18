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
    private const int Pitch = 47, Size = 44;
    private const float SlotScale = 0.85f;
    private Func<int> legacyX;

    public override void PostSetupContent()
    {
        if (!ModLoader.TryGetMod("armor", out var legacy)) return;
        legacyX = () => -265;
        try
        {
            // More Armor Slots 1.4 publishes its own right-relative X offset.
            var type = legacy.Code.GetType("armor.ArmorConfig");
            if (type?.GetField("OffsetX") is not { FieldType: var t } field || t != typeof(int)) return;
            var get = typeof(ModContent).GetMethod(nameof(ModContent.GetInstance), Type.EmptyTypes);
            var config = get?.MakeGenericMethod(type).Invoke(null, null);
            if (config != null) legacyX = () => (int)field.GetValue(config);
        }
        catch (Exception ex)
        {
            Mod.Logger.Info("Using the default More Armor Slots position: " + ex.Message);
        }
    }

    internal static Point Origin(int width, int height, int mapHeight, int extraSlots,
        int visible, int offsetX, int offsetY, int? reserved)
    {
        // Match DrawInventory: X uses a fixed pitch. Each Y is rounded only
        // after multiplying the absolute row by 56 * inventoryScale.
        int top = 174 + mapHeight;
        if (height < 950 && extraSlots >= 2) top -= (int)(56f * SlotScale * (extraSlots - 1));
        int first = width - 92 - Pitch * 3;
        int span = (visible - 1) * Pitch;
        if (reserved is int x && first + Size > width + x && first - span < width + x + Size)
            first = width + x - Pitch;
        return new Point(Math.Clamp(first + offsetX, span, Math.Max(span, width - Size)),
            Math.Clamp(top + offsetY, 0, Math.Max(0, height - RowY(2) - Size)));
    }

    internal static int RowY(int row) => (int)(row * 56 * SlotScale);

    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
    {
        int inventory = layers.FindIndex(layer => layer.Name == "Vanilla: Inventory");
        if (inventory >= 0)
            layers.Insert(inventory, new LegacyGameInterfaceLayer("EquipmentVanitySwitch: Extra armor", Draw, InterfaceScaleType.UI));
    }

    private bool Draw()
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
        int map = Main.mapEnabled ? Math.Min(!Main.mapFullscreen && Main.mapStyle == 1 ? 256 : 0,
            Main.screenHeight - Main.instance.RecommendedEquipmentAreaPushUp) : 0;
        var origin = Origin(Main.screenWidth, Main.screenHeight, map,
            Main.LocalPlayer.GetAmountOfExtraAccessorySlotsToShow(), visible,
            cfg.ArmorColumnOffsetX, cfg.ArmorColumnOffsetY, legacyX?.Invoke());
        float scale = Main.inventoryScale;
        try
        {
            Main.inventoryScale = SlotScale;
            for (int c = 0; c < visible; ++c)
                for (int r = 0; r < 3; ++r)
                {
                    if (c >= count && rack.Columns[c][r].IsAir) continue;
                    var box = new Rectangle(origin.X - c * Pitch, origin.Y + RowY(r), Size, Size);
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
        if (!piece.IsAir)
        {
            Main.HoverItem = piece.Clone();
            Main.HoverItem.wornArmor = false;
            Main.HoverItem.tooltipContext = ItemSlot.Context.EquipArmor;
            FunctionalArmorSetTooltipGlobalItem.TrackColumn(rack, column, row);
        }
        Main.hoverItemName = piece.IsAir ? Language.GetTextValue("LegacyInterface." + (12 + row)) : piece.Name;
        if (!enabled)
            Main.hoverItemName += " (" + Language.GetTextValue("Mods.EquipmentVanitySwitch.ArmorCases.Withdraw") + ")";
    }
}
