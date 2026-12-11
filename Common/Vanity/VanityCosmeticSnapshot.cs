using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace EquipmentVanitySwitch.Common.Vanity;

// Pure bounded protocol. Wire IDs are sorted stable names with a complete
// map fingerprint, NOT tML's dynamic indices or persisted slot identities.
internal sealed class VanityCosmeticSnapshot
{
    internal const byte Schema = 2, OwnerMessage = 1, RelayMessage = 2;
    internal const int MaxKeys = VanityPreferences.MaxSavedModKeys;
    internal const int DigestLength = 32;
    internal const int MaxPayload = 2 + 1 + DigestLength + 1 + 2 + 2 + 4 * MaxKeys;
    private readonly int[] ids;
    internal int Loadout { get; }
    internal ushort NativeMask { get; }

    private VanityCosmeticSnapshot(int loadout, ushort mask, int[] ids)
    { Loadout = loadout; NativeMask = mask; this.ids = ids; }

    internal bool HidesRow(int loadout, int row) => loadout == Loadout && row >= 0 &&
        row < VanitySlotKey.NativePreferenceRowCount && (NativeMask & (1 << row)) != 0;
    internal bool HidesId(int loadout, int id) => loadout == Loadout && Array.BinarySearch(ids, id) >= 0;
    internal IEnumerable<int> Ids => ids;
    internal bool Same(VanityCosmeticSnapshot other) => other != null && Loadout == other.Loadout &&
        NativeMask == other.NativeMask && ids.SequenceEqual(other.ids);

    internal static bool TryCreate(int loadout, int mask, IEnumerable<int> keys, int knownCount,
        out VanityCosmeticSnapshot result)
    {
        result = null;
        if (!VanitySlotKey.ValidLoadout(loadout) || mask < 0 || mask > VanityPreferences.NativeMask ||
            knownCount < 0 || keys == null)
            return false;
        var list = new List<int>();
        int previous = -1;
        foreach (int id in keys)
        {
            if (list.Count >= MaxKeys || id <= previous || id >= knownCount)
                return false;
            list.Add(id);
            previous = id;
        }
        result = new VanityCosmeticSnapshot(loadout, (ushort)mask, list.ToArray());
        return true;
    }

    internal static byte[] Fingerprint(IEnumerable<string> names)
    {
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, new UTF8Encoding(false, true), true))
            foreach (string name in names) writer.Write(name);
        return SHA256.HashData(stream.ToArray());
    }

    internal byte[] Encode(byte kind, int player, byte[] fingerprint)
    {
        if (fingerprint == null || fingerprint.Length != DigestLength ||
            (kind != OwnerMessage && kind != RelayMessage) ||
            (kind == RelayMessage && (player < 0 || player >= 255)))
            throw new ArgumentException("Invalid cosmetic envelope");
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(kind);
        writer.Write(Schema);
        if (kind == RelayMessage) writer.Write((byte)player);
        writer.Write(fingerprint);
        writer.Write((byte)Loadout);
        writer.Write(NativeMask);
        writer.Write((ushort)ids.Length);
        foreach (int id in ids) writer.Write(id);
        return stream.ToArray();
    }

    internal static bool TryDecode(byte[] payload, bool fromOwner, byte[] fingerprint, int knownCount,
        out int player, out VanityCosmeticSnapshot snapshot)
    {
        player = -1;
        snapshot = null;
        int header = 2 + (fromOwner ? 0 : 1) + DigestLength + 1 + 2 + 2;
        if (payload == null || payload.Length < header || payload.Length > MaxPayload ||
            fingerprint == null || fingerprint.Length != DigestLength)
            return false;
        using var stream = new MemoryStream(payload, false);
        using var reader = new BinaryReader(stream);
        if (reader.ReadByte() != (fromOwner ? OwnerMessage : RelayMessage) || reader.ReadByte() != Schema)
            return false;
        int claimed = fromOwner ? -1 : reader.ReadByte();
        if (claimed == 255 || !reader.ReadBytes(DigestLength).SequenceEqual(fingerprint))
            return false;
        int loadout = reader.ReadByte(), mask = reader.ReadUInt16(), count = reader.ReadUInt16();
        if (count > MaxKeys || payload.Length != header + 4 * count)
            return false;
        var keys = new int[count];
        for (int i = 0; i < count; i++) keys[i] = reader.ReadInt32();
        if (!TryCreate(loadout, mask, keys, knownCount, out snapshot))
            return false;
        player = claimed;
        return true;
    }

    // Read the exact native frame extent from the already consumed header.
    // This is independent of the reader's backing buffer capacity.
    internal static bool TryFrameLength(int frameLength, int netIdBytes, int remaining, out int payloadLength)
    {
        payloadLength = 0;
        if ((netIdBytes != 1 && netIdBytes != 2) || frameLength < 3 + netIdBytes ||
            frameLength > ushort.MaxValue)
            return false;
        int length = frameLength - 3 - netIdBytes;
        if (length > remaining)
            return false;
        payloadLength = length;
        return true;
    }

    internal static int EffectiveNativeMask(int saved, byte categories) =>
        saved & (((categories & 1) != 0 ? 7 : 0) | ((categories & 2) != 0 ? 1016 : 0) | ((categories & 8) != 0 ? 7168 : 0));
}
