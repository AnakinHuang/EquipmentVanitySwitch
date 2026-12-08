using System;
using System.Collections.Generic;
using System.Linq;
using EquipmentVanitySwitch.Common.Functional;
using EquipmentVanitySwitch.Common.Vanity;

internal static class AccessoryOccupancyTests
{
    private static int total, failures;
    private static void Check(bool ok, string name)
    {
        total++;
        if (!ok) failures++;
        Console.WriteLine((ok ? "PASS " : "FAIL ") + name);
    }

    private static int Main()
    {
        var capture = new AccessoryOccupancy<object>();
        var a = new AccessoryItem<object>(new object(),100,100,0);
        var b = new AccessoryItem<object>(new object(),100,100,0);
        var c = new AccessoryItem<object>(new object(),101,101,2);
        var current = new Dictionary<object, AccessoryItem<object>>(ReferenceEqualityComparer.Instance)
        {
            [a.Item] = a, [b.Item] = b, [c.Item] = c
        };
        AccessoryItem<object> Current(object item) => current[item];
        Check(capture.TrySnapshot(Current,out var snapshot) && snapshot.Length == 0, "Empty observation is an empty baseline");
        capture.Observe(default);
        Check(capture.TrySnapshot(Current,out snapshot) && snapshot.Length == 0, "Air observation ignored");
        capture.Observe(a);
        capture.Observe(a);
        capture.Observe(a);
        Check(capture.TrySnapshot(Current,out snapshot) && snapshot.Length == 1, "Three native phases do not triple occupancy");
        capture.Observe(b);
        Check(capture.TrySnapshot(Current,out snapshot) && snapshot.Length == 2, "Two physical copies retained");
        capture.Observe(c);
        Check(capture.TrySnapshot(Current,out snapshot) && snapshot.Length == 3, "Foreign wing occupancy retained");
        VanitySlotKey.TryNativeRow(0,3,out var key);
        var candidate = new AccessoryCandidate<object>(key,3,new(new object(),100,100,0),true,true,true,true,false);
        var options = new AccessoryOptions(true,true,true,true,true);
        Check(FunctionalAccessoryPolicy.TryPlan(0,options,default,true,snapshot,new[] { candidate },
            (a,b)=>true,_=>true,out var plan) && plan[0].Decision == AccessoryDecision.Duplicate,
            "Observed foreign/native duplicate denies additional grant");
        Check(FunctionalAccessoryPolicy.TryPlan(0,options,default,true,snapshot,
            new[] { candidate with { Item = new(new object(),105,105,3) } },
            (a,b)=>true,_=>true,out plan) && plan[0].Decision == AccessoryDecision.WingsConflict,
            "Observed external wings deny second wings");
        current[a.Item] = a with { Type = 200 };
        Check(!capture.TrySnapshot(Current,out snapshot) && snapshot.Length == 0, "Changed item before plan invalidates snapshot");
        current[a.Item] = a;
        capture.Observe(a with { Type = 200 });
        Check(!capture.TrySnapshot(Current,out snapshot), "Identity changed between native phases invalidates observation");
        capture.Observe(a);
        Check(!capture.TrySnapshot(Current,out _), "Invalid observation cannot recover by repeating phase");
        capture.Clear();
        Check(capture.TrySnapshot(Current,out snapshot) && snapshot.Length == 0, "New native update clears previous observation");
        capture.Observe(c);
        Check(capture.TrySnapshot(Current,out snapshot) && snapshot.Single() == c, "Next wearer/update starts independently");
        Console.WriteLine($"Accessory occupancy: {total-failures}/{total} PASS");
        return failures == 0 ? 0 : 1;
    }
}
