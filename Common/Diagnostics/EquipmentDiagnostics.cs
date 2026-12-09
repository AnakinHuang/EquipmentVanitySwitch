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
        int Occupied,int Denied,int External,int Budget,int Category,int Excluded,int WingLimit);
    private readonly record struct ArmorSample(int Pieces,int Parts,int Denied);
    private readonly record struct SetSample(int Native,int Mod,string Description);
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
    private static string lastDebugSummary,lastChatSummary;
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
        try { if(Local(p)){armor=default;sets=default;} } catch(Exception) { armor=default;sets=default; }
    }
    internal static void ObserveAccessories(Player p,AccessoryOptions options,
        AccessoryPlanRow<Item>[] plan,int occupied,int phases)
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
                new(native,mod,phases,wings,shoes,occupied,denied,external,budget,category,excluded,wingLimit));
        }
        catch(Exception) { accessory=default; }
    }

    internal static void ObserveArmor(Player p,ArmorOptions options,ArmorPlanRow<Item>[] plan,
        int pieces)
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
            armor=new(p,Main.GameUpdateCount,p.CurrentLoadoutIndex,options,new(pieces,parts,denied));
        }
        catch(Exception) { armor=default; }
    }

    internal static void ObserveSets(Player p,ArmorOptions options,int native,int mod,string description)
    {
        try
        {
            if(!Local(p)) return;
            sets=new(p,Main.GameUpdateCount,p.CurrentLoadoutIndex,options,new(native,mod,description));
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
            NativeAccessoryGrantHooks.Ready,NativeArmorPieceHooks.Ready,NativeArmorSetHooks.Ready,
            FunctionalAccessoryRuntime.IsSuspended,FunctionalArmorRuntime.IsSuspended,FunctionalArmorSetRuntime.IsSuspended,
            accessory.Read(p,a),armor.Read(p,b),sets.Read(p,b));
    }
    private static string YesNo(bool b)=>L(b?"Yes":"No");
    private static string OnOff(bool b)=>L(b?"On":"Off");
    private static string Num(int? n)=>n.HasValue?n.Value.ToString(System.Globalization.CultureInfo.InvariantCulture):L("Unavailable");
    private static string State(bool requested,bool ready,bool suspended,bool observed) =>
        !requested?L("Disabled"):suspended?L("Suspended"):!ready?L("Unavailable"):
        observed?L("Observed"):L("NotObserved");
    private static string[][] Build(View v)
    {
        var result=new List<string[]>();
        void Add(string id,string group,string label,string value,string tip)
        {
            result.Add(new[]{id,L(group),L(label),EquipmentObservationPolicy.Literal(value,128),L(tip)});
        }
        var a=v.Accessory;var b=v.Armor;
        var ac=v.AccessoryReady&&!v.AccessorySuspended?v.AccessoryObserved:null;
        var ar=v.ArmorReady&&!v.ArmorSuspended?v.ArmorObserved:null;
        var se=v.SetReady&&!v.SetSuspended&&!v.ArmorSuspended?v.SetObserved:null;
        bool accRequested=a.Grants!=AccessoryGrant.None && (!a.LimitsValid || a.HasAvailableDomain);
        bool armorRequested=b.Grants!=ArmorGrant.None;
        bool setRequested=b.WantsSets;
        string n(int? value,bool requested)=>requested?Num(value):L("Disabled");
        string part(int bit)=>!armorRequested?L("Disabled"):ar is ArmorSample q?YesNo((q.Parts&bit)!=0):L("Unavailable");
        Add("State.Functional","Overview","Functional",OnOff(a.Master),"RequestedTip");
        Add("State.Loadout","Overview","Loadout",Num(v.Loadout+1),"LoadoutTip");
        Add("Visibility.Requested","Overview","Visibility",OnOff(v.Visible),"RequestedTip");
        Add("Visibility.Armor","Overview","ArmorControls",YesNo((v.Visibility&1)!=0),"VisibilityTip");
        Add("Visibility.Accessory","Overview","AccessoryControls",YesNo((v.Visibility&2)!=0),"VisibilityTip");
        Add("Visibility.Mod","Overview","ModControls",YesNo((v.Visibility&4)!=0),"VisibilityTip");
        Add("Accessory.State","Accessories","Sample",a.LimitsValid?State(accRequested,v.AccessoryReady,v.AccessorySuspended,ac.HasValue):L("Invalid"),"SampleTip");
        Add("Accessory.Effects","Accessories","AccessoryEffects",OnOff(a.Effects),"RequestedTip");
        Add("Accessory.Prefix","Accessories","Prefixes",OnOff(a.Prefixes),"RequestedTip");
        Add("Accessory.ModSlots","Accessories","ModSlots",OnOff(a.ModSlots),"RequestedTip");
        Add("Accessory.NativeLimit","Accessories","NativeLimit",Num(a.NativeLimit),"LimitTip");
        Add("Accessory.ModLimit","Accessories","ModLimit",a.UnlimitedMod?L("Unlimited"):Num(a.ModLimit),"LimitTip");
        Add("Accessory.WingsAllowed","Accessories","WingsAllowed",OnOff(a.AllowWings),"RequestedTip");
        Add("Accessory.MultipleWings","Accessories","MultipleWings",OnOff(a.AllowMultipleWings),"RequestedTip");
        Add("Accessory.ShoesAllowed","Accessories","ShoesAllowed",OnOff(a.AllowShoes),"RequestedTip");
        Add("Accessory.Native","Accessories","NativeGranted",n(ac?.Native,accRequested),"GrantTip");
        Add("Accessory.Mod","Accessories","ModGranted",n(ac?.Mod,accRequested),"GrantTip");
        Add("Accessory.Phases","Accessories","Phases",n(ac?.Phases,accRequested),"PhaseTip");
        Add("Accessory.Wings","Accessories","WingsGranted",n(ac?.Wings,accRequested),"GrantTip");
        Add("Accessory.Shoes","Accessories","ShoesGranted",n(ac?.Shoes,accRequested),"GrantTip");
        Add("Accessory.Occupied","Qualification","Occupied",n(ac?.Occupied,accRequested),"OccupiedTip");
        Add("Accessory.Denied","Qualification","Denied",n(ac?.Denied,accRequested),"DeniedTip");
        Add("Accessory.External","Qualification","External",n(ac?.External,accRequested),"DeniedTip");
        Add("Accessory.Budget","Qualification","Budget",n(ac?.Budget,accRequested),"DeniedTip");
        Add("Accessory.Category","Qualification","Category",n(ac?.Category,accRequested),"DeniedTip");
        Add("Accessory.WingLimit","Qualification","WingLimit",n(ac?.WingLimit,accRequested),"WingLimitTip");
        Add("Accessory.Excluded","Qualification","Excluded",n(ac?.Excluded,accRequested),"DeniedTip");
        Add("Armor.State","Armor","Sample",State(armorRequested,v.ArmorReady,v.ArmorSuspended,ar.HasValue),"SampleTip");
        Add("Armor.Base","Armor","Base",OnOff(b.BaseStats),"RequestedTip");
        Add("Armor.Special","Armor","Special",OnOff(b.Special),"RequestedTip");
        Add("Armor.Callbacks","Armor","Callbacks",OnOff(b.ModCallbacks),"RequestedTip");
        Add("Armor.HeadAllowed","Armor","HeadAllowed",OnOff(b.Head),"RequestedTip");
        Add("Armor.BodyAllowed","Armor","BodyAllowed",OnOff(b.Body),"RequestedTip");
        Add("Armor.LegsAllowed","Armor","LegsAllowed",OnOff(b.Legs),"RequestedTip");
        Add("Armor.Pieces","Armor","Pieces",n(ar?.Pieces,armorRequested),"GrantTip");
        Add("Armor.Head","Armor","HeadGranted",part(1),"GrantTip");
        Add("Armor.Body","Armor","BodyGranted",part(2),"GrantTip");
        Add("Armor.Legs","Armor","LegsGranted",part(4),"GrantTip");
        Add("Armor.Denied","Armor","Denied",n(ar?.Denied,armorRequested),"DeniedTip");
        Add("Set.State","Sets","Sample",State(setRequested,v.SetReady,v.SetSuspended,se.HasValue),"SampleTip");
        Add("Set.Requested","Sets","SetRequested",OnOff(b.SetBonuses),"RequestedTip");
        Add("Set.Qualified","Sets","Qualified",!setRequested?L("Disabled"):se.HasValue?YesNo(se.Value.Native>0):L("Unavailable"),"QualifiedTip");
        Add("Set.Native","Sets","NativeSet",n(se?.Native,setRequested),"SetTip");
        Add("Set.Mod","Sets","ModSet",n(se?.Mod,setRequested),"SetTip");
        Add("Set.Description","Sets","Description",!setRequested?L("Disabled"):se.HasValue?
            (string.IsNullOrEmpty(se.Value.Description)?L("None"):se.Value.Description):L("Unavailable"),"DescriptionTip");
        var rows=result.ToArray();
        return EquipmentObservationPolicy.ValidRows(rows)?rows:Array.Empty<string[]>();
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
    internal static string[][] GetRows()=>EquipmentObservationPolicy.Copy(Rows());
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
        string Count(string key, int? value, bool requested, bool failed) =>
            !requested ? Line(key,B("Disabled"),"AAAAAA") :
            failed ? Line(key,B("Suspended"),"FF6E6E") :
            !value.HasValue ? Line(key,B("Unavailable"),"AAAAAA") :
            Line(key,value.Value.ToString(System.Globalization.CultureInfo.InvariantCulture));
        if (!TryLocalPlayer(out var player)) return "";
        var v = Current(player);
        bool a = v.Accessory.Grants != AccessoryGrant.None && v.Accessory.HasAvailableDomain;
        bool b = v.Armor.Grants != ArmorGrant.None;
        bool s = v.Armor.WantsSets;
        var ac = v.AccessoryReady && !v.AccessorySuspended ? v.AccessoryObserved : null;
        var ar = v.ArmorReady && !v.ArmorSuspended ? v.ArmorObserved : null;
        var se = v.SetReady && !v.SetSuspended && !v.ArmorSuspended ? v.SetObserved : null;
        return string.Join("\n",
            Line("Functional",B(v.Accessory.Master ? "On" : "Off"),v.Accessory.Master ? "F29AAE" : "AAAAAA"),
            Count("NativeAccessories",ac?.Native,a,v.AccessorySuspended || !v.Accessory.LimitsValid),
            Count("ModAccessories",ac?.Mod,a && v.Accessory.ModSlots,v.AccessorySuspended || !v.Accessory.LimitsValid),
            Count("ArmorPieces",ar?.Pieces,b,v.ArmorSuspended),
            Count("NativeSetPasses",se?.Native,s,v.SetSuspended),
            Count("ModSetPasses",se?.Mod,s && v.Armor.ModCallbacks,v.SetSuspended));
    }

    private static void Chat(string s)
    {
        var color=new Color(242,154,174);
        Main.NewText("[EVS]",color); Main.NewText(s,color);
    }
    internal static void RequestPrint()=>pendingPrint=true;
    public override void Load()=>owner=Mod;
    public override void PostSetupContent()
    {
        if(Main.dedServ || !ModLoader.TryGetMod("LiveModConfig",out var lmc)) return;
        try
        {
            if(lmc.Call("GetReadOnlyPanelApiVersion") is int version && version==1)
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
        if(!TryLocalPlayer(out _))
        {
            Clear();
            return;
        }
        bool enabled=ModContent.GetInstance<EVSClientConfig>().DebugMode;
        if(enabled!=debugEnabled)
        {
            debugEnabled=enabled;debugReported=false;lastDebugSummary=lastChatSummary=null;
            Chat(L(enabled?"DebugEnabled":"DebugDisabled"));
            owner?.Logger.Info("[EVS][DEBUG] state="+(enabled?"enabled":"disabled"));
        }
        ulong now=Main.GameUpdateCount;
        if(enabled && (!debugReported || now<lastDebug || now-lastDebug>=30))
        {
            lastDebug=now;debugReported=true;
            string summary=StatusSummary();
            string fingerprint=string.Join("|",Rows().Select(x=>x[0]+"="+x[3]));
            if(fingerprint!=lastDebugSummary)
            {
                lastDebugSummary=fingerprint;
                owner?.Logger.Info("[EVS][DEBUG] "+fingerprint);
                if(summary!=lastChatSummary) { lastChatSummary=summary; Chat(summary); }
            }
        }
        if(pendingPrint)
        {
            pendingPrint=false;
            var rows=Rows();
            if(rows.Length==0){Chat(L("Unavailable"));return;}
            Chat(L("Title")+"\n"+string.Join("\n",rows.Select(x=>x[2]+": "+x[3])));
        }
    }
    private static void Clear()
    {
        accessory=default;armor=default;sets=default;cachedRows=null;cachedView=default;
        culture=null;pendingPrint=false;debugEnabled=debugReported=false;lastDebugSummary=lastChatSummary=null;
        lastDebug=rowTick=0;
    }
    public override void OnWorldLoad()=>Clear();
    public override void OnWorldUnload()=>Clear();
    public override void Unload(){Clear();owner=null;}
}
