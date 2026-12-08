using System;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
using MonoMod.Cil;

namespace EquipmentVanitySwitch.Common.Vanity;

// Shared exact-shape helpers. No raw original IL offset is used for insertion.
internal static class NativeVanityIL
{
    internal static bool Field(Instruction i, string owner, string name) =>
        i?.Operand is FieldReference f && f.DeclaringType.FullName == owner && f.Name == name;

    internal static bool Call(Instruction i, string owner, string name) =>
        i != null && (i.OpCode == OpCodes.Call || i.OpCode == OpCodes.Callvirt) &&
        i.Operand is MethodReference m && m.DeclaringType.FullName == owner && m.Name == name;

    internal static bool VoidCall(Instruction i, string owner, string name, bool instance, params string[] types) =>
        Call(i, owner, name) && i.Operand is MethodReference m && m.HasThis == instance &&
        m.ReturnType.FullName == "System.Void" &&
        m.Parameters.Select(p => p.ParameterType.FullName).SequenceEqual(types);

    internal static bool Int(Instruction i, int value)
    {
        if (i == null)
            return false;
        return i.OpCode.Code switch
        {
            Code.Ldc_I4_M1 => value == -1,
            Code.Ldc_I4_0 => value == 0,
            Code.Ldc_I4_1 => value == 1,
            Code.Ldc_I4_2 => value == 2,
            Code.Ldc_I4_3 => value == 3,
            Code.Ldc_I4_4 => value == 4,
            Code.Ldc_I4_5 => value == 5,
            Code.Ldc_I4_6 => value == 6,
            Code.Ldc_I4_7 => value == 7,
            Code.Ldc_I4_8 => value == 8,
            Code.Ldc_I4_S => i.Operand is sbyte s && s == value,
            Code.Ldc_I4 => i.Operand is int n && n == value,
            _ => false
        };
    }

    internal static int Local(Instruction i)
    {
        if (i == null)
            return -1;
        return i.OpCode.Code switch
        {
            Code.Ldloc_0 => 0,
            Code.Ldloc_1 => 1,
            Code.Ldloc_2 => 2,
            Code.Ldloc_3 => 3,
            Code.Ldloc or Code.Ldloc_S => i.Operand is VariableDefinition v ? v.Index : -1,
            _ => -1
        };
    }

    internal static int StoreLocal(Instruction i)
    {
        if (i == null)
            return -1;
        return i.OpCode.Code switch
        {
            Code.Stloc_0 => 0,
            Code.Stloc_1 => 1,
            Code.Stloc_2 => 2,
            Code.Stloc_3 => 3,
            Code.Stloc or Code.Stloc_S => i.Operand is VariableDefinition v ? v.Index : -1,
            _ => -1
        };
    }

    // Physical IL argument index, independent of whether MonoMod has
    // cloned the receiver into an explicit first parameter.
    internal static int InstanceArgument(ILContext il, Instruction i) =>
        NativeArgumentLayout.Read(il.Method, i);

    internal static void EmitInstanceArgument(ILCursor c, ILContext il, int argument)
    {
        Require(argument >= 0 && argument < NativeArgumentLayout.Count(il.Method),
            "Native physical argument outside method signature: " + argument);
        switch (argument)
        {
            case 0: c.Emit(OpCodes.Ldarg_0); break;
            case 1: c.Emit(OpCodes.Ldarg_1); break;
            case 2: c.Emit(OpCodes.Ldarg_2); break;
            case 3: c.Emit(OpCodes.Ldarg_3); break;
            default: c.Emit(OpCodes.Ldarg, NativeArgumentLayout.ParameterAt(il.Method, argument)); break;
        }
    }

    internal static Instruction Target(Instruction branch) => branch?.Operand switch
    {
        ILLabel label => label.Target,
        Instruction instruction => instruction,
        _ => null
    };

    internal static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }

    internal static Instruction One(Instruction[] matches, string message)
    {
        Require(matches.Length == 1, message + " (found " + matches.Length + ")");
        return matches[0];
    }

    // At a verified void call site, the original evaluated arguments remain
    // on the stack. Add a bool guard above them; if true consume exactly
    // those arguments (including this) and skip only that native call.
    internal static void GuardVoidCall(ILContext il, Instruction call, int argumentCount, Action<ILCursor> emitGuard)
    {
        var c = new ILCursor(il);
        c.Goto(call, MoveType.AfterLabel);
        var run = c.DefineLabel();
        var done = c.DefineLabel();
        emitGuard(c);
        c.Emit(OpCodes.Brfalse, run);
        for (int i = 0; i < argumentCount; i++)
            c.Emit(OpCodes.Pop);
        c.Emit(OpCodes.Br, done);
        c.MarkLabel(run);
        c.Goto(call, MoveType.After);
        c.MarkLabel(done);
    }
}
