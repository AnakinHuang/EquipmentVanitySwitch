using System;
using System.Linq;
using Terraria;
using Terraria.ModLoader;
using EquipmentVanitySwitch.Common;
using EquipmentVanitySwitch.Common.Diagnostics;
using EquipmentVanitySwitch.Common.Functional;

internal static class FullFunctionalityRuntimeTests
{
    private static int total,failed;
    private static void Check(bool ok,string name)
    {total++;if(!ok)failed++;Console.WriteLine((ok?"PASS ":"FAIL ")+name);}
    private static readonly AccessoryOptions All=new(true,true,true,true,true,7,250,true,true,true,true,true,true);
    private static readonly ArmorOptions Whole=new(true,true,true,true,true,true,true,true,true);
    private static (Player,EVSServerConfig) Setup()
    {
        var p=new Player();
        for(int i=13;i<20;i++)p.Unlocked[i]=false;
        EquipmentDiagnostics.Local=p;
        NativeAccessoryGrantHooks.Ready=false;NativeAccessoryGrantHooks.Checks=0;
        FunctionalProviderCoverage.Coverage=default;
        FunctionalProviderCoverage.Known=FunctionalProviderCoverage.ArmorKnown=true;
        FunctionalProviderCoverage.ArmorOwned=false;
        Terraria.Main.expertMode=false;
        FullFunctionalityRuntime.Initialize(new Mod());
        return(p,new EVSServerConfig{Options=All,ArmorOptions=Whole});
    }
    private static Item Put(Player p,int i,string name,int type,bool accessory=true)
    {p.Unlocked[i]=true;return p.armor[i]=new Item(name,type,accessory);}
    private static void Slot(Player p,string name,int type,bool hide=false,bool enabled=true)
    {p.Slots.Items.Add(new ModAccessorySlot{FullName="Fixture/"+name,VanityItem=new Item(name,type,type!=0),HideVisuals=hide,Enabled=enabled});}
    private static void Run(Player p,EVSServerConfig c)=>FullFunctionalityRuntime.UpdateEquips(p,c);
    private static int Main()
    {
        var (p,c)=Setup();
        Put(p,10,"A",100,false);Put(p,12,"B",102,true); // ATS does not require armor-part metadata.
        Put(p,13,"N1",103);Put(p,14,"N2",104).expertOnly=true;
        Put(p,15,"Locked",105);p.Unlocked[15]=false;p.Unlocked[16]=true;
        p.hideVisibleAccessory[3]=true;
        Slot(p,"M1",201,true);Slot(p,"Mair",0);Slot(p,"Mdisabled",202,false,false);Slot(p,"M2",203);
        Run(p,c);
        Check(p.Calls.SequenceEqual(new[]{"E:A","P:B","E:B","P:N1","E:N1","F:N1:True","F:N2:False","F:air16:False",
            "P:M1","E:M1","F:M1:True","E:Mair","F:Mair:False","P:M2","E:M2","F:M2:False"}),"ATS order including native and Mod empty functional calls");
        Check(NativeAccessoryGrantHooks.Checks==0 && p.ModCallbacks.Count==p.Calls.Count(x=>x.StartsWith("E:")||x.StartsWith("F:")),
            "Whole native execution does not require selective hooks");
        Check(EquipmentDiagnostics.Pieces==2 && EquipmentDiagnostics.AccessoryRows.Count(x=>x.Grants!=AccessoryGrant.None)==4 &&
            EquipmentDiagnostics.Occupied==null && EquipmentDiagnostics.Phases==10,"Nonempty completed observation, not fabricated baseline occupancy");
        Check(p.Tails.Contains("air16")&&p.Tails.Contains("Mair"),"Full mode retains entire native functional tail");
        (p,c)=Setup();c.ArmorOptions=default;c.Options=All with{UnlimitedNative=false,NativeLimit=1,ModSlots=false};
        p.Unlocked[13]=true;Put(p,14,"Later",104);
        Run(p,c);Check(p.Calls.SequenceEqual(new[]{"F:air13:False"}),"Finite native count is physical prefix, not eligible count");
        (p,c)=Setup();c.ArmorOptions=default;c.Options=All with{UnlimitedNative=false,NativeLimit=0,UnlimitedMod=false,ModLimit=1};
        Slot(p,"Empty",0);Slot(p,"First",201);Slot(p,"Later",202);
        Run(p,c);Check(p.Calls.SequenceEqual(new[]{"E:Empty","F:Empty:False","P:First","E:First","F:First:False"}),"EVS Mod budget counts accepted nonempty rows");
        (p,c)=Setup();c.ArmorOptions=default;c.Options=All with{ModSlots=false};
        var duplicate=Put(p,13,"Same",103);p.armor[14]=duplicate;p.Unlocked[14]=true;
        Run(p,c);Check(p.Calls.Count(x=>x=="P:Same")==2&&p.Calls.Count(x=>x=="F:Same:False")==2,"Duplicate reference executes independently");
        (p,c)=Setup();c.ArmorOptions=default;c.Options=All with{AllowMultipleWings=false,ModSlots=false};
        p.wingsLogic=1;Put(p,13,"Wing",103).wingSlot=2;Put(p,14,"Other",104);
        Run(p,c);Check(!p.Calls.Any(x=>x.Contains("Wing"))&&p.Calls.Count==3,"Explicit wing priority leaves unrelated equipment alone");
        (p,c)=Setup();c.ArmorOptions=default;c.Options=All with{AllowWings=false,AllowShoes=false,ModSlots=false};
        Put(p,13,"Wing",103).wingSlot=2;Put(p,14,"Shoe",104).shoeSlot=1;Put(p,15,"Excluded",105);c.ExcludedAccessories.Add(105);
        Run(p,c);Check(p.Calls.Count==0,"Explicit categories and exclusions still apply");
        (p,c)=Setup();Put(p,10,"A",100,false);Put(p,13,"Owned",103);Put(p,14,"Free",104);Slot(p,"M1",201);
        FunctionalProviderCoverage.Coverage=new(true,true,1,true);FunctionalProviderCoverage.ArmorOwned=true;
        Run(p,c);Check(p.Calls.SequenceEqual(new[]{"P:Free","E:Free","F:Free:False"}),"Verified ATS overlap only; distinct rows remain");
        (p,c)=Setup();Put(p,10,"A",100,false);Put(p,13,"N1",103);FunctionalProviderCoverage.Known=false;
        Run(p,c);Check(p.Calls.SequenceEqual(new[]{"E:A"}),"Unknown accessory ownership does not block independent armor");
        (p,c)=Setup();c.ArmorOptions=default;c.Options=All with{ModCallbacks=false,ModSlots=false};
        Put(p,13,"N1",103);Run(p,c);
        Check(p.Calls.SequenceEqual(new[]{"P:N1"})&&!FullFunctionalityRuntime.AccessoryReady(c.Options),"Unavailable selective hook leaves independent prefix");
        (p,c)=Setup();c.ArmorOptions=default;c.Options=All with{ModCallbacks=false,ModSlots=false};
        NativeAccessoryGrantHooks.Ready=true;Put(p,13,"N1",103);Run(p,c);
        Check(p.Calls.Count==3&&p.ModCallbacks.Count==0&&p.Tails.SequenceEqual(new[]{"N1"}),"Selective scope gates callbacks without truncating tail");
        (p,c)=Setup();c.ArmorOptions=Whole with{Special=false};c.Options=All with{Effects=false,Prefixes=false,ModSlots=false};
        Put(p,10,"A",100,false);Run(p,c);
        Check(p.Calls.Count==0&&!FullFunctionalityRuntime.ArmorReady(c.ArmorOptions),"Unavailable selective armor never silently grants full effects");
        (p,c)=Setup();c.ArmorOptions=Whole with{Special=false};c.Options=All with{Effects=false,Prefixes=false,ModSlots=false};
        NativeAccessoryGrantHooks.Ready=true;Put(p,10,"A",100,false);Run(p,c);
        Check(p.Calls.SequenceEqual(new[]{"E:A"})&&p.ModCallbacks.Count==0&&!ArmorPieceExecution<Player,Item>.Running,"Selective armor scope enters and clears");
        (p,c)=Setup();c.ArmorOptions=default;c.Options=All with{ModSlots=false};Put(p,13,"Bad",103);p.ThrowOn="Bad";
        bool threw=false;try{Run(p,c);}catch(InvalidOperationException){threw=true;}
        Check(threw&&FullFunctionalityRuntime.AccessoryFailed&&p.Calls.SequenceEqual(new[]{"P:Bad","E:Bad"}),"Native exception propagates; no subsequent phase or retry");
        p.ThrowOn=null;p.Calls.Clear();Run(p,c);
        Check(!FullFunctionalityRuntime.AccessoryFailed&&p.Calls.SequenceEqual(new[]{"P:Bad","E:Bad","F:Bad:False"}),"Next native lifecycle not permanently vetoed");
        (p,c)=Setup();c.ArmorOptions=default;c.Options=All with{Master=false};Put(p,13,"N1",103);Run(p,c);
        Check(p.Calls.Count==0,"Master off grants nothing");
        (p,c)=Setup();
        Put(p,10,"Plus",100,false).UpgradeDefense=6;
        Put(p,11,"Ordinary",101,false);
        Put(p,12,"Locked",102,false).UpgradeDefense=6;
        p.Unlocked[12]=false;Run(p,c);
        Check(p.statDefense==6,"Only accepted upgraded vanity pieces add defense");
        (p,c)=Setup();
        Put(p,10,"Ward",100,false).prefix=65;Run(p,c);
        Check(p.Calls.SequenceEqual(new[]{"P:Ward","E:Ward"}),"One armor prefix before the full vanity grant");
        (p,c)=Setup();c.ArmorOptions=Whole with{BaseStats=false};
        NativeAccessoryGrantHooks.Ready=true;
        var special=Put(p,10,"Plus",100,false);special.prefix=65;special.UpgradeDefense=6;Run(p,c);
        Check(p.statDefense==0&&p.Calls.SequenceEqual(new[]{"E:Plus"}),"Special effects alone leave upgrade defense off");
        (p,c)=Setup();FunctionalProviderCoverage.ArmorOwned=true;
        Put(p,10,"Plus",100,false).UpgradeDefense=6;Run(p,c);
        Check(p.statDefense==0,"External vanity ownership skips the EVS piece grant");
        Console.WriteLine($"Full Functionality runtime: {total-failed}/{total} PASS");
        return failed==0?0:1;
    }
}
