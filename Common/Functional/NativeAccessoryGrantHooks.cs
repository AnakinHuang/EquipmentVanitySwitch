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

// Observe the native equipment pass and gate only the callbacks requested by EVS.
// Prefixes go through Player.GrantPrefixBenefits once per eligible row. A mod
// may forward or replace that call, so its body is not an EVS hook target.
internal static class NativeAccessoryGrantHooks
{
    private const BindingFlags Methods = BindingFlags.Public | BindingFlags.NonPublic |
        BindingFlags.Instance | BindingFlags.DeclaredOnly;
    private static readonly List<ILHook> hooks = new();
    internal static bool Ready { get; private set; }

    internal static bool Install(Mod mod)
    {
        Uninstall(mod);
        if (hooks.Count != 0) return false;
        try
        {
            // Inspect the actual signatures and callback sites. Wrappers installed by
            // other mods are part of the same chain used by normal equipment.
            var info = PlayerMethod("RefreshInfoAccsFromItemType", typeof(Item));
            var equip = PlayerMethod(nameof(Player.GrantArmorBenefits), typeof(Item));
            var functional = PlayerMethod(nameof(Player.ApplyEquipFunctional), typeof(Item), typeof(bool));
            var update = PlayerMethod(nameof(Player.UpdateEquips), typeof(int));
            hooks.Add(new ILHook(info, EditInfo));
            hooks.Add(new ILHook(equip, EditEquip));
            hooks.Add(new ILHook(functional, EditFunctional));
            hooks.Add(new ILHook(update, EditUpdate));
            Ready = true;
            if (NativeArmorPieceHooks.Prepared)
                mod.Logger.Info("[EVS] VII-D1 armor piece: INSTALLED | scoped native base/special region");
            else
                mod.Logger.Warn("[EVS] VII-D1 armor piece: UNAVAILABLE | native region mismatch");
            mod.Logger.Info("[EVS] VII-C3 functional accessory: INSTALLED | 4/4 native sites; prefixes use the equipment chain");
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
        for (int i = hooks.Count - 1; i >= 0; i--)
        {
            try { hooks[i].Dispose(); hooks.RemoveAt(i); }
            catch (Exception ex) { mod.Logger.Warn("[EVS] functional grant hook disposal: " + ex.Message); }
        }
    }

    // Later detours can join the native chain. Only check the hooks EVS owns.
    internal static bool CheckCurrentHooks()
    {
        if (!Ready) return false;
        foreach (var hook in hooks)
        {
            if (hook.IsApplied) continue;
            Ready = false;
            FunctionalAccessoryRuntime.Suspend("native-hook-removed", null);
            return false;
        }
        return true;
    }

    private static void ObserveEntry(ILContext il, AccessoryPhase phase)
    {
        var c = new ILCursor(il);
        var first = c.DefineLabel();
        c.Emit(OpCodes.Ldarg_0);
        c.Emit(OpCodes.Ldarg_1);
        c.EmitDelegate<Func<Player, Item, bool>>((player, item) =>
            AccessoryExecution<Player, Item>.SuppressRepeatedEntry(player, item, phase));
        c.Emit(OpCodes.Brfalse, first);
        c.Emit(OpCodes.Ret);
        c.MarkLabel(first);
        c.Emit(OpCodes.Ldarg_0);
        c.Emit(OpCodes.Ldarg_1);
        c.EmitDelegate<Action<Player, Item>>(FunctionalAccessoryRuntime.Observe);
        if (phase == AccessoryPhase.Equip)
        {
            c.Emit(OpCodes.Ldarg_0);
            c.Emit(OpCodes.Ldarg_1);
            c.EmitDelegate<Action<Player,Item>>(FunctionalArmorRuntime.Observe);
        }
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
        var functional = One(body.Where(i => VoidCall(i, "Terraria.Player", "ApplyEquipFunctional", true,
            "Terraria.Item", "System.Boolean")).ToArray(), "Native functional pass");
        Require(InstanceArgument(il, loader.Previous) == 0 &&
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

    private static MethodInfo PlayerMethod(string name, params Type[] args)
    {
        var method = typeof(Player).GetMethod(name, Methods, null, args, null);
        Require(method != null && !method.ContainsGenericParameters && method.ReturnType == typeof(void) &&
            method.GetMethodBody() != null, "Functional target signature: Player." + name);
        return method;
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
        ObserveEntry(il, AccessoryPhase.Equip);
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
        ObserveEntry(il, AccessoryPhase.Functional);
    }
}
