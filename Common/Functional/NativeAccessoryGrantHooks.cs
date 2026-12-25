using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Mono.Cecil;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using MonoMod.RuntimeDetour;
using Terraria;
using Terraria.ModLoader;
using static EquipmentVanitySwitch.Common.Vanity.NativeVanityIL;

namespace EquipmentVanitySwitch.Common.Functional;

// C2 prepared group; C3 owns installation and the pre-derived dispatcher.
// No global ModItem/GlobalItem or PrefixLoader hooks. Ordinary native and
// foreign equipment calls remain unchanged when an EVS scope is absent.
internal static class NativeAccessoryGrantHooks
{
    private const string ReviewedMvid = "8805824b-0d0b-4ae4-a8c3-1512ad3fe91c";
    private const BindingFlags Methods = BindingFlags.Public | BindingFlags.NonPublic |
        BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
    private static readonly List<ILHook> hooks = new();
    private static readonly Dictionary<MethodInfo, MethodBase[]> expectedHooks = new();
    private static ulong checkedTick;
    private static bool checkedOnce;
    internal static bool Ready { get; private set; }

    internal static bool Install(Mod mod)
    {
        Uninstall(mod);
        if (hooks.Count != 0) return false;
        try
        {
            Require(typeof(Player).Module.ModuleVersionId == new Guid(ReviewedMvid), "Functional target MVID");
            var info = Method(typeof(Player), "RefreshInfoAccsFromItemType", 0, typeof(void), false, typeof(Item));
            // A2 identifies two overloads; bind the Item overload by
            // signature and actual original call, not by guessed token.
            var equip = Method(typeof(Player), "GrantArmorBenefits", 0x0a12, typeof(void), false, typeof(Item));
            var functional = Method(typeof(Player), "ApplyEquipFunctional", 0x0a1c, typeof(void), false, typeof(Item), typeof(bool));
            var prefix = Method(typeof(Player), "GrantPrefixBenefits", 0x0a13, typeof(void), false, typeof(Item));
            var update = typeof(Player).GetMethods(Methods).Single(m => m.Name == "UpdateEquips" &&
                m.MetadataToken == 0x06000a11 && !m.IsStatic && m.ReturnType == typeof(void) &&
                m.GetMethodBody() != null);
            OriginalCall(info, 0x000e, "Terraria.ModLoader.ItemLoader", "UpdateInfoAccessory");
            OriginalCall(equip, 0x2183, "Terraria.ModLoader.ItemLoader", "UpdateEquip");
            OriginalCall(functional, 0x2056, "Terraria.ModLoader.ItemLoader", "UpdateAccessory");
            OriginalCall(update, 0x01d6, "Terraria.ModLoader.PlayerLoader", "UpdateEquips");
            // These are gameplay grant bodies, not display-only hooks.
            // An unreviewed direct detour could replay the native call or
            // inject effects outside our scoped guards. Ordinary loader
            // ModItem/GlobalItem/ModPrefix callbacks are not rejected.
            var targets = new[] { info, equip, functional, prefix, update };
            foreach (var method in targets)
            {
                RequireUnmodifiedGrantTarget(method);
                foreach (var entry in Applied(method))
                    mod.Logger.Info("[EVS] VII-C3 reviewed direct hook | target=" + method.Name +
                        " owner=" + entry.DeclaringType?.FullName + "." + entry.Name +
                        " mvid=" + entry.Module.ModuleVersionId);
            }
            hooks.Add(new ILHook(info, EditInfo));
            hooks.Add(new ILHook(equip, EditEquip));
            hooks.Add(new ILHook(functional, EditFunctional));
            hooks.Add(new ILHook(prefix, EditPrefix));
            hooks.Add(new ILHook(update, EditUpdate));
            foreach (var target in targets)
                expectedHooks.Add(target, Applied(target).ToArray());
            Ready = true;
            if (NativeArmorPieceHooks.Prepared)
                mod.Logger.Info("[EVS] VII-D1 armor piece: INSTALLED | scoped native base/special region");
            else
                mod.Logger.Warn("[EVS] VII-D1 armor piece: UNAVAILABLE | native region mismatch");
            mod.Logger.Info("[EVS] VII-C3 functional accessory: INSTALLED | 5/5 incoming methods; original prefix retained; pre-derived dispatch");
            return true;
        }
        catch (Exception ex)
        {
            Uninstall(mod);
            mod.Logger.Warn("[EVS] VII-C3 functional accessory: UNAVAILABLE | " + ex.GetType().Name + ": " + ex.Message);
            return false;
        }
    }

    internal static void Uninstall(Mod mod)
    {
        Ready = false;
        NativeArmorPieceHooks.Reset();
        expectedHooks.Clear();
        checkedOnce = false;
        for (int i = hooks.Count - 1; i >= 0; i--)
        {
            try { hooks[i].Dispose(); hooks.RemoveAt(i); }
            catch (Exception ex) { mod.Logger.Warn("[EVS] functional grant hook disposal: " + ex.Message); }
        }
    }

    // Actual r1 client identity + narrow public source review. The prefix
    // rework either forwards once or replaces the vanilla prefix effect;
    // do not replay the original or assume its entry observer always runs.
    // Ordinary accessory equip/functional calls still supply occupancy.
    // The scopes edit changes visibility-dependent zoom. No assembly-wide
    // exemption; other binary revisions and changed chains fail closed.
    private static bool ReviewedCalamity(MethodInfo target, MethodBase entry, bool detour)
    {
        if (entry is not MethodInfo method || !ModLoader.TryGetMod("CalamityMod", out var mod) ||
            entry.DeclaringType?.Assembly != mod.Code ||
            entry.Module.ModuleVersionId != new Guid("7614607c-68d0-4303-b15c-f81f41595072") ||
            mod.Version.Major != 2 || mod.Version.Minor != 2 || mod.Version.Build != 4 ||
            method.ReturnType != typeof(void))
            return false;
        if (!detour)
            return target.Name == "ApplyEquipFunctional" &&
                entry.DeclaringType.FullName == "CalamityMod.ILEditing.ILChanges" &&
                entry.Name == "ScopesRequireVisibilityToZoom";
        if (target.Name != "GrantPrefixBenefits" ||
            entry.DeclaringType.FullName != "CalamityMod.Prefixes.VanillaPrefixChanges.VanillaPrefixChangeSystem" ||
            entry.Name != "OnGrantBenefits")
            return false;
        var args = method.GetParameters();
        if (args.Length != 3 || args[1].ParameterType != typeof(Player) ||
            args[2].ParameterType != typeof(Item) ||
            !typeof(Delegate).IsAssignableFrom(args[0].ParameterType))
            return false;
        var invoke = args[0].ParameterType.GetMethod("Invoke");
        var originalArgs = invoke?.GetParameters();
        return invoke?.ReturnType == typeof(void) && originalArgs?.Length == 2 &&
            originalArgs[0].ParameterType == typeof(Player) && originalArgs[1].ParameterType == typeof(Item);
    }

    // Souls 2.0.0.9 forwards exactly once, then applies Eternity's
    // adjustments to defense, endurance and speed. Leave the complete
    // chain (including Calamity's prefix replacement) in its native order.
    private static bool ReviewedFargoPrefix(MethodInfo target, MethodBase entry)
    {
        if (target.Name != nameof(Player.GrantPrefixBenefits) ||
            entry is not MethodInfo { IsStatic: true, Name: "EModePrefixChanges" } method ||
            method.DeclaringType?.FullName != "FargowiltasSouls.Content.Items.EModeGlobalItem" ||
            !ModLoader.TryGetMod("FargowiltasSouls", out var souls) ||
            method.DeclaringType.Assembly != souls.Code ||
            souls.Version != new Version(2, 0, 0, 9) ||
            method.Module.ModuleVersionId != new Guid("83211c96-6118-402b-82c3-554a0aaea9ed") ||
            method.ReturnType != typeof(void))
            return false;
        var args = method.GetParameters();
        return args.Length == 3 && args[0].ParameterType == typeof(On_Player.orig_GrantPrefixBenefits) &&
            args[1].ParameterType == typeof(Player) && args[2].ParameterType == typeof(Item);
    }

    // TerraPlayerBot 1.0.11 redirects local-player checks to the bot,
    // wraps UpdateEquips in its reach scope, and shares Paladin's Shield
    // with bot teammates. The latter runs a separate ward-only delegate.
    private static bool ReviewedBot(MethodInfo target, MethodBase entry, bool detour)
    {
        if (entry is not MethodInfo method || method.ReturnType != typeof(void) ||
            !ModLoader.TryGetMod("TerraPlayerBot", out var mod) || entry.DeclaringType?.Assembly != mod.Code ||
            mod.Version != new Version(1, 0, 11) ||
            entry.Module.ModuleVersionId != new Guid("57046482-f1b2-437c-875d-3c9e9a42ef30"))
            return false;

        const string client = "TerraPlayerBot.BotNativeClientResponsibilities+";
        const string team = "TerraPlayerBot.BotNativeTeamResponsibilities+";
        return (target.Name, detour, entry.DeclaringType.FullName, entry.Name) switch
        {
            ("GrantArmorBenefits", false, client + "<>c__DisplayClass8_0", "<All>b__0") => true,
            ("UpdateEquips", false, client + "<>c", "<Load>b__10_8") => true,
            ("UpdateEquips", true, client + "<>c", "<Load>b__10_11") => true,
            ("ApplyEquipFunctional", true, team + "<>c__DisplayClass9_0", "<Load>b__0") => true,
            _ => false
        };
    }

    private static IEnumerable<MethodBase> Applied(MethodInfo method)
    {
        var info = DetourManager.GetDetourInfo(method);
        foreach (var detour in info.Detours)
            if (detour.IsApplied) yield return detour.Entry;
        foreach (var hook in info.ILHooks)
            if (hook.IsApplied) yield return hook.ManipulatorMethod;
    }

    private static void RequireUnmodifiedGrantTarget(MethodInfo method)
    {
        var info = DetourManager.GetDetourInfo(method);
        foreach (var detour in info.Detours)
            Require(!detour.IsApplied || ReviewedCalamity(method, detour.Entry, true) ||
                ReviewedFargoPrefix(method, detour.Entry) || ReviewedBot(method, detour.Entry, true),
                "Unreviewed direct functional detour: " + method.Name +
                " / " + detour.Entry?.DeclaringType?.FullName + "." + detour.Entry?.Name);
        foreach (var hook in info.ILHooks)
            Require(!hook.IsApplied || ReviewedCalamity(method, hook.ManipulatorMethod, false) ||
                ReviewedBot(method, hook.ManipulatorMethod, false),
                "Unreviewed direct functional IL hook: " + method.Name +
                " / " + hook.ManipulatorMethod?.DeclaringType?.FullName + "." + hook.ManipulatorMethod?.Name);
    }

    internal static bool CheckCurrentHooks()
    {
        if (!Ready) return false;
        ulong tick = Main.GameUpdateCount;
        if (checkedOnce && checkedTick == tick) return true;
        checkedOnce = true;
        checkedTick = tick;
        try
        {
            foreach (var pair in expectedHooks)
                Require(Applied(pair.Key).SequenceEqual(pair.Value), "Functional hook chain changed: " + pair.Key.Name);
            return true;
        }
        catch (Exception ex)
        {
            Ready = false;
            FunctionalAccessoryRuntime.Suspend("hook-chain-changed", ex);
            return false;
        }
    }

    private static void ObserveEntry(ILContext il, bool armor = false)
    {
        var c = new ILCursor(il);
        c.Emit(OpCodes.Ldarg_0);
        c.Emit(OpCodes.Ldarg_1);
        c.EmitDelegate<Action<Player, Item>>(FunctionalAccessoryRuntime.Observe);
        if (armor)
        {
            c.Emit(OpCodes.Ldarg_0);
            c.Emit(OpCodes.Ldarg_1);
            c.EmitDelegate<Action<Player,Item>>(FunctionalArmorRuntime.Observe);
        }
    }

    private static void EditPrefix(ILContext il)
    {
        Require(EquipmentVanitySwitch.Common.Vanity.NativeArgumentLayout.MatchesInstance(il.Method,
            "Terraria.Player", "Terraria.Item"), "Functional prefix physical signature");
        One(il.Body.Instructions.Where(i => VoidCall(i, "Terraria.ModLoader.PrefixLoader",
            "ApplyAccessoryEffects", false, "Terraria.Player", "Terraria.Item")).ToArray(), "Native prefix callback");
        ObserveEntry(il);
    }

    private static void EditUpdate(ILContext il)
    {
        Require(EquipmentVanitySwitch.Common.Vanity.NativeArgumentLayout.MatchesInstance(il.Method,
            "Terraria.Player", "System.Int32"), "Functional UpdateEquips physical signature");
        var body = il.Body.Instructions.ToArray();
        var loader = One(body.Where(i => VoidCall(i, "Terraria.ModLoader.PlayerLoader", "UpdateEquips",
            false, "Terraria.Player")).ToArray(), "Native pre-derived phase");
        var equip = One(body.Where(i => VoidCall(i, "Terraria.Player", "GrantArmorBenefits", true,
            "Terraria.Item")).ToArray(), "Native equip pass");
        var prefix = One(body.Where(i => VoidCall(i, "Terraria.Player", "GrantPrefixBenefits", true,
            "Terraria.Item")).ToArray(), "Native prefix pass");
        var functional = One(body.Where(i => VoidCall(i, "Terraria.Player", "ApplyEquipFunctional", true,
            "Terraria.Item", "System.Boolean")).ToArray(), "Native functional pass");
        Require(InstanceArgument(il, loader.Previous) == 0 &&
            Array.IndexOf(body, prefix) < Array.IndexOf(body, equip) &&
            Array.IndexOf(body, equip) < Array.IndexOf(body, functional) &&
            Array.IndexOf(body, functional) < Array.IndexOf(body, loader),
            "Native equipment phase order");
        var c = new ILCursor(il);
        c.Emit(OpCodes.Ldarg_0);
        c.EmitDelegate<Action<Player>>(FunctionalAccessoryRuntime.Begin);
        c.Emit(OpCodes.Ldarg_0);
        c.EmitDelegate<Action<Player>>(FunctionalArmorRuntime.Begin);
        // ModPlayer.UpdateEquips owns dispatch; this hook only observes the ordinary baseline.
        foreach (var ret in body.Where(i => i.OpCode == OpCodes.Ret))
        {
            c.Goto(ret, MoveType.AfterLabel);
            c.Emit(OpCodes.Ldarg_0);
            c.EmitDelegate<Action<Player>>(FunctionalAccessoryRuntime.End);
            c.Emit(OpCodes.Ldarg_0);
            c.EmitDelegate<Action<Player>>(FunctionalArmorRuntime.End);
        }
    }

    private static MethodInfo Method(Type owner, string name, int row, Type returns, bool isStatic, params Type[] args)
    {
        var method = owner.GetMethod(name, Methods, null, args, null);
        Require(method != null && method.ReturnType == returns && method.IsStatic == isStatic &&
            (row == 0 || method.MetadataToken == (0x06000000 | row)) && method.GetMethodBody() != null,
            "Functional target signature: " + owner.FullName + "." + name);
        return method;
    }

    private static void OriginalCall(MethodInfo source, int offset, string owner, string name)
    {
        byte[] bytes = source.GetMethodBody()?.GetILAsByteArray();
        Require(bytes != null && offset >= 0 && offset <= bytes.Length - 5 &&
            (bytes[offset] == 0x28 || bytes[offset] == 0x6f), "Functional original call: " + source.Name);
        var target = source.Module.ResolveMethod(BitConverter.ToInt32(bytes, offset + 1));
        Require(target?.DeclaringType?.FullName == owner && target.Name == name,
            "Functional original call target: " + source.Name + " -> " + name);
    }

    private static Instruction Callback(ILContext il, string name, params string[] types) =>
        One(il.Body.Instructions.Where(i => VoidCall(i, "Terraria.ModLoader.ItemLoader", name, false, types)).ToArray(),
            "Functional callback " + name);

    private static void GuardCallback(ILContext il, Instruction call, int count, AccessoryPhase phase)
    {
        GuardVoidCall(il, call, count, c =>
        {
            c.Emit(OpCodes.Ldarg_0);
            c.Emit(OpCodes.Ldarg_1);
            c.EmitDelegate<Func<Player, Item, bool>>((player, item) =>
                (Ready && AccessoryExecution<Player, Item>.SkipModCallbacks(player, item, phase)) ||
                (phase == AccessoryPhase.Equip && ArmorPieceExecution<Player,Item>.SkipModCallbacks(player,item)));
        });
    }

    private static void EditInfo(ILContext il)
    {
        Require(EquipmentVanitySwitch.Common.Vanity.NativeArgumentLayout.MatchesInstance(il.Method,
            "Terraria.Player", "Terraria.Item"), "Functional info physical signature");
        var call = Callback(il, "UpdateInfoAccessory", "Terraria.Item", "Terraria.Player");
        GuardCallback(il, call, 2, AccessoryPhase.Equip);
    }

    private static void EditEquip(ILContext il)
    {
        Require(EquipmentVanitySwitch.Common.Vanity.NativeArgumentLayout.MatchesInstance(il.Method,
            "Terraria.Player", "Terraria.Item"), "Functional equip physical signature");
        var call = Callback(il, "UpdateEquip", "Terraria.Item", "Terraria.Player");
        NativeArmorPieceHooks.Edit(il);
        GuardCallback(il, call, 2, AccessoryPhase.Equip);
        ObserveEntry(il, true);
    }

    private static void EditFunctional(ILContext il)
    {
        Require(EquipmentVanitySwitch.Common.Vanity.NativeArgumentLayout.MatchesInstance(il.Method,
            "Terraria.Player", "Terraria.Item", "System.Boolean"), "Functional accessory physical signature");
        var call = Callback(il, "UpdateAccessory", "Terraria.Item", "Terraria.Player", "System.Boolean");
        var body = il.Body.Instructions.ToArray();
        int split = Array.IndexOf(body, call);
        var tail = body.Skip(split + 1).ToArray();
        // Reviewed native gameplay body ends at UpdateAccessory. The
        // remaining local owner-only music/beard/recording tail contains
        // actual Item.SetDefaults calls. Never replay that tail for extras.
        Require(split >= 0 && tail.Length > 0 && tail[^1].OpCode == OpCodes.Ret &&
            !il.Body.HasExceptionHandlers &&
            tail.Count(i => Call(i, "Terraria.Player", "ApplyMusicBox")) == 1 &&
            tail.Any(i => Call(i, "Terraria.Player", "ApplyWilsonBeard")) &&
            tail.Any(i => Call(i, "Terraria.Item", "SetDefaults")) &&
            tail.Take(12).Any(i => Field(i, "Terraria.Main", "myPlayer") ||
                Call(i, "Terraria.Main", "get_myPlayer")) &&
            tail.Take(12).Any(i => Field(i, "Terraria.Entity", "whoAmI") || Field(i, "Terraria.Player", "whoAmI")),
            "Functional owner-only visual/music tail");
        var tailSet = new HashSet<Instruction>(tail);
        // A branch into the middle of the owner tail could bypass our
        // boundary. Native early returns may still target the final ret.
        foreach (var instruction in body.Take(split))
        {
            var target = Target(instruction);
            Require(target == null || !tailSet.Contains(target) || target == tail[^1],
                "Functional branch crosses owner tail");
            if (instruction.Operand is Instruction[] targets)
                Require(targets.All(t => !tailSet.Contains(t) || t == tail[^1]), "Functional switch crosses owner tail");
            if (instruction.Operand is ILLabel[] labels)
                Require(labels.All(t => !tailSet.Contains(t.Target) || t.Target == tail[^1]), "Functional switch crosses owner tail");
        }

        var c = new ILCursor(il);
        c.Goto(call, MoveType.After);
        c.Emit(OpCodes.Ldarg_0);
        c.Emit(OpCodes.Ldarg_1);
        c.EmitDelegate<Func<Player, Item, bool>>((player, item) =>
            Ready && AccessoryExecution<Player, Item>.SuppressFunctionalTail(player, item));
        var ordinary = c.DefineLabel();
        c.Emit(OpCodes.Brfalse, ordinary);
        c.Emit(OpCodes.Ret);
        c.MarkLabel(ordinary);
        GuardCallback(il, call, 3, AccessoryPhase.Functional);
        ObserveEntry(il);
    }
}
