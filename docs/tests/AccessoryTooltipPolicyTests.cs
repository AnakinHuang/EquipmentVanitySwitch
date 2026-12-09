using System;
using EquipmentVanitySwitch.Common.Functional;
using EquipmentVanitySwitch.Common.Vanity;

internal static class AccessoryTooltipPolicyTests
{
    private static int total, failed;
    private static void Check(bool ok, string name)
    {
        total++;
        if (!ok) { failed++; Console.WriteLine("FAIL: " + name); }
    }

    public static int Main()
    {
        var options = new AccessoryOptions(true,true,true,true,true, AllowWings: true, AllowShoes: true);
        var kind = VanitySlotKind.Native;
        AccessoryTooltipState State(AccessoryDecision? d, AccessoryGrant g = AccessoryGrant.None,
            bool failed = false, bool wing = false, bool shoes = false, AccessoryOptions? o = null,
            VanitySlotKind k = VanitySlotKind.Native) =>
            AccessoryTooltipPolicy.Resolve(o ?? options,k,wing,shoes,failed,d,g);
        Check(State(AccessoryDecision.Accepted,AccessoryGrant.Prefix) == AccessoryTooltipState.Effective,"completed prefix");
        Check(State(AccessoryDecision.Accepted,AccessoryGrant.Functional) == AccessoryTooltipState.Effective,"completed functional");
        Check(State(AccessoryDecision.Accepted) == AccessoryTooltipState.NotEffective,"no grant is not success");
        Check(State(null) == AccessoryTooltipState.NotEffective,"no sample is not success");
        Check(State(AccessoryDecision.Accepted,AccessoryGrant.Prefix,true) == AccessoryTooltipState.Error,"suspended runtime");
        Check(State(null,o:options with { Master=false }) == AccessoryTooltipState.Disabled,"master disabled");
        Check(State(null,o:options with { Effects=false, Prefixes=false }) == AccessoryTooltipState.Disabled,"all grants disabled");
        Check(State(null,o:options with { ModSlots=false },k:VanitySlotKind.Mod) == AccessoryTooltipState.Disabled,"mod domain off");
        Check(State(null,wing:true,o:options with { AllowWings=false }) == AccessoryTooltipState.Disabled,"wing category off");
        Check(State(null,shoes:true,o:options with { AllowShoes=false }) == AccessoryTooltipState.Disabled,"shoe category off");
        Check(State(AccessoryDecision.ExternalOwner) == AccessoryTooltipState.ExternalOwner,"external owner is neutral");
        Check(State(AccessoryDecision.Excluded) == AccessoryTooltipState.NotEffective,"excluded");
        Check(State(AccessoryDecision.Locked) == AccessoryTooltipState.NotEffective,"locked");
        Check(State(AccessoryDecision.LimitReached) == AccessoryTooltipState.NotEffective,"finite budget");
        Check(State(AccessoryDecision.WingStackingDisabled) == AccessoryTooltipState.NotEffective,"wing preference");
        Check(State(AccessoryDecision.UnsupportedSlot) == AccessoryTooltipState.NotEffective,"unsupported slot");
        Check(State(AccessoryDecision.NoApplicableGrant) == AccessoryTooltipState.NotEffective,"no applicable native grant");
        Check(State(null,o:options with { NativeLimit=8 }) == AccessoryTooltipState.Error,"invalid settings");
        Check(AccessoryTooltipPolicy.Color(AccessoryTooltipState.Effective)=="7DDC9B" &&
            AccessoryTooltipPolicy.Color(AccessoryTooltipState.Disabled)=="AAAAAA" &&
            AccessoryTooltipPolicy.Color(AccessoryTooltipState.ExternalOwner)=="AAAAAA" &&
            AccessoryTooltipPolicy.Color(AccessoryTooltipState.NotEffective)=="F0A66E" &&
            AccessoryTooltipPolicy.Color(AccessoryTooltipState.Error)=="FF6E6E","shared palette");

        var player = new object();
        var item = new object();
        VanitySlotKey.TryNativeRow(0,3,out var a);
        VanitySlotKey.TryNativeRow(0,4,out var b);
        var identity = new AccessoryItem<object>(item,42,42,0);
        var candidate = new AccessoryCandidate<object>(a,3,identity,true,true,true,true,false);
        var row = new AccessoryPlanRow<object>(candidate,AccessoryDecision.Accepted,AccessoryGrant.Prefix);
        var denied = new AccessoryPlanRow<object>(candidate with { Key=b, Order=4 },AccessoryDecision.LimitReached,AccessoryGrant.None);
        var snapshot = new AccessoryTooltipSnapshot<object,object>();
        snapshot.Publish(player,100,0,options,new[]{row,denied},_=>1);
        Check(snapshot.TryRead(player,100,0,options,a,identity,1,false,out var observed) && observed.Decision==AccessoryDecision.Accepted,"actual accepted row");
        Check(snapshot.TryRead(player,100,0,options,b,identity,1,false,out observed) && observed.Decision==AccessoryDecision.LimitReached,"same reference distinct row");
        Check(!snapshot.TryRead(new object(),100,0,options,a,identity,1,false,out _),"different player");
        Check(!snapshot.TryRead(player,100,1,options,a,identity,1,false,out _),"different loadout");
        Check(!snapshot.TryRead(player,107,0,options,a,identity,1,false,out _),"stale sample");
        Check(!snapshot.TryRead(player,99,0,options,a,identity,1,false,out _),"tick reset");
        Check(!snapshot.TryRead(player,100,0,options with { Prefixes=false },a,identity,1,false,out _),"changed configuration");
        Check(!snapshot.TryRead(player,100,0,options,a,identity with { Item=new object() },1,false,out _),"replaced item same type");
        Check(!snapshot.TryRead(player,100,0,options,a,identity with { Type=43 },1,false,out _),"changed item metadata");
        Check(!snapshot.TryRead(player,100,0,options,a,identity,2,false,out _),"changed prefix");
        Check(!snapshot.TryRead(player,100,0,options,a,identity,1,true,out _),"changed exclusion");
        snapshot.Clear();
        Check(!snapshot.TryRead(player,100,0,options,a,identity,1,false,out _),"world/next update clear");
        Console.WriteLine($"Accessory tooltip policy: {total-failed}/{total} PASS");
        return failed==0 ? 0 : 1;
    }
}
