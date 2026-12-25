using System;
using EquipmentVanitySwitch.Common.Functional;

internal static class ArmorSetPolicyTests
{
    private static int total, failed;
    private static void Check(bool ok, string name)
    {
        total++;
        if (!ok) { failed++; Console.WriteLine("FAIL: " + name); }
    }

    public static int Main()
    {
        var enabled = new ArmorOptions(true, false, false, false, true, true, true, true);
        var modded = enabled with { ModCallbacks = true };
        Check(ArmorSetPolicy.ShouldRegister(modded, true, false), "framework can grant sets without pieces");
        Check(ArmorSetPolicy.ShouldRegister(modded with { FullFunctionality = true }, true, false), "full mode uses framework too");
        Check(!ArmorSetPolicy.ShouldRegister(enabled, true, false), "do not opt into framework callbacks without permission");
        Check(!ArmorSetPolicy.ShouldRegister(modded with { SetBonuses = false }, true, false), "remove EVS entry on set toggle");
        Check(!ArmorSetPolicy.ShouldRegister(modded with { Master = false }, true, false), "remove EVS entry on master toggle");
        Check(ArmorSetPolicy.ShouldRegister(default, true, true), "ATS can own the framework entry independently");
        Check(!ArmorSetPolicy.ShouldRegister(modded, false, true), "uncertain owner cannot keep a stale framework entry");
        Check(ArmorSetPolicy.ShouldReplay(enabled, true, false, true),
            "enabled vanity armor receives an independent native set pass");
        Check(ArmorSetPolicy.ShouldReplay(enabled, true, false, true),
            "same item type or same set is not filtered by EVS");
        Check(!ArmorSetPolicy.ShouldReplay(enabled with { Master = false }, true, false, true),
            "functional vanity master switch off");
        Check(!ArmorSetPolicy.ShouldReplay(enabled with { SetBonuses = false }, true, false, true),
            "set bonus switch off");
        Check(!ArmorSetPolicy.ShouldReplay(enabled, false, false, true),
            "unknown provider ownership does not double-dispatch");
        Check(!ArmorSetPolicy.ShouldReplay(enabled, true, true, true),
            "Antisocial SocialArmor ownership does not double-dispatch");
        Check(!ArmorSetPolicy.ShouldReplay(enabled, true, false, false),
            "empty vanity armor does not replay the native set pass");
        Check(ArmorSetPolicy.ShouldReplay(enabled, true, false, true),
            "different native IL groups are not compared or restricted");
        Check(ArmorSetPolicy.ShouldReplay(enabled with { Head = false, Body = false, Legs = false },
            true, false, true), "per-part piece permissions do not gate the independent set pass");
        Check(ArmorSetTooltipPolicy.ShouldShowBonus(true, "Leaf crystal shards"),
            "exact hovered vanity armor item receives a nonempty set description");
        Check(!ArmorSetTooltipPolicy.ShouldShowBonus(false, "Leaf crystal shards"),
            "functional armor and unrelated items do not receive vanity set descriptions");
        Check(!ArmorSetTooltipPolicy.ShouldShowBonus(true, ""),
            "empty native set descriptions are not fabricated");
        Check(ArmorSetTooltipPolicy.ShouldShowSourceMod(true, "Terraria (Vanilla)"),
            "source footer is shown when enabled");
        Check(!ArmorSetTooltipPolicy.ShouldShowSourceMod(false, "Calamity Mod"),
            "source footer can be hidden independently");
        Check(!ArmorSetTooltipPolicy.ShouldShowSourceMod(true, ""),
            "source footer is omitted when no source is available");
        // Phase 3: tooltip read policy only; no effect replay from hover.
        var player = new object();
        var otherPlayer = new object();
        var head = new ArmorItem<object>(new object(), 100, 100, 1, 5, -1, -1, false);
        var body = new ArmorItem<object>(new object(), 101, 101, 0, -1, 6, -1, false);
        Check(ArmorSetTooltipPolicy.MatchesSample(enabled, enabled, true, false), "matching accepted configuration");
        Check(!ArmorSetTooltipPolicy.MatchesSample(enabled, enabled with { Master = false }, true, false), "master changed");
        Check(!ArmorSetTooltipPolicy.MatchesSample(enabled, enabled with { SetBonuses = false }, true, false), "set gate changed");
        Check(!ArmorSetTooltipPolicy.MatchesSample(enabled, enabled with { ModCallbacks = true }, true, false), "callback gate changed");
        Check(!ArmorSetTooltipPolicy.MatchesSample(enabled, enabled, false, false), "unknown provider");
        Check(!ArmorSetTooltipPolicy.MatchesSample(enabled, enabled, true, true), "foreign owner");
        Check(ArmorSetTooltipPolicy.SameStamp(head, head), "same original armor reference and metadata");
        Check(!ArmorSetTooltipPolicy.SameStamp(head, head with { Item = new object() }), "replacement of same item type");
        Check(!ArmorSetTooltipPolicy.SameStamp(head, head with { Prefix = 2 }), "prefix changed");
        Check(!ArmorSetTooltipPolicy.SameStamp(head, head with { Head = 9 }), "armor appearance slot metadata changed");
        Check(!ArmorSetTooltipPolicy.SameStamp(head, default), "armor removed");
        Check(ArmorSetTooltipPolicy.CurrentPartAllowed(head, 0, true, false), "head eligible");
        Check(ArmorSetTooltipPolicy.CurrentPartAllowed(body, 1, true, false), "body eligible");
        Check(ArmorSetTooltipPolicy.CurrentPartAllowed(default(ArmorItem<object>), 2, false, false), "empty part in partial set allowed");
        Check(!ArmorSetTooltipPolicy.CurrentPartAllowed(head, 1, true, false), "wrong part");
        Check(!ArmorSetTooltipPolicy.CurrentPartAllowed(head, 0, false, false), "locked part");
        Check(!ArmorSetTooltipPolicy.CurrentPartAllowed(head, 0, true, true), "newly excluded part");
        Check(!ArmorSetTooltipPolicy.CurrentPartAllowed(head, 3, true, false), "invalid part");
        bool Hover(object current, int loadout = 1, ulong tick = 50, bool array = true,
            int slot = 10, bool original = true, bool clone = true, bool metadata = true) =>
            ArmorSetTooltipPolicy.ExactHover(player, current, 1, loadout, 50, tick, array, slot, original, clone, metadata);
        Check(Hover(player), "exact head hover");
        Check(Hover(player, slot: 12), "exact leg hover");
        Check(!Hover(otherPlayer), "different player");
        Check(!Hover(player, loadout: 2), "different loadout");
        Check(!Hover(player, tick: 51), "stale hover");
        Check(!Hover(player, tick: 49), "tick rollback");
        Check(!Hover(player, array: false), "different inventory");
        Check(!Hover(player, slot: 0), "ordinary armor row");
        Check(!Hover(player, slot: 13), "accessory row");
        Check(!Hover(player, original: false), "replacement original");
        Check(!Hover(player, clone: false), "unrelated hover clone");
        Check(!Hover(player, metadata: false), "changed item metadata");
        Check(!ArmorSetTooltipPolicy.ShouldShowBonus(true, " \n\t"), "whitespace only has no displayed bonus");
        Check(ArmorSetTooltipPolicy.ShouldShowBonus(true, "[c/FF00FF:First]\nSecond"), "nonempty rich multiline native description");
        var pieceOptions = enabled with { BaseStats = true, SetBonuses = false };
        ArmorSlotTooltipState Slot(ArmorOptions o, int part = 0, bool known = true,
            bool external = false, bool pieceFailed = false, bool setFailed = false,
            bool eligible = true, bool piece = false, bool set = false) =>
            ArmorSlotTooltipPolicy.Resolve(o,part,known,external,pieceFailed,setFailed,eligible,piece,set);
        Check(Slot(pieceOptions,piece:true) == ArmorSlotTooltipState.Effective,"completed piece dispatch");
        Check(Slot(pieceOptions) == ArmorSlotTooltipState.NotEffective,"no piece sample");
        Check(Slot(pieceOptions with { Master=false },piece:true) == ArmorSlotTooltipState.Disabled,"master off");
        Check(Slot(pieceOptions with { Head=false },piece:true) == ArmorSlotTooltipState.Disabled,"part off without set");
        Check(Slot(enabled with { Head=false },set:true) == ArmorSlotTooltipState.Effective,"set independent of piece permission");
        Check(Slot(enabled) == ArmorSlotTooltipState.NotEffective,"empty or unobserved set description");
        Check(Slot(enabled,eligible:false,set:true) == ArmorSlotTooltipState.NotEffective,"excluded or locked");
        Check(Slot(pieceOptions,known:false,piece:true) == ArmorSlotTooltipState.NotEffective,"unknown provider");
        Check(Slot(pieceOptions,external:true,piece:true) == ArmorSlotTooltipState.ExternalOwner,"verified external owner");
        Check(Slot(default,external:true) == ArmorSlotTooltipState.ExternalOwner,"ATS still owns armor if EVS effects are off");
        Check(Slot(pieceOptions,pieceFailed:true,piece:true) == ArmorSlotTooltipState.Error,"piece suspension");
        Check(Slot(enabled,setFailed:true,set:true) == ArmorSlotTooltipState.Error,"set suspension");
        Check(Slot(pieceOptions,setFailed:true,piece:true) == ArmorSlotTooltipState.Effective,"unused set failure irrelevant");
        Check(Slot(enabled,pieceFailed:true,set:true) == ArmorSlotTooltipState.Effective,"unused piece failure irrelevant");
        Check(ArmorSlotTooltipPolicy.Color(ArmorSlotTooltipState.Effective)=="7DDC9B" &&
            ArmorSlotTooltipPolicy.Color(ArmorSlotTooltipState.Disabled)=="AAAAAA" &&
            ArmorSlotTooltipPolicy.Color(ArmorSlotTooltipState.ExternalOwner)=="AAAAAA" &&
            ArmorSlotTooltipPolicy.Color(ArmorSlotTooltipState.NotEffective)=="F0A66E" &&
            ArmorSlotTooltipPolicy.Color(ArmorSlotTooltipState.Error)=="FF6E6E","shared semantic palette");
        var pieceSnapshot = new ArmorPieceTooltipSnapshot<object,object>();
        var candidate = new ArmorCandidate<object>(0,head,true,true,false);
        var accepted = new ArmorPlanRow<object>(candidate,ArmorDecision.Accepted,ArmorGrant.BaseStats);
        var denied = new ArmorPlanRow<object>(new ArmorCandidate<object>(1,body,true,true,true),
            ArmorDecision.Excluded,ArmorGrant.None);
        var empty = new ArmorPlanRow<object>(new ArmorCandidate<object>(2,default,true,true,false),
            ArmorDecision.Empty,ArmorGrant.None);
        var plan = new[] { accepted,denied,empty };
        bool Piece(object wearer, ulong now = 55, int load = 1, ArmorOptions? opt = null,
            ArmorItem<object>? stamp = null, int part = 0, bool unlocked = true,
            bool difficulty = true, bool excluded = false) =>
            pieceSnapshot.Completed(wearer,now,load,opt ?? pieceOptions,part,stamp ?? head,unlocked,difficulty,excluded);
        Check(!Piece(player),"no sample before completed dispatch");
        pieceSnapshot.Publish(player,50,1,pieceOptions,plan);
        Check(Piece(player),"completed exact row");
        Check(!Piece(player,part:1,stamp:body,excluded:true),"excluded row not completed");
        Check(!Piece(player,part:2,stamp:default(ArmorItem<object>)),"empty row not completed");
        Check(!Piece(player,part:3),"invalid row");
        Check(!Piece(otherPlayer),"different wearer");
        Check(!Piece(player,now:57),"stale tick");
        Check(!Piece(player,now:49),"tick rollback");
        Check(!Piece(player,load:2),"changed loadout");
        Check(!Piece(player,opt:pieceOptions with { Special=true }),"changed accepted options");
        Check(!Piece(player,stamp:head with { Item=new object() }),"same type replacement");
        Check(!Piece(player,stamp:head with { Prefix=3 }),"changed prefix");
        Check(!Piece(player,unlocked:false),"changed slot eligibility");
        Check(!Piece(player,difficulty:false),"changed difficulty");
        Check(!Piece(player,excluded:true),"changed exclusion");
        plan[0]=denied;
        Check(Piece(player),"published plan copied");
        string Label(ArmorSlotTooltipState state, bool piece = false, bool set = false,
            bool excluded = false, bool unlocked = true, bool difficulty = true, bool known = true, ArmorOptions? config = null) =>
            ArmorSlotTooltipPolicy.Label(state, config ?? pieceOptions, 0, piece, set, excluded, unlocked, difficulty, known);
        const ArmorSlotTooltipState granted = ArmorSlotTooltipState.Effective;
        const ArmorSlotTooltipState deniedState = ArmorSlotTooltipState.NotEffective;
        Check(Label(granted, piece:true) == "PieceOnly", "piece evidence");
        Check(Label(granted, set:true, config:enabled) == "SetOnly", "set evidence");
        Check(Label(granted, piece:true, set:true, config:pieceOptions with { SetBonuses=true }) == "PieceAndSet",
            "piece and set evidence");
        Check(Label(deniedState, excluded:true) == "Excluded", "armor excluded");
        Check(Label(deniedState, unlocked:false) == "Locked", "armor locked");
        Check(Label(deniedState, difficulty:false) == "Difficulty", "armor difficulty");
        Check(Label(deniedState, known:false) == "Unconfirmed", "missing armor coverage");
        Check(Label(deniedState, config:enabled) == "NoSet", "no set evidence");
        Check(Label(ArmorSlotTooltipState.Disabled, config:pieceOptions with { Head=false }) == "PartOff",
            "part disabled");
        Check(Label(ArmorSlotTooltipState.ExternalOwner, excluded:true) == "ExternalOwner", "external armor owner");
        Check(Label(ArmorSlotTooltipState.Error, piece:true) == "Error", "armor errors visible");
        pieceSnapshot.Clear();
        Check(!Piece(player),"cleared on lifecycle");
        Console.WriteLine($"Armor set replay and tooltip policy: {total - failed}/{total} PASS");
        return failed == 0 ? 0 : 1;
    }
}
