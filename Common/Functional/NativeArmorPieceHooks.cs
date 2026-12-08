using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using Terraria;
using static EquipmentVanitySwitch.Common.Vanity.NativeVanityIL;

namespace EquipmentVanitySwitch.Common.Functional;

// D1 extends the already reviewed incoming GrantArmorBenefits edit.
// Match the exact contiguous original stack-balanced base region from
// C3_original_methods.txt, not raw insertion offsets. If the region is
// missing, leave C3's original edit intact and do not enable D1.
internal static class NativeArmorPieceHooks
{
    internal static bool Prepared { get; private set; }
    internal static bool Ready => Prepared && NativeAccessoryGrantHooks.Ready;
    internal static void Reset() => Prepared = false;

    internal static void Edit(ILContext il)
    {
        Prepared = false;
        var body = il.Body.Instructions.ToArray();
        if (il.Body.HasExceptionHandlers || body.Length < 16 ||
            body.Count(i => i.OpCode == OpCodes.Ret) != 1 || body[^1].OpCode != OpCodes.Ret ||
            !EquipmentVanitySwitch.Common.Vanity.NativeArgumentLayout.MatchesInstance(il.Method,
                "Terraria.Player", "Terraria.Item")) return;

        bool Arg(Instruction i, int a) => InstanceArgument(il, i) == a;
        bool PlayerField(Instruction i, string name, OpCode op) =>
            i.OpCode == op && Field(i, "Terraria.Player", name);
        bool ItemField(Instruction i, string name) =>
            i.OpCode == OpCodes.Ldfld && Field(i, "Terraria.Item", name);

        var matches = new List<int>();
        for (int n = 0; n + 14 < body.Length; n++)
        {
            if (Arg(body[n], 0) && Arg(body[n+1], 0) &&
                PlayerField(body[n+2], "statDefense", OpCodes.Ldfld) &&
                Arg(body[n+3], 1) && ItemField(body[n+4], "defense") &&
                Call(body[n+5], "Terraria.Player/DefenseStat", "op_Addition") &&
                PlayerField(body[n+6], "statDefense", OpCodes.Stfld) &&
                Arg(body[n+7], 0) && Arg(body[n+8], 0) &&
                PlayerField(body[n+9], "lifeRegen", OpCodes.Ldfld) &&
                Arg(body[n+10], 1) && ItemField(body[n+11], "lifeRegen") &&
                body[n+12].OpCode == OpCodes.Add &&
                PlayerField(body[n+13], "lifeRegen", OpCodes.Stfld))
                matches.Add(n);
        }
        if (matches.Count != 1) return;
        int start = matches[0];
        if (start < 3 || start + 15 >= body.Length || !Arg(body[0],1) || !ItemField(body[1],"type") ||
            StoreLocal(body[2]) != 0 || !Arg(body[start+14],1) ||
            !ItemField(body[start+15],"shieldSlot")) return;

        // No branch may enter the middle of the base region or return
        // from the later special body to the pre-base region.
        var middle = new HashSet<Instruction>(body.Skip(start+1).Take(13));
        var before = new HashSet<Instruction>(body.Take(start+14));
        for (int n = 0; n < body.Length; n++)
        {
            bool Forbidden(Instruction target) => target != null &&
                (middle.Contains(target) || (n >= start+14 && before.Contains(target)));
            if (Forbidden(Target(body[n]))) return;
            if (body[n].Operand is Instruction[] targets && targets.Any(Forbidden)) return;
            if (body[n].Operand is ILLabel[] labels && labels.Any(x => Forbidden(x.Target))) return;
        }

        var c = new ILCursor(il);
        var exit = c.DefineLabel();
        c.Goto(body[^1], MoveType.AfterLabel);
        c.MarkLabel(exit);
        var specialTail = c.DefineLabel();
        c.Goto(body[start+14], MoveType.AfterLabel);
        c.MarkLabel(specialTail);
        Emit(c, ArmorPieceExecution<Player,Item>.SkipSpecial);
        c.Emit(OpCodes.Brtrue, exit);

        var baseStart = c.DefineLabel();
        c.Goto(body[start], MoveType.AfterLabel);
        c.MarkLabel(baseStart);
        Emit(c, ArmorPieceExecution<Player,Item>.SkipBase);
        c.Emit(OpCodes.Brtrue, specialTail);

        c.Goto(body[0], MoveType.AfterLabel);
        Emit(c, ArmorPieceExecution<Player,Item>.SuppressRepeatedEntry);
        c.Emit(OpCodes.Brtrue, exit);
        Emit(c, ArmorPieceExecution<Player,Item>.SkipSpecial);
        c.Emit(OpCodes.Brtrue, baseStart);
        Prepared = true;
    }

    private static void Emit(ILCursor c, Func<Player,Item,bool> predicate)
    {
        c.Emit(OpCodes.Ldarg_0);
        c.Emit(OpCodes.Ldarg_1);
        c.EmitDelegate(predicate);
    }
}
