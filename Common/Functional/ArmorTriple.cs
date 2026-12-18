using System.IO;
using Terraria;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.ModLoader.Default;

namespace EquipmentVanitySwitch.Common.Functional;

// Only single pieces of armor. Never decode a container inside another case.
internal static class ArmorTriple
{
    internal static bool Fits(Item piece, int index) => piece != null && (piece.IsAir || (index switch
    {
        0 => piece.headSlot >= 0,
        1 => piece.bodySlot >= 0,
        2 => piece.legSlot >= 0,
        _ => false
    }));

    internal static bool Accepts(Item piece, int index) => piece != null && !piece.IsAir &&
        piece.stack == 1 && piece.ModItem is not Items.ArmorCase && Fits(piece, index);

    // Temporarily missing armor mods leave tML placeholders. These can be
    // saved or retrieved, but they are never eligible for an equipment grant.
    internal static bool CanSync(Item piece, int index) => piece?.ModItem is UnloadedItem || Fits(piece, index);

    internal static void Write(Item[] pieces, BinaryWriter writer)
    {
        foreach (var piece in pieces)
        {
            writer.Write7BitEncodedInt(piece.IsAir ? 0 : piece.netID);
            if (piece.IsAir) continue;
            writer.Write7BitEncodedInt(piece.prefix);
            writer.Write(piece.favorited);
            ItemIO.SendModData(piece, writer);
        }
    }

    internal static Item[] Read(BinaryReader reader)
    {
        var result = new Item[3];
        for (int i = 0; i < result.Length; i++)
        {
            int type = reader.Read7BitEncodedInt();
            if (type < 0 || type >= ItemLoader.ItemCount) throw new InvalidDataException("Invalid armor type");
            var piece = result[i] = new Item(type);
            if (type == 0) continue;
            // Check the slot before invoking any nested item decoder.
            if (piece.IsAir || !CanSync(piece, i)) throw new InvalidDataException("Unexpected armor slot");
            int prefix = reader.Read7BitEncodedInt();
            if (prefix < 0 || prefix >= PrefixLoader.PrefixCount) throw new InvalidDataException("Invalid armor prefix");
            if (prefix != 0) piece.Prefix(prefix);
            piece.favorited = reader.ReadBoolean();
            ItemIO.ReceiveModData(piece, reader);
        }
        return result;
    }
}
