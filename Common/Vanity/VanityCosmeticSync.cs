using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.Default;

namespace EquipmentVanitySwitch.Common.Vanity;

// Server owns the relay identity, not the client's packet. No inventory,
// stats, configuration permissions or remote saves are synchronized here.
internal static class VanityCosmeticSync
{
    private const ulong Interval = 6;
    private const int Players = 255;
    private static Mod mod;
    private static byte[] fingerprint;
    private static ModAccessorySlot[] registry = Array.Empty<ModAccessorySlot>();
    private static readonly Dictionary<string, int> byName = new(StringComparer.Ordinal);
    private static readonly Dictionary<int, (ModAccessorySlot Slot, string Name)> byType = new();
    private static readonly VanityCosmeticSnapshot[] remote = new VanityCosmeticSnapshot[Players];
    private static readonly byte[][] pending = new byte[Players][];
    private static readonly Player[] pendingOwner = new Player[Players];
    private static readonly ulong[] nextServer = new ulong[Players];
    private static bool entered;
    private static bool firstOwnerAcknowledged;
    private static bool rejectedReported;
    private static Player local;
    private static ulong nextLocal;
    private static uint lastRevision;
    private static int lastLoadout = -1;
    private static byte lastCategories;
    private static VanityCosmeticSnapshot sent;
    internal static bool Ready => mod != null && fingerprint != null;

    internal static void Initialize(Mod owner)
    {
        Unload();
        try
        {
            if (!NativeVanityTarget.Ready)
                throw new InvalidOperationException("Native target unavailable");
            var pairs = ModContent.GetContent<ModAccessorySlot>().Select(slot => (Slot: slot, Name: slot.FullName))
                .OrderBy(pair => pair.Name, StringComparer.Ordinal).ToArray();
            for (int i = 0; i < pairs.Length; i++)
            {
                if (!VanitySlotKey.TryStoredMod(VanitySlotKey.SharedLoadout, pairs[i].Name, out _) ||
                    pairs[i].Slot.Type < 0 || !byName.TryAdd(pairs[i].Name, i) ||
                    !byType.TryAdd(pairs[i].Slot.Type, pairs[i]))
                    throw new InvalidOperationException("Invalid/duplicate registered cosmetic slot");
            }
            registry = pairs.Select(pair => pair.Slot).ToArray();
            fingerprint = VanityCosmeticSnapshot.Fingerprint(pairs.Select(pair => pair.Name));
            mod = owner;
            owner.Logger.Info("[EVS] VII-B3c cosmetic registry: READY | " + registry.Length + " registered native Mod slots");
        }
        catch (Exception ex)
        {
            Unload();
            owner.Logger.Warn("[EVS] VII-B3c cosmetic registry: UNAVAILABLE | " + ex.Message);
        }
    }

    internal static void ClearWorld()
    {
        Array.Clear(remote, 0, remote.Length);
        Array.Clear(pending, 0, pending.Length);
        Array.Clear(pendingOwner, 0, pendingOwner.Length);
        Array.Clear(nextServer, 0, nextServer.Length);
        entered = false;
        firstOwnerAcknowledged = false;
        rejectedReported = false;
        local = null;
        sent = null;
        nextLocal = 0;
        lastLoadout = -1;
        lastRevision = 0;
        lastCategories = 0;
    }

    internal static void Unload()
    {
        ClearWorld();
        mod = null;
        fingerprint = null;
        registry = Array.Empty<ModAccessorySlot>();
        byName.Clear();
        byType.Clear();
    }

    // FullName may allocate through a provider's virtual Name getter.
    // Resolve once at content setup, never per frame/vanity contribution.
    internal static bool TryRegisteredName(int type, ModAccessorySlot actual, out string name)
    {
        name = null;
        if (!byType.TryGetValue(type, out var entry) || !ReferenceEquals(entry.Slot, actual))
            return false;
        name = entry.Name;
        return true;
    }

    internal static void Enter(Player player)
    {
        if (Main.netMode != NetmodeID.MultiplayerClient || player.whoAmI != Main.myPlayer)
            return;
        local = player;
        entered = true;
        firstOwnerAcknowledged = false;
        sent = null;
        nextLocal = 0;
        lastLoadout = -1;
    }

    internal static void Disconnect(int id)
    {
        if (id < 0 || id >= Players)
            return;
        remote[id] = null;
        pending[id] = null;
        pendingOwner[id] = null;
        nextServer[id] = 0;
        if (id == Main.myPlayer && Main.netMode == NetmodeID.MultiplayerClient)
        {
            entered = false; local = null; sent = null;
        }
    }

    private static bool OwnsRegistryId(Player player, int id)
    {
        if (player == null || id < 0 || id >= registry.Length ||
            !player.TryGetModPlayer(out ModAccessorySlotPlayer slots))
            return false;
        int type = registry[id].Type;
        return type >= 0 && type < slots.LoadedSlotCount && type < slots.SlotCount;
    }

    private static VanityCosmeticSnapshot Capture(Player player, VanityPreferencePlayer state, byte categories)
    {
        int loadout = player.CurrentLoadoutIndex;
        if (!VanitySlotKey.ValidLoadout(loadout))
            return null;
        int mask = state.CanEdit ? VanityCosmeticSnapshot.EffectiveNativeMask(state.CaptureNativeMasks()[loadout], categories) : 0;
        var ids = new SortedSet<int>();
        if (state.CanEdit && (categories & 4) != 0 &&
            player.TryGetModPlayer(out ModAccessorySlotPlayer slots))
        {
            foreach (VanitySlotKey key in state.CaptureModKeys())
            {
                if ((key.IsShared || key.Loadout == loadout) &&
                    byName.TryGetValue(key.ModSlotFullName, out int id) && OwnsRegistryId(player, id) &&
                    NativeVanityTarget.TryReadShared(slots, registry[id].Type, out bool shared) && shared == key.IsShared)
                    ids.Add(id);
            }
        }
        return VanityCosmeticSnapshot.TryCreate(loadout, mask, ids, registry.Length, out var result) ? result : null;
    }

    internal static void UpdateOwner(Player player, VanityPreferencePlayer state)
    {
        if (!Ready || !entered || Main.netMode != NetmodeID.MultiplayerClient ||
            !ReferenceEquals(player, local) || !player.active || player.whoAmI != Main.myPlayer ||
            Netplay.Connection.State != 10)
            return;
        ulong now = Main.GameUpdateCount;
        byte categories = VanityVisibilityRuntime.OwnerCategories();
        int loadout = player.CurrentLoadoutIndex;
        if (sent != null && state.Revision == lastRevision && categories == lastCategories && loadout == lastLoadout)
            return;
        if (now < nextLocal)
            return;
        nextLocal = now + Interval;
        VanityCosmeticSnapshot snapshot = Capture(player, state, categories);
        if (snapshot == null)
            return;
        if (!snapshot.Same(sent))
        {
            if (!Send(snapshot, VanityCosmeticSnapshot.OwnerMessage, -1, -1, -1))
                return;
            if (sent == null)
                mod.Logger.Info("[EVS] VII-B3c owner initial cosmetic snapshot sent");
            sent = snapshot;
        }
        lastRevision = state.Revision;
        lastCategories = categories;
        lastLoadout = loadout;
    }

    private static bool Send(VanityCosmeticSnapshot snapshot, byte kind, int player, int to, int ignore)
    {
        if (!Ready)
            return false;
        try
        {
            byte[] payload = snapshot.Encode(kind, player, fingerprint);
            ModPacket packet = mod.GetPacket(payload.Length + 8);
            packet.Write(payload);
            packet.Send(to, ignore);
            return true;
        }
        catch (Exception)
        {
            // Disconnect or transport transition: do not change authoritative
            // state. An unsent owner update retries at the bounded interval.
            return false;
        }
    }

    // ModNet.HandleModPacket supplies a BinaryReader over the native shared
    // readBuffer. Its post-call underflow check is too late for state changes.
    // Read the native ushort frame header (length includes length/type/ID),
    // verify the message type, and copy only the exact bounded payload.
    private static byte[] ReadFrame(BinaryReader reader)
    {
        Stream stream = reader.BaseStream;
        if (!stream.CanSeek)
            return null;
        int idBytes = ModNet.NetModCount < 256 ? 1 : 2;
        long start = stream.Position, header = start - 3 - idBytes;
        if (header < 0)
            return null;
        stream.Position = header;
        int frame = reader.ReadUInt16();
        int type = reader.ReadByte();
        stream.Position = start;
        long remaining = stream.Length - start;
        if (type != MessageID.ModPacket || remaining < 0 ||
            !VanityCosmeticSnapshot.TryFrameLength(frame, idBytes, (int)Math.Min(int.MaxValue, remaining), out int length))
            return null;
        // Share tML frame validation only. Armor data has its own message
        // and owner validation and does not require the cosmetic registry.
        if (length > 0)
        {
            bool armor = reader.ReadByte() == Functional.ExtraArmorPlayer.Message;
            stream.Position = start;
            if (armor) return reader.ReadBytes(length);
        }
        if (length > VanityCosmeticSnapshot.MaxPayload || !Ready)
        {
            stream.Position = start + length;
            return null;
        }
        byte[] data = reader.ReadBytes(length);
        return data.Length == length ? data : null;
    }

    private static bool ActiveSender(int id) => id >= 0 && id < Players && id < Main.player.Length && id < Netplay.Clients.Length &&
        Main.player[id] != null && Main.player[id].active &&
        Netplay.Clients[id] != null && Netplay.Clients[id].IsConnected() && Netplay.Clients[id].State == 10;

    internal static void Receive(BinaryReader reader, int who)
    {
        byte[] data;
        try
        {
            data = ReadFrame(reader);
            if (data is { Length: > 0 } && data[0] == Functional.ExtraArmorPlayer.Message)
            {
                Functional.ExtraArmorPlayer.Receive(data, who);
                return;
            }
        }
        catch (Exception) { return; }
        if (data == null)
            return;
        if (Main.netMode == NetmodeID.Server)
        {
            if (!ActiveSender(who))
                return;
            // One bounded pending packet per connection; expensive validation
            // and broadcast coalesce at most once per interval. Last valid
            // owner state is never modified by invalid packets.
            pending[who] = data;
            pendingOwner[who] = Main.player[who];
        }
        else if (Main.netMode == NetmodeID.MultiplayerClient && who == 256)
        {
            if (!VanityCosmeticSnapshot.TryDecode(data, false, fingerprint, registry.Length, out int id, out var snapshot) ||
                id < 0 || id >= Players)
            {
                ReportRejected("server relay schema/length/map");
                return;
            }
            if (id == Main.myPlayer)
            {
                if (!firstOwnerAcknowledged)
                {
                    firstOwnerAcknowledged = true;
                    mod.Logger.Info("[EVS] VII-B3c owner initial cosmetic snapshot acknowledged");
                }
                return; // acknowledgement only; never replace local preferences.
            }
            // Existing-player SyncPlayer may arrive before vanilla active.
            // Appearance still requires the actual active wearer/loadout.
            if (remote[id] == null)
                mod.Logger.Info("[EVS] VII-B3c initial remote cosmetic snapshot received | player " + id);
            remote[id] = snapshot;
        }
    }

    private static void ReportRejected(string reason)
    {
        if (rejectedReported)
            return;
        rejectedReported = true;
        mod?.Logger.Warn("[EVS] VII-B3c cosmetic snapshot rejected | " + reason);
    }

    internal static void FlushServer()
    {
        if (!Ready || Main.netMode != NetmodeID.Server)
            return;
        ulong now = Main.GameUpdateCount;
        for (int id = 0; id < Players; id++)
        {
            if (pending[id] == null || now < nextServer[id])
                continue;
            byte[] data = pending[id];
            Player owner = pendingOwner[id];
            pending[id] = null; pendingOwner[id] = null;
            nextServer[id] = now + Interval;
            if (!ActiveSender(id) || !ReferenceEquals(owner, Main.player[id]))
                continue;
            if (!VanityCosmeticSnapshot.TryDecode(data, true, fingerprint, registry.Length, out _, out var snapshot) ||
                !snapshot.Ids.All(key => OwnsRegistryId(owner, key)))
            {
                ReportRejected("owner direction/schema/length/map/slot");
                continue;
            }
            bool first = remote[id] == null;
            if (snapshot.Same(remote[id]))
                continue;
            remote[id] = snapshot;
            Send(snapshot, VanityCosmeticSnapshot.RelayMessage, id, -1, id);
            if (first)
            {
                mod.Logger.Info("[EVS] VII-B3c initial owner cosmetic snapshot accepted | player " + id);
                // Native SyncPlayer is the primary join path. Re-send the
                // latest accepted peer state once after the joining owner
                // actually enters the world, in case early sync preceded
                // client world initialization.
                Send(snapshot, VanityCosmeticSnapshot.RelayMessage, id, id, -1);
                for (int peer = 0; peer < Players; peer++)
                    if (peer != id && remote[peer] != null && ActiveSender(peer))
                        Send(remote[peer], VanityCosmeticSnapshot.RelayMessage, peer, id, -1);
            }
        }
    }

    internal static void SyncExisting(Player player, int toWho, int fromWho)
    {
        int id = player.whoAmI;
        if (Ready && Main.netMode == NetmodeID.Server && id >= 0 && id < Players && remote[id] != null)
            Send(remote[id], VanityCosmeticSnapshot.RelayMessage, id, toWho, fromWho);
    }

    internal static bool IsRemoteHidden(Player player, VanitySlotKey key)
    {
        int id = player.whoAmI;
        if (!Ready || id < 0 || id >= Players || id >= Main.player.Length || !player.active ||
            !ReferenceEquals(Main.player[id], player) || remote[id] is not VanityCosmeticSnapshot snapshot)
            return false;
        int loadout = player.CurrentLoadoutIndex;
        if (key.Kind is VanitySlotKind.Native or VanitySlotKind.FunctionalArmor)
            return snapshot.HidesRow(loadout, key.NativeRow);
        return key.Kind == VanitySlotKind.Mod && byName.TryGetValue(key.ModSlotFullName, out int wireId) &&
            snapshot.HidesId(loadout, wireId);
    }
}

internal sealed class VanityCosmeticSyncSystem : ModSystem
{
    public override void ClearWorld() => VanityCosmeticSync.ClearWorld();
    public override void OnWorldUnload() => VanityCosmeticSync.ClearWorld();
    public override void PostUpdateEverything() => VanityCosmeticSync.FlushServer();
}
