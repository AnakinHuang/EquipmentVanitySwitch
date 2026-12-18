using System.Reflection;
using MonoMod.RuntimeDetour;
using Terraria;
using Terraria.ModLoader;
using Terraria.UI;

namespace EquipmentVanitySwitch.Common.Items;

// Only omit other EVS pockets from the same-type check. Keep the target slot,
// all unrelated accessories, equip locks and the normal native CanEquip hooks.
internal sealed class PocketEquipSystem : ModSystem
{
    private delegate bool Check(Player player, Item[] items, Item item, int slot);
    private delegate bool HookCheck(Check original, Player player, Item[] items, Item item, int slot);
    private Hook hook;

    public override void Load()
    {
        var method = typeof(ItemSlot).GetMethod("AccCheck_ForPlayer", BindingFlags.NonPublic | BindingFlags.Static,
            null, new[] { typeof(Player), typeof(Item[]), typeof(Item), typeof(int) }, null);
        if (method?.ReturnType == typeof(bool))
            hook = new Hook(method, (HookCheck)AllowPockets);
        else Mod.Logger.Warn("[EVS] Multiple native pockets unavailable on this version of tML.");
    }

    private static bool AllowPockets(Check original, Player player, Item[] items, Item item, int slot)
    {
        if (item?.ModItem is ArmorCase)
        {
            Item[] filtered = null;
            for (int i = 0; i < items.Length; i++)
            {
                if (i == slot || items[i]?.ModItem is not ArmorCase) continue;
                filtered ??= (Item[])items.Clone();
                filtered[i] = new Item();
            }
            items = filtered ?? items;
        }
        return original(player, items, item, slot);
    }

    public override void Unload() { hook?.Dispose(); hook = null; }
}
