using System;
using System.IO;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace EquipmentVanitySwitch.Common.Functional;

// One shared rack per character, independent of loadouts, vanity, inventory
// and all accessory slots. Lowering the configured count never deletes gear.
internal sealed class ExtraArmorPlayer : ModPlayer
{
    internal const int Maximum = 4;
    internal const byte Message = 0xE4;
    internal Item[][] Columns { get; private set; }
    private int[] revisions;
    private struct Observation
    {
        public ulong Tick;
        public int Observed;
        public string Bonus;
        public ArmorItem<Item> Head, Body, Legs;
    }

    private Observation[] observations;

    internal void ObservePieces(int column, int observed)
    {
        var pieces = Columns[column];
        observations[column] = new Observation {
            Tick = Main.GameUpdateCount, Observed = observed,
            Head = FunctionalArmorRuntime.Describe(pieces[0]),
            Body = FunctionalArmorRuntime.Describe(pieces[1]),
            Legs = FunctionalArmorRuntime.Describe(pieces[2])
        };
    }

    internal void ObserveColumn(int column, string text) => observations[column].Bonus = text;

    internal ArmorSlotTooltipState Tooltip(int column, int row, out string text)
    {
        text = null;
        var cfg = ModContent.GetInstance<EVSServerConfig>();
        if (column >= Count || !(cfg.ColumnSets || cfg.ColumnStats || cfg.ColumnDefense))
            return ArmorSlotTooltipState.Disabled;
        ref var sample = ref observations[column];
        var pieces = Columns[column];
        if (Main.GameUpdateCount - sample.Tick > 1 ||
            !ArmorSetTooltipPolicy.SameStamp(sample.Head, FunctionalArmorRuntime.Describe(pieces[0])) ||
            !ArmorSetTooltipPolicy.SameStamp(sample.Body, FunctionalArmorRuntime.Describe(pieces[1])) ||
            !ArmorSetTooltipPolicy.SameStamp(sample.Legs, FunctionalArmorRuntime.Describe(pieces[2])))
            return ArmorSlotTooltipState.NotEffective;
        if (cfg.ColumnSets) text = sample.Bonus;
        return ((cfg.ColumnStats || cfg.ColumnDefense) && (sample.Observed & (1 << row)) != 0) ||
            !string.IsNullOrWhiteSpace(text) ? ArmorSlotTooltipState.Effective : ArmorSlotTooltipState.NotEffective;
    }

    private bool pendingProfile;
    internal static int Count => Math.Clamp(ModContent.GetInstance<EVSServerConfig>().ExtraArmorColumns, 0, Maximum);

    public override void Initialize()
    {
        revisions = new int[Maximum];
        observations = new Observation[Maximum];
        Columns = new Item[Maximum][];
        for (int i = 0; i < Maximum; ++i)
            Columns[i] = new Item[] { new(), new(), new() };
    }

    internal bool Exchange(int column, int row, ref Item cursor)
    {
        if ((uint)column >= Maximum || (uint)row >= 3 || cursor == null) return false;
        ref var current = ref Columns[column][row];
        if (cursor.IsAir ? current.IsAir : column >= Count || !ArmorTriple.Accepts(cursor, row)) return false;
        Utils.Swap(ref cursor, ref current);
        observations[column] = default;
        // A same-type swap can have an equal Item.NetStateVersion on both
        // items even when a mod's selected modes are different.
        unchecked { ++revisions[column]; }
        current.NetStateChanged();
        cursor.NetStateChanged();
        return true;
    }

    private static string Key(int column, int row) => $"armor{column}_{row}";

    public override void SaveData(TagCompound tag)
    {
        for (int c = 0; c < Maximum; c++)
            for (int r = 0; r < 3; r++)
                if (!Columns[c][r].IsAir) tag[Key(c, r)] = Columns[c][r];
    }

    public override void LoadData(TagCompound tag)
    {
        pendingProfile = Main.netMode == NetmodeID.Server;
        for (int c = 0; c < Maximum; c++)
            for (int r = 0; r < 3; r++)
                Columns[c][r] = tag.TryGet(Key(c, r), out Item item) ? item : new Item();
    }

    // TPB can restore a profile after the normal player join handshake.
    public override void PostUpdate()
    {
        if (!pendingProfile || !Player.active || (uint)Player.whoAmI >= Main.maxPlayers ||
            !ReferenceEquals(Player, Main.player[Player.whoAmI])) return;
        pendingProfile = false;
        SyncPlayer(-1, -1, false);
    }

    public override void CopyClientState(ModPlayer targetCopy)
    {
        var copy = (ExtraArmorPlayer)targetCopy;
        revisions.CopyTo(copy.revisions, 0);
        var target = copy.Columns;
        for (int c = 0; c < Maximum; c++)
            for (int r = 0; r < 3; r++)
                Columns[c][r].CopyNetStateTo(target[c][r]);
    }

    public override void SendClientChanges(ModPlayer clientPlayer)
    {
        var snapshot = (ExtraArmorPlayer)clientPlayer;
        var before = snapshot.Columns;
        for (int c = 0; c < Maximum; c++)
            for (int r = 0; r < 3; r++)
                if (revisions[c] != snapshot.revisions[c] || Columns[c][r].IsNetStateDifferent(before[c][r]))
                {
                    Send(c);
                    break;
                }
    }

    public override void SyncPlayer(int toWho, int fromWho, bool newPlayer)
    {
        for (int c = 0; c < Maximum; ++c) Send(c, toWho, fromWho);
    }

    internal void Send(int column, int toWho = -1, int ignore = -1)
    {
        if (Main.netMode == NetmodeID.SinglePlayer || (uint)Player.whoAmI >= Main.maxPlayers ||
            (Main.netMode == NetmodeID.MultiplayerClient && Player.whoAmI != Main.myPlayer)) return;
        var packet = Mod.GetPacket();
        packet.Write(Message);
        packet.Write((byte)Player.whoAmI);
        packet.Write((byte)column);
        ArmorTriple.Write(Columns[column], packet);
        packet.Send(toWho, ignore);
    }

    // Decode a bounded frame to a temporary triple. A client can only supply
    // its own gear, never a different player's or a server-controlled bot's.
    internal static void Receive(byte[] data, int who)
    {
        if (data.Length < 6 || data[0] != Message) return;
        int id = data[1], column = data[2];
        if (id >= Main.maxPlayers || column >= Maximum || Main.player[id] is not Player owner) return;
        bool host = Main.netMode == NetmodeID.Server;
        if (host ? id != who || !Netplay.Clients[id].IsConnected() :
            Main.netMode != NetmodeID.MultiplayerClient || who != 256 || id == Main.myPlayer) return;
        using var input = new BinaryReader(new MemoryStream(data, 3, data.Length - 3, false));
        var incoming = ArmorTriple.Read(input);
        if (input.BaseStream.Position != input.BaseStream.Length) return;
        var rack = owner.GetModPlayer<ExtraArmorPlayer>();
        rack.Columns[column] = incoming;
        if (host) rack.Send(column, -1, id);
    }
}
