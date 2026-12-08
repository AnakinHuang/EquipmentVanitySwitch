using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Mono.Cecil;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using Terraria;
using static EquipmentVanitySwitch.Common.Vanity.NativeVanityIL;

namespace EquipmentVanitySwitch.Common.Functional;

// Single original set pass. Never clone effect regions, replace actual
// armor items or write head/body/legs. The selected group reads one
// immutable full vanity triple, all other groups read native fields.
internal static class NativeArmorSetRegions
{
    internal const string Fingerprint="e302f4af0763ef8063c75e1bee40c16c3605b4aec049d93d70eb672a0fae369b";
    internal static bool Prepared {get;private set;}
    internal static string LocalSignature {get;private set;}="";
    internal static void Reset(){Prepared=false;LocalSignature="";}

    internal static void Edit(ILContext il)
    {
        Prepared=false;
        var body=il.Body.Instructions.ToArray();
        Require(!il.Body.HasExceptionHandlers && body.Length==2652 &&
            EquipmentVanitySwitch.Common.Vanity.NativeArgumentLayout.MatchesInstance(il.Method,
                "Terraria.Player","System.Int32"),"Original A1 set layout");
        var indices=body.Select((instruction,index)=>(instruction,index)).ToDictionary(x=>x.instruction,x=>x.index);
        Require(Digest(il,body,indices)==Fingerprint,"A1 normalized full set IL fingerprint");
        var locals=il.Body.Variables.Select(v=>v.VariableType.FullName).ToArray();
        // The edit never reads or writes an original local: it appends one
        // Int32 selection local. The exact target MVID, metadata token,
        // complete normalized IL fingerprint, initialized-local flag and
        // local count identify this original body. Do not gate on a guessed
        // compiler-local type map that is unrelated to the injected stack.
        Require(il.Body.InitLocals && locals.Length==28,"A1 initialized local count");
        LocalSignature=string.Join(";",locals.Select((type,index)=>index+":"+type));

        var reads=new List<(Instruction Instruction,int Group,int Part)>();
        var stores=new List<(Instruction Instruction,int Group)>();
        for(int g=0;g<NativeSetGroupPolicy.Count;g++)
        {
            var region=NativeSetGroupPolicy.At(g);
            Require(region.Start<region.End && region.Start>=3 && region.End<=2635 &&
                (g==0 ? region.Start==3 : NativeSetGroupPolicy.At(g-1).End==region.Start),
                "A1 group interval");
            for(int n=0;n<body.Length;n++)
            {
                var target=Target(body[n]);
                if(target==null) continue;
                int dest=indices[target];
                bool inside=n>=region.Start && n<region.End;
                Require(inside ? dest>region.Start && dest<=region.End :
                    dest<=region.Start || dest>=region.End,"A1 group edge");
            }
            for(int n=region.Start;n<region.End;n++)
            {
                var ins=body[n];
                int part=EquipPart(ins);
                if(part>=0)
                {
                    Require(n>region.Start && InstanceArgument(il,body[n-1])==0,
                        "A1 group receiver");
                    reads.Add((ins,g,part));
                }
                if(ins.OpCode==OpCodes.Stfld && Field(ins,"Terraria.Player","setBonus"))
                    stores.Add((ins,g));
            }
        }
        Require(NativeSetGroupPolicy.Count==54 && reads.Count==247 && stores.Count==66 &&
            body.Count(x=>EquipPart(x)>=0)==reads.Count &&
            body.Count(x=>x.OpCode==OpCodes.Stfld && Field(x,"Terraria.Player","setBonus"))==stores.Count+1 &&
            body.Count(x=>x.OpCode==OpCodes.Ret)==1,"A1 complete group coverage");

        var guarded=new HashSet<Instruction>(reads.Select(x=>x.Instruction).Concat(stores.Select(x=>x.Instruction)));
        Require(body.All(i=>!guarded.Contains(Target(i))),"A1 guarded stack-entry anchors");

        // Widen original short branches before inserting new instructions.
        // Branch operands and original destinations stay unchanged.
        foreach(var ins in body)
            ins.OpCode=ins.OpCode.Code switch
            {
                Code.Br_S=>OpCodes.Br, Code.Brfalse_S=>OpCodes.Brfalse, Code.Brtrue_S=>OpCodes.Brtrue,
                Code.Beq_S=>OpCodes.Beq, Code.Bne_Un_S=>OpCodes.Bne_Un,
                Code.Blt_S=>OpCodes.Blt, Code.Blt_Un_S=>OpCodes.Blt_Un,
                Code.Ble_S=>OpCodes.Ble, Code.Ble_Un_S=>OpCodes.Ble_Un,
                Code.Bgt_S=>OpCodes.Bgt, Code.Bgt_Un_S=>OpCodes.Bgt_Un,
                Code.Bge_S=>OpCodes.Bge, Code.Bge_Un_S=>OpCodes.Bge_Un,
                _=>ins.OpCode
            };

        // A local per invocation prevents another player or nested native
        // call from sharing a selected group. Existing branch labels at
        // group entries deliberately flow through the validation guard.
        var selected=new VariableDefinition(il.Method.Module.TypeSystem.Int32);
        il.Body.Variables.Add(selected);
        var c=new ILCursor(il);
        c.Goto(body[0],MoveType.AfterLabel);
        c.Emit(OpCodes.Ldarg_0);
        c.EmitDelegate<Func<Player,int>>(FunctionalArmorSetRuntime.SelectNativeGroup);
        c.Emit(OpCodes.Stloc,selected);

        for(int g=0;g<NativeSetGroupPolicy.Count;g++)
        {
            var region=NativeSetGroupPolicy.At(g);
            c.Goto(body[region.Start],MoveType.AfterLabel);
            var normal=c.DefineLabel();
            c.Emit(OpCodes.Ldloc,selected);
            c.Emit(OpCodes.Ldc_I4,g);
            c.Emit(OpCodes.Bne_Un,normal);
            c.Emit(OpCodes.Ldarg_0);
            c.Emit(OpCodes.Ldc_I4,g);
            c.EmitDelegate<Func<Player,int,bool>>(FunctionalArmorSetRuntime.BeginNativeGroup);
            c.Emit(OpCodes.Brtrue,normal);
            c.Emit(OpCodes.Ldc_I4_M1);
            c.Emit(OpCodes.Stloc,selected);
            c.MarkLabel(normal);
        }
        foreach(var entry in reads)
        {
            c.Goto(entry.Instruction,MoveType.AfterLabel);
            var normal=c.DefineLabel();
            var done=c.DefineLabel();
            // The original Player reference is on the stack in both paths.
            c.Emit(OpCodes.Ldloc,selected);
            c.Emit(OpCodes.Ldc_I4,entry.Group);
            c.Emit(OpCodes.Bne_Un,normal);
            c.Emit(OpCodes.Ldc_I4,entry.Part);
            c.EmitDelegate<Func<Player,int,int>>(FunctionalArmorSetRuntime.ReadNativeEquip);
            c.Emit(OpCodes.Br,done);
            c.MarkLabel(normal);
            c.Goto(entry.Instruction,MoveType.After);
            c.MarkLabel(done);
        }
        foreach(var entry in stores)
        {
            c.Goto(entry.Instruction,MoveType.AfterLabel);
            var normal=c.DefineLabel();
            var done=c.DefineLabel();
            // Preserve ordinary setBonus text. Extra text is recorded
            // separately and is never used as a reward identity.
            c.Emit(OpCodes.Ldloc,selected);
            c.Emit(OpCodes.Ldc_I4,entry.Group);
            c.Emit(OpCodes.Bne_Un,normal);
            c.EmitDelegate<Action<Player,string>>(FunctionalArmorSetRuntime.RecordNativeDescription);
            c.Emit(OpCodes.Br,done);
            c.MarkLabel(normal);
            c.Goto(entry.Instruction,MoveType.After);
            c.MarkLabel(done);
        }
        Prepared=true;
    }

    private static int EquipPart(Instruction i)
    {
        if(i.OpCode!=OpCodes.Ldfld || i.Operand is not FieldReference f ||
            f.DeclaringType.FullName!="Terraria.Player" || f.FieldType.FullName!="System.Int32") return -1;
        return f.Name switch {"head"=>0,"body"=>1,"legs"=>2,_=>-1};
    }

    // Normalize Cecil macro forms, branch ordinals, invariant numeric
    // operands and actual member signatures. Never rely on raw incoming
    // byte offsets. Any unrecognized operand refuses the native group.
    private static string Digest(ILContext il,Instruction[] body,Dictionary<Instruction,int> indices)
    {
        string Number(int n)=>n.ToString(CultureInfo.InvariantCulture);
        var lines=new string[body.Length];
        for(int n=0;n<body.Length;n++)
        {
            var i=body[n];
            string op=i.OpCode.Name,arg="";
            if(Target(i) is Instruction target)
            {
                if(op.EndsWith(".s",StringComparison.Ordinal)) op=op[..^2];
                arg="@"+Number(indices[target]);
            }
            else if(op.StartsWith("ldarg",StringComparison.Ordinal))
            {
                int index=InstanceArgument(il,i);
                Require(index>=0,"A1 argument identity");
                op="ldarg";arg=Number(index);
            }
            else if(op.StartsWith("ldloc",StringComparison.Ordinal) || op.StartsWith("stloc",StringComparison.Ordinal))
            {
                int index=i.Operand is VariableDefinition v?v.Index:
                    op.StartsWith("ldloc",StringComparison.Ordinal)?Local(i):StoreLocal(i);
                Require(index>=0,"A1 local identity");
                op=op.Split('.')[0];arg=Number(index);
            }
            else if(op.StartsWith("ldc.i4",StringComparison.Ordinal))
            {
                int value=i.Operand is int x?x:i.Operand is sbyte y?y:
                    op=="ldc.i4.m1"?-1:int.Parse(op.Split('.').Last(),CultureInfo.InvariantCulture);
                op="ldc.i4";arg=Number(value);
            }
            else if(i.Operand is float f) arg=Number(BitConverter.SingleToInt32Bits(f));
            else if(i.Operand is string s) arg=s;
            else if(i.Operand is MemberReference member) arg=member.FullName;
            else Require(i.Operand==null,"Unrecognized A1 IL operand");
            lines[n]=op+"|"+arg;
        }
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join("\n",lines)))).ToLowerInvariant();
    }
}
