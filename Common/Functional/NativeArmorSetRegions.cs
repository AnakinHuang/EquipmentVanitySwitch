using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Terraria;
using CCode = Mono.Cecil.Cil.Code;
using ROp = System.Reflection.Emit.OpCodes;

namespace EquipmentVanitySwitch.Common.Functional;

// Conservative first native region compiler. Read the installed original
// method, not a per-armor numerical effect catalogue. Only independent
// three-equality predicates with straight-line additive/monotone rewards
// are admitted. OR/nested predicates, shared cleanup, arbitrary calls,
// local state, direct scalar replacement and visual/owner effects remain
// explicitly unsupported in this batch.
internal sealed record NativeArmorSetRegion(string Key, SetEquipIds Ids, Action<Player> Apply);

internal static class NativeArmorSetRegions
{
    private static readonly HashSet<string> Numeric = new(StringComparer.Ordinal)
    {
        "statManaMax2", "maxMinions", "maxTurrets", "moveSpeed", "manaCost", "pickSpeed",
        "whipRangeMultiplier", "summonerWeaponSpeedBonus", "endurance", "meleeSpeed"
    };
    private static readonly HashSet<string> Flags = new(StringComparer.Ordinal)
    {
        "ashWoodBonus", "noKnockback", "spaceGun", "crimsonRegen", "anglerSetSpawnReduction",
        "cactusThorns", "ammoCost80", "ammoCost75", "onHitRegen", "onHitPetal", "frostBurn"
    };
    private static readonly HashSet<string> DamageGetters = new(StringComparer.Ordinal)
    {
        "get_allDamage", "get_meleeDamage", "get_rangedDamage", "get_magicDamage",
        "get_minionDamage", "get_throwingDamage"
    };
    private static readonly HashSet<string> FloatGetters = new(StringComparer.Ordinal)
    {
        "get_allCrit", "get_meleeCrit", "get_rangedCrit", "get_magicCrit", "get_throwingCrit",
        "get_meleeSpeed"
    };

    internal static NativeArmorSetRegion[] Compile(MethodInfo installed)
    {
        var location = installed.DeclaringType.Assembly.Location;
        if (string.IsNullOrEmpty(location)) throw new InvalidOperationException("Installed assembly path unavailable");
        using var target = AssemblyDefinition.ReadAssembly(location);
        if (target.MainModule.Mvid != installed.Module.ModuleVersionId)
            throw new InvalidOperationException("Installed set assembly identity mismatch");
        var method = target.MainModule.GetType("Terraria.Player").Methods.Single(m =>
            m.MetadataToken.ToInt32() == installed.MetadataToken && m.Name == "UpdateArmorSets");
        if (!method.HasBody || method.Body.HasExceptionHandlers)
            throw new InvalidOperationException("Native set body unavailable");
        var body = method.Body.Instructions.ToArray();
        var indices = body.Select((v,i)=>(v,i)).ToDictionary(x=>x.v,x=>x.i);
        var counts = body.Where(i=>i.OpCode.Code==CCode.Ldstr && i.Operand is string key &&
            key.StartsWith("ArmorSetBonus.",StringComparison.Ordinal))
            .GroupBy(i=>(string)i.Operand,StringComparer.Ordinal)
            .ToDictionary(g=>g.Key,g=>g.Count(),StringComparer.Ordinal);
        var result = new List<NativeArmorSetRegion>();
        for (int i=0;i+16<body.Length;i++)
        {
            if (!TryRegion(body,indices,counts,i,out var key,out var ids,out int from,out int to))
                continue;
            // The emitted instructions are the original validated effect
            // body, minus only the native description assignment.
            if (!SafeEffects(body,from,to)) continue;
            var dynamic = new DynamicMethod("EVS_SetRegion_" + i,typeof(void),
                new[]{typeof(Player)},typeof(Player),true);
            var gen = dynamic.GetILGenerator();
            for (int n=from;n<to;n++) Emit(gen,installed.Module,body[n]);
            gen.Emit(ROp.Ret);
            result.Add(new(key,ids,(Action<Player>)dynamic.CreateDelegate(typeof(Action<Player>))));
        }
        // Keep one unambiguous candidate for each equipment tuple.
        // SelectNative also rejects any unexpected duplicate at dispatch.
        return result.ToArray();
    }

    private static bool TryRegion(Instruction[] b, Dictionary<Instruction,int> indices,
        Dictionary<string,int> counts,int start,out string key,out SetEquipIds ids,out int from,out int to)
    {
        key=null; ids=default; from=to=0;
        var fields = new Dictionary<string,int>(StringComparer.Ordinal);
        Instruction join=null;
        for (int k=0;k<3;k++)
        {
            int n=start+4*k;
            if (!Arg(b[n]) || b[n+1].OpCode.Code!=CCode.Ldfld ||
                b[n+1].Operand is not FieldReference f || f.DeclaringType.FullName!="Terraria.Player" ||
                f.Name is not ("head" or "body" or "legs") || f.FieldType.FullName!="System.Int32" ||
                !Int(b[n+2],out int v) || v<0 || !fields.TryAdd(f.Name,v) ||
                b[n+3].OpCode.Code is not (CCode.Bne_Un or CCode.Bne_Un_S) ||
                b[n+3].Operand is not Instruction target || (join!=null && target!=join))
                return false;
            join=target;
        }
        int positive=start+12;
        if (!indices.TryGetValue(join,out to) || to<=positive+4 ||
            !Arg(b[positive]) || b[positive+1].OpCode.Code!=CCode.Ldstr ||
            b[positive+1].Operand is not string name ||
            !counts.TryGetValue(name,out int count) || count!=1 ||
            !Method(b[positive+2],"Terraria.Localization.Language","GetTextValue",1,"System.String") ||
            !Field(b[positive+3],CCode.Stfld,"setBonus","System.String"))
            return false;
        // No external entry to the predicate/body interior; reject any
        // encompassing jump, including an else-chain or nested region.
        for (int n=0;n<b.Length;n++)
        {
            bool Unsafe(Instruction target)
            {
                if (!indices.TryGetValue(target,out int t)) return true;
                bool inside=n>=start && n<to;
                return (!inside && t>start && t<to) ||
                    (n<start && t>=to) ||
                    (inside && (n<positive ? t!=to : true));
            }
            if (b[n].Operand is Instruction dest && Unsafe(dest)) return false;
            if (b[n].Operand is Instruction[] dests && dests.Any(Unsafe)) return false;
        }
        key=name;
        ids=new(fields["head"],fields["body"],fields["legs"]);
        from=positive+4;
        return from<to;
    }

    private static bool SafeEffects(Instruction[] b,int from,int to)
    {
        int n=from;
        while (n<to)
        {
            // Monotone flags only. No dashType, counters, buff deletion,
            // visual state, arbitrary player fields or replacement values.
            if (n+3<=to && Arg(b[n]) && Int(b[n+1],out int flag) && flag==1 &&
                b[n+2].Operand is FieldReference bf && Flags.Contains(bf.Name) &&
                Field(b[n+2],CCode.Stfld,bf.Name,"System.Boolean"))
            { n+=3; continue; }

            if (n+6<=to && Arg(b[n]) && Arg(b[n+1]) &&
                b[n+2].Operand is FieldReference nf && Numeric.Contains(nf.Name) &&
                (nf.FieldType.FullName=="System.Int32" || nf.FieldType.FullName=="System.Single") &&
                Field(b[n+2],CCode.Ldfld,nf.Name,nf.FieldType.FullName) &&
                Constant(b[n+3],nf.FieldType.FullName) &&
                (b[n+4].OpCode.Code is CCode.Add or CCode.Sub) &&
                Field(b[n+5],CCode.Stfld,nf.Name,nf.FieldType.FullName))
            { n+=6; continue; }

            const string defense="Terraria.Player/DefenseStat";
            if (n+6<=to && Arg(b[n]) && Arg(b[n+1]) &&
                Field(b[n+2],CCode.Ldfld,"statDefense",defense) && Int(b[n+3],out _) &&
                Method(b[n+4],defense,"op_Addition",2,defense) &&
                Field(b[n+5],CCode.Stfld,"statDefense",defense))
            { n+=6; continue; }
            if (n+5<=to && Arg(b[n]) && Arg(b[n+1]) &&
                Field(b[n+2],CCode.Ldfld,"statDefense",defense) &&
                Method(b[n+3],defense,"op_Increment",1,defense) &&
                Field(b[n+4],CCode.Stfld,"statDefense",defense))
            { n+=5; continue; }

            const string stat="Terraria.ModLoader.StatModifier";
            if (n+7<=to && Arg(b[n]) && b[n+1].Operand is MethodReference dg &&
                DamageGetters.Contains(dg.Name) && Method(b[n+1],"Terraria.Player",dg.Name,0,stat+"&") &&
                b[n+2].OpCode.Code==CCode.Dup && TypeOp(b[n+3],CCode.Ldobj,stat) &&
                Constant(b[n+4],"System.Single") &&
                (Method(b[n+5],stat,"op_Addition",2,stat) || Method(b[n+5],stat,"op_Subtraction",2,stat)) &&
                TypeOp(b[n+6],CCode.Stobj,stat))
            { n+=7; continue; }
            if (n+7<=to && Arg(b[n]) && b[n+1].Operand is MethodReference fg &&
                FloatGetters.Contains(fg.Name) && Method(b[n+1],"Terraria.Player",fg.Name,0,"System.Single&") &&
                b[n+2].OpCode.Code==CCode.Dup && b[n+3].OpCode.Code==CCode.Ldind_R4 &&
                Constant(b[n+4],"System.Single") && (b[n+5].OpCode.Code is CCode.Add or CCode.Sub) &&
                b[n+6].OpCode.Code==CCode.Stind_R4)
            { n+=7; continue; }
            return false;
        }
        return n==to && from<to;
    }

    private static bool Arg(Instruction i)=>i.OpCode.Code==CCode.Ldarg_0;
    private static bool Field(Instruction i,CCode code,string name,string type) =>
        i.OpCode.Code==code && i.Operand is FieldReference f && f.DeclaringType.FullName=="Terraria.Player" &&
        f.Name==name && f.FieldType.FullName==type;
    private static bool Method(Instruction i,string owner,string name,int args,string returns) =>
        i.OpCode.Code==CCode.Call && i.Operand is MethodReference m && m.DeclaringType.FullName==owner &&
        m.Name==name && m.Parameters.Count==args && m.ReturnType.FullName==returns;
    private static bool TypeOp(Instruction i,CCode code,string type) =>
        i.OpCode.Code==code && i.Operand is TypeReference t && t.FullName==type;
    private static bool Constant(Instruction i,string type) => type=="System.Int32" ? Int(i,out _) :
        type=="System.Single" && i.OpCode.Code==CCode.Ldc_R4 && i.Operand is float f && float.IsFinite(f);
    private static bool Int(Instruction i,out int value)
    {
        value=i.OpCode.Code switch {
            CCode.Ldc_I4_M1=>-1,CCode.Ldc_I4_0=>0,CCode.Ldc_I4_1=>1,CCode.Ldc_I4_2=>2,
            CCode.Ldc_I4_3=>3,CCode.Ldc_I4_4=>4,CCode.Ldc_I4_5=>5,CCode.Ldc_I4_6=>6,
            CCode.Ldc_I4_7=>7,CCode.Ldc_I4_8=>8,CCode.Ldc_I4_S when i.Operand is sbyte v=>v,
            CCode.Ldc_I4 when i.Operand is int v=>v,_=>int.MinValue};
        return value!=int.MinValue;
    }

    private static void Emit(ILGenerator gen,System.Reflection.Module module,Instruction i)
    {
        if (Int(i,out int value)) { gen.Emit(ROp.Ldc_I4,value); return; }
        switch (i.OpCode.Code)
        {
            case CCode.Ldarg_0: gen.Emit(ROp.Ldarg_0); break;
            case CCode.Ldc_R4: gen.Emit(ROp.Ldc_R4,(float)i.Operand); break;
            case CCode.Ldfld: gen.Emit(ROp.Ldfld,module.ResolveField(((FieldReference)i.Operand).MetadataToken.ToInt32())); break;
            case CCode.Stfld: gen.Emit(ROp.Stfld,module.ResolveField(((FieldReference)i.Operand).MetadataToken.ToInt32())); break;
            case CCode.Call: gen.Emit(ROp.Call,(MethodInfo)module.ResolveMethod(((MethodReference)i.Operand).MetadataToken.ToInt32())); break;
            case CCode.Add: gen.Emit(ROp.Add); break;
            case CCode.Sub: gen.Emit(ROp.Sub); break;
            case CCode.Dup: gen.Emit(ROp.Dup); break;
            case CCode.Ldobj: gen.Emit(ROp.Ldobj,module.ResolveType(((TypeReference)i.Operand).MetadataToken.ToInt32())); break;
            case CCode.Stobj: gen.Emit(ROp.Stobj,module.ResolveType(((TypeReference)i.Operand).MetadataToken.ToInt32())); break;
            case CCode.Ldind_R4: gen.Emit(ROp.Ldind_R4); break;
            case CCode.Stind_R4: gen.Emit(ROp.Stind_R4); break;
            default: throw new InvalidOperationException("Unvalidated native region instruction");
        }
    }
}
