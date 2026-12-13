using AnakinsQoL.Internal;
using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using EquipmentVanitySwitch.Common.Functional;
using EquipmentVanitySwitch.Common.Vanity;

namespace EquipmentVanitySwitch.Common.Diagnostics;

// Local-only observations of existing completed native calls, not a new
// scan or inferred attribute delta. No mutation or network payload.
internal sealed class EquipmentDiagnostics : ModSystem
{
    private readonly record struct AccessorySample(int Native,int Mod,int Phases,int Wings,int Shoes,
        int? Occupied,int Denied,int External,int Budget,int Category,int Excluded,int WingLimit,
        bool NativeOwned,bool ModOwned);
    private readonly record struct ArmorSample(int Pieces,int Parts,int Denied,bool ExternalOwner);
    private readonly record struct SetSample(int Native,int? Mod,string Description,bool ExternalOwner);
    private readonly record struct Observation<T,TOptions>(Player Owner,ulong Tick,int Loadout,TOptions Options,T Value)
        where T:struct where TOptions:struct
    {
        internal T? Read(Player p,TOptions options) =>
            ReferenceEquals(p,Owner) && EqualityComparer<TOptions>.Default.Equals(Options,options) &&
            EquipmentObservationPolicy.Fresh(Owner!=null,Tick,Main.GameUpdateCount,Loadout,p.CurrentLoadoutIndex)
            ? Value : null;
    }
    private static Observation<AccessorySample,AccessoryOptions> accessory;
    private static Observation<ArmorSample,ArmorOptions> armor;
    private static Observation<SetSample,ArmorOptions> sets;
    private static string[][] cachedRows;
    private static string culture;
    private static ulong rowTick,lastDebug;
    private static bool debugEnabled,debugReported,pendingPrint;
    private static string lastDebugSummary;
    private static Mod owner;
    internal static bool TryLocalPlayer(out Player player)
    {
        player=null;
        if(Main.dedServ || Main.netMode==NetmodeID.Server || Main.gameMenu ||
            Main.myPlayer<0 || Main.myPlayer>=Main.maxPlayers || Main.myPlayer>=Main.player.Length) return false;
        player=Main.LocalPlayer;
        return player!=null && player.active && !player.dead && player.whoAmI==Main.myPlayer &&
            ReferenceEquals(player,Main.player[Main.myPlayer]);
    }
    private static bool Local(Player p)=>TryLocalPlayer(out var local)&&ReferenceEquals(p,local);
    internal static string L(string key)=>Language.GetTextValue("Mods.EquipmentVanitySwitch.Statistics."+key);

    internal static void BeginAccessories(Player p)
    {
        try { if(Local(p)) accessory=default; } catch(Exception) { accessory=default; }
    }
    internal static void BeginArmor(Player p)
    {
        try { if(Local(p)) armor=default; } catch(Exception) { armor=default; }
    }
    internal static void BeginSets(Player p)
    {
        try { if(Local(p)) sets=default; } catch(Exception) { sets=default; }
    }
    internal static void ObserveAccessories(Player p,AccessoryOptions options,
        AccessoryPlanRow<Item>[] plan,int? occupied,int phases,AntisocialCoverage coverage = default)
    {
        try
        {
            if(!Local(p)) return;
            int native=0,mod=0,wings=0,shoes=0,denied=0,external=0,budget=0,category=0,excluded=0,wingLimit=0;
            foreach(var row in plan)
            {
                if(row.Grants!=AccessoryGrant.None)
                {
                    if(row.Candidate.Key.Kind==VanitySlotKind.Native) native++; else mod++;
                    if(row.Candidate.Item.IsWing) wings++;
                    if(row.Candidate.Item.Shoes) shoes++;
                }
                else if(row.Candidate.Item.Present)
                {
                    denied++;
                    switch(row.Decision)
                    {
                        case AccessoryDecision.ExternalOwner: external++;break;
                        case AccessoryDecision.LimitReached: budget++;break;
                        case AccessoryDecision.CategoryDisabled: category++;break;
                        case AccessoryDecision.WingStackingDisabled: wingLimit++;break;
                        case AccessoryDecision.Excluded: excluded++;break;
                    }
                }
            }
            accessory=new(p,Main.GameUpdateCount,p.CurrentLoadoutIndex,options,
                new(native,mod,phases,wings,shoes,occupied,denied,external,budget,category,excluded,wingLimit,
                    coverage.Loaded && coverage.Verified && (coverage.NativeCount == -1 || coverage.NativeCount >=
                        (options.FullFunctionality && !options.UnlimitedNative ? options.NativeLimit : 7)),
                    coverage.Loaded && coverage.Verified && coverage.ModSlots));
        }
        catch(Exception) { accessory=default; }
    }

    internal static void ObserveArmor(Player p,ArmorOptions options,ArmorPlanRow<Item>[] plan,
        int pieces, bool externalOwner = false)
    {
        try
        {
            if(!Local(p)) return;
            int parts=0,denied=0;
            foreach(var row in plan)
            {
                if(row.Grants!=ArmorGrant.None) parts|=1<<row.Candidate.Part;
                else if(row.Candidate.Item.Present && row.Decision!=ArmorDecision.Disabled) denied++;
            }
            armor=new(p,Main.GameUpdateCount,p.CurrentLoadoutIndex,options,new(pieces,parts,denied,externalOwner));
        }
        catch(Exception) { armor=default; }
    }

    internal static void ObserveSets(Player p,ArmorOptions options,int native,int? mod,string description,bool externalOwner = false)
    {
        try
        {
            if(!Local(p)) return;
            sets=new(p,Main.GameUpdateCount,p.CurrentLoadoutIndex,options,new(native,mod,description,externalOwner));
        }
        catch(Exception) { sets=default; }
    }

    private readonly record struct View(Player Player,int Loadout,AccessoryOptions Accessory,ArmorOptions Armor,
        bool Visible,byte Visibility,bool AccessoryReady,bool ArmorReady,bool SetReady,
        bool AccessorySuspended,bool ArmorSuspended,bool SetSuspended,
        AccessorySample? AccessoryObserved,ArmorSample? ArmorObserved,SetSample? SetObserved);
    private static View cachedView;

    private static View Current(Player p)
    {
        var config=ModContent.GetInstance<EVSServerConfig>();
        var client=ModContent.GetInstance<EVSClientConfig>();
        var a=config.Options;
        var b=config.ArmorOptions;
        return new(p,p.CurrentLoadoutIndex,a,b,client.EnableVanityVisibility,VanityVisibilityRuntime.OwnerCategories(),
            a.FullFunctionality ? FullFunctionalityRuntime.AccessoryReady(a) : NativeAccessoryGrantHooks.Ready,
            b.FullFunctionality ? FullFunctionalityRuntime.ArmorReady(b) : NativeArmorPieceHooks.Ready,
            FunctionalArmorSetRuntime.Ready(b),
            a.FullFunctionality ? FullFunctionalityRuntime.AccessoryFailed : FunctionalAccessoryRuntime.IsSuspended,
            b.FullFunctionality ? FullFunctionalityRuntime.ArmorFailed : FunctionalArmorRuntime.IsSuspended,
            FunctionalArmorSetRuntime.IsSuspended,
            accessory.Read(p,a),armor.Read(p,b),sets.Read(p,b));
    }
    private static string YesNo(bool b)=>L(b?"Yes":"No");
    private static string OnOff(bool b)=>L(b?"On":"Off");
    private static string Num(int? n)=>n.HasValue?n.Value.ToString(System.Globalization.CultureInfo.InvariantCulture):L("Unavailable");
    private readonly record struct Evidence(View View)
    {
        private AccessoryOptions A => View.Accessory;
        private ArmorOptions B => View.Armor;
        internal bool NativeRequested => A.Grants != AccessoryGrant.None && (!A.LimitsValid || A.UnlimitedNative || A.NativeLimit > 0);
        internal bool ModRequested => A.Grants != AccessoryGrant.None && A.ModSlots && (!A.LimitsValid || A.UnlimitedMod || A.ModLimit > 0);
        internal bool ArmorRequested => B.Grants != ArmorGrant.None && (B.Head || B.Body || B.Legs);
        internal bool SetRequested => B.WantsSets;
        internal AccessorySample? Accessories => View.AccessorySuspended ? null : View.AccessoryObserved;
        internal ArmorSample? Armor => View.ArmorSuspended ? null : View.ArmorObserved;
        internal SetSample? Sets => View.SetSuspended ? null : View.SetObserved;
        private EquipmentEvidence Accessory(bool requested,bool external) =>
            EquipmentObservationPolicy.Resolve(requested,A.LimitsValid,View.AccessoryReady,View.AccessorySuspended,Accessories.HasValue,external);
        internal EquipmentEvidence Native => Accessory(NativeRequested,Accessories?.NativeOwned == true);
        internal EquipmentEvidence Mod => Accessory(ModRequested,Accessories?.ModOwned == true);
        internal EquipmentEvidence AllAccessories => Accessory(NativeRequested || ModRequested,
            (NativeRequested || ModRequested) && (!NativeRequested || Accessories?.NativeOwned == true) &&
                (!ModRequested || Accessories?.ModOwned == true));
        internal EquipmentEvidence Pieces => EquipmentObservationPolicy.Resolve(ArmorRequested,true,View.ArmorReady,
            View.ArmorSuspended,Armor.HasValue,Armor?.ExternalOwner == true);
        internal EquipmentEvidence Set => EquipmentObservationPolicy.Resolve(SetRequested,true,View.SetReady,
            View.SetSuspended,Sets.HasValue,Sets?.ExternalOwner == true);
        internal EquipmentEvidence ModSet => B.ModCallbacks ? Set : EquipmentEvidence.Disabled;
        internal EquipmentEvidence Part(int part) => B.Allows(part) ? Pieces : EquipmentEvidence.Disabled;
        private static bool PathIssue(EquipmentEvidence state) => state is EquipmentEvidence.Invalid or EquipmentEvidence.Suspended or EquipmentEvidence.Partial or EquipmentEvidence.Unavailable;
        internal bool PathUnavailable => PathIssue(Native) || PathIssue(Mod) || PathIssue(Pieces) || PathIssue(Set);
    }
    private static string Count(int? value,EquipmentEvidence state,Func<string,string> localize)
    {
        string key=EquipmentObservationPolicy.CountKey(state,value.HasValue);
        return key == null ? value.Value.ToString(System.Globalization.CultureInfo.InvariantCulture) : localize(key);
    }
    private static string Flag(bool? value,EquipmentEvidence state)
    {
        string key=EquipmentObservationPolicy.CountKey(state,value.HasValue);
        return key == null ? YesNo(value.Value) : L(key);
    }
    private static StatisticsValueState State(EquipmentEvidence evidence, bool status = false, bool hasValue = true) => evidence switch
    {
        EquipmentEvidence.Disabled => StatisticsValueState.Disabled,
        EquipmentEvidence.Invalid or EquipmentEvidence.Suspended => StatisticsValueState.Error,
        EquipmentEvidence.ExternalOwner => StatisticsValueState.ExternalOwner,
        EquipmentEvidence.Partial => StatisticsValueState.Partial,
        EquipmentEvidence.Observed => !hasValue ? StatisticsValueState.Unavailable :
            status ? StatisticsValueState.Observed : StatisticsValueState.Normal,
        _ => StatisticsValueState.Unavailable
    };
    private static string[][] Build(View v)
    {
        var result=new List<string[]>();
        void Add(string id,string group,string label,string value,string tip,StatisticsValueState state=StatisticsValueState.Normal)
        {
            result.Add(StatisticsRows.Row(id,L(group),L(label),EquipmentObservationPolicy.Literal(value,128),L(tip),state));
        }
        var a=v.Accessory;var b=v.Armor;
        var e=new Evidence(v);
        var ac=e.Accessories; var ar=e.Armor; var se=e.Sets;
        string n(int? value,EquipmentEvidence state)=>Count(value,state,L);
        string part(int index)=>Flag(ar.HasValue ? (ar.Value.Parts & (1<<index))!=0 : null,e.Part(index));
        Add("State.Functional","Overview","Functional",OnOff(a.Master),"RequestedTip",StatisticsRows.Enabled(a.Master));
        Add("State.Loadout","Overview","Loadout",Num(v.Loadout+1),"LoadoutTip");
        Add("Visibility.Requested","Overview","Visibility",OnOff(v.Visible),"RequestedTip",StatisticsRows.Enabled(v.Visible));
        Add("Visibility.Armor","Overview","ArmorControls",YesNo((v.Visibility&1)!=0),"VisibilityTip");
        Add("Visibility.FunctionalArmor","Overview","FunctionalArmorControls",YesNo((v.Visibility&8)!=0),"VisibilityTip");
        Add("Visibility.Accessory","Overview","AccessoryControls",YesNo((v.Visibility&2)!=0),"VisibilityTip");
        Add("Visibility.Mod","Overview","ModControls",YesNo((v.Visibility&4)!=0),"VisibilityTip");
        Add("Accessory.State","Accessories","Sample",L(e.AllAccessories.ToString()),"SampleTip",State(e.AllAccessories,status:true));
        Add("Accessory.Effects","Accessories","AccessoryEffects",OnOff(a.Effects),"RequestedTip");
        Add("Accessory.Prefix","Accessories","Prefixes",OnOff(a.Prefixes),"RequestedTip");
        Add("Accessory.ModSlots","Accessories","ModSlots",OnOff(a.ModSlots),"RequestedTip");
        Add("Accessory.NativeLimit","Accessories","NativeLimit",a.UnlimitedNative?L("Unlimited"):Num(a.NativeLimit),"LimitTip");
        Add("Accessory.ModLimit","Accessories","ModLimit",a.UnlimitedMod?L("Unlimited"):Num(a.ModLimit),"LimitTip");
        Add("Accessory.WingsAllowed","Accessories","WingsAllowed",OnOff(a.AllowWings),"RequestedTip");
        Add("Accessory.MultipleWings","Accessories","MultipleWings",OnOff(a.AllowMultipleWings),"RequestedTip");
        Add("Accessory.ShoesAllowed","Accessories","ShoesAllowed",OnOff(a.AllowShoes),"RequestedTip");
        Add("Accessory.Native","Accessories","NativeGranted",n(ac?.Native,e.Native),"GrantTip",State(e.Native,hasValue:(ac?.Native).HasValue));
        Add("Accessory.Mod","Accessories","ModGranted",n(ac?.Mod,e.Mod),"GrantTip",State(e.Mod,hasValue:(ac?.Mod).HasValue));
        Add("Accessory.Phases","Accessories","Phases",n(ac?.Phases,e.AllAccessories),"PhaseTip",State(e.AllAccessories,hasValue:(ac?.Phases).HasValue));
        Add("Accessory.Wings","Accessories","WingsGranted",n(ac?.Wings,e.AllAccessories),"GrantTip",State(e.AllAccessories,hasValue:(ac?.Wings).HasValue));
        Add("Accessory.Shoes","Accessories","ShoesGranted",n(ac?.Shoes,e.AllAccessories),"GrantTip",State(e.AllAccessories,hasValue:(ac?.Shoes).HasValue));
        Add("Accessory.Occupied","Qualification","Occupied",n(ac?.Occupied,e.AllAccessories),"OccupiedTip",State(e.AllAccessories,hasValue:(ac?.Occupied).HasValue));
        Add("Accessory.Denied","Qualification","Denied",n(ac?.Denied,e.AllAccessories),"DeniedTip",State(e.AllAccessories,hasValue:(ac?.Denied).HasValue));
        Add("Accessory.External","Qualification","External",n(ac?.External,e.AllAccessories),"DeniedTip",State(e.AllAccessories,hasValue:(ac?.External).HasValue));
        Add("Accessory.Budget","Qualification","Budget",n(ac?.Budget,e.AllAccessories),"DeniedTip",State(e.AllAccessories,hasValue:(ac?.Budget).HasValue));
        Add("Accessory.Category","Qualification","Category",n(ac?.Category,e.AllAccessories),"DeniedTip",State(e.AllAccessories,hasValue:(ac?.Category).HasValue));
        Add("Accessory.WingLimit","Qualification","WingLimit",n(ac?.WingLimit,e.AllAccessories),"WingLimitTip",State(e.AllAccessories,hasValue:(ac?.WingLimit).HasValue));
        Add("Accessory.Excluded","Qualification","Excluded",n(ac?.Excluded,e.AllAccessories),"DeniedTip",State(e.AllAccessories,hasValue:(ac?.Excluded).HasValue));
        Add("Armor.State","Armor","Sample",L(e.Pieces.ToString()),"SampleTip",State(e.Pieces,status:true));
        Add("Armor.Base","Armor","Base",OnOff(b.BaseStats),"RequestedTip");
        Add("Armor.Special","Armor","Special",OnOff(b.Special),"RequestedTip");
        Add("Armor.Callbacks","Armor","Callbacks",OnOff(b.ModCallbacks),"RequestedTip");
        Add("Armor.HeadAllowed","Armor","HeadAllowed",OnOff(b.Head),"RequestedTip");
        Add("Armor.BodyAllowed","Armor","BodyAllowed",OnOff(b.Body),"RequestedTip");
        Add("Armor.LegsAllowed","Armor","LegsAllowed",OnOff(b.Legs),"RequestedTip");
        Add("Armor.Pieces","Armor","Pieces",n(ar?.Pieces,e.Pieces),"GrantTip",State(e.Pieces,hasValue:(ar?.Pieces).HasValue));
        Add("Armor.Head","Armor","HeadGranted",part(0),"GrantTip",State(e.Part(0),hasValue:ar.HasValue));
        Add("Armor.Body","Armor","BodyGranted",part(1),"GrantTip",State(e.Part(1),hasValue:ar.HasValue));
        Add("Armor.Legs","Armor","LegsGranted",part(2),"GrantTip",State(e.Part(2),hasValue:ar.HasValue));
        Add("Armor.Denied","Armor","Denied",n(ar?.Denied,e.Pieces),"DeniedTip",State(e.Pieces,hasValue:(ar?.Denied).HasValue));
        Add("Set.State","Sets","Sample",L(e.Set.ToString()),"SampleTip",State(e.Set,status:true));
        Add("Set.Requested","Sets","SetRequested",OnOff(b.SetBonuses),"RequestedTip");
        Add("Set.Qualified","Sets","Qualified",Flag(se.HasValue ? se.Value.Native>0 : null,e.Set),"QualifiedTip",State(e.Set,hasValue:se.HasValue));
        Add("Set.Native","Sets","NativeSet",n(se?.Native,e.Set),"SetTip",State(e.Set,hasValue:(se?.Native).HasValue));
        Add("Set.Mod","Sets","ModSet",n(se?.Mod,e.ModSet),"SetTip",State(e.ModSet,hasValue:(se?.Mod).HasValue));
        Add("Set.Description","Sets","Description",e.Set==EquipmentEvidence.Observed && se?.Description!=null ?
            (se.Value.Description.Length==0?L("None"):se.Value.Description):Count(null,e.Set,L),"DescriptionTip",State(e.Set,hasValue:se?.Description!=null));
        Add("State.ExecutionMode","Overview","ExecutionMode",!a.Master?L("Disabled"):
            e.PathUnavailable?L(a.FullFunctionality?"FullPartial":"StandardPartial"):L(a.FullFunctionality?"FullMode":"StandardMode"),"ExecutionModeTip",
            !a.Master?StatisticsValueState.Disabled:e.PathUnavailable?StatisticsValueState.Partial:StatisticsValueState.Normal);
        var rows=result.ToArray();
        return EquipmentObservationPolicy.ValidRows(StatisticsRows.V1(rows))?rows:Array.Empty<string[]>();
    }
    private static string[][] Rows()
    {
        try { return ReadRows(); }
        catch(Exception) { cachedRows=null; return Array.Empty<string[]>(); }
    }
    private static string[][] ReadRows()
    {
        if(!TryLocalPlayer(out var p)) return Array.Empty<string[]>();
        var v=Current(p);
        string lang=Language.ActiveCulture.Name;
        ulong now=Main.GameUpdateCount;
        if(cachedRows==null || v!=cachedView || culture!=lang || now<rowTick || now-rowTick>=6)
        {
            cachedRows=Build(v);cachedView=v;culture=lang;rowTick=now;
        }
        return cachedRows;
    }
    internal static string[][] GetRows()=>StatisticsRows.V1(Rows());
    internal static string[][] GetRowsV2()=>StatisticsRows.Copy(Rows());
    internal static string StatusSummary()
    {
        var rows=Rows();
        string Value(string id)=>rows.FirstOrDefault(x=>x[0]==id)?[3]??L("Unavailable");
        return L("Functional")+": "+Value("State.Functional")+"\n"+
            L("NativeGranted")+": "+Value("Accessory.Native")+" | "+L("ModGranted")+": "+Value("Accessory.Mod")+"\n"+
            L("Pieces")+": "+Value("Armor.Pieces")+" | "+L("NativeSet")+": "+Value("Set.Native")+
            " | "+L("ModSet")+": "+Value("Set.Mod");
    }
    // Reviewed compact native Buff summary: read the same bounded local
    // observations directly, without building or copying the expanded rows.
    // Separate localization ownership from the statistics window and chat.
    internal static string BuffSummary()
    {
        string B(string key) => Language.GetTextValue("Mods.EquipmentVanitySwitch.StatusTooltip." + key);
        string Line(string key, string value, string color = "F29AAE") =>
            "[c/E3C989:" + B(key) + ":] [c/" + color + ":" + value + "]";
        string Show(string key,int? value,EquipmentEvidence state)
        {
            string status=EquipmentObservationPolicy.CountKey(state,value.HasValue);
            return Line(key,Count(value,state,B),EquipmentObservationPolicy.Color(status));
        }
        if (!TryLocalPlayer(out var player)) return "";
        var v=Current(player); var e=new Evidence(v);
        return string.Join("\n",
            Line("Functional",B(v.Accessory.Master?"On":"Off"),v.Accessory.Master?"F29AAE":"AAAAAA"),
            Show("NativeAccessories",e.Accessories?.Native,e.Native),
            Show("ModAccessories",e.Accessories?.Mod,e.Mod),
            Show("ArmorPieces",e.Armor?.Pieces,e.Pieces),
            Show("NativeSetPasses",e.Sets?.Native,e.Set),
            Show("ModSetPasses",e.Sets?.Mod,e.ModSet));
    }

    private static void Print()
    {
        var accent=new Color(242,154,174);
        Main.NewText("[EVS]",accent);
        Main.NewText(L("Title"),accent);
        var rows=Rows();
        if(rows.Length==0){Main.NewText(L("Unavailable"),Color.Gray);return;}
        foreach(var group in rows.GroupBy(row=>row[1]))
        {
            Main.NewText(group.Key,accent);
            foreach(var row in group)
                Main.NewText(row[2]+": [c/"+StatisticsRows.Hex(row,"FFFFFF")+":"+row[3]+"]",Color.White);
        }
    }

    private static string Fingerprint(View v)
    {
        var e=new Evidence(v); var a=v.Accessory; var b=v.Armor; var ac=e.Accessories; var ar=e.Armor; var se=e.Sets;
        return FormattableString.Invariant($"mode={(a.FullFunctionality?"full":"standard")} loadout={v.Loadout} master={a.Master} effects={a.Effects} prefixes={a.Prefixes} modCallbacks={a.ModCallbacks} modSlots={a.ModSlots} nativeUnlimited={a.UnlimitedNative} nativeLimit={a.NativeLimit} modUnlimited={a.UnlimitedMod} modLimit={a.ModLimit} wings={a.AllowWings} multipleWings={a.AllowMultipleWings} shoes={a.AllowShoes} armorBase={b.BaseStats} armorSpecial={b.Special} armorHead={b.Head} armorBody={b.Body} armorLegs={b.Legs} setRequested={b.SetBonuses} visibility={v.Visibility} nativeState={e.Native} modState={e.Mod} armorState={e.Pieces} setState={e.Set} nativeGranted={ac?.Native} modGranted={ac?.Mod} phases={ac?.Phases} wingGranted={ac?.Wings} shoeGranted={ac?.Shoes} occupied={ac?.Occupied} denied={ac?.Denied} external={ac?.External} budget={ac?.Budget} category={ac?.Category} excluded={ac?.Excluded} wingLimit={ac?.WingLimit} pieces={ar?.Pieces} parts={ar?.Parts} armorDenied={ar?.Denied} nativeSet={se?.Native} modSet={se?.Mod}");
    }

    internal static void RequestPrint()=>pendingPrint=true;
    public override void Load()=>owner=Mod;
    public override void PostSetupContent()
    {
        if(Main.dedServ || !ModLoader.TryGetMod("LiveModConfig",out var lmc)) return;
        try
        {
            if(lmc.Call("GetScalarEditorApiVersion") is int scalarVersion && scalarVersion==1)
            {
                if(lmc.Call("RegisterScalarEditor",Mod,typeof(global::EquipmentVanitySwitch.Common.UI.IntegerPrecisionElement),typeof(int)) is not true)
                    Mod.Logger.Warn("[EVS] LMC integer precision scalar rejected");
                if(lmc.Call("RegisterScalarEditor",Mod,typeof(global::EquipmentVanitySwitch.Common.UI.VisibilityBatchElement),typeof(global::EquipmentVanitySwitch.Common.VisibilityControlState)) is not true)
                    Mod.Logger.Warn("[EVS] LMC visibility batch scalar rejected");
            }
        }
        catch(Exception ex){Mod.Logger.Warn("[EVS] LMC scalar registration unavailable: "+ex.GetType().Name);}
        try
        {
            if(lmc.Call("GetScalarEditorApiVersion") is int colorVersion && colorVersion==1 &&
                lmc.Call("RegisterScalarEditor",Mod,typeof(global::EquipmentVanitySwitch.Common.UI.OutlineColorElement),typeof(Microsoft.Xna.Framework.Color)) is not true)
                Mod.Logger.Warn("[EVS] LMC outline color scalar rejected");
        }
        catch(Exception ex){Mod.Logger.Warn("[EVS] LMC color registration unavailable: "+ex.GetType().Name);}
        try
        {
            bool v2=false;
            try { v2=lmc.Call("GetReadOnlyPanelApiVersionV2") is int typed && typed==2; }
            catch(Exception) { /* Older consumer. */ }
            if(v2)
            {
                if(lmc.Call("RegisterReadOnlyPanelV2",Mod,"EquipmentStatistics",
                    "Mods.EquipmentVanitySwitch.Statistics.Title",new[]{nameof(EVSClientConfig),nameof(EVSServerConfig)},
                    "GetStatisticsRowsV1","GetStatisticsRowsV2") is not true)
                    Mod.Logger.Warn("[EVS] LMC V2 read-only panel rejected; standalone retained");
            }
            else if(lmc.Call("GetReadOnlyPanelApiVersion") is int version && version==1)
            {
                bool ok=lmc.Call("RegisterReadOnlyPanel",Mod,"EquipmentStatistics",
                    "Mods.EquipmentVanitySwitch.Statistics.Title",new[]{nameof(EVSClientConfig),nameof(EVSServerConfig)},
                    "GetStatisticsRowsV1") is true;
                if(!ok) Mod.Logger.Warn("[EVS] LMC read-only panel rejected; standalone retained");
            }
        }
        catch(Exception ex){Mod.Logger.Warn("[EVS] LMC registration unavailable: "+ex.GetType().Name);}
    }
    public override void PostUpdateEverything()
    {
        if(!TryLocalPlayer(out var player))
        {
            Clear();
            return;
        }
        bool enabled=ModContent.GetInstance<EVSClientConfig>().DebugMode;
        if(enabled!=debugEnabled)
        {
            debugEnabled=enabled;debugReported=false;lastDebugSummary=null;
            owner?.Logger.Info("[EVS][DIAGNOSTICS][STATE] enabled="+(enabled?"true":"false"));
        }
        ulong now=Main.GameUpdateCount;
        if(enabled && (!debugReported || now<lastDebug || now-lastDebug>=30))
        {
            lastDebug=now;debugReported=true;
            string fingerprint=Fingerprint(Current(player));
            if(fingerprint!=lastDebugSummary)
            {
                lastDebugSummary=fingerprint;
                owner?.Logger.Info("[EVS][DIAGNOSTICS][OBS] "+fingerprint);
            }
        }
        if(pendingPrint)
        {
            pendingPrint=false;
            Print();
        }
    }
    private static void Clear()
    {
        accessory=default;armor=default;sets=default;cachedRows=null;cachedView=default;
        culture=null;pendingPrint=false;debugEnabled=debugReported=false;lastDebugSummary=null;
        lastDebug=rowTick=0;
    }
    public override void OnWorldLoad()=>Clear();
    public override void OnWorldUnload()=>Clear();
    public override void Unload(){Clear();owner=null;}
}
