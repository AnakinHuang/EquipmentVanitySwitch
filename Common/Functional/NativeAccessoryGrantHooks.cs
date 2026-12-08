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
using Terraria.UI;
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
    private static Func<int, bool> equipLocked;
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
            var locked = Method(typeof(ItemSlot), "isEquipLocked", 0, typeof(bool), true, typeof(int));
            OriginalCall(info, 0x000e, "Terraria.ModLoader.ItemLoader", "UpdateInfoAccessory");
            OriginalCall(equip, 0x2183, "Terraria.ModLoader.ItemLoader", "UpdateEquip");
            OriginalCall(functional, 0x2056, "Terraria.ModLoader.ItemLoader", "UpdateAccessory");
            OriginalCall(update, 0x01d6, "Terraria.ModLoader.PlayerLoader", "UpdateEquips");
            // These are gameplay grant bodies, not display-only hooks.
            // An unreviewed direct detour could replay the native call or
            // inject effects outside our scoped guards. Ordinary loader
            // ModItem/GlobalItem/ModPrefix callbacks are not rejected.
            foreach (var method in new[] { info, equip, functional, prefix, locked })
                RequireUnmodifiedGrantTarget(method);
            equipLocked = (Func<int, bool>)locked.CreateDelegate(typeof(Func<int, bool>));
            hooks.Add(new ILHook(info, EditInfo));
            hooks.Add(new ILHook(equip, EditEquip));
            hooks.Add(new ILHook(functional, EditFunctional));
            Ready = true;
            mod.Logger.Info("[EVS] VII-C2 grant boundary: INSTALLED | 3/3 incoming methods; prefix native; dispatcher separately gated");
            return true;
        }
        catch (Exception ex)
        {
            Uninstall(mod);
            mod.Logger.Warn("[EVS] VII-C2 grant boundary: UNAVAILABLE | " + ex.GetType().Name + ": " + ex.Message);
            return false;
        }
    }

    internal static bool IsEquipLocked(int type) => !Ready || equipLocked == null || equipLocked(type);

    internal static void Uninstall(Mod mod)
    {
        Ready = false;
        equipLocked = null;
        for (int i = hooks.Count - 1; i >= 0; i--)
        {
            try { hooks[i].Dispose(); hooks.RemoveAt(i); }
            catch (Exception ex) { mod.Logger.Warn("[EVS] functional grant hook disposal: " + ex.Message); }
        }
    }

    private static void RequireUnmodifiedGrantTarget(MethodInfo method)
    {
        var info = DetourManager.GetDetourInfo(method);
        foreach (var detour in info.Detours)
            Require(!detour.IsApplied, "Unreviewed direct functional detour: " + method.Name +
                " / " + detour.Entry?.DeclaringType?.FullName + "." + detour.Entry?.Name);
        foreach (var hook in info.ILHooks)
            Require(!hook.IsApplied, "Unreviewed direct functional IL hook: " + method.Name +
                " / " + hook.ManipulatorMethod?.DeclaringType?.FullName + "." + hook.ManipulatorMethod?.Name);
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
                Ready && AccessoryExecution<Player, Item>.SkipModCallbacks(player, item, phase));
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
        GuardCallback(il, call, 2, AccessoryPhase.Equip);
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
            Ready && AccessoryExecution<Player, Item>.IsScoped(player, item, AccessoryPhase.Functional));
        var ordinary = c.DefineLabel();
        c.Emit(OpCodes.Brfalse, ordinary);
        c.Emit(OpCodes.Ret);
        c.MarkLabel(ordinary);
        GuardCallback(il, call, 3, AccessoryPhase.Functional);
    }
}
