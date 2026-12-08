using System;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace EquipmentVanitySwitch.Common.Vanity;

// Cecil instance bodies have an implicit receiver; MonoMod can instead
// expose a static cloned body with an explicit receiver parameter. Use the
// actual incoming signature, never unconditional Parameter.Index + 1.
internal static class NativeArgumentLayout
{
    internal static int Count(MethodDefinition method) =>
        method.Parameters.Count + (method.HasThis ? 1 : 0);

    internal static ParameterDefinition ParameterAt(MethodDefinition method, int physical)
    {
        if (physical < 0 || physical >= Count(method))
            throw new ArgumentOutOfRangeException(nameof(physical));
        if (method.HasThis && physical == 0)
            return method.Body.ThisParameter;
        return method.Parameters[physical - (method.HasThis ? 1 : 0)];
    }

    internal static int Read(MethodDefinition method, Instruction instruction)
    {
        if (instruction == null)
            return -1;
        int physical;
        switch (instruction.OpCode.Code)
        {
            case Code.Ldarg_0: physical = 0; break;
            case Code.Ldarg_1: physical = 1; break;
            case Code.Ldarg_2: physical = 2; break;
            case Code.Ldarg_3: physical = 3; break;
            case Code.Ldarg:
            case Code.Ldarg_S:
                if (instruction.Operand is not ParameterDefinition parameter)
                    return -1;
                if (method.HasThis && ReferenceEquals(parameter, method.Body.ThisParameter))
                    return 0;
                int index = parameter.Index;
                if (index < 0 || index >= method.Parameters.Count ||
                    !ReferenceEquals(parameter, method.Parameters[index]))
                    return -1;
                physical = index + (method.HasThis ? 1 : 0);
                break;
            default: return -1;
        }
        return physical < Count(method) ? physical : -1;
    }

    internal static bool MatchesInstance(MethodDefinition method, string owner, params string[] parameters)
    {
        if (Count(method) != parameters.Length + 1)
            return false;
        if (method.HasThis ? method.DeclaringType.FullName != owner :
            method.Parameters[0].ParameterType.FullName != owner)
            return false;
        for (int i = 0; i < parameters.Length; i++)
            if (ParameterAt(method, i + 1).ParameterType.FullName != parameters[i])
                return false;
        return true;
    }
}
