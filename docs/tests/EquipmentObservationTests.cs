using System;
using System.Linq;
using AnakinsQoL.Internal;
using EquipmentVanitySwitch.Common.Diagnostics;
using EquipmentVanitySwitch.Common.Status;
using EquipmentVanitySwitch.Common.UI;

internal static class EquipmentObservationTests
{
    private static int total,failed;
    private static void Check(bool ok,string name){total++;if(!ok){failed++;Console.WriteLine("FAIL: "+name);}}
    public static int Main()
    {
        Check(!EquipmentObservationPolicy.Fresh(false,1,1,0,0),"unobserved");
        Check(EquipmentObservationPolicy.Fresh(true,1,3,0,0),"recent two ticks");
        Check(!EquipmentObservationPolicy.Fresh(true,1,4,0,0),"stale");
        Check(!EquipmentObservationPolicy.Fresh(true,5,4,0,0),"clock rollback");
        Check(!EquipmentObservationPolicy.Fresh(true,1,1,0,1),"loadout change");
        var rows=new[]{new[]{"EVS.Test","Section","Label","0","Tooltip"}};
        var copy=EquipmentObservationPolicy.Copy(rows);copy[0][3]="1";
        Check(rows[0][3]=="0"&&!ReferenceEquals(rows,copy)&&!ReferenceEquals(rows[0],copy[0]),"nested copies");
        Check(EquipmentObservationPolicy.ValidRows(rows),"five strings");
        Check(!EquipmentObservationPolicy.ValidRows(new[]{rows[0],rows[0]}),"duplicate IDs");
        Check(!EquipmentObservationPolicy.ValidRows(new[]{new[]{"x","y"}}),"malformed rows");
        Check(!EquipmentObservationPolicy.ValidRows(new[]{new[]{"bad id","s","l","v","t"}}),"invalid ID");
        Check(!EquipmentObservationPolicy.ValidRows(new[]{new[]{"x","s","l",new string('x',129),"t"}}),"value bound");
        const string enGrant = "Rows whose requested native calls completed;\nopaque Mod stat changes are not measured.";
        const string zhGrant = "请求的原生调用已完成的栏位；\n不测量模组内部属性变化。";
        string[][] Tip(string tip) => new[]{new[]{"EVS.Grant","Section","Label","0",tip}};
        Check(EquipmentObservationPolicy.ValidRows(Tip(enGrant)), "actual English multiline GrantTip");
        Check(EquipmentObservationPolicy.ValidRows(Tip(zhGrant)), "actual Chinese multiline GrantTip");
        Check(EquipmentObservationPolicy.ValidRows(Tip("first\r\n\tsecond")), "CR LF tab only in tooltip");
        Check(new[]{"\0","\v","\u001b","\u007f"}.All(c=>!EquipmentObservationPolicy.ValidRows(Tip("bad"+c))), "other tooltip controls rejected");
        Check(Enumerable.Range(0,4).All(i=>{
            var invalid=Tip(enGrant);invalid[0][i]+="\n";
            return !EquipmentObservationPolicy.ValidRows(invalid);
        }), "control characters in ID/section/label/value rejected");
        Check(EquipmentObservationPolicy.ValidRows(Tip(new string('x',384))) &&
            !EquipmentObservationPolicy.ValidRows(Tip(new string('x',385))), "EVS tooltip bound retained");
        var typed=Enumerable.Range(0,46).Select(i=>StatisticsRows.Row("EVS."+i,"Section","Label","0",
            i%2==0?enGrant:zhGrant,StatisticsValueState.Observed)).ToArray();
        var projected=StatisticsRows.V1(typed);
        Check(EquipmentObservationPolicy.ValidRows(projected) &&
            StatisticsRows.TryCopy(typed,128,out var validated) && validated.Length==46 &&
            !ReferenceEquals(typed[0],validated[0]) &&
            StatisticsRows.V1(validated).SelectMany(r=>r).SequenceEqual(projected.SelectMany(r=>r)),
            "46-row bilingual payload survives V1 and shared V2 exact validation");
        typed[0][5]="InvalidState";
        Check(!StatisticsRows.TryCopy(typed,128,out var invalidTyped) && invalidTyped.Length==0,
            "invalid V2 state still rejects atomically");
        Check(EquipmentObservationPolicy.Literal("[x]\n",128)=="［x］ ","literal text");
        Check(EquipmentObservationPolicy.Literal("a😀",2)=="a","no split surrogate");
        Check(EquipmentObservationPolicy.Literal(null,128)=="","null safe");
        Check(StatusBuffPolicy.Decide(true,true,-1,0,0,true)==StatusBuffAction.None,"full capacity waits");
        Check(StatusBuffPolicy.Decide(true,true,-1,1,0,true)==StatusBuffAction.Add,"last free slot");
        Check(StatusBuffPolicy.Decide(true,true,2,0,60,true)==StatusBuffAction.Refresh,"refresh at capacity");
        Check(StatusBuffPolicy.Decide(false,true,2,0,60,true)==StatusBuffAction.Remove,"disable own slot");
        Check(StatusBuffPolicy.Decide(true,false,2,0,60,true)==StatusBuffAction.Remove,"death");
        Check(StatusBuffPolicy.Decide(true,true,-1,1,0,false)==StatusBuffAction.None,"retry throttle");
        Check(StatusBuffPolicy.Due(true,20,50,30),"retry at boundary");
        Check(!StatusBuffPolicy.Due(true,20,49,30),"retry before boundary");
        Check(EquipmentStatisticsPolicy.Opacity(0)==10&&EquipmentStatisticsPolicy.Opacity(110)==100,"opacity clamp");
        Check(!EquipmentStatisticsPolicy.Fits(379,200)&&EquipmentStatisticsPolicy.Fits(380,200),"viewport bound");
        Check(EquipmentStatisticsPolicy.Bounds(800,600,9999,9999).X==320,"clamped position");
        Check(EquipmentStatisticsPolicy.Recent(true,10,12)&&!EquipmentStatisticsPolicy.Recent(true,10,13),"actual HUD commit freshness");
        Check(EquipmentStatisticsPolicy.HudState(true,false,true)=="Suspended","HUD not inferred from enable");
        Check(EquipmentObservationPolicy.Resolve(false,false,false,true,false)==EquipmentEvidence.Disabled,"disabled dominates unused failures");
        Check(EquipmentObservationPolicy.Resolve(true,false,true,false,true)==EquipmentEvidence.Invalid,"requested invalid limit");
        Check(EquipmentObservationPolicy.Resolve(true,true,true,true,true)==EquipmentEvidence.Suspended,"actual failure dominates sample");
        Check(EquipmentObservationPolicy.Resolve(true,true,true,false,true,true)==EquipmentEvidence.ExternalOwner,"verified external owner");
        Check(EquipmentObservationPolicy.Resolve(true,true,false,false,false)==EquipmentEvidence.Unavailable,"unavailable selective hook");
        Check(EquipmentObservationPolicy.Resolve(true,true,false,false,true)==EquipmentEvidence.Partial,"partial observation not full success");
        Check(EquipmentObservationPolicy.Resolve(true,true,true,false,false)==EquipmentEvidence.NotObserved,"unobserved is not zero");
        Check(EquipmentObservationPolicy.Resolve(true,true,true,false,true)==EquipmentEvidence.Observed,"completed observation");
        Check(EquipmentObservationPolicy.CountKey(EquipmentEvidence.Observed,true)==null,"measured zero formatted as numeric");
        Check(EquipmentObservationPolicy.CountKey(EquipmentEvidence.Observed,false)=="Unavailable","missing observer data");
        Check(EquipmentObservationPolicy.CountKey(EquipmentEvidence.NotObserved,false)=="Unavailable","unobserved count");
        Check(EquipmentObservationPolicy.CountKey(EquipmentEvidence.Disabled,true)=="Disabled","disabled dominates count");
        Check(EquipmentObservationPolicy.CountKey(EquipmentEvidence.Partial,true)=="Partial","partial not represented as complete count");
        Check(EquipmentObservationPolicy.Color("Observed")=="7DDC9B" && EquipmentObservationPolicy.Color("ExternalOwner")=="AAAAAA" &&
            EquipmentObservationPolicy.Color("Partial")=="F0A66E" && EquipmentObservationPolicy.Color("Invalid")=="FF6E6E","semantic palette");
        Console.WriteLine($"Equipment observation / status / HUD policy: {total-failed}/{total} PASS");
        return failed==0?0:1;
    }
}
