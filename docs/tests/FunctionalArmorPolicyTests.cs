using System;
using System.Linq;
using EquipmentVanitySwitch.Common.Functional;

internal static class FunctionalArmorPolicyTests
{
    private static int total, failures;
    private static void Check(bool pass, string name)
    {
        total++;
        if (!pass) { failures++; Console.WriteLine("FAIL: " + name); }
    }
    private static ArmorItem<object> Item(int type, int part) =>
        new(new object(),type,type,0,part==0?1:-1,part==1?1:-1,part==2?1:-1,false);
    private static ArmorCandidate<object> Row(int part, int type) => new(part,Item(type,part),true,true,false);

    public static int Main()
    {
        var all = new ArmorOptions(true,true,true,true,true,true,true);
        var rows = new[] { Row(0,100), Row(1,101), Row(2,102) };
        ArmorPlanRow<object>[] Plan(ArmorOptions opts, ArmorCandidate<object>[] input = null,
            bool foreign = false)
        {
            if (!FunctionalArmorPolicy.TryPlan(opts,true,foreign,input??rows,out var plan))
                throw new InvalidOperationException("unexpected invalid fixture");
            return plan;
        }
        Check(Plan(all).All(x=>x.Grants==all.Grants),"all three matching pieces");
        Check(Plan(all with {Master=false}).All(x=>x.Decision==ArmorDecision.Disabled),"master off");
        Check(Plan(all with {BaseStats=false,Special=false}).All(x=>x.Grants==ArmorGrant.None),"both grants off");
        Check(Plan(all with {Special=false}).All(x=>x.Grants==ArmorGrant.BaseStats),"base only; no Mod callbacks");
        Check(Plan(all with {BaseStats=false}).All(x=>x.Grants==(ArmorGrant.Special|ArmorGrant.ModCallbacks)),"special only");
        Check(Plan(all with {ModCallbacks=false}).All(x=>x.Grants==(ArmorGrant.BaseStats|ArmorGrant.Special)),"callback gate");
        Check(Plan(all with {Head=false})[0].Decision==ArmorDecision.Disabled &&
            Plan(all with {Head=false}).Skip(1).All(x=>x.Decision==ArmorDecision.Accepted),"head independent");
        Check(Plan(all with {Body=false})[1].Decision==ArmorDecision.Disabled,"body independent");
        Check(Plan(all with {Legs=false})[2].Decision==ArmorDecision.Disabled,"legs independent");
        Check(Plan(all,new[]{rows[0] with {Item=default},rows[1],rows[2]})[0].Decision==ArmorDecision.Empty,"empty");
        Check(Plan(all,new[]{rows[0] with {Item=Item(103,1)},rows[1],rows[2]})[0].Decision==ArmorDecision.WrongKind,"wrong part");
        Check(Plan(all,new[]{rows[0] with {Item=rows[0].Item with {Accessory=true}},rows[1],rows[2]})[0].Decision==ArmorDecision.Accepted,"valid hybrid armor remains eligible");
        Check(Plan(all,new[]{rows[0] with {Unlocked=false},rows[1],rows[2]})[0].Decision==ArmorDecision.Locked,"locked");
        Check(Plan(all,new[]{rows[0] with {DifficultyAllowed=false},rows[1],rows[2]})[0].Decision==ArmorDecision.Difficulty,"difficulty");
        Check(Plan(all,new[]{rows[0] with {Excluded=true},rows[1],rows[2]})[0].Decision==ArmorDecision.Excluded,"exclusion");
        Check(Plan(all,foreign:true).All(x=>x.Decision==ArmorDecision.ExternalOwner),"foreign armor ownership");
        Check(!FunctionalArmorPolicy.TryPlan(all,false,false,rows,out _),"unknown owner fail closed");
        Check(!FunctionalArmorPolicy.TryPlan(all,true,false,rows.Take(2).ToArray(),out _),"incomplete rows");
        Check(!FunctionalArmorPolicy.TryPlan(all,true,false,new[]{rows[1],rows[0],rows[2]},out _),"wrong order");
        Check(Plan(all,new[]{rows[0],rows[1] with {Item=Item(100,1)},rows[2]})[1].Decision==ArmorDecision.Accepted,"same item type across independent vanity rows is not filtered");

        object player = new(), other = new();
        var planAll = Plan(all);
        int observed = 0;
        bool scoped = true;
        void Dispatch(object p, object item)
        {
            scoped &= ArmorPieceExecution<object,object>.IsScoped(p,item) &&
                !ArmorPieceExecution<object,object>.IsScoped(other,item) &&
                !ArmorPieceExecution<object,object>.IsScoped(p,new object()) &&
                !ArmorPieceExecution<object,object>.SuppressRepeatedEntry(p,item) &&
                ArmorPieceExecution<object,object>.SuppressRepeatedEntry(p,item);
            observed++;
        }
        var result=ArmorPieceExecution<object,object>.Run(player,planAll,all.Grants,c=>true,Dispatch,out int n,out _);
        Check(result==AccessoryExecutionResult.Completed && n==3 && observed==3 && scoped,"exact scope and once-entry gate");
        var shared = new ArmorItem<object>(new object(),999,999,0,1,1,1,true);
        var sharedRows = new[] {
            new ArmorPlanRow<object>(new ArmorCandidate<object>(0,shared,true,true,false),ArmorDecision.Accepted,all.Grants),
            new ArmorPlanRow<object>(new ArmorCandidate<object>(1,shared,true,true,false),ArmorDecision.Accepted,all.Grants),
            new ArmorPlanRow<object>(new ArmorCandidate<object>(2,shared,true,true,false),ArmorDecision.Accepted,all.Grants)
        };
        int sharedCalls=0;
        result=ArmorPieceExecution<object,object>.Run(player,sharedRows,all.Grants,c=>true,(p,i)=>{
            bool first=!ArmorPieceExecution<object,object>.SuppressRepeatedEntry(p,i);
            bool second=ArmorPieceExecution<object,object>.SuppressRepeatedEntry(p,i);
            if(first&&second)sharedCalls++;
        },out n,out _);
        Check(result==AccessoryExecutionResult.Completed && n==3 && sharedCalls==3,
            "same item reference across independent vanity rows is not deduplicated");
        Check(!ArmorPieceExecution<object,object>.Running && !ArmorPieceExecution<object,object>.IsScoped(player,rows[0].Item.Item),"clear after success");
        var baseOnly=all with {Special=false};
        bool baseGate=true;
        result=ArmorPieceExecution<object,object>.Run(player,Plan(baseOnly),baseOnly.Grants,c=>true,(p,i)=>{
            ArmorPieceExecution<object,object>.SuppressRepeatedEntry(p,i);
            baseGate &= !ArmorPieceExecution<object,object>.SkipBase(p,i) && ArmorPieceExecution<object,object>.SkipSpecial(p,i) &&
                ArmorPieceExecution<object,object>.SkipModCallbacks(p,i);
        },out n,out _);
        Check(result==AccessoryExecutionResult.Completed && baseGate,"base-only native gates");
        var specialOnly=all with {BaseStats=false,ModCallbacks=false};
        bool specialGate=true;
        result=ArmorPieceExecution<object,object>.Run(player,Plan(specialOnly),specialOnly.Grants,c=>true,(p,i)=>{
            ArmorPieceExecution<object,object>.SuppressRepeatedEntry(p,i);
            specialGate &= ArmorPieceExecution<object,object>.SkipBase(p,i) && !ArmorPieceExecution<object,object>.SkipSpecial(p,i) &&
                ArmorPieceExecution<object,object>.SkipModCallbacks(p,i);
        },out n,out _);
        Check(result==AccessoryExecutionResult.Completed && specialGate,"special-only native gates");
        result=ArmorPieceExecution<object,object>.Run(player,planAll,all.Grants,c=>c.Part!=1,Dispatch,out n,out _);
        Check(result==AccessoryExecutionResult.Changed && n==0,"preflight before any call");
        int calls=0;
        result=ArmorPieceExecution<object,object>.Run(player,planAll,all.Grants,c=>calls==0, (p,i)=>{
            ArmorPieceExecution<object,object>.SuppressRepeatedEntry(p,i); calls++;
        },out n,out _);
        Check(result==AccessoryExecutionResult.Changed && n==1 && calls==1,"stop on identity change");
        result=ArmorPieceExecution<object,object>.Run(player,planAll,all.Grants,c=>true,(p,i)=>throw new InvalidOperationException(),out n,out var ex);
        Check(result==AccessoryExecutionResult.Failed && n==1 && ex!=null &&
            !ArmorPieceExecution<object,object>.Running,"exception no retry and cleanup");
        bool reentrant=true;
        result=ArmorPieceExecution<object,object>.Run(player,planAll,all.Grants,c=>true,(p,i)=>{
            ArmorPieceExecution<object,object>.SuppressRepeatedEntry(p,i);
            reentrant &= ArmorPieceExecution<object,object>.Run(p,planAll,all.Grants,c=>true,Dispatch,out _,out _)==AccessoryExecutionResult.Reentrant;
        },out n,out _);
        Check(result==AccessoryExecutionResult.Completed && reentrant,"reject nested execution");
        result=ArmorPieceExecution<object,object>.Run(player,planAll,all.Grants,c=>true,(p,i)=>{},out n,out _);
        Check(result==AccessoryExecutionResult.Changed && n==1,"missing native entry stops");
        Check(!ArmorPieceExecution<object,object>.SkipBase(player,rows[0].Item.Item) &&
            !ArmorPieceExecution<object,object>.SkipSpecial(player,rows[0].Item.Item) &&
            !ArmorPieceExecution<object,object>.SkipModCallbacks(player,rows[0].Item.Item),"ordinary native path unchanged");
        Console.WriteLine($"Functional armor policy and piece execution: {total-failures}/{total} PASS");
        return failures==0?0:1;
    }
}
