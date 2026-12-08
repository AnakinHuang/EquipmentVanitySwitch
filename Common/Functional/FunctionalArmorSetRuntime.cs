using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Terraria;
using Terraria.ModLoader;

namespace EquipmentVanitySwitch.Common.Functional;

// One actual native set pass per wearer/tick. At most one selected
// native condition group uses the full vanity triple; explicit-triple
// ItemLoader callbacks follow. No equipment substitution or set replay.
internal static class FunctionalArmorSetRuntime
{
    private sealed class Pending
    {
        internal Player Player;
        internal ulong Tick;
        internal int Loadout;
        internal EVSServerConfig Config;
        internal ArmorOptions Options;
        internal ArmorItem<Item>[] Existing;
        internal Item[] Ordinary;
        internal ArmorItem<Item>[] OrdinaryStamps;
        internal ArmorCandidate<Item>[] Vanity;

        internal bool Valid()
        {
            var p=Player;
            if (!NativeArmorSetHooks.Ready || !NativeArmorPieceHooks.Ready ||
                !FunctionalArmorRuntime.Context(p) || Tick!=Main.GameUpdateCount || Loadout!=p.CurrentLoadoutIndex ||
                !ReferenceEquals(ModContent.GetInstance<EVSServerConfig>(),Config) || Config.ArmorOptions!=Options ||
                !Options.WantsSets || Config.ExcludedArmor==null ||
                !FunctionalProviderCoverage.TryReadArmor(out bool foreign) || foreign ||
                Existing.Any(x=>FunctionalArmorRuntime.Describe(x.Item)!=x))
                return false;
            for (int i=0;i<3;i++)
            {
                var c=Vanity[i];
                if (Ordinary[i]==null || !ReferenceEquals(p.armor[i],Ordinary[i]) ||
                    FunctionalArmorRuntime.Describe(p.armor[i])!=OrdinaryStamps[i] ||
                    !ReferenceEquals(p.armor[10+i],c.Item.Item) || FunctionalArmorRuntime.Describe(c.Item.Item)!=c.Item ||
                    !p.IsItemSlotUnlockedAndUsable(i) || !p.IsItemSlotUnlockedAndUsable(10+i) ||
                    !NativeAccessoryEligibility.DifficultyAllowed(c.Item.Item) ||
                    FunctionalArmorRuntime.Excluded(Config,c.Item.Item)) return false;
            }
            return true;
        }
        internal bool Triple(Item h,Item b,Item l,bool extra) =>
            extra ? ReferenceEquals(h,Vanity[0].Item.Item) && ReferenceEquals(b,Vanity[1].Item.Item) &&
                ReferenceEquals(l,Vanity[2].Item.Item) :
                ReferenceEquals(h,Ordinary[0]) && ReferenceEquals(b,Ordinary[1]) && ReferenceEquals(l,Ordinary[2]);
    }

    private sealed class Frame
    {
        internal Pending Plan;
        internal readonly SetRewardLedger Ledger=new();
        internal bool Invalid, Extra, InsideLoader, OrdinarySeen, ExtraSeen;
        internal int Entered;
        internal bool SelectionConsumed,NativeStarted;
        internal int NativeGroup=-1,NativeDescriptions;
        internal SetEquipIds NativeIds,NormalIds;
        internal string NativeDescription;
    }

    [ThreadStatic] private static Pending pending;
    [ThreadStatic] private static Frame frame;
    private static Mod owner;
    private static bool suspended;
    internal static bool IsSuspended => suspended;
    private static readonly HashSet<string> reported=new(StringComparer.Ordinal);
    private static readonly Dictionary<Type,MethodInfo> methods=new();

    internal static void Initialize(Mod mod) { ClearWorld(); owner=mod; }
    internal static void Disarm(Player p) { if (ReferenceEquals(pending?.Player,p)) pending=null; }

    internal static void Arm(Player p,EVSServerConfig config,ArmorOptions options,
        ArmorItem<Item>[] existing,Item[] ordinary,ArmorItem<Item>[] stamps,ArmorCandidate<Item>[] triple)
    {
        if (suspended || !NativeArmorSetHooks.Ready || frame!=null ||
            ordinary.Any(x=>x==null)) return;
        pending=new(){Player=p,Tick=Main.GameUpdateCount,Loadout=p.CurrentLoadoutIndex,Config=config,
            Options=options,Existing=existing,Ordinary=ordinary,OrdinaryStamps=stamps,Vanity=triple};
    }

    internal static void AroundSet(NativeArmorSetHooks.OrigSet orig,Player p,int i)
    {
        if (frame!=null)
        {
            if (ReferenceEquals(frame.Plan.Player,p))
            {
                frame.Invalid=true;
                if (frame.Extra) return; // no nested same-wearer extra replay
            }
            orig(p,i); return;
        }
        var plan=pending;
        if (ReferenceEquals(plan?.Player,p)) pending=null;
        bool armed=false;
        try
        {
            armed=!suspended && ReferenceEquals(plan?.Player,p) &&
                NativeArmorSetHooks.CheckCurrentHooks() && plan.Valid();
        }
        catch (Exception ex) { Suspend("preflight",ex); }
        if (!armed) { orig(p,i); return; }

        var current=new Frame{Plan=plan};
        frame=current;
        try
        {
            try { orig(p,i); } // single original pass; native groups execute in original order
            catch(Exception ex)
            {
                if(current.NativeStarted) Suspend("native-group-original-pass-failed",ex);
                throw; // preserve the original exception semantics, never retry
            }
            string originalDescription=p.setBonus;
            try
            {
                if (current.NativeStarted)
                {
                    if(current.NativeDescriptions!=1 || current.Invalid || !plan.Valid())
                    {
                        Suspend("native-group-context-changed",null);
                        return;
                    }
                    current.Entered++;
                    Notice("native-group-completed key="+NativeSetGroupPolicy.At(current.NativeGroup).Key);
                }
                if (current.Invalid || !current.OrdinarySeen ||
                    !NativeArmorSetHooks.CheckCurrentHooks(true) || !plan.Valid()) return;
                current.Extra=true;
                if (plan.Options.ModCallbacks && !current.Invalid && plan.Valid())
                {
                    ItemLoader.UpdateArmorSet(p,plan.Vanity[0].Item.Item,plan.Vanity[1].Item.Item,plan.Vanity[2].Item.Item);
                    if (!current.ExtraSeen) current.Invalid=true;
                }
                if (current.Invalid || !plan.Valid()) Suspend("set-context-changed",null);
                else
                {
                    int native=current.NativeStarted?1:0;
                    EquipmentVanitySwitch.Common.Diagnostics.EquipmentDiagnostics.ObserveSets(p,plan.Options,
                        native,current.Entered-native,current.NativeDescription);
                    if (current.Entered>0) Notice("dispatch-completed callbacks-and-groups="+current.Entered);
                }
            }
            catch (Exception ex) { Suspend("extra-set-dispatch",ex); }
            finally { if (current.Extra) p.setBonus=originalDescription; }
        }
        finally { frame=null; }
    }

    // Called exactly once at the edited native entry. A nested native
    // invocation cannot acquire the same frame's selection.
    internal static int SelectNativeGroup(Player p)
    {
        var f=frame;
        if(f==null || !ReferenceEquals(f.Plan.Player,p) || f.SelectionConsumed ||
            f.Invalid || !NativeArmorSetHooks.HasNativeRegions) return -1;
        f.SelectionConsumed=true;
        try
        {
            if(!f.Plan.Valid()) return -1;
            f.NormalIds=new(p.head,p.body,p.legs);
            if(f.NormalIds!=new SetEquipIds(f.Plan.Ordinary[0].headSlot,
                f.Plan.Ordinary[1].bodySlot,f.Plan.Ordinary[2].legSlot)) return -1;
            f.NativeIds=new(f.Plan.Vanity[0].Item.Head,f.Plan.Vanity[1].Item.Body,f.Plan.Vanity[2].Item.Legs);
            f.NativeGroup=NativeSetGroupPolicy.Select(f.NormalIds,f.NativeIds);
            if(f.NativeGroup<0 && f.Plan.Vanity.All(x=>x.Item.Item.ModItem==null))
                Notice("native-group-not-admitted-or-conflict");
            return f.NativeGroup;
        }
        catch(Exception ex) { f.Invalid=true;Suspend("native-group-selection",ex);return -1; }
    }

    internal static bool BeginNativeGroup(Player p,int group)
    {
        var f=frame;
        if(f==null || !ReferenceEquals(f.Plan.Player,p) || f.Invalid || f.NativeStarted ||
            f.NativeGroup!=group || !NativeArmorSetHooks.HasNativeRegions) return false;
        try
        {
            if(!f.Plan.Valid() || f.NormalIds!=new SetEquipIds(p.head,p.body,p.legs) ||
                !NativeArmorSetHooks.CheckCurrentHooks(true)) return false;
            f.NativeStarted=true;
            return true;
        }
        catch(Exception ex) { f.Invalid=true;Suspend("native-group-preflight",ex);return false; }
    }

    // Called only from the selected local group. Never switch to the
    // ordinary tuple part-way through: that would synthesize a mixed set.
    internal static int ReadNativeEquip(Player p,int part)
    {
        var f=frame;
        if(f==null || !ReferenceEquals(f.Plan.Player,p) || !f.NativeStarted)
            throw new InvalidOperationException("Native group scope lost");
        return part switch {0=>f.NativeIds.Head,1=>f.NativeIds.Body,2=>f.NativeIds.Legs,
            _=>throw new InvalidOperationException("Native group part")};
    }

    internal static void RecordNativeDescription(Player p,string value)
    {
        var f=frame;
        if(f==null || !ReferenceEquals(f.Plan.Player,p) || !f.NativeStarted)
            throw new InvalidOperationException("Native description scope lost");
        f.NativeDescriptions++;
        f.NativeDescription=value;
    }

    internal static void AroundLoader(NativeArmorSetHooks.OrigLoader orig,Player p,Item h,Item b,Item l)
    {
        var f=frame;
        if (f==null || !ReferenceEquals(f.Plan.Player,p)) { orig(p,h,b,l); return; }
        if (f.InsideLoader || !f.Plan.Triple(h,b,l,f.Extra) || (f.Extra?f.ExtraSeen:f.OrdinarySeen))
        {
            f.Invalid=true;
            if (!f.Extra) orig(p,h,b,l);
            return;
        }
        if (f.Extra) f.ExtraSeen=true; else f.OrdinarySeen=true;
        f.InsideLoader=true;
        try { orig(p,h,b,l); }
        finally { f.InsideLoader=false; }
    }

    private static SetRewardIdentity ModIdentity(ModItem item)
    {
        Type type=item.GetType();
        if (!methods.TryGetValue(type,out var method))
        {
            method=type.GetMethod(nameof(ModItem.UpdateArmorSet),BindingFlags.Public|BindingFlags.Instance,
                null,new[]{typeof(Player)},null);
            methods[type]=method;
        }
        // A shared override is conservatively one identity even across
        // distinct instances. Cannot infer arbitrary provider semantics.
        return new(false,method,null);
    }

    private static bool Scoped(Player p) =>
        frame!=null && ReferenceEquals(frame.Plan.Player,p) && frame.InsideLoader;

    private static bool Allow(Player p,Func<SetRewardIdentity> identify)
    {
        var f=frame;
        if (!Scoped(p)) return true;
        if (f.Extra)
        {
            if (f.Invalid || !f.Plan.Valid()) { f.Invalid=true; return false; }
            var identity=identify();
            if (!SetRewardLedger.Valid(identity)) { f.Invalid=true; return false; }
            if (!f.Ledger.TryEnterExtra(identity)) return false;
            f.Entered++;
            return true;
        }
        // Any failure to identify an ordinary provider must never prevent
        // the original callback, but invalidates the extra set pass.
        try { if (!f.Ledger.ObserveOrdinary(identify())) f.Invalid=true; }
        catch { f.Invalid=true; }
        return true;
    }
    internal static void ModCallback(ModItem item,Player p)
    {
        // No captured delegate allocation in the normal disabled path.
        if (!Scoped(p)) { item.UpdateArmorSet(p); return; }
        if (Allow(p,()=>ModIdentity(item))) item.UpdateArmorSet(p);
    }
    internal static void GlobalCallback(GlobalItem item,Player p,string key)
    {
        if (!Scoped(p)) { item.UpdateArmorSet(p,key); return; }
        if (Allow(p,()=>new(true,item.GetType(),key))) item.UpdateArmorSet(p,key);
    }

    internal static void Notice(string detail)
    {
        if (reported.Count<64 && reported.Add(detail)) owner?.Logger.Info("[EVS][ARMOR-SET] "+detail);
    }
    internal static void Suspend(string detail,Exception ex)
    {
        if (suspended) return;
        suspended=true;
        owner?.Logger.Warn("[EVS][ARMOR-SET] SUSPENDED | "+detail+
            (ex==null?"":" | "+ex.GetType().Name+": "+ex.Message));
    }
    internal static void ClearWorld() { pending=null; frame=null; suspended=false; reported.Clear(); }
    internal static void Unload() { ClearWorld(); methods.Clear(); owner=null; }
}
