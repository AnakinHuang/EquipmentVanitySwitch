using System;
using System.IO;
using System.Reflection;
using Terraria;
using Terraria.ModLoader;
using EquipmentVanitySwitch.Common.Functional;

namespace EquipmentVanitySwitch.Common.Compatibility;

// PocketArmors 1.0 saves three Items to disk, but has no net payload and
// memberwise-clones its Item[]. AccBag already delegates each slot to ItemIO.
internal sealed class ArmorPocketSync : GlobalItem
{
    private static FieldInfo slots;

    public override bool InstancePerEntity => true;

    public override bool IsLoadingEnabled(Mod mod)
    {
        if (!ModLoader.TryGetMod("PocketArmors", out var pocket))
            return false;
        var type = pocket.Code.GetType("PocketArmors.ArmorPocket");
        if (type == null || !typeof(ModItem).IsAssignableFrom(type)) return false;
        var field = type.GetField("armor", BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly);
        if (field?.FieldType != typeof(Item[]) || field.IsInitOnly ||
            type.GetMethod(nameof(ModItem.NetSend), new[] { typeof(BinaryWriter) })?.DeclaringType != typeof(ModItem) ||
            type.GetMethod(nameof(ModItem.NetReceive), new[] { typeof(BinaryReader) })?.DeclaringType != typeof(ModItem))
            return false;
        slots = field;
        return true;
    }

    public override void Unload() => slots = null;

    public override bool AppliesToEntity(Item entity, bool lateInstantiation) =>
        entity.ModItem?.GetType() == slots.DeclaringType;

    public override GlobalItem Clone(Item from, Item to)
    {
        var copy = base.Clone(from, to);
        if (from.ModItem != to.ModItem && slots.GetValue(from.ModItem) is Item[] { Length: 3 } pieces &&
            ReferenceEquals(pieces, slots.GetValue(to.ModItem)))
        {
            var result = (Item[])pieces.Clone();
            for (int i = 0; i < result.Length; i++)
                if (ArmorTriple.CanSync(result[i], i)) result[i] = result[i].Clone();
            slots.SetValue(to.ModItem, result);
        }
        return copy;
    }

    public override void RightClick(Item item, Player player) => item.NetStateChanged();

    public override void NetSend(Item item, BinaryWriter writer)
    {
        if (slots.GetValue(item.ModItem) is not Item[] { Length: 3 } pieces ||
            !ArmorTriple.CanSync(pieces[0], 0) || !ArmorTriple.CanSync(pieces[1], 1) || !ArmorTriple.CanSync(pieces[2], 2))
        {
            writer.Write(false);
            return;
        }

        writer.Write(true);
        ArmorTriple.Write(pieces, writer);
    }

    public override void NetReceive(Item item, BinaryReader reader)
    {
        if (!reader.ReadBoolean()) return;
        // Always consume our packet, but never replace a provider's different slot layout.
        var pieces = ArmorTriple.Read(reader);
        if (slots.GetValue(item.ModItem) is Item[] { Length: 3 }) slots.SetValue(item.ModItem, pieces);
    }
}
