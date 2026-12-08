using System;
using System.Linq;
using EquipmentVanitySwitch.Common.Functional;

internal static class ArmorSetPolicyTests
{
    private static int total,failed;
    private static void Check(bool ok,string name) { total++; if(!ok){failed++;Console.WriteLine("FAIL: "+name);} }
    private static ArmorItem<object> Item(int type,int part)=>new(new object(),type,type,0,
        part==0?type:-1,part==1?type:-1,part==2?type:-1,false);
    private static ArmorCandidate<object> Row(int part,int type)=>new(part,Item(type,part),true,true,false);
    public static int Main()
    {
        var opts=new ArmorOptions(true,false,false,false,true,true,true,true);
        var rows=new[]{Row(0,1),Row(1,2),Row(2,3)};
        var empty=Array.Empty<ArmorItem<object>>();
        bool Pass(ArmorOptions o,ArmorCandidate<object>[] c=null,ArmorItem<object>[] baseline=null,
            bool known=true,bool foreign=false)=>ArmorSetPolicy.TryTriple(o,known,foreign,baseline??empty,c??rows,out _);
        Check(Pass(opts),"set independent of piece grants");
        Check(!Pass(opts with {Master=false}),"master off");
        Check(!Pass(opts with {SetBonuses=false}),"set switch off");
        Check(!Pass(opts with {Head=false}),"head required");
        Check(!Pass(opts with {Body=false}),"body required");
        Check(!Pass(opts with {Legs=false}),"legs required");
        Check(!Pass(opts,rows.Take(2).ToArray()),"no missing part or functional substitution");
        Check(!Pass(opts,new[]{rows[0],rows[1] with {Item=default},rows[2]}),"empty piece");
        Check(!Pass(opts,new[]{rows[0],rows[1] with {Excluded=true},rows[2]}),"excluded piece");
        Check(!Pass(opts,new[]{rows[0],rows[1] with {DifficultyAllowed=false},rows[2]}),"difficulty");
        Check(!Pass(opts,new[]{rows[0],rows[1] with {Unlocked=false},rows[2]}),"locked");
        Check(!Pass(opts,new[]{rows[0],rows[1] with {Item=Item(7,0)},rows[2]}),"wrong part");
        Check(!Pass(opts,baseline:new[]{Item(2,1)}),"ordinary duplicate piece");
        Check(!Pass(opts,known:false),"unknown provider");
        Check(!Pass(opts,foreign:true),"foreign owner");
        Check(ArmorSetPolicy.TryTriple(opts,true,false,empty,rows,out var triple)&&
            triple.SequenceEqual(rows),"original full triple, no clone");

        var a=new SetEquipIds(1,2,3);var b=new SetEquipIds(4,5,6);var c2=new SetEquipIds(7,8,9);
        Check(ArmorSetPolicy.SelectNative(a,b,new[]{a,b})==1,"different admitted native region");
        Check(ArmorSetPolicy.SelectNative(a,a,new[]{a,b})==-1,"same native region");
        Check(ArmorSetPolicy.SelectNative(a,c2,new[]{a,b})==-1,"unadmitted region");
        Check(ArmorSetPolicy.SelectNative(a,b,new[]{b,b})==-1,"ambiguous region");
        var ledger=new SetRewardLedger();
        object provider=new(),other=new();
        var mod=new SetRewardIdentity(false,provider,null);
        var otherMod=new SetRewardIdentity(false,other,null);
        var g=new SetRewardIdentity(true,provider,"raw");
        var g2=new SetRewardIdentity(true,provider,"distinct");
        Check(ledger.ObserveOrdinary(mod)&&ledger.ObserveOrdinary(mod),"ordinary repeats never rejected");
        Check(!ledger.TryEnterExtra(mod),"same Mod override");
        Check(ledger.TryEnterExtra(otherMod)&&!ledger.TryEnterExtra(otherMod),"distinct Mod once");
        Check(ledger.ObserveOrdinary(g)&&!ledger.TryEnterExtra(g),"same Global raw set");
        Check(ledger.TryEnterExtra(g2)&&!ledger.TryEnterExtra(g2),"distinct Global raw set once");
        Check(ledger.TryEnterExtra(new(true,other,"raw")),"same raw key distinct provider");
        Check(!ledger.TryEnterExtra(new(true,provider,"")),"empty key invalid");
        Check(!ledger.TryEnterExtra(new(false,null,null)),"unknown callback identity");
        Check(!ledger.TryEnterExtra(new(false,provider,"localized")),"Mod display string never identity");
        Console.WriteLine($"Armor set policy: {total-failed}/{total} PASS");
        return failed==0?0:1;
    }
}
