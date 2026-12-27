// Isolated orchestration fixtures, not a replacement for the real tML binary.
using System;
using System.Collections.Generic;
using System.Linq;
using EquipmentVanitySwitch.Common.Functional;
using EquipmentVanitySwitch.Common.Vanity;
using Terraria.ModLoader;
using Terraria.ModLoader.Default;

namespace Terraria
{
    public class Item
    {
        public string Name;
        public int type,netID,prefix,wingSlot,shoeSlot,headSlot=-1,bodySlot=-1,legSlot=-1;
        public bool accessory,expertOnly;
        public int UpgradeDefense;
        public bool IsAir => type==0;
        public Item(string name,int id=0,bool accessory=false)
        { Name=name;type=netID=id;this.accessory=accessory; }
    }
    public static class Main { public static ulong GameUpdateCount; public static bool expertMode; }
    public class Player
    {
        public Item[] armor=Enumerable.Range(0,20).Select(i=>new Item("air"+i)).ToArray();
        public bool[] hideVisibleAccessory=new bool[10],Unlocked=Enumerable.Repeat(true,20).ToArray();
        public int CurrentLoadoutIndex,wingsLogic,statDefense;
        public readonly ModAccessorySlotPlayer Slots=new();
        public readonly List<string> Calls=new(), ModCallbacks=new(), Tails=new();
        public string ThrowOn;
        public bool IsItemSlotUnlockedAndUsable(int i)=>Unlocked[i];
        public T GetModPlayer<T>() where T:class => Slots as T;
        public void GrantPrefixBenefits(Item item) => Calls.Add("P:"+item.Name);
        public void GrantArmorBenefits(Item item)
        {
            if (ArmorPieceExecution<Player,Item>.SuppressRepeatedEntry(this,item)) return;
            Calls.Add("E:"+item.Name);
            if (ThrowOn==item.Name) throw new InvalidOperationException("fixture");
            if (!AccessoryExecution<Player,Item>.SkipModCallbacks(this,item,AccessoryPhase.Equip) &&
                !ArmorPieceExecution<Player,Item>.SkipModCallbacks(this,item)) ModCallbacks.Add("E:"+item.Name);
        }
        public void ApplyEquipFunctional(Item item,bool hide)
        {
            Calls.Add("F:"+item.Name+":"+hide);
            if (!AccessoryExecution<Player,Item>.SkipModCallbacks(this,item,AccessoryPhase.Functional))
                ModCallbacks.Add("F:"+item.Name);
            if (!AccessoryExecution<Player,Item>.SuppressFunctionalTail(this,item)) Tails.Add(item.Name);
        }
    }
}
namespace Terraria.ModLoader
{
    using Terraria;
    public class Mod
    {
        public readonly FixtureLogger Logger=new();
    }
    public class FixtureLogger
    {
        public readonly List<string> Messages=new();
        public void Warn(string text)=>Messages.Add(text);
        public void Info(string text)=>Messages.Add(text);
    }
    public static class ModContent
    {
        public static T GetInstance<T>() where T:new()=>new T();
    }
    public class ModAccessorySlot
    {
        public string FullName;
        public Item VanityItem;
        public bool Enabled=true,HideVisuals;
    }
    public class AccessorySlotLoader
    {
        public bool ModdedIsItemSlotUnlockedAndUsable(int i,Player p)=>p.Slots.Items[i].Enabled;
        public ModAccessorySlot Get(int i,Player p)=>p.Slots.Items[i];
    }
    public static class LoaderManager
    {
        public static T Get<T>() where T:new()=>new T();
    }
}
namespace Terraria.ModLoader.Default
{
    public class ModAccessorySlotPlayer
    {
        public readonly List<ModAccessorySlot> Items=new();
        public int SlotCount=>Items.Count;
    }
}
namespace EquipmentVanitySwitch.Common
{
    internal static class ArmorSlots
    {
        internal static void Grant(Terraria.Player p, Terraria.Item item)
        {
            if (item.prefix > 0) p.GrantPrefixBenefits(item);
        }
    }
    internal sealed class EVSServerConfig
    {
        internal AccessoryOptions Options;
        internal ArmorOptions ArmorOptions;
        internal bool EnableFunctionalVanity=>Options.Master || ArmorOptions.Master;
        internal bool EnableAccessoryPrefixes=>Options.Prefixes;
        internal HashSet<int> ExcludedArmor=new(),ExcludedAccessories=new();
    }
    public sealed class EVSClientConfig { public bool DebugMode=false; }
}
namespace EquipmentVanitySwitch.Common.Diagnostics
{
    using Terraria;
    internal static class EquipmentDiagnostics
    {
        internal static Player Local;
        internal static AccessoryPlanRow<Item>[] AccessoryRows;
        internal static ArmorPlanRow<Item>[] ArmorRows;
        internal static int Phases,Pieces;
        internal static int? Occupied;
        internal static bool TryLocalPlayer(out Player p){p=Local;return p!=null;}
        internal static void BeginArmor(Player p){ArmorRows=null;Pieces=0;}
        internal static void BeginAccessories(Player p){AccessoryRows=null;Phases=0;Occupied=null;}
        internal static void ObserveArmor(Player p,ArmorOptions o,ArmorPlanRow<Item>[] r,int n,bool externalOwner=false)
        {ArmorRows=r;Pieces=n;}
        internal static void ObserveAccessories(Player p,AccessoryOptions o,AccessoryPlanRow<Item>[] r,int? occupied,int phases,AntisocialCoverage c=default)
        {AccessoryRows=r;Occupied=occupied;Phases=phases;}
    }
}
namespace EquipmentVanitySwitch.Common.Vanity
{
    using Terraria;
    internal static class NativeVanitySlotIdentity
    {
        // Deliberately absent visibility/registry identity: must not veto a grant.
        internal static bool TryModVanity(Player p,int i,out ModAccessorySlot slot,out VanitySlotKey key)
        {slot=null;key=default;return false;}
    }
}
namespace EquipmentVanitySwitch.Common.Functional
{
    using Terraria;
    internal static class NativeAccessoryGrantHooks
    {
        internal static bool Ready;
        internal static int Checks;
        internal static bool CheckCurrentHooks(){Checks++;return Ready;}
    }
    internal static class NativeArmorPieceHooks { internal static bool Ready=>NativeAccessoryGrantHooks.Ready; }
    internal static class FunctionalProviderCoverage
    {
        internal static bool Known=true,ArmorKnown=true,ArmorOwned;
        internal static AntisocialCoverage Coverage;
        internal static bool TryRead(out AntisocialCoverage c){c=Coverage;return Known;}
        internal static bool TryReadArmor(out bool owned){owned=ArmorOwned;return ArmorKnown;}
    }
    internal static class NativeAccessoryEligibility
    {
        internal static AccessoryItem<Item> Describe(Item i)=>i==null||i.IsAir?default:new(i,i.type,i.netID,i.wingSlot,false,i.shoeSlot>0);
        internal static bool DifficultyAllowed(Item i)=>i!=null&&(!i.expertOnly||Terraria.Main.expertMode);
    }
    internal static class CatalystArmor
    {
        internal static int Defense(Item item) => item.UpgradeDefense;
    }
    internal static class FunctionalArmorRuntime
    {
        internal static bool Excluded(EVSServerConfig c,Item i)=>i!=null&&c.ExcludedArmor.Contains(i.type);
        internal static ArmorItem<Item> Describe(Item i)=>i==null||i.IsAir?default:new(i,i.type,i.netID,i.prefix,i.headSlot,i.bodySlot,i.legSlot,i.accessory);
        internal static void ClearTooltip(Player p){}
        internal static void PublishFull(Player p,ArmorOptions o,ArmorPlanRow<Item>[] rows){}
    }
    internal static class FunctionalAccessoryRuntime
    {
        internal static bool Excluded(EVSServerConfig c,Item i)=>i!=null&&c.ExcludedAccessories.Contains(i.type);
        internal static void ClearTooltip(Player p){}
        internal static void PublishFull(Player p,AccessoryOptions o,AccessoryPlanRow<Item>[] rows){}
    }
}
