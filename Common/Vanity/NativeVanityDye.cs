using System;
using System.Reflection;
using Terraria;
using Terraria.ModLoader;

namespace EquipmentVanitySwitch.Common.Vanity;

// Shared native dye entry. Both domains retain the functional path and
// original row dye. A hidden vanity contribution notifies the documented
// visual hook once with hideVisual=true, without the native dye writes.
internal static class NativeVanityDye
{
    private delegate void DyeCall(Player player, bool functional, bool hidden, Item item, Item dye);
    private static DyeCall original;

    internal static void Bind()
    {
        MethodInfo method = typeof(Player).GetMethod("UpdateItemDye",
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly,
            null, new[] { typeof(bool), typeof(bool), typeof(Item), typeof(Item) }, null);
        if (method == null || method.ReturnType != typeof(void) || method.MetadataToken != 0x060009e7)
            throw new InvalidOperationException("Native dye signature changed");
        original = (DyeCall)method.CreateDelegate(typeof(DyeCall));
    }

    internal static void Clear() => original = null;

    internal static void Apply(Player player, bool functional, bool hidden, Item item, Item dye, bool evsHidden, bool functionalArmor = false)
    {
        if (evsHidden && (!functional || functionalArmor))
        {
            if (item != null && !item.IsAir && dye != null)
                ItemLoader.UpdateItemDye(item, player, dye.dye, true);
        }
        else
            original(player, functional, hidden, item, dye);
    }
}
