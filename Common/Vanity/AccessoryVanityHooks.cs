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
using Terraria.ModLoader.Default;
using static EquipmentVanitySwitch.Common.Vanity.NativeVanityIL;

namespace EquipmentVanitySwitch.Common.Vanity;

// Native accessory capability. Draw calls carry the already computed
// eligibility and actual native geometry; no foreign callback is replayed.
// The native dye loop is shared with the armor group.
internal static class AccessoryVanityHooks
{
    private const BindingFlags Methods = BindingFlags.Public | BindingFlags.NonPublic |
        BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
    private const string Loader = "Terraria.ModLoader.AccessorySlotLoader";
    private const string SlotPlayer = "Terraria.ModLoader.Default.ModAccessorySlotPlayer";
    private const string NativePlayer = "Terraria.Player";
    private static readonly List<ILHook> hooks = new();
    private delegate void DrawSlotCall(AccessorySlotLoader loader, Item[] items, int context,
        int slot, bool disabled, int x, int y, bool skip);
    private static DrawSlotCall drawSlot;
    private static Mod diagnosticsOwner;
    private static byte scopedDomains, drawnDomains, rejectedDomains;
    internal static bool Active { get; private set; }
    internal static bool HasInstalledHandles => hooks.Count != 0;

    [ThreadStatic] private static DrawScope scope;
    private readonly record struct DrawScope(Item[] Items, int Context, int Slot, bool Accepted);
    [ThreadStatic] private static Player pendingPlayer;
    [ThreadStatic] private static Item pendingItem;

    internal static void Install(Mod mod)
    {
        Uninstall(mod);
        if (hooks.Count != 0 || !ArmorVanityHooks.Active || !NativeVanityTarget.Ready)
        {
            mod.Logger.Info("[EVS] VII-B3b accessory visibility: UNAVAILABLE | shared native dye/target gate");
            return;
        }
        try
        {
            var drawMethod = Method(typeof(AccessorySlotLoader), "DrawSlot", 0x1adf, typeof(void),
                typeof(Item[]), typeof(int), typeof(int), typeof(bool), typeof(int), typeof(int), typeof(bool));
            hooks.Add(new ILHook(drawMethod, EditDrawSlot));
            drawSlot = (DrawSlotCall)drawMethod.CreateDelegate(typeof(DrawSlotCall));
            Add(typeof(AccessorySlotLoader), "Draw", 0, typeof(bool), EditDraw,
                typeof(int), typeof(bool), typeof(int), typeof(Microsoft.Xna.Framework.Color));
            Add(typeof(Player), "UpdateVisibleAccessories", 0x0aed, typeof(void), il => EditVisible(il, false));
            Add(typeof(ModAccessorySlotPlayer), "UpdateVisibleVanityAccessories", 0x2e89, typeof(void),
                il => EditVisible(il, true));
            Add(typeof(ModAccessorySlotPlayer), "UpdateDyes", 0, typeof(void), EditModDyes, typeof(bool));
            Add(typeof(Player), "ApplyEquipVanity", 0, typeof(void), EditNativeVanityWrapper, typeof(int), typeof(Item));
            Add(typeof(ModAccessorySlot), "ApplyEquipEffects", 0x2036, typeof(void), EditModVanityCaller);
            Add(typeof(Player), "ApplyEquipVanity", 0x0a19, typeof(void), EditVanityBody, typeof(Item));
            diagnosticsOwner = mod;
            Active = true;
            mod.Logger.Info("[EVS] VII-B3b accessory visibility: INSTALLED | 8/8 incoming IL methods + shared native dye");
        }
        catch (Exception ex)
        {
            Uninstall(mod);
            mod.Logger.Warn("[EVS] VII-B3b accessory visibility: UNAVAILABLE | " + ex.GetType().Name + ": " + ex.Message);
        }
    }

    private static MethodInfo Method(Type owner, string name, int row, Type returns, params Type[] parameters)
    {
        MethodInfo result = owner.GetMethod(name, Methods, null, parameters, null);
        Require(result != null && result.ReturnType == returns &&
            (row == 0 || result.MetadataToken == (0x06000000 | row)), "Accessory signature: " + owner.Name + "." + name);
        return result;
    }

    private static void Add(Type owner, string name, int row, Type returns,
        ILContext.Manipulator edit, params Type[] parameters) =>
        hooks.Add(new ILHook(Method(owner, name, row, returns, parameters), edit));

    internal static void Uninstall(Mod mod)
    {
        Active = false;
        diagnosticsOwner = null;
        scopedDomains = drawnDomains = rejectedDomains = 0;
        scope = default;
        pendingPlayer = null;
        pendingItem = null;
        for (int i = hooks.Count - 1; i >= 0; i--)
        {
            try { hooks[i].Dispose(); hooks.RemoveAt(i); }
            catch (Exception ex) { mod.Logger.Warn("[EVS] accessory hook disposal: " + ex.Message); }
        }
        if (hooks.Count == 0)
            drawSlot = null;
    }

    private static bool DrawCall(Instruction i) => VoidCall(i, Loader, "DrawSlot", true,
        "Terraria.Item[]", "System.Int32", "System.Int32", "System.Boolean",
        "System.Int32", "System.Int32", "System.Boolean");

    private static bool NativeContext(ILContext il, Instruction call, int context, bool modded)
    {
        // Exact last operands: disabled, x, y, default skip=false.
        Instruction skip = call.Previous, y = skip?.Previous, x = y?.Previous, disabled = x?.Previous;
        if (!Int(skip, 0) || Local(y) < 0 || Local(x) < 0 || Local(disabled) < 0)
            return false;
        Instruction add = disabled.Previous;
        if (add?.OpCode != OpCodes.Add)
            return false;
        // Native array offset uses dye.Length; Mod uses the current
        // player's SlotCount. Inspect the real context argument and index.
        Instruction offset = add.Previous;
        if (modded)
        {
            return Call(offset, SlotPlayer, "get_SlotCount") && Local(offset.Previous) >= 0 &&
                InstanceArgument(il, offset.Previous.Previous) == 3 &&
                Int(offset.Previous.Previous.Previous, context) &&
                Field(offset.Previous.Previous.Previous.Previous, SlotPlayer, "exAccessorySlot");
        }
        if (offset?.OpCode == OpCodes.Conv_I4)
            offset = offset.Previous;
        return offset?.OpCode == OpCodes.Ldlen && Field(offset.Previous, NativePlayer, "dye") &&
            Call(offset.Previous.Previous, Loader, "get_Player") &&
            InstanceArgument(il, offset.Previous.Previous.Previous) == 3 &&
            Int(offset.Previous.Previous.Previous.Previous, context) &&
            Field(offset.Previous.Previous.Previous.Previous.Previous, NativePlayer, "armor");
    }

    private static int ConflictLocal(Instruction call, out int aggregate)
    {
        aggregate = -1;
        Instruction branch = call.Next, first = branch?.Next, second = first?.Next,
            third = second?.Next, fourth = third?.Next;
        // Functional false branch goes directly to the next predicate;
        // vanity false branch joins after an explicit unconditional jump
        // from the true path (actual target IL_0046 -> IL_008c).
        Instruction next = fourth?.Next, join = Target(branch);
        bool sameJoin = next != null && join != null && (join == next ||
            ((next.OpCode == OpCodes.Br || next.OpCode == OpCodes.Br_S) && Target(next) == join));
        Require(branch != null && (branch.OpCode == OpCodes.Brfalse || branch.OpCode == OpCodes.Brfalse_S) &&
            Int(first, 1) && Int(third, 1) && StoreLocal(second) >= 0 && StoreLocal(fourth) >= 0 &&
            sameJoin, "Native shared-slot conflict branch changed");
        aggregate = StoreLocal(second);
        return StoreLocal(fourth);
    }

    private static void EditDraw(ILContext il)
    {
        Instruction[] body = il.Body.Instructions.ToArray();
        Instruction[] calls = body.Where(DrawCall).ToArray();
        Require(calls.Length == 6, "Expected six native DrawSlot callsites");
        Instruction native = One(calls.Where(i => NativeContext(il, i, 11, false)).ToArray(), "Native accessory vanity draw");
        Instruction modded = One(calls.Where(i => NativeContext(il, i, -11, true)).ToArray(), "Mod accessory vanity draw");
        var conflicts = body.Where(i => Call(i, SlotPlayer, "SharedSlotHasLoadoutConflict") &&
            i.Operand is MethodReference m && m.ReturnType.FullName == "System.Boolean" &&
            m.Parameters.Select(p => p.ParameterType.FullName).SequenceEqual(new[]{"System.Int32","System.Boolean"})).ToArray();
        Require(conflicts.Length == 2, "Expected native functional and vanity conflict branches");
        Instruction functionalConflict = One(conflicts.Where(i => Int(i.Previous, 0)).ToArray(), "Functional conflict branch");
        Instruction vanityConflict = One(conflicts.Where(i => Int(i.Previous, 1)).ToArray(), "Vanity conflict branch");
        int functional = ConflictLocal(functionalConflict, out int aggregate1);
        int vanity = ConflictLocal(vanityConflict, out int aggregate2);
        Require(aggregate1 == aggregate2 && functional != vanity && vanity != aggregate1 &&
            il.Body.Variables[vanity].VariableType.FullName == "System.Boolean" &&
            Array.IndexOf(body, vanityConflict) < Array.IndexOf(body, modded) &&
            body.Take(Array.IndexOf(body, functionalConflict)).Any(i => StoreLocal(i) == vanity && Int(i.Previous, 0)),
            "Vanity-specific conflict local");
        // Native DrawSlot still gets exactly its original arguments. Only
        // the extra EVS context knows the native vanity conflict result.
        WrapDraw(il, native, -1);
        WrapDraw(il, modded, vanity);
    }

    private static void WrapDraw(ILContext il, Instruction call, int conflict)
    {
        var c = new ILCursor(il);
        c.Goto(call, MoveType.AfterLabel);
        if (conflict < 0)
            c.Emit(OpCodes.Ldc_I4_0);
        else
            c.Emit(OpCodes.Ldloc, il.Body.Variables[conflict]);
        c.EmitDelegate<Action<AccessorySlotLoader, Item[], int, int, bool, int, int, bool, bool>>(DrawWithScope);
        c.Remove();
    }

    private static void DrawWithScope(AccessorySlotLoader loader, Item[] items, int context,
        int slot, bool disabled, int x, int y, bool skip, bool conflict)
    {
        DrawScope old = scope;
        scope = new DrawScope(items, context, slot, Active && !disabled && !skip && !conflict);
        try
        {
            if (scope.Accepted)
                ReportOnce(ref scopedDomains, context, "eligible native DrawSlot scope");
            drawSlot(loader, items, context, slot, disabled, x, y, skip);
        }
        finally { scope = old; }
    }

    private static bool MatchesScope(Item[] items, int context, int slot) =>
        Active && scope.Accepted && ReferenceEquals(scope.Items, items) &&
        scope.Context == context && scope.Slot == slot;

    private static bool BlockInput(bool original, Item[] items, int context, int slot, int x, int y) =>
        original || (MatchesScope(items, context, slot) &&
            NativeVanityButton.BlocksAccessoryInput(items, context, slot, true, x, y));

    private static void ReportOnce(ref byte mask, int context, string detail)
    {
        byte bit = context == 11 ? (byte)1 : context == -11 ? (byte)2 : (byte)0;
        if (bit == 0 || (mask & bit) != 0) return;
        mask |= bit;
        diagnosticsOwner?.Logger.Info("[EVS] VII-B3-r2 accessory draw | " +
            (context == 11 ? "native" : "mod") + " | " + detail);
    }

    private static void DrawButton(Item[] items, int context, int slot, int x, int y)
    {
        if (!MatchesScope(items, context, slot)) return;
        if (NativeVanityButton.DrawAccessory(items, context, slot, true, x, y))
            ReportOnce(ref drawnDomains, context, "visibility button rendered");
        else
            ReportOnce(ref rejectedDomains, context, "slot control not eligible (config/identity/provider/owner)");
    }

    private static void EditDrawSlot(ILContext il)
    {
        Require(NativeArgumentLayout.MatchesInstance(il.Method, Loader, "Terraria.Item[]",
            "System.Int32", "System.Int32", "System.Boolean", "System.Int32", "System.Int32",
            "System.Boolean"), "Native DrawSlot incoming physical signature");
        Instruction[] body = il.Body.Instructions.ToArray();
        Instruction redirect = One(body.Where(i => VoidCall(i, Loader, "DrawRedirect", true, "Terraria.Item[]",
            "System.Int32", "System.Int32", "Microsoft.Xna.Framework.Vector2", "System.Boolean")).ToArray(),
            "Native DrawRedirect");
        Instruction ctor = redirect.Previous?.Previous;
        Require(Local(redirect.Previous) >= 0 && ctor?.OpCode == OpCodes.Newobj &&
            ctor.Operand is MethodReference m && m.DeclaringType.FullName == "Microsoft.Xna.Framework.Vector2" &&
            m.Parameters.Select(p => p.ParameterType.FullName).SequenceEqual(new[]{"System.Single","System.Single"}),
            "Native DrawSlot position");
        Instruction y = ctor.Previous;
        if (y?.OpCode == OpCodes.Conv_R4) y = y.Previous;
        Instruction x = y?.Previous;
        if (x?.OpCode == OpCodes.Conv_R4) x = x.Previous;
        int xLocal = Local(x);
        Require(InstanceArgument(il, y) == 6 && xLocal >= 0 &&
            il.Body.Variables[xLocal].VariableType.FullName == "System.Int32" &&
            InstanceArgument(il, x.Previous) == 3 && InstanceArgument(il, x.Previous.Previous) == 2 &&
            InstanceArgument(il, x.Previous.Previous.Previous) == 1 &&
            InstanceArgument(il, x.Previous.Previous.Previous.Previous) == 0,
            "Native DrawRedirect actual arguments | HasThis=" + il.Method.HasThis +
            " params=" + il.Method.Parameters.Count + " y=" + InstanceArgument(il, y) +
            " xLocal=" + xLocal + " preceding=" +
            string.Join(",", new[] { x?.Previous, x?.Previous?.Previous, x?.Previous?.Previous?.Previous,
                x?.Previous?.Previous?.Previous?.Previous }.Select(i => InstanceArgument(il, i))));
        Instruction xStore = One(body.Where(i => StoreLocal(i) == xLocal &&
            i.Previous?.OpCode == OpCodes.Sub).ToArray(), "Native slot x computation");
        int start = Array.IndexOf(body, xStore);
        Require(body.Take(start).Reverse().Take(18).Any(i => Field(i, Loader, "slotDrawLoopCounter")),
            "Native slot counter anchor");
        Instruction skip = One(body.Where(i => InstanceArgument(il, i) == 7 &&
            i.Next != null && (i.Next.OpCode == OpCodes.Brtrue || i.Next.OpCode == OpCodes.Brtrue_S)).ToArray(),
            "Native DrawSlot skipCheck");
        int skipIndex = Array.IndexOf(body, skip);
        Require(skipIndex > start && skipIndex < Array.IndexOf(body, redirect),
            "Native skipCheck after position and before draw");

        var c = new ILCursor(il);
        c.Goto(skip, MoveType.After);
        DrawArgs(c, il, xLocal);
        c.EmitDelegate<Func<bool, Item[], int, int, int, int, bool>>(BlockInput);
        c.Goto(redirect, MoveType.After);
        DrawArgs(c, il, xLocal);
        c.EmitDelegate<Action<Item[], int, int, int, int>>(DrawButton);
    }

    private static void DrawArgs(ILCursor c, ILContext il, int x)
    {
        for (int i = 1; i <= 3; i++) EmitInstanceArgument(c, il, i);
        c.Emit(OpCodes.Ldloc, il.Body.Variables[x]);
        EmitInstanceArgument(c, il, 6);
    }

    private static void EditVisible(ILContext il, bool modded)
    {
        Instruction call = One(il.Body.Instructions.Where(i => VoidCall(i, NativePlayer,
            "UpdateVisibleAccessory", true, "System.Int32", "Terraria.Item", "System.Boolean") &&
            Int(i.Previous, modded ? 1 : 0)).ToArray(), "Native vanity visible contribution");
        // Both exact callsites are inside the existing native eligibility
        // and visual-compatibility branch. Do not rerun either predicate.
        Instruction[] body = il.Body.Instructions.ToArray();
        int position = Array.IndexOf(body, call);
        // The incompatible branch must actually skip this call, not just
        // appear somewhere earlier in a modified method.
        Instruction compatibility = One(body.Take(position).Where(i =>
            Call(i, NativePlayer, "ItemIsVisuallyIncompatible") &&
            i.Next != null && (i.Next.OpCode == OpCodes.Brtrue || i.Next.OpCode == OpCodes.Brtrue_S) &&
            Array.IndexOf(body, Target(i.Next)) > position).ToArray(), "Native vanity visual-compatibility branch");
        Require(body.Take(Array.IndexOf(body, compatibility)).Any(i => Call(i, modded ? Loader : NativePlayer,
            modded ? "ModdedIsSpecificItemSlotUnlockedAndUsable" : "IsItemSlotUnlockedAndUsable") &&
            (!modded || Int(i.Previous, 1)) && i.Next != null &&
            (i.Next.OpCode == OpCodes.Brfalse || i.Next.OpCode == OpCodes.Brfalse_S) &&
            Array.IndexOf(body, Target(i.Next)) > position),
            "Native vanity eligibility branch");
        // Keep the original native predicate instruction. Observe its
        // boolean result and reload the exact already-selected item only
        // through the verified local/array access chain.
        var c = new ILCursor(il);
        Instruction itemRead = compatibility.Previous;
        Instruction indexRead = modded ? itemRead?.Previous : call.Previous?.Previous?.Previous;
        int traceIndex = Local(indexRead);
        bool traceShape = traceIndex >= 0 && il.Body.Variables[traceIndex].VariableType.FullName == "System.Int32" &&
            (modded
                ? itemRead?.OpCode == OpCodes.Ldelem_Ref &&
                  Field(indexRead?.Previous, SlotPlayer, "exAccessorySlot") &&
                  InstanceArgument(il, indexRead?.Previous?.Previous) == 0 &&
                  Call(indexRead?.Previous?.Previous?.Previous, "Terraria.ModLoader.ModPlayer", "get_Player") &&
                  InstanceArgument(il, indexRead?.Previous?.Previous?.Previous?.Previous) == 0 &&
                  Local(call.Previous?.Previous?.Previous) == traceIndex
                : Local(itemRead) >= 0 && Local(itemRead) == Local(call.Previous?.Previous) &&
                  InstanceArgument(il, itemRead?.Previous) == 0);
        if (traceShape && CompatibilitySignature(compatibility))
        {
            c.Goto(compatibility, MoveType.After);
            c.EmitDelegate<Func<bool>>(VanityVisualTrace.IsActive);
            var done = c.DefineLabel();
            c.Emit(OpCodes.Brfalse, done);
            c.Emit(OpCodes.Ldarg_0);
            if (modded)
            {
                c.Emit(OpCodes.Call, (MethodReference)indexRead.Previous.Previous.Previous.Operand);
                c.Emit(OpCodes.Ldarg_0);
                c.Emit(OpCodes.Ldfld, (FieldReference)indexRead.Previous.Operand);
                c.Emit(OpCodes.Ldloc, il.Body.Variables[traceIndex]);
                c.Emit(OpCodes.Ldelem_Ref);
            }
            else c.Emit(OpCodes.Ldloc, il.Body.Variables[Local(itemRead)]);
            c.Emit(OpCodes.Ldloc, il.Body.Variables[traceIndex]);
            c.Emit(OpCodes.Ldc_I4, modded ? 1 : 0);
            c.EmitDelegate<Func<bool, Player, Item, int, bool, bool>>(ObserveCompatibility);
            c.MarkLabel(done);
        }

        c.Goto(call, MoveType.AfterLabel);
        c.EmitDelegate<Action<Player, int, Item, bool>>(Visible);
        c.Remove();
    }

    private static bool CompatibilitySignature(Instruction call) =>
        call.Operand is MethodReference m && m.HasThis &&
        m.ReturnType.FullName == "System.Boolean" &&
        m.Parameters.Count == 1 && m.Parameters[0].ParameterType.FullName == "Terraria.Item";

    private static bool ObserveCompatibility(bool incompatible, Player player, Item item, int index, bool modded)
    {
        VanityVisualTrace.Record(player, item, index, modded, incompatible ? "native-incompatible" : "native-compatible");
        return incompatible;
    }

    private static void Visible(Player player, int index, Item item, bool modded)
    {
        bool hidden = VanityVisibilityRuntime.ShouldHideAccessory(player, index, item, modded);
        VanityVisualTrace.Record(player, item, index, modded, hidden ? "visible-hidden-before" : "visible-native-before");
        if (hidden)
        {
            // Native functional-hide path uses this same hook with true.
            // Preserve ModItem/GlobalItem notification exactly once;
            // arbitrary foreign visuals remain outside our control.
            ItemLoader.UpdateVisibleAccessory(item, player, true);
        }
        else player.UpdateVisibleAccessory(index, item, modded);
        VanityVisualTrace.Record(player, item, index, modded, hidden ? "visible-hidden-after" : "visible-native-after");
    }

    private static void EditModDyes(ILContext il)
    {
        Instruction[] body = il.Body.Instructions.ToArray();
        Instruction call = One(body.Where(i => VoidCall(i, NativePlayer, "UpdateItemDye", true,
            "System.Boolean", "System.Boolean", "Terraria.Item", "Terraria.Item")).ToArray(), "Mod dye contribution");
        Instruction itemRead = One(body.Take(Array.IndexOf(body, call)).Where(i =>
            i.OpCode == OpCodes.Ldelem_Ref && Local(i.Previous) >= 0 &&
            Field(i.Previous.Previous, SlotPlayer, "exAccessorySlot")).ToArray(), "Mod dye actual vanity index");
        int index = Local(itemRead.Previous);
        Require(il.Body.Variables[index].VariableType.FullName == "System.Int32" &&
            body.Take(Array.IndexOf(body, call)).Any(i => Call(i, Loader, "ModdedIsSpecificItemSlotUnlockedAndUsable")),
            "Mod dye native eligibility and index");
        var c = new ILCursor(il);
        c.Goto(call, MoveType.AfterLabel);
        c.Emit(OpCodes.Ldloc, il.Body.Variables[index]);
        EmitInstanceArgument(c, il, 1);
        c.EmitDelegate<Action<Player, bool, bool, Item, Item, int, bool>>(Dye);
        c.Remove();
    }

    private static void Dye(Player player, bool functional, bool hidden, Item item, Item dye, int index, bool social)
    {
        bool evsHidden = Active && !functional && VanityVisibilityRuntime.ShouldHideModDye(player, index, item, social);
        if (evsHidden && player.TryGetModPlayer(out VanityPreferencePlayer state))
            state.MarkHiddenModDye(index);
        if (social && !functional)
            VanityVisualTrace.Record(player, item, index, true, evsHidden ? "dye-hidden" : "dye-native");
        NativeVanityDye.Apply(player, functional, hidden, item, dye, evsHidden);
    }

    private static void EditNativeVanityWrapper(ILContext il)
    {
        Instruction call = One(il.Body.Instructions.Where(i => VoidCall(i, NativePlayer,
            "ApplyEquipVanity", true, "Terraria.Item") && InstanceArgument(il, i.Previous) == 2 &&
            InstanceArgument(il, i.Previous.Previous) == 0).ToArray(), "Indexed native vanity wrapper");
        var c = new ILCursor(il);
        c.Goto(call, MoveType.AfterLabel);
        EmitInstanceArgument(c, il, 1);
        c.EmitDelegate<Action<Player, Item, int>>((player, item, index) =>
            ApplyScoped(player, item, VanityVisibilityRuntime.ShouldHideAccessory(player, index, item, false)));
        c.Remove();
    }

    private static void EditModVanityCaller(ILContext il)
    {
        Instruction call = One(il.Body.Instructions.Where(i => VoidCall(i, NativePlayer, "ApplyEquipVanity",
            true, "Terraria.Item") && Call(i.Previous, "Terraria.ModLoader.ModAccessorySlot", "get_VanityItem") &&
            InstanceArgument(il, i.Previous.Previous) == 0 &&
            Call(i.Previous.Previous.Previous, "Terraria.ModLoader.ModAccessorySlot", "get_Player"))
            .ToArray(), "Base Mod vanity effect call");
        var c = new ILCursor(il);
        c.Goto(call, MoveType.AfterLabel);
        c.Emit(OpCodes.Ldarg_0);
        c.EmitDelegate<Action<Player, Item, ModAccessorySlot>>(ApplyModScoped);
        c.Remove();
    }

    private static void ApplyModScoped(Player player, Item item, ModAccessorySlot slot)
    {
        bool hide = Active && slot != null && player != null &&
            ReferenceEquals(Main.CurrentPlayer, player) &&
            player.TryGetModPlayer(out ModAccessorySlotPlayer slots) &&
            slot.Type >= 0 && slot.Type < slots.LoadedSlotCount && slot.Type < slots.SlotCount &&
            player.TryGetModPlayer(out VanityPreferencePlayer state) &&
            state.WasHiddenModDye(slot.Type + slots.SlotCount) &&
            VanityVisibilityRuntime.ShouldHideAccessory(player, slot.Type + slots.SlotCount, item, true);
        ApplyScoped(player, item, hide);
    }

    private static void ApplyScoped(Player player, Item item, bool hide)
    {
        Player previousPlayer = pendingPlayer;
        Item previousItem = pendingItem;
        pendingPlayer = hide ? player : null;
        pendingItem = hide ? item : null;
        try { player.ApplyEquipVanity(item); }
        finally { pendingPlayer = previousPlayer; pendingItem = previousItem; }
    }

    private static bool TakeScope(Player player, Item item)
    {
        bool hide = Active && pendingPlayer != null && pendingItem != null &&
            ReferenceEquals(pendingPlayer, player) && ReferenceEquals(pendingItem, item);
        pendingPlayer = null;
        pendingItem = null;
        return hide;
    }

    private static void EditVanityBody(ILContext il)
    {
        Instruction[] body = il.Body.Instructions.ToArray();
        Instruction wings = One(body.Where(i => i.OpCode == OpCodes.Stfld && Field(i, NativePlayer, "wings") &&
            Field(i.Previous, "Terraria.Item", "wingSlot") &&
            InstanceArgument(il, i.Previous.Previous) == 1 &&
            InstanceArgument(il, i.Previous.Previous.Previous) == 0).ToArray(), "Vanity wing visual write");
        Instruction boots = One(body.Where(i => VoidCall(i, NativePlayer, "UpdateBootVisualEffects", true,
            "Terraria.Item") && InstanceArgument(il, i.Previous) == 1 &&
            InstanceArgument(il, i.Previous.Previous) == 0).ToArray(), "Vanity boot visual call");
        Require(body.Count(i => i.OpCode == OpCodes.Stfld && Field(i, NativePlayer, "wings")) == 1 &&
            body.Count(i => VoidCall(i, "Terraria.ModLoader.ItemLoader", "UpdateVanity", false,
                "Terraria.Item", "Terraria.Player")) == 1, "Vanity visual/foreign callback boundary");
        var hidden = new VariableDefinition(il.Method.Module.TypeSystem.Boolean);
        il.Body.Variables.Add(hidden);
        il.Body.InitLocals = true;
        var c = new ILCursor(il);
        c.Goto(body[0], MoveType.Before);
        EmitInstanceArgument(c, il, 0);
        EmitInstanceArgument(c, il, 1);
        c.EmitDelegate<Func<Player, Item, bool>>(TakeScope);
        c.Emit(OpCodes.Stloc, hidden);
        // Both writes/calls consume two stack entries and return no value.
        // Only those native character-visual contributions are suppressed.
        // All other native and foreign work runs exactly once as before.
        GuardVoidCall(il, wings, 2, cursor => cursor.Emit(OpCodes.Ldloc, hidden));
        GuardVoidCall(il, boots, 2, cursor => cursor.Emit(OpCodes.Ldloc, hidden));
    }
}
