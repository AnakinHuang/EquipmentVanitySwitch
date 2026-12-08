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

        var emptyIds=new SetEquipIds(-1,-1,-1);
        var wood=new SetEquipIds(52,32,31);
        var boreal=new SetEquipIds(53,33,32);
        var solar=new SetEquipIds(171,177,112);
        var stardust=new SetEquipIds(189,190,130);
        Check(NativeSetGroupPolicy.Count==54,"all original groups present");
        Check(NativeSetGroupPolicy.At(0).Start==3 && NativeSetGroupPolicy.At(53).End==2635 &&
            Enumerable.Range(0,53).All(i=>NativeSetGroupPolicy.At(i).End==NativeSetGroupPolicy.At(i+1).Start),
            "group intervals continuous");
        Check(NativeSetGroupPolicy.Select(solar,stardust)==43,"different complete stateful sets");
        Check(NativeSetGroupPolicy.Select(stardust,solar)==40,"reverse stateful selection");
        Check(NativeSetGroupPolicy.Select(wood,boreal)==-1,"same reward across wood variants");
        Check(NativeSetGroupPolicy.Select(wood,wood)==-1,"same triple");
        Check(NativeSetGroupPolicy.Select(emptyIds,wood)==1,"empty ordinary set permits complete vanity");
        Check(NativeSetGroupPolicy.Select(solar,new(189,177,130))==-1,"no mixed triple");
        Check(NativeSetGroupPolicy.Select(emptyIds,new(14,58,-1))==-1,"Wizard still needs full vanity triple");
        Check(NativeSetGroupPolicy.Select(emptyIds,new(14,58,1))==12,"Wizard native robe predicate");
        Check(NativeSetGroupPolicy.Select(new(157,105,98),new(157,106,98))==-1,"Beetle exclusive group");
        Check(NativeSetGroupPolicy.Select(emptyIds,new(78,51,47))==24 &&
            NativeSetGroupPolicy.Select(wood,new(78,51,47))==24,
            "Chlorophyte/Leaf Crystal vanity bonus with empty or distinct ordinary set");
        Check(NativeSetGroupPolicy.Select(new(78,51,47),new(79,51,47))==-1,"Chlorophyte shared maintenance");
        Check(NativeSetGroupPolicy.Select(new(11,20,19),new(216,20,19))==-1,"Mining repeated reward");
        Check(NativeSetGroupPolicy.Select(new(89,56,51),new(91,56,51))==-1,"Titanium repeated reward");
        Check(NativeSetGroupPolicy.Select(new(41,24,23),new(254,229,212))==-1,"Hallowed group priority");
        Check(NativeSetGroupPolicy.Select(new(101,66,55),new(156,66,55))==-1,"Spectre mode conflict");
        Check(NativeSetGroupPolicy.Select(new(261,230,213),solar)==-1 &&
            NativeSetGroupPolicy.Select(solar,new(261,230,213))==-1,"dash conflict symmetric");
        Check(NativeSetGroupPolicy.Select(new(103,67,56),new(169,175,110))==-1,"stealth mode conflict");
        Check(NativeSetGroupPolicy.Select(new(204,201,145),new(210,204,152))==-1,"DD2 overlapping flags");
        Check(NativeSetGroupPolicy.Select(emptyIds,new(999,999,999))==-1,"unknown equipment tuple");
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
