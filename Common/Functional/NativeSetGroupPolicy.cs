using System;

namespace EquipmentVanitySwitch.Common.Functional;

// Original A1 UpdateArmorSets groups, keyed by normalized incoming IL
// ordinals only after a whole-method fingerprint has matched. These
// predicates select the group; native instructions still recognize the
// chosen complete triple and perform every reward and cleanup.
internal static class NativeSetGroupPolicy
{
    internal readonly record struct Group(int Start,int End,string Key,Func<int,int,int,bool> Match);
    private static readonly Group[] groups =
    {
        new(3,26,"Shroomite",static (h,b,l)=>b==67 && l==56 && h is >=103 and <=105),
        new(26,119,"Wood",static (h,b,l)=>(h,b,l) is (52,32,31) or (53,33,32) or (54,34,33) or (55,35,34) or (71,47,43) or (166,173,108) or (167,174,109)),
        new(119,138,"AshWood",static (h,b,l)=>(h,b,l)==(278,246,234)),
        new(138,188,"MetalTier1",static (h,b,l)=>(h,b,l) is (1,1,1) or (72,2,2) or (2,2,2) or (47,28,27)),
        new(188,250,"MetalTier2",static (h,b,l)=>(h,b,l) is (3,3,3) or (73,4,4) or (4,4,4) or (48,29,28) or (49,30,29)),
        new(250,272,"Platinum",static (h,b,l)=>(h,b,l)==(50,31,30)),
        new(272,295,"Pumpkin",static (h,b,l)=>(h,b,l)==(112,75,64)),
        new(295,314,"Gladiator",static (h,b,l)=>(h,b,l)==(180,182,122)),
        new(314,336,"Ninja",static (h,b,l)=>(h,b,l)==(22,14,14)),
        new(336,355,"Fossil",static (h,b,l)=>(h,b,l)==(188,189,129)),
        new(355,382,"Bone",static (h,b,l)=>(h is 75 or 7) && b==7 && l==7),
        new(382,959,"Beetle",static (h,b,l)=>h==157 && (b is 105 or 106) && l==98),
        new(959,990,"Wizard",static (h,b,l)=>h==14 && (b is >=58 and <=63 or 167 or 213)),
        new(990,1020,"MagicHat",static (h,b,l)=>h==159 && (b is >=58 and <=63 or 167 or 213)),
        new(1020,1051,"ShadowScale",static (h,b,l)=>(h is 5 or 74) && (b is 5 or 48) && (l is 5 or 44)),
        new(1051,1070,"Crimson",static (h,b,l)=>(h,b,l)==(57,37,35)),
        new(1070,1096,"SpectreHealing",static (h,b,l)=>(h,b,l)==(101,66,55)),
        new(1096,1115,"SpectreDamage",static (h,b,l)=>(h,b,l)==(156,66,55)),
        new(1115,1134,"Meteor",static (h,b,l)=>(h,b,l)==(6,6,6)),
        new(1134,1167,"Frost",static (h,b,l)=>(h,b,l)==(46,27,26)),
        new(1167,1201,"Jungle",static (h,b,l)=>(h is 76 or 8) && (b is 49 or 8) && (l is 45 or 8)),
        new(1201,1229,"Molten",static (h,b,l)=>(h,b,l)==(9,9,9)),
        new(1229,1267,"Snow",static (h,b,l)=>(h is 58 or 77) && (b is 38 or 50) && (l is 36 or 46)),
        new(1267,1311,"Mining",static (h,b,l)=>(h is 11 or 216) && b==20 && l==19),
        new(1311,1389,"Chlorophyte",static (h,b,l)=>(h is 78 or 79 or 80) && b==51 && l==47),
        new(1389,1408,"Angler",static (h,b,l)=>(h,b,l)==(161,169,104)),
        new(1408,1427,"Cactus",static (h,b,l)=>(h,b,l)==(70,46,42)),
        new(1427,1455,"Turtle",static (h,b,l)=>(h,b,l)==(99,65,54)),
        new(1455,1505,"Cobalt",static (h,b,l)=>(h is 29 or 30 or 31) && b==17 && l==16),
        new(1505,1555,"Mythril",static (h,b,l)=>(h is 32 or 33 or 34) && b==18 && l==17),
        new(1555,1611,"Adamantite",static (h,b,l)=>(h is 35 or 36 or 37) && b==19 && l==18),
        new(1611,1638,"Palladium",static (h,b,l)=>(h is 83 or 84 or 85) && b==54 && l==49),
        new(1638,1665,"Orichalcum",static (h,b,l)=>(h is 86 or 87 or 88) && b==55 && l==50),
        new(1665,1712,"Titanium",static (h,b,l)=>(h is 89 or 90 or 91) && b==56 && l==51),
        new(1712,1786,"Hallowed",static (h,b,l)=>(h is 41 or 42 or 43 or 254 or 255 or 256 or 257 or 258) && (b is 24 or 229) && (l is 23 or 212)),
        new(1786,1819,"CrystalNinja",static (h,b,l)=>(h,b,l)==(261,230,213)),
        new(1819,1847,"Tiki",static (h,b,l)=>(h,b,l)==(82,53,48)),
        new(1847,1870,"Spooky",static (h,b,l)=>(h,b,l)==(134,95,79)),
        new(1870,1908,"Bee",static (h,b,l)=>(h,b,l)==(160,168,103)),
        new(1908,1931,"Spider",static (h,b,l)=>(h,b,l)==(162,170,105)),
        new(1931,2197,"Solar",static (h,b,l)=>(h,b,l)==(171,177,112)),
        new(2197,2226,"Vortex",static (h,b,l)=>(h,b,l)==(169,175,110)),
        new(2226,2255,"Nebula",static (h,b,l)=>(h,b,l)==(170,176,111)),
        new(2255,2342,"Stardust",static (h,b,l)=>(h,b,l)==(189,190,130)),
        new(2342,2375,"Forbidden",static (h,b,l)=>(h,b,l)==(200,198,142)),
        new(2375,2400,"SquireTier2",static (h,b,l)=>(h,b,l)==(204,201,145)),
        new(2400,2425,"ApprenticeTier2",static (h,b,l)=>(h,b,l)==(203,200,144)),
        new(2425,2454,"HuntressTier2",static (h,b,l)=>h==205 && b==202 && (l is 146 or 147)),
        new(2454,2479,"MonkTier2",static (h,b,l)=>(h,b,l)==(206,203,148)),
        new(2479,2507,"SquireTier3",static (h,b,l)=>(h,b,l)==(210,204,152)),
        new(2507,2535,"ApprenticeTier3",static (h,b,l)=>(h,b,l)==(211,205,153)),
        new(2535,2567,"HuntressTier3",static (h,b,l)=>h==212 && b==206 && (l is 154 or 155)),
        new(2567,2595,"MonkTier3",static (h,b,l)=>(h,b,l)==(213,207,156)),
        new(2595,2635,"ObsidianOutlaw",static (h,b,l)=>(h,b,l)==(185,187,127)),
    };
    internal static int Count => groups.Length;
    internal static Group At(int index) => groups[index];
    internal static int Find(SetEquipIds ids)
    {
        int result=-1;
        for(int i=0;i<groups.Length;i++)
        {
            if(!groups[i].Match(ids.Head,ids.Body,ids.Legs)) continue;
            if(result>=0) return -2;
            result=i;
        }
        return result;
    }
    internal static int Select(SetEquipIds ordinary,SetEquipIds vanity)
    {
        // Native Wizard/robe predicates do not require legs, but EVS
        // always requires all three separately eligible vanity pieces.
        if(vanity.Head<0 || vanity.Body<0 || vanity.Legs<0) return -1;
        int extra=Find(vanity),normal=Find(ordinary);
        if(extra<0 || normal==-2 || extra==normal || Conflict(normal,extra)) return -1;
        return extra;
    }
    private static bool Pair(int a,int b,int x,int y) => (a==x && b==y)||(a==y && b==x);
    private static bool Conflict(int a,int b)
    {
        // Conservative explicit boundaries: competing stealth modes,
        // spectre modes, dash assignment and overlapping DD2 class
        // flags. Same condition group already refuses a second grant.
        return Pair(a,b,0,41) || Pair(a,b,16,17) || Pair(a,b,35,40) ||
            Pair(a,b,45,49) || Pair(a,b,46,50) || Pair(a,b,47,51) || Pair(a,b,48,52);
    }
}
