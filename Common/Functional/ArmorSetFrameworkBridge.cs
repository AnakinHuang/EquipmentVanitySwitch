using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Terraria;
using Terraria.ModLoader;

namespace EquipmentVanitySwitch.Common.Functional;

// MASF 1.2.1 replaces Player.UpdateArmorSets with sound/dust only. Register
// the vanity triple before its UpdateEquips. EVS or Antisocial still grants
// each piece. Never replay a callback to obtain text or invalidate a bag.
internal sealed class ArmorSetFrameworkBridge
{
    internal const string ModName = "MultipleArmorSetsFramework";
    private readonly string Key;

    internal ArmorSetFrameworkBridge(int index = -1) => Key = index < 0
        ? "EquipmentVanitySwitch/VanityArmor" : "EquipmentVanitySwitch/ArmorCase/" + index;
    private static Api api;
    private static Mod owner;
    internal static bool Active => api != null;

    // Bind only the public registration API, without a build-time dependency.
    private sealed class Api
    {
        internal readonly ModPlayer Template;
        internal readonly FieldInfo Manager, Text;
        internal readonly MethodInfo Register, Remove;
        internal readonly ConstructorInfo Triple;
        internal readonly Type ListType;
        internal readonly object SetsOnly;

        internal Api(Mod framework)
        {
            Template = framework.Find<ModPlayer>("护甲玩家");
            Type Find(string name) => framework.Code.GetType(ModName + "." + name, true);
            var group = Find("类型_护甲组合");
            var config = Find("类型_模组配置");
            var mode = Find("枚举_加成模式");
            ListType = typeof(List<>).MakeGenericType(group);
            Manager = Template.GetType().GetField("护甲管理器");
            Text = Template.GetType().GetField("套装文本映射缓存");
            Register = Manager?.FieldType.GetMethod("注册", new[] { typeof(string), ListType, config });
            Remove = Manager?.FieldType.GetMethod("注销", new[] { typeof(string) });
            Triple = group.GetConstructor(new[] { typeof(Item), typeof(Item), typeof(Item) });
            if (Manager is not { IsStatic: false } || Text is not { IsStatic: false } ||
                Register is not { IsStatic: false, ContainsGenericParameters: false } ||
                Remove is not { IsStatic: false, ContainsGenericParameters: false } ||
                Triple == null || !mode.IsEnum || Text.FieldType != typeof(Dictionary<Item, string>))
                throw new MissingMemberException("Unexpected armor registration API");
            SetsOnly = Activator.CreateInstance(config, Enum.Parse(mode, "禁用"), Enum.Parse(mode, "启用"));
        }
    }

    internal static void Load(Mod mod)
    {
        owner = mod;
        if (!ModLoader.TryGetMod(ModName, out var framework)) return;
        try
        {
            api = new Api(framework);
            mod.Logger.Info("[EVS][ARMOR-SET] Multiple Armor Sets Framework: sets only, EVS / Antisocial");
        }
        catch (Exception ex)
        {
            mod.Logger.Warn("[EVS][ARMOR-SET] Framework compatibility unavailable: " + ex.Message);
        }
    }

    internal static void Unload() { api = null; owner = null; }

    // Per ModPlayer. Include the exact references even for empty slots:
    // the framework stores actual Items, and those can change in place.
    private readonly record struct Part(Item Reference, ArmorItem<Item> Stamp)
    {
        internal Part(Item item) : this(item, FunctionalArmorRuntime.Describe(item)) { }
    }
    private readonly record struct Entry(Part Head, Part Body, Part Legs, int Loadout, bool Antisocial)
    {
        internal static Entry Capture(Player p, bool foreign) =>
            new(new(p.armor[10]), new(p.armor[11]), new(p.armor[12]), p.CurrentLoadoutIndex, foreign);
    }

    private object manager;
    private Dictionary<Item, string> texts;
    private Entry? registered, scoped;
    private string scopedText;
    private bool failed;

    private static Entry? Candidate(Player p)
    {
        if (p.whoAmI < 0 || p.whoAmI >= Main.maxPlayers || p.armor == null || p.armor.Length < 13)
            return null;
        bool known = FunctionalProviderCoverage.TryReadArmor(out bool foreign);
        var config = ModContent.GetInstance<EVSServerConfig>();
        if (!ArmorSetPolicy.ShouldRegister(config?.ArmorOptions ?? default, known, foreign)) return null;
        if (!foreign && (config?.ExcludedArmor == null ||
            (!config.EnableFullFunctionalityMode && !FunctionalArmorRuntime.Context(p)))) return null;

        bool any = false;
        for (int i = 0; i < 3; ++i)
        {
            var item = p.armor[10 + i];
            if (item == null) return null;
            if (item.IsAir) continue;
            if (!foreign && FunctionalArmorRuntime.Excluded(config, item)) return null;
            if (!foreign && !config.EnableFullFunctionalityMode &&
                (!FunctionalArmorRuntime.Describe(item).Matches(i) || !p.IsItemSlotUnlockedAndUsable(10 + i)))
                return null;
            any = true;
        }
        return any ? Entry.Capture(p, foreign) : null;
    }

    internal void Sync(Player player) => Sync(player, Candidate(player));

    internal void SyncCase(Player player, Item[] pieces) =>
        Sync(player, pieces == null ? null : new Entry(new(pieces[0]), new(pieces[1]), new(pieces[2]),
            player.CurrentLoadoutIndex, false));

    private void Sync(Player player, Entry? next)
    {
        if (failed || api == null) return;
        try
        {
            // Catalyst reads player.armor[0] inside its GlobalItem callback.
            // Do not also register these sets in the framework's unscoped cache.
            scoped = next is Entry row && CatalystArmor.Complete(row.Head.Reference,
                row.Body.Reference, row.Legs.Reference) ? row : null;
            scopedText = null;
            if (scoped.HasValue) next = null;
            if (next == registered) return;
            if (next is not Entry e)
            {
                Remove();
                return;
            }
            if (!player.TryGetModPlayer(api.Template, out var target)) return;
            manager = api.Manager.GetValue(target);
            texts = (Dictionary<Item, string>)api.Text.GetValue(target);
            var groups = (IList)Activator.CreateInstance(api.ListType);
            groups.Add(api.Triple.Invoke(new object[] { e.Head.Reference, e.Body.Reference, e.Legs.Reference }));
            // Register replaces this key and marks only this player's cache dirty.
            api.Register.Invoke(manager, new[] { Key, groups, api.SetsOnly });
            registered = next;
        }
        catch (Exception ex)
        {
            failed = true;
            owner.Logger.Warn("[EVS][ARMOR-SET] Framework registration failed: " + ex.GetBaseException().Message);
            try { Remove(); }
            catch (Exception cleanup) { owner.Logger.Warn("[EVS][ARMOR-SET] Cleanup failed: " + cleanup.Message); }
        }
    }

    private void Remove()
    {
        if (manager != null) api.Remove.Invoke(manager, new object[] { Key });
        registered = null;
        manager = null;
        texts = null;
    }

    internal void ApplyScoped(Player player)
    {
        if (!failed && scoped is Entry e && CatalystArmor.Complete(e.Head.Reference,
            e.Body.Reference, e.Legs.Reference))
            scopedText = FunctionalArmorSetRuntime.ApplyTriple(player, e.Head.Reference,
                e.Body.Reference, e.Legs.Reference, true);
    }

    internal string ExtraDescription(Item head) =>
        scoped is Entry direct && ReferenceEquals(direct.Head.Reference, head) ? scopedText :
        !failed && registered is Entry e && ReferenceEquals(e.Head.Reference, head) &&
        texts != null && texts.TryGetValue(head, out var text) ? text : null;

    internal string Description(Player player, bool foreign)
    {
        if (failed || (scoped ?? registered) is not Entry e || player.armor == null || player.armor.Length < 13 ||
            e != Entry.Capture(player, foreign)) return null;

        if (scoped.HasValue) return scopedText;
        // The mapping uses original items, not Main.HoverItem (a clone).
        Item part = e.Head.Stamp.Present ? e.Head.Reference :
            e.Body.Stamp.Present ? e.Body.Reference : e.Legs.Reference;
        return texts != null && texts.TryGetValue(part, out string text) ? text : string.Empty;
    }
}
