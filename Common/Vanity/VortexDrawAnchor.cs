using System.Collections.Generic;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace EquipmentVanitySwitch.Common.Vanity;

internal static class VortexDrawAnchor
{
    private static bool Reads(Instruction instruction, string owner, string field) =>
        instruction.OpCode == OpCodes.Ldfld && instruction.Operand is FieldReference reference &&
        reference.DeclaringType.FullName == owner && reference.Name == field;

    // Three branches read Player.stealth. Admit exactly one read dominated by
    // the requested armor guard and followed by the native 0.03 floor.
    internal static int Find(IList<Instruction> il, string guard = "setVortex")
    {
        int hit = -1;
        for (int i = 4; i + 4 < il.Count; i++)
        {
            if (!Reads(il[i], "Terraria.Player", "stealth") ||
                !Reads(il[i - 4], "Terraria.Player", guard) ||
                il[i - 3].OpCode.Code is not (Code.Brfalse or Code.Brfalse_S) ||
                il[i - 2].OpCode != OpCodes.Ldarg_0 ||
                !Reads(il[i - 1], "Terraria.DataStructures.PlayerDrawSet", "drawPlayer") ||
                il[i + 1].OpCode.Code is not (Code.Stloc_S or Code.Stloc) ||
                il[i + 2].OpCode.Code is not (Code.Ldloc_S or Code.Ldloc) ||
                il[i + 1].Operand != il[i + 2].Operand || il[i + 3].OpCode != OpCodes.Conv_R8 ||
                il[i + 4].OpCode != OpCodes.Ldc_R8 || il[i + 4].Operand is not double floor || floor != 0.03)
                continue;

            if (hit != -1)
                return -1;

            hit = i;
        }

        return hit;
    }
}
