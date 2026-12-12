using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Mono.Cecil;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using MonoMod.RuntimeDetour;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;
using static EquipmentVanitySwitch.Common.Vanity.NativeVanityIL;

namespace EquipmentVanitySwitch.Common.Vanity;

// One coherent armor capability: input/draw, frame, dust, dye and hat
// stacks. No hooks are active for EVS behavior until all five IL edits
// have matched and installed. No item array is rewritten.
internal static class ArmorVanityHooks
{
    private const BindingFlags Methods = BindingFlags.Public | BindingFlags.NonPublic |
        BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
    private static readonly List<ILHook> hooks = new();
    internal static bool Active { get; private set; }
    private static readonly List<ILHook> functionalHooks = new();
    private static bool functionalInstalled, functionalDyesReady;
    internal static bool FunctionalActive => Active && functionalInstalled && functionalDyesReady;

    internal static void Install(Mod mod)
    {
        Uninstall(mod);
        if (hooks.Count != 0 || functionalHooks.Count != 0 || Main.dedServ || !NativeVanityTarget.Ready ||
            ModLoader.HasMod("HiddenVanity") || ModLoader.HasMod("HideVanityAccessories"))
        {
            mod.Logger.Info("[EVS] VII-B3a armor visibility: UNAVAILABLE | client/target/rollback/overlapping visibility mod gate");
            return;
        }
        try
        {
            NativeVanityDye.Bind();
            Add(typeof(Main), "DrawInventory", 0x04f3, typeof(void), EditInventory);
            Add(typeof(Player), "PlayerFrame", 0x0ae8, typeof(void), il => EditEquipOverrides(il, false));
            Add(typeof(Player), "ApplyArmorSoundAndDustChanges", 0x0b03, typeof(void), il => EditEquipOverrides(il, true));
            Add(typeof(Player), "UpdateDyes", 0x09e6, typeof(void), EditDyes);
            Add(typeof(PlayerDrawLayers), "GetHatStacks", 0x4bb3, typeof(int), EditHatStacks,
                typeof(PlayerDrawSet).MakeByRefType(), typeof(int));
            Active = true;
            mod.Logger.Info("[EVS] armor vanity visibility: INSTALLED | 5/5 incoming IL methods");
            InstallFunctional(mod);
        }
        catch (Exception ex)
        {
            Uninstall(mod);
            mod.Logger.Warn("[EVS] VII-B3a armor visibility: UNAVAILABLE | " + ex.GetType().Name + ": " + ex.Message);
        }
    }

    private static void InstallFunctional(Mod mod)
    {
        try
        {
            Require(functionalDyesReady, "Functional armor dye presence shape unavailable");
            AddTo(functionalHooks, typeof(Main), "DrawInventory", 0x04f3, typeof(void), EditFunctionalInventory);
            AddTo(functionalHooks, typeof(Player), "PlayerFrame", 0x0ae8, typeof(void), il => EditFunctionalEquip(il, false));
            AddTo(functionalHooks, typeof(Player), "ApplyArmorSoundAndDustChanges", 0x0b03, typeof(void), il => EditFunctionalEquip(il, true));
            AddTo(functionalHooks, typeof(PlayerDrawLayers), "GetHatStacks", 0x4bb3, typeof(int), EditFunctionalHat,
                typeof(PlayerDrawSet).MakeByRefType(), typeof(int));
            functionalInstalled = true;
            mod.Logger.Info("[EVS] functional armor visibility: INSTALLED");
        }
        catch (Exception ex)
        {
            UninstallFunctional(mod);
            mod.Logger.Warn("[EVS] functional armor visibility: UNAVAILABLE | " + ex.Message);
        }
    }

    private static void UninstallFunctional(Mod mod)
    {
        functionalInstalled = false;
        for (int i = functionalHooks.Count - 1; i >= 0; i--)
        {
            try { functionalHooks[i].Dispose(); functionalHooks.RemoveAt(i); }
            catch (Exception ex) { mod.Logger.Warn("[EVS] functional armor hook disposal: " + ex.Message); }
        }
    }

    private static void Add(Type owner, string name, int row, Type returns,
        ILContext.Manipulator edit, params Type[] parameters) =>
        AddTo(hooks, owner, name, row, returns, edit, parameters);

    private static void AddTo(List<ILHook> destination, Type owner, string name, int row, Type returns,
        ILContext.Manipulator edit, params Type[] parameters)
    {
        MethodInfo method = owner.GetMethod(name, Methods, null, parameters, null);
        Require(method != null && method.ReturnType == returns &&
            method.MetadataToken == (0x06000000 | row), "Armor target signature: " + owner.Name + "." + name);
        destination.Add(new ILHook(method, edit));
    }

    internal static void Uninstall(Mod mod)
    {
        Active = false;
        UninstallFunctional(mod);
        functionalDyesReady = false;
        for (int i = hooks.Count - 1; i >= 0; i--)
        {
            try
            {
                hooks[i].Dispose();
                hooks.RemoveAt(i);
            }
            catch (Exception ex)
            {
                // Keep failed handles for a later unload retry; the shared
                // effective gate is already false, so no EVS behavior.
                mod.Logger.Warn("[EVS] armor hook disposal: " + ex.Message);
            }
        }
        // A failed accessory disposal can leave the shared dye adapter
        // callable even when both effective feature gates are false.
        if (hooks.Count == 0 && !AccessoryVanityHooks.HasInstalledHandles)
            NativeVanityDye.Clear();
    }

    private static readonly string[] equipFields = { "headSlot", "bodySlot", "legSlot" };
    private static readonly string[] playerFields = { "head", "body", "legs" };

    // Exact direct array read. The loaded player must be the receiver.
    private static bool ArmorElement(Instruction read, int index) =>
        read?.OpCode == OpCodes.Ldelem_Ref && Int(read.Previous, index) &&
        read.Previous.Previous?.OpCode == OpCodes.Ldfld &&
        Field(read.Previous.Previous, "Terraria.Player", "armor");

    private static bool OwnEquipRead(Instruction i, int index, string field) =>
        i?.OpCode == OpCodes.Ldfld && Field(i, "Terraria.Item", field) &&
        ArmorElement(i.Previous, index) &&
        i.Previous.Previous.Previous.Previous?.OpCode == OpCodes.Ldarg_0;

    private static bool SkipOnAbsent(Instruction read)
    {
        Instruction value = read.Next;
        Instruction branch = value?.Next;
        if (branch == null)
            return false;
        return (Int(value, 0) && (branch.OpCode == OpCodes.Blt || branch.OpCode == OpCodes.Blt_S ||
            branch.OpCode == OpCodes.Ble || branch.OpCode == OpCodes.Ble_S)) ||
            (Int(value, -1) && (branch.OpCode == OpCodes.Beq || branch.OpCode == OpCodes.Beq_S));
    }

    private static void EditEquipOverrides(ILContext il, bool dust)
    {
        Instruction[] body = il.Body.Instructions.ToArray();
        int limit = dust ? body.Length : Array.IndexOf(body, One(body.Where(i =>
            VoidCall(i, "Terraria.Player", "UpdateVisibleAccessories", true)).ToArray(),
            "PlayerFrame native visible-accessories anchor"));
        var checks = new List<(Instruction read, int slot)>();
        for (int row = 0; row < 3; row++)
        {
            string field = equipFields[row];
            Instruction[] native = body.Take(limit).Where(i => OwnEquipRead(i, row, field)).ToArray();
            Instruction[] vanity = body.Take(limit).Where(i => OwnEquipRead(i, row + 10, field)).ToArray();
            Require(native.Length >= 1 && vanity.Length == 2 &&
                Array.IndexOf(body, native[0]) < Array.IndexOf(body, vanity[0]),
                il.Method.Name + ": expected native source and two vanity equip reads for " + field);
            Instruction condition = vanity[0], assignment = vanity[1];
            Instruction branch = condition.Next?.Next;
            Instruction target = Target(branch);
            Instruction store = assignment.Next;
            bool correctStore = dust
                ? StoreLocal(store) >= 0 && StoreLocal(store) == StoreLocal(native[0].Next)
                : store?.OpCode == OpCodes.Stfld && Field(store, "Terraria.Player", playerFields[row]) &&
                  native[0].Next?.OpCode == OpCodes.Stfld &&
                  Field(native[0].Next, "Terraria.Player", playerFields[row]);
            Require(SkipOnAbsent(condition) && correctStore &&
                target == store.Next && Array.IndexOf(body, assignment) > Array.IndexOf(body, branch),
                il.Method.Name + ": vanity override branch/store changed for " + field);
            // Only replace the condition's value; actual assignment and
            // native functional value are untouched.
            checks.Add((condition, row + 10));
        }
        foreach (var entry in checks)
            EmitEquipGate(il, entry.read, entry.slot);
    }

    // Only modify the first, actual functional appearance assignment, not
    // gameplay armor IDs initialized elsewhere in Player.Update.
    private static void EditFunctionalEquip(ILContext il, bool dust)
    {
        Instruction[] body = il.Body.Instructions.ToArray();
        int limit = dust ? body.Length : Array.IndexOf(body, One(body.Where(i =>
            VoidCall(i, "Terraria.Player", "UpdateVisibleAccessories", true)).ToArray(),
            "Functional armor frame boundary"));
        var reads = new List<(Instruction read, int part)>();
        for (int part = 0; part < 3; part++)
        {
            var native = body.Take(limit).Where(i => OwnEquipRead(i, part, equipFields[part])).ToArray();
            var vanity = body.Take(limit).Where(i => OwnEquipRead(i, part + 10, equipFields[part])).ToArray();
            Require(native.Length >= 1 && vanity.Length == 2 &&
                Array.IndexOf(body, native[0]) < Array.IndexOf(body, vanity[0]),
                "Functional armor appearance source " + part);
            Instruction store = native[0].Next;
            bool valid = dust ? StoreLocal(store) >= 0 && StoreLocal(store) == StoreLocal(vanity[1].Next)
                : store?.OpCode == OpCodes.Stfld && Field(store, "Terraria.Player", playerFields[part]) &&
                    Field(vanity[1].Next, "Terraria.Player", playerFields[part]);
            Require(valid, "Functional armor appearance store " + part);
            reads.Add((native[0], part));
        }
        foreach (var entry in reads) EmitEquipGate(il, entry.read, entry.part);
    }

    private static bool ComparesEquipPresence(Instruction read)
    {
        if (SkipOnAbsent(read))
            return true;
        Instruction value = read.Next, branch = value?.Next;
        return branch != null &&
            ((Int(value, 0) && (branch.OpCode == OpCodes.Bge || branch.OpCode == OpCodes.Bge_S ||
                branch.OpCode == OpCodes.Bgt || branch.OpCode == OpCodes.Bgt_S)) ||
             (Int(value, -1) && (branch.OpCode == OpCodes.Bne_Un || branch.OpCode == OpCodes.Bne_Un_S)));
    }

    private static void EmitEquipGate(ILContext il, Instruction read, int slot)
    {
        var c = new ILCursor(il);
        c.Goto(read, MoveType.After);
        c.Emit(OpCodes.Ldarg_0);
        c.Emit(OpCodes.Ldc_I4, slot);
        c.EmitDelegate<Func<int, Player, int, int>>((original, player, index) =>
            VanityVisibilityRuntime.ShouldHideArmor(player, index) ? -1 : original);
    }

    private static void EditDyes(ILContext il)
    {
        Instruction[] body = il.Body.Instructions.ToArray();
        Instruction call = One(body.Where(i => VoidCall(i, "Terraria.Player", "UpdateItemDye", true,
            "System.Boolean", "System.Boolean", "Terraria.Item", "Terraria.Item")).ToArray(),
            "Native dye-loop call");
        int callIndex = Array.IndexOf(body, call);
        Instruction[] candidates = body.Skip(Math.Max(0, callIndex - 32)).Take(Math.Min(32, callIndex))
            .Where(i => i.OpCode == OpCodes.Ldelem_Ref && Local(i.Previous) >= 0 &&
                Field(i.Previous.Previous, "Terraria.Player", "armor") &&
                i.Previous.Previous.Previous?.OpCode == OpCodes.Ldarg_0).ToArray();
        Instruction element = One(candidates, "Native dye-loop actual armor index");
        int index = Local(element.Previous);
        Require(il.Body.Variables[index].VariableType.FullName == "System.Int32",
            "Native dye-loop index type");
        // Shared row dyes must remain. Only gate direct vanity equip
        // eligibility checks if the initial armor dye path actually has
        // them, and reject unknown direct vanity reads there.
        var early = new List<(Instruction read, int slot)>();
        for (int row = 0; row < 3; row++)
        {
            foreach (Instruction direct in body.Take(callIndex).Where(i => ArmorElement(i, row + 10)))
            {
                Instruction read = direct.Next;
                Require(OwnEquipRead(read, row + 10, equipFields[row]) && ComparesEquipPresence(read),
                    "Unreviewed direct armor vanity dye read: " + (row + 10));
                early.Add((read, row + 10));
            }
        }
        // The existing vanity capability remains usable if new functional
        // armor presence checks do not match. Gate the extension atomically.
        functionalDyesReady = false;
        var functionalEarly = new List<(Instruction read, int slot)>();
        bool supported = true;
        for (int part = 0; part < 3; part++)
        {
            foreach (Instruction direct in body.Take(callIndex).Where(i => ArmorElement(i, part)))
            {
                Instruction read = direct.Next;
                if (!OwnEquipRead(read, part, equipFields[part]) || !ComparesEquipPresence(read))
                    supported = false;
                else functionalEarly.Add((read, part));
            }
        }
        foreach (var entry in early)
            EmitEquipGate(il, entry.read, entry.slot);
        if (supported)
        {
            foreach (var entry in functionalEarly) EmitEquipGate(il, entry.read, entry.slot);
            functionalDyesReady = true;
        }
        var cursor = new ILCursor(il);
        cursor.Goto(call, MoveType.AfterLabel);
        cursor.Emit(OpCodes.Ldloc, il.Body.Variables[index]);
        cursor.EmitDelegate<Action<Player, bool, bool, Item, Item, int>>((player, functional, hidden, item, dye, slot) =>
            NativeVanityDye.Apply(player, functional, hidden, item, dye,
                functional ? VanityVisibilityRuntime.ShouldHideFunctionalArmor(player, slot) :
                    VanityVisibilityRuntime.ShouldHideNativeDye(player, slot),
                functionalArmor: functional && slot >= 0 && slot < 3));
        cursor.Remove();
    }

    private delegate bool HatMismatch(int original, int requested, ref PlayerDrawSet info);

    private static bool HatLocalRead(Instruction read, int index, string field) =>
        read?.OpCode == OpCodes.Ldfld && Field(read, "Terraria.Item", field) &&
        read.Previous?.OpCode == OpCodes.Ldelem_Ref &&
        Local(read.Previous.Previous) == index &&
        read.Previous.Previous.Previous?.OpCode == OpCodes.Ldfld &&
        Field(read.Previous.Previous.Previous, "Terraria.Player", "armor") &&
        read.Previous.Previous.Previous.Previous?.OpCode == OpCodes.Ldfld &&
        Field(read.Previous.Previous.Previous.Previous, "Terraria.DataStructures.PlayerDrawSet", "drawPlayer") &&
        read.Previous.Previous.Previous.Previous.Previous?.OpCode == OpCodes.Ldarg_0;

    private static void EditHatStacks(ILContext il)
    {
        // Actual target 0x4bb3: V_1=0 functional head, then V_1=10
        // vanity head. Both paths use ldloc, not literal array indices.
        // Keep native null/stack/cap checks and the functional path intact.
        Instruction[] body = il.Body.Instructions.ToArray();
        Instruction vanityStore = One(body.Where(i => StoreLocal(i) >= 0 &&
            Int(i.Previous, 10)).ToArray(), "Native vanity hat index assignment");
        int index = StoreLocal(vanityStore), split = Array.IndexOf(body, vanityStore);
        Require(il.Body.Variables[index].VariableType.FullName == "System.Int32" &&
            body.Count(i => StoreLocal(i) == index) == 2 &&
            body.Take(split).Count(i => StoreLocal(i) == index && Int(i.Previous, 0)) == 1,
            "Native functional/vanity hat index lifetime");
        Instruction functionalRead = One(body.Take(split).Where(i => HatLocalRead(i, index, "type")).ToArray(),
            "Native functional hat type");
        Instruction read = One(body.Skip(split + 1).Where(i => HatLocalRead(i, index, "type")).ToArray(),
            "Native vanity hat type");
        Instruction branch = read.Next?.Next, functionalBranch = functionalRead.Next?.Next;
        Instruction target = Target(branch);
        Require(read.Next?.OpCode == OpCodes.Ldarg_1 && functionalRead.Next?.OpCode == OpCodes.Ldarg_1 &&
            branch != null && (branch.OpCode == OpCodes.Bne_Un || branch.OpCode == OpCodes.Bne_Un_S) &&
            functionalBranch != null && (functionalBranch.OpCode == OpCodes.Bne_Un || functionalBranch.OpCode == OpCodes.Bne_Un_S) &&
            Target(functionalBranch) == vanityStore.Previous && target != null &&
            Array.IndexOf(body, target) > Array.IndexOf(body, branch) &&
            body.Skip(Array.IndexOf(body, branch) + 1).Take(Array.IndexOf(body, target) - Array.IndexOf(body, branch) - 1)
                .Count(i => HatLocalRead(i, index, "stack")) == 2,
            "Native hat comparison and stack contribution branches");
        // Stack contains original type and requested type. Replace only
        // the vanity mismatch comparison with equivalent bool plus hide
        // predicate; keep its original native exit target.
        var c = new ILCursor(il);
        c.Goto(branch, MoveType.AfterLabel);
        c.Emit(OpCodes.Ldarg_0);
        c.EmitDelegate<HatMismatch>((int original, int requested, ref PlayerDrawSet info) =>
            original != requested || VanityVisibilityRuntime.ShouldHideArmor(info.drawPlayer, 10));
        branch.OpCode = OpCodes.Brtrue;
    }

    private static void EditFunctionalHat(ILContext il)
    {
        Instruction[] body = il.Body.Instructions.ToArray();
        Instruction vanityStore = One(body.Where(i => StoreLocal(i) >= 0 && Int(i.Previous, 10)).ToArray(),
            "Functional hat boundary");
        int index = StoreLocal(vanityStore), split = Array.IndexOf(body, vanityStore);
        Instruction read = One(body.Take(split).Where(i => HatLocalRead(i, index, "type")).ToArray(),
            "Functional hat source");
        Instruction branch = read.Next?.Next;
        Require(read.Next?.OpCode == OpCodes.Ldarg_1 && branch != null &&
            (branch.OpCode == OpCodes.Bne_Un || branch.OpCode == OpCodes.Bne_Un_S) &&
            Target(branch) == vanityStore.Previous &&
            body.Take(split).Count(i => StoreLocal(i) == index && Int(i.Previous, 0)) == 1,
            "Functional hat comparison and local lifetime");
        var c = new ILCursor(il);
        c.Goto(branch, MoveType.AfterLabel);
        c.Emit(OpCodes.Ldarg_0);
        c.EmitDelegate<HatMismatch>((int original, int requested, ref PlayerDrawSet info) =>
            original != requested || VanityVisibilityRuntime.ShouldHideFunctionalArmor(info.drawPlayer, 0));
        branch.OpCode = OpCodes.Brtrue;
    }

    // A1 identifies the original locals; confirm their types AND actual
    // use in each call before attaching to them. No hardcoded screen position.
    private const int Slot = 96, X = 98, Y = 99, Context = 100;

    private static bool LocalArmorArray(Instruction i)
    {
        if (i?.OpCode != OpCodes.Ldfld || !Field(i, "Terraria.Player", "armor"))
            return false;
        Instruction owner = i.Previous;
        return Call(owner, "Terraria.Main", "get_LocalPlayer") ||
            (owner?.OpCode == OpCodes.Ldelem_Ref &&
             Field(owner.Previous, "Terraria.Main", "myPlayer") &&
             Field(owner.Previous?.Previous, "Terraria.Main", "player"));
    }

    private static Instruction ReadCoordinate(Instruction i, int local)
    {
        if (i?.OpCode == OpCodes.Conv_R4)
            i = i.Previous;
        return Local(i) == local ? i : null;
    }

    private static bool UsesArmorDrawArguments(Instruction call)
    {
        // Position is a real Vector2 constructed from the same two locals.
        // Match the operands, not offsets or a nearby unrelated x/y load.
        Instruction i = call.Previous;
        for (int n = 0; i != null && n < 16; n++, i = i.Previous)
        {
            if (i.OpCode != OpCodes.Newobj || i.Operand is not MethodReference ctor ||
                ctor.DeclaringType.FullName != "Microsoft.Xna.Framework.Vector2" ||
                ctor.Name != ".ctor" || !ctor.Parameters.Select(p => p.ParameterType.FullName)
                    .SequenceEqual(new[] { "System.Single", "System.Single" }))
                continue;
            Instruction y = ReadCoordinate(i.Previous, Y);
            Instruction x = y == null ? null : ReadCoordinate(y.Previous, X);
            if (x != null && Local(x.Previous) == Slot &&
                Local(x.Previous.Previous) == Context && LocalArmorArray(x.Previous.Previous.Previous))
                return true;
        }
        return false;
    }

    private static void EditInventory(ILContext il)
    {
        var variables = il.Body.Variables;
        Require(variables.Count > Context && variables[Slot].VariableType.FullName == "System.Int32" &&
            variables[Context].VariableType.FullName == "System.Int32" &&
            Coordinate(variables[X]) && Coordinate(variables[Y]), "Native armor inventory local types");
        Instruction[] body = il.Body.Instructions.ToArray();
        Instruction start = One(body.Where(i => StoreLocal(i) == Slot && Int(i.Previous, 10)).ToArray(),
            "Armor vanity loop start");
        Instruction end = One(body.Where(i => Local(i.Previous?.Previous) == Slot && Int(i.Previous, 13) &&
            (i.OpCode == OpCodes.Blt || i.OpCode == OpCodes.Blt_S) &&
            Target(i) != null && Array.IndexOf(body, Target(i)) < Array.IndexOf(body, i)).ToArray(),
            "Armor-only vanity loop bound");
        int begin = Array.IndexOf(body, start), finish = Array.IndexOf(body, end);
        int loopTarget = Array.IndexOf(body, Target(end));
        Require(begin < finish && loopTarget > begin && loopTarget < finish, "Armor inventory loop order");
        Instruction[] loop = body.Skip(begin + 1).Take(finish - begin - 1).ToArray();
        Require(loop.Any(i => StoreLocal(i) == Context && Int(i.Previous, 9)),
            "Armor vanity context assignment");
        string[] inputNames = { "OverrideHover", "LeftClick", "RightClick", "MouseHover" };
        var input = new List<Instruction>();
        foreach (string name in inputNames)
            input.Add(One(loop.Where(i => VoidCall(i, "Terraria.UI.ItemSlot", name, false,
                "Terraria.Item[]", "System.Int32", "System.Int32") &&
                Local(i.Previous) == Slot && Local(i.Previous.Previous) == Context &&
                LocalArmorArray(i.Previous.Previous.Previous)).ToArray(),
                "Armor vanity " + name));
        Instruction draw = One(loop.Where(i => VoidCall(i, "Terraria.UI.ItemSlot", "Draw", false,
            "Microsoft.Xna.Framework.Graphics.SpriteBatch", "Terraria.Item[]", "System.Int32",
            "System.Int32", "Microsoft.Xna.Framework.Vector2", "Microsoft.Xna.Framework.Color") &&
            UsesArmorDrawArguments(i)).ToArray(), "Armor vanity draw/position");
        Require(input.All(i => Array.IndexOf(body, i) < Array.IndexOf(body, draw)),
            "Armor vanity input precedes draw");
        // All required sites are established before editing this method.

        foreach (Instruction call in input)
            GuardVoidCall(il, call, 3, c =>
            {
                EmitInventoryArgs(c, il);
                c.EmitDelegate<Func<int, int, float, float, bool>>(NativeVanityButton.BlocksArmorInput);
            });
        var cursor = new ILCursor(il);
        cursor.Goto(draw, MoveType.After);
        EmitInventoryArgs(cursor, il);
        cursor.EmitDelegate<Action<int, int, float, float>>(NativeVanityButton.DrawArmor);
    }

    // Discover the actual functional armor slot loop by operand identity.
    // No assumed local indices or screen offsets for the new loop.
    private readonly record struct ArmorLoop(int Slot, int Context, int X, int Y);
    private static bool ContextMatches(Instruction i, int context) => context < 0 ? Int(i, 8) : Local(i) == context;

    private static bool TryFunctionalDraw(ILContext il, Instruction call, out ArmorLoop loop)
    {
        loop = default;
        if (!VoidCall(call, "Terraria.UI.ItemSlot", "Draw", false,
            "Microsoft.Xna.Framework.Graphics.SpriteBatch", "Terraria.Item[]", "System.Int32",
            "System.Int32", "Microsoft.Xna.Framework.Vector2", "Microsoft.Xna.Framework.Color"))
            return false;
        var variables = il.Body.Variables;
        Instruction i = call.Previous;
        for (int n = 0; i != null && n < 16; n++, i = i.Previous)
        {
            if (i.OpCode != OpCodes.Newobj || i.Operand is not MethodReference ctor ||
                ctor.DeclaringType.FullName != "Microsoft.Xna.Framework.Vector2" || ctor.Name != ".ctor" ||
                !ctor.Parameters.Select(p => p.ParameterType.FullName).SequenceEqual(new[] { "System.Single", "System.Single" }))
                continue;
            Instruction y = i.Previous;
            if (y?.OpCode == OpCodes.Conv_R4) y = y.Previous;
            Instruction x = y?.Previous;
            if (x?.OpCode == OpCodes.Conv_R4) x = x.Previous;
            int yId = Local(y), xId = Local(x), slot = Local(x?.Previous);
            Instruction contextRead = x?.Previous?.Previous;
            int context = Local(contextRead);
            if (slot < 0 || xId < 0 || yId < 0 ||
                slot >= variables.Count || xId >= variables.Count || yId >= variables.Count ||
                variables[slot].VariableType.FullName != "System.Int32" ||
                !Coordinate(variables[xId]) || !Coordinate(variables[yId]) ||
                !LocalArmorArray(contextRead?.Previous) ||
                (context < 0 ? !Int(contextRead, 8) :
                    context >= variables.Count || variables[context].VariableType.FullName != "System.Int32"))
                continue;
            loop = new(slot, context, xId, yId);
            return true;
        }
        return false;
    }

    private static void EditFunctionalInventory(ILContext il)
    {
        Instruction[] body = il.Body.Instructions.ToArray();
        var candidates = new List<(Instruction draw, ArmorLoop loop, Instruction[] input)>();
        // Native functional armor has no RightClick call; vanity armor does.
        // If a supported outer edit adds one, guard it too, never require it.
        string[] names = { "OverrideHover", "LeftClick", "MouseHover" };
        foreach (Instruction draw in body)
        {
            if (!TryFunctionalDraw(il, draw, out var loop)) continue;
            int at = Array.IndexOf(body, draw);
            // The actual loop initializes at armor slot 0 and iterates
            // at least the three armor rows. Reject ambiguous candidates.
            var starts = body.Take(at).Where(i => StoreLocal(i) == loop.Slot && Int(i.Previous, 0)).ToArray();
            var ends = body.Skip(at + 1).Where(i => Local(i.Previous?.Previous) == loop.Slot &&
                (Int(i.Previous, 3) || Int(i.Previous, 10)) &&
                (i.OpCode == OpCodes.Blt || i.OpCode == OpCodes.Blt_S) &&
                Target(i) != null && Array.IndexOf(body, Target(i)) < at).ToArray();
            if (starts.Length == 0 || ends.Length != 1) continue;
            int start = Array.IndexOf(body, starts.Last()), end = Array.IndexOf(body, ends[0]);
            int target = Array.IndexOf(body, Target(ends[0]));
            if (target <= start || target >= at) continue;
            var region = body.Skip(start + 1).Take(end - start - 1).ToArray();
            if (loop.Context >= 0 && !region.Any(i => StoreLocal(i) == loop.Context && Int(i.Previous, 8)))
                continue;
            var input = new List<Instruction>();
            foreach (string name in names)
            {
                var found = region.Where(i => VoidCall(i, "Terraria.UI.ItemSlot", name, false,
                    "Terraria.Item[]", "System.Int32", "System.Int32") &&
                    Local(i.Previous) == loop.Slot && ContextMatches(i.Previous.Previous, loop.Context) &&
                    LocalArmorArray(i.Previous.Previous.Previous) && Array.IndexOf(body, i) < at).ToArray();
                if (found.Length != 1) break;
                input.Add(found[0]);
            }
            if (input.Count != names.Length) continue;
            var rightClick = region.Where(i => VoidCall(i, "Terraria.UI.ItemSlot", "RightClick", false,
                "Terraria.Item[]", "System.Int32", "System.Int32") &&
                Local(i.Previous) == loop.Slot && ContextMatches(i.Previous.Previous, loop.Context) &&
                LocalArmorArray(i.Previous.Previous.Previous) && Array.IndexOf(body, i) < at).ToArray();
            if (rightClick.Length > 1) continue;
            input.AddRange(rightClick);
            candidates.Add((draw, loop, input.ToArray()));
        }
        Require(candidates.Count == 1, "Functional armor inventory draw/input loop (found " + candidates.Count + ")");
        var candidate = candidates[0];
        void Args(ILCursor cursor)
        {
            var v = il.Body.Variables;
            cursor.Emit(OpCodes.Ldloc, v[candidate.loop.Slot]);
            if (candidate.loop.Context < 0) cursor.Emit(OpCodes.Ldc_I4_8);
            else cursor.Emit(OpCodes.Ldloc, v[candidate.loop.Context]);
            cursor.Emit(OpCodes.Ldloc, v[candidate.loop.X]); cursor.Emit(OpCodes.Conv_R4);
            cursor.Emit(OpCodes.Ldloc, v[candidate.loop.Y]); cursor.Emit(OpCodes.Conv_R4);
        }
        foreach (var call in candidate.input)
            GuardVoidCall(il, call, 3, c =>
            {
                Args(c);
                c.EmitDelegate<Func<int, int, float, float, bool>>(NativeVanityButton.BlocksArmorInput);
            });
        var cursor = new ILCursor(il);
        cursor.Goto(candidate.draw, MoveType.After);
        Args(cursor);
        cursor.EmitDelegate<Action<int, int, float, float>>(NativeVanityButton.DrawArmor);
    }

    private static bool Coordinate(VariableDefinition v) =>
        v.VariableType.FullName == "System.Int32" || v.VariableType.FullName == "System.Single";

    private static void EmitInventoryArgs(ILCursor c, ILContext il)
    {
        c.Emit(OpCodes.Ldloc, il.Body.Variables[Slot]);
        c.Emit(OpCodes.Ldloc, il.Body.Variables[Context]);
        c.Emit(OpCodes.Ldloc, il.Body.Variables[X]);
        c.Emit(OpCodes.Conv_R4);
        c.Emit(OpCodes.Ldloc, il.Body.Variables[Y]);
        c.Emit(OpCodes.Conv_R4);
    }
}
