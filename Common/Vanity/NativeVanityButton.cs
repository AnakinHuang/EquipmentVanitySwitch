using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace EquipmentVanitySwitch.Common.Vanity;

// Reuses the actual native visibility texture/geometry. Input is consumed
// only inside this exact slot's button, never through a global ItemSlot hook.
internal static class NativeVanityButton
{
    private static Texture2D Texture(bool hidden) =>
        hidden ? TextureAssets.InventoryTickOff.Value : TextureAssets.InventoryTickOn.Value;

    private static Rectangle Bounds(float x, float y, Texture2D texture) =>
        new((int)x + 34, (int)y - 2, texture.Width, texture.Height);

    private static bool Hovered(Rectangle bounds) =>
        !PlayerInput.IgnoreMouseInterface && bounds.Contains(Main.mouseX, Main.mouseY);

    internal static bool BlocksArmorInput(int slot, int context, float x, float y)
    {
        return VanityVisibilityRuntime.TryArmorControl(slot, context, out _, out var state, out var key) &&
            Hovered(Bounds(x, y, Texture(state.IsHidden(key))));
    }

    internal static void DrawArmor(int slot, int context, float x, float y)
    {
        if (!VanityVisibilityRuntime.TryArmorControl(slot, context, out var player, out var state, out var key))
            return;

        Draw(player, state, key, x, y);
    }

    internal static bool BlocksAccessoryInput(Item[] items, int context, int slot, bool accepted, int x, int y) =>
        VanityVisibilityRuntime.TryAccessoryControl(items, context, slot, accepted, out _, out var state, out var key) &&
        Hovered(Bounds(x, y, Texture(state.IsHidden(key))));

    internal static bool DrawAccessory(Item[] items, int context, int slot, bool accepted, int x, int y)
    {
        if (!VanityVisibilityRuntime.TryAccessoryControl(items, context, slot, accepted, out var player, out var state, out var key))
            return false;
        Draw(player, state, key, x, y);
        return true;
    }

    private static void Draw(Player player, VanityPreferencePlayer state, VanitySlotKey key, float x, float y)
    {
        bool hidden = state.IsHidden(key);
        Texture2D texture = Texture(hidden);
        Rectangle bounds = Bounds(x, y, texture);
        if (Hovered(bounds))
        {
            player.mouseInterface = true;
            if (Main.mouseLeft && Main.mouseLeftRelease)
            {
                // No vanilla armor/hideVisibleAccessory writes or vanilla
                // player-info packet. B3c synchronizes the EVS preference.
                Main.mouseLeftRelease = false;
                if (state.TrySetHidden(key, !hidden))
                {
                    hidden = !hidden;
                    texture = Texture(hidden);
                    SoundEngine.PlaySound(SoundID.MenuTick);
                }
            }
            Main.HoverItem = new Item();
            Main.hoverItemName = Language.GetTextValue("Mods.EquipmentVanitySwitch.VanityVisibility." +
                (hidden ? "Show" : "Hide"));
        }

        Main.spriteBatch.Draw(texture, new Vector2(bounds.X, bounds.Y), Color.White * 0.7f);
    }
}
