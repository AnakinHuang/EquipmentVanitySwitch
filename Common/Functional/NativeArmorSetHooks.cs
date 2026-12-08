using System;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using MonoMod.RuntimeDetour;
using Terraria;
using Terraria.ModLoader;
using static EquipmentVanitySwitch.Common.Vanity.NativeVanityIL;

namespace EquipmentVanitySwitch.Common.Functional;

// Independent transactional D2 group. D1/C3 remain installed on an
// unsupported set target. No arbitrary direct gameplay detour admission.
internal static class NativeArmorSetHooks
{
    internal delegate void OrigSet(Player player,int i);
    private delegate void SetDetour(OrigSet orig,Player player,int i);
    internal delegate void OrigLoader(Player player,Item head,Item body,Item legs);
    private delegate void LoaderDetour(OrigLoader orig,Player player,Item head,Item body,Item legs);
    private static readonly List<IDisposable> handles=new();
    private static readonly Dictionary<MethodInfo,MethodBase[]> expected=new();
    private static NativeArmorSetRegion[] regions=Array.Empty<NativeArmorSetRegion>();
    private static SetEquipIds[] ids=Array.Empty<SetEquipIds>();
    private static ulong checkedTick;
    private static bool checkedOnce;
    internal static bool Ready {get;private set;}
    internal static bool HasNativeRegions => Ready && regions.Length>0;

    internal static void Install(Mod mod)
    {
        Uninstall(mod);
        if (handles.Count!=0 || !NativeArmorPieceHooks.Ready) return;
        try
        {
            const BindingFlags flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|
                BindingFlags.Static|BindingFlags.DeclaredOnly;
            var set=typeof(Player).GetMethod("UpdateArmorSets",flags,null,new[]{typeof(int)},null);
            var loader=typeof(ItemLoader).GetMethod("UpdateArmorSet",flags,null,
                new[]{typeof(Player),typeof(Item),typeof(Item),typeof(Item)},null);
            Require(set!=null && !set.IsStatic && set.ReturnType==typeof(void) &&
                set.MetadataToken==0x06000a1f && set.Module.ModuleVersionId==new Guid("8805824b-0d0b-4ae4-a8c3-1512ad3fe91c") &&
                loader!=null && loader.IsStatic && loader.ReturnType==typeof(void) &&
                loader.MetadataToken==0x06001ef8 && loader.Module.ModuleVersionId==set.Module.ModuleVersionId,
                "Native set signatures and target identity");
            var il=set.GetMethodBody()?.GetILAsByteArray();
            Require(il!=null && il.Length>0x1d4d && il[0x1d2b]==0x28 && il[0x1d49]==0x28 &&
                set.Module.ResolveMethod(BitConverter.ToInt32(il,0x1d2c)).Name=="ApplyArmorSoundAndDustChanges" &&
                set.Module.ResolveMethod(BitConverter.ToInt32(il,0x1d4a))==loader,"Original set tail");
            Require(!Applied(set).Any() && !Applied(loader).Any(),"Unreviewed direct set hooks");
            try
            {
                regions=NativeArmorSetRegions.Compile(set);
                ids=regions.Select(r=>r.Ids).ToArray();
                mod.Logger.Info("[EVS] VII-D2 native regions candidate | admitted="+regions.Length+
                    " keys="+string.Join(",",regions.Select(r=>r.Key)));
            }
            catch(Exception ex)
            {
                regions=Array.Empty<NativeArmorSetRegion>(); ids=Array.Empty<SetEquipIds>();
                mod.Logger.Warn("[EVS] VII-D2 native regions UNAVAILABLE | "+ex.GetType().Name+": "+ex.Message);
            }
            handles.Add(new ILHook(loader,EditLoader));
            handles.Add(new Hook(loader,(LoaderDetour)FunctionalArmorSetRuntime.AroundLoader));
            handles.Add(new Hook(set,(SetDetour)FunctionalArmorSetRuntime.AroundSet));
            foreach(var method in new[]{set,loader}) expected.Add(method,Applied(method).ToArray());
            Ready=true;
            mod.Logger.Info("[EVS] VII-D2 set dispatch: INSTALLED | 2 targets; 3 handles; native-region coverage="+regions.Length);
        }
        catch(Exception ex)
        {
            Uninstall(mod);
            mod.Logger.Warn("[EVS] VII-D2 set dispatch: UNAVAILABLE | "+ex.GetType().Name+": "+ex.Message);
        }
    }

    private static IEnumerable<MethodBase> Applied(MethodInfo method)
    {
        var info=DetourManager.GetDetourInfo(method);
        foreach(var h in info.Detours) if(h.IsApplied) yield return h.Entry;
        foreach(var h in info.ILHooks) if(h.IsApplied) yield return h.ManipulatorMethod;
    }

    internal static bool CheckCurrentHooks(bool force=false)
    {
        if(!Ready) return false;
        if(!force && checkedOnce && checkedTick==Main.GameUpdateCount) return true;
        checkedOnce=true; checkedTick=Main.GameUpdateCount;
        try
        {
            Require(expected.All(x=>Applied(x.Key).SequenceEqual(x.Value)),"Set hook chain changed");
            return true;
        }
        catch(Exception ex)
        {
            Ready=false;
            FunctionalArmorSetRuntime.Suspend("hook-chain-changed",ex);
            return false;
        }
    }

    internal static bool TryGrantNative(Player p,SetEquipIds ordinary,SetEquipIds vanity,out string key)
    {
        key=null;
        if(!Ready) return false;
        int index=ArmorSetPolicy.SelectNative(ordinary,vanity,ids);
        if(index<0) return false;
        regions[index].Apply(p);
        key=regions[index].Key;
        return true;
    }

    private static void EditLoader(ILContext il)
    {
        var body=il.Body.Instructions.ToArray();
        Require(!il.Body.HasExceptionHandlers,"Set loader exception regions");
        var mod=body.Where(i=>VoidCall(i,"Terraria.ModLoader.ModItem","UpdateArmorSet",true,"Terraria.Player")).ToArray();
        var global=body.Where(i=>VoidCall(i,"Terraria.ModLoader.GlobalItem","UpdateArmorSet",true,
            "Terraria.Player","System.String")).ToArray();
        Require(mod.Length==3 && global.Length==1 &&
            mod.Concat(global).All(i=>i.OpCode==OpCodes.Callvirt) &&
            body.Count(i=>Call(i,"Terraria.ModLoader.ModItem","IsArmorSet"))==3 &&
            body.Count(i=>Call(i,"Terraria.ModLoader.GlobalItem","IsArmorSet"))==1,
            "Native set predicate/callback counts");
        var targets=new HashSet<Instruction>(mod.Concat(global));
        foreach(var ins in body)
        {
            Require(!targets.Contains(Target(ins)),"Direct set callback branch");
            if(ins.Operand is Instruction[] branches) Require(!branches.Any(targets.Contains),"Set callback switch branch");
            if(ins.Operand is ILLabel[] labels) Require(!labels.Any(l=>targets.Contains(l.Target)),"Set callback label branch");
        }
        foreach(var call in mod)
        {
            var c=new ILCursor(il);
            c.Goto(call,MoveType.AfterLabel);
            c.EmitDelegate<Action<ModItem,Player>>(FunctionalArmorSetRuntime.ModCallback);
            c.Remove();
        }
        foreach(var call in global)
        {
            var c=new ILCursor(il);
            c.Goto(call,MoveType.AfterLabel);
            c.EmitDelegate<Action<GlobalItem,Player,string>>(FunctionalArmorSetRuntime.GlobalCallback);
            c.Remove();
        }
    }

    internal static void Uninstall(Mod mod)
    {
        Ready=false; checkedOnce=false; expected.Clear();
        regions=Array.Empty<NativeArmorSetRegion>(); ids=Array.Empty<SetEquipIds>();
        for(int i=handles.Count-1;i>=0;i--)
        {
            try { handles[i].Dispose(); handles.RemoveAt(i); }
            catch(Exception ex) { mod.Logger.Warn("[EVS] set hook disposal: "+ex.Message); }
        }
    }
}
