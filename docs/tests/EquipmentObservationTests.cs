using System;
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
        Console.WriteLine($"Equipment observation / status / HUD policy: {total-failed}/{total} PASS");
        return failed==0?0:1;
    }
}
