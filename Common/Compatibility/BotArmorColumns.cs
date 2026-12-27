using System;
using System.Collections.Generic;
using System.Reflection;
using EquipmentVanitySwitch.Common.Functional;
using MonoMod.RuntimeDetour;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace EquipmentVanitySwitch.Common.Compatibility;

// The panel protocol already supports named slots, eligibility masks and
// inventory handoffs. Append functional rows only, without registering 12
// accessory slots (tML sends both halves of that array with signed byte IDs).
internal sealed class BotArmorColumns : ModSystem
{
    private const string Prefix = "EquipmentVanitySwitch/ExtraArmor/";
    private delegate object[] Snapshot(Player bot, Player owner);
    private delegate object[] Execute(Player bot, Player owner, object[] request);
    private Hook snapshot, execute;
    private Func<int, int, bool> owned;

    public override bool IsLoadingEnabled(Mod mod) => ModLoader.HasMod("TerraPlayerBot");

    public override void PostSetupContent()
    {
        var provider = ModLoader.GetMod("TerraPlayerBot");
        try
        {
            var api = provider.Code.GetType("TerraPlayerBot.BotModEquipment", true);
            var system = provider.Find<ModSystem>("TerraPlayerBotSystem");
            owned = system.GetType().GetMethod("IsOwnedBot", BindingFlags.Instance | BindingFlags.NonPublic,
                null, new[] { typeof(int), typeof(int) }, null)?.CreateDelegate<Func<int, int, bool>>(system);
            const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            var send = api.GetMethod("Execute", flags, null,
                new[] { typeof(Player), typeof(Player), typeof(object[]) }, null);
            var view = api.GetMethod("Snapshot", flags, null, new[] { typeof(Player), typeof(Player) }, null);
            if (owned == null || send?.ReturnType != typeof(object[]) || view?.ReturnType != typeof(object[]) ||
                send.ContainsGenericParameters || view.ContainsGenericParameters)
                throw new MissingMemberException("TerraPlayerBot equipment API");
            execute = new Hook(send, (Func<Execute, Player, Player, object[], object[]>)Exchange);
            snapshot = new Hook(view, (Func<Snapshot, Player, Player, object[]>)Append);
        }
        catch (Exception e)
        {
            Unload();
            Mod.Logger.Warn("[EVS] TerraPlayerBot extra armor panel unavailable: " + e.Message);
        }
    }

    public override void Unload()
    {
        snapshot?.Dispose();
        execute?.Dispose();
        snapshot = execute = null;
        owned = null;
    }

    private static object[] Describe(Item item) => item == null || item.IsAir
        ? new object[5] { 0, 0, 0, false, string.Empty }
        : new object[5] { item.type, item.stack, item.prefix, item.favorited, CatalystArmor.IsPlus(item) ? item.Name + "+" : item.Name };

    private object[] Append(Snapshot original, Player bot, Player owner)
    {
        object[] result = original(bot, owner);
        if (result is not [_, object[] existing]) return result;
        foreach (var row in existing)
            if (row is not object[] { Length: 9 }) return result;
        var columns = bot.GetModPlayer<ExtraArmorPlayer>().Columns;
        int count = ExtraArmorPlayer.Count;
        List<object> rows = null;
        for (int c = 0; c < ExtraArmorPlayer.Maximum; ++c)
            for (int r = 0; r < 3; ++r)
            {
                Item piece = columns[c][r];
                if (c >= count && piece.IsAir) continue;
                rows ??= new List<object>(existing);
                if (rows.Count >= 256) return result;
                var mask = new ulong[6];
                if (c < count)
                {
                    for (int i = 0; i < 50; ++i)
                    {
                        if (ArmorTriple.Accepts(bot.inventory[i], r)) mask[0] |= 1UL << i;
                        if (ArmorTriple.Accepts(owner.inventory[i], r)) mask[3] |= 1UL << i;
                    }
                }
                string label = Language.GetTextValue("Mods.EquipmentVanitySwitch.ArmorCases.Bot" + r, c + 1);
                if (c >= count) label += " " + Language.GetTextValue("Mods.EquipmentVanitySwitch.ArmorCases.Withdraw");
                rows.Add(new object[] { Prefix + (c * 3 + r), label, Mod.Name, Mod.DisplayName, 3,
                    Describe(piece), Describe(null), Describe(null), mask });
            }
        if (rows != null) result[1] = rows.ToArray();
        return result;
    }

    private object[] Exchange(Execute original, Player bot, Player owner, object[] request)
    {
        if (request is not [_, _, string key, ..] || !key.StartsWith(Prefix, StringComparison.Ordinal))
            return original(bot, owner, request);
        static object[] Fail() => new object[] { false, Language.GetTextValue("Mods.EquipmentVanitySwitch.ArmorCases.Retry") };
        // TPB dispatches this after owner authorization and saves the profile
        // on success. Repeat its stale selection and protected item checks.
        if (Main.netMode == NetmodeID.MultiplayerClient || !owned(owner.whoAmI, bot.whoAmI) ||
            Main.player[bot.whoAmI] != bot || Main.player[owner.whoAmI] != owner ||
            !int.TryParse(key.AsSpan(Prefix.Length), out int index) || (uint)index >= ExtraArmorPlayer.Maximum * 3 ||
            request is not [_, _, _, int kind, 0, int bag, int type, int stack, int prefix, int oldType,
                int oldStack, int oldPrefix, int loadout, 0, 0] || kind is < 0 or > 3 ||
            (uint)bag >= 50 || loadout != bot.CurrentLoadoutIndex || bot.dead || bot.itemAnimation > 0 || bot.itemTime > 0)
            return Fail();

        bool cross = kind >= 2;
        if (cross && (owner.dead || owner.itemAnimation > 0 || owner.itemTime > 0 || owner.HasLockedInventory())) return Fail();
        var rack = bot.GetModPlayer<ExtraArmorPlayer>();
        var source = cross ? owner : bot;
        ref var incoming = ref source.inventory[bag];
        var current = rack.Columns[index / 3][index % 3];
        static bool Matches(Item item, int id, int number, int modifier) => item.IsAir
            ? id == 0 && number == 0 && modifier == 0
            : item.type == id && item.stack == number && item.prefix == modifier;
        if (!Matches(incoming, type, stack, prefix) || !Matches(current, oldType, oldStack, oldPrefix) ||
            (cross && (incoming.favorited || current.favorited)) || (kind % 2 == 1 ? current.IsAir : incoming.IsAir) ||
            !rack.Exchange(index / 3, index % 3, ref incoming)) return Fail();

        if (Main.netMode == NetmodeID.Server)
        {
            NetMessage.SendData(MessageID.SyncEquipment, -1, -1, null, source.whoAmI, bag);
            rack.Send(index / 3);
        }
        return new object[] { true, Language.GetTextValue("Mods.EquipmentVanitySwitch.ArmorCases.Updated") };
    }
}
