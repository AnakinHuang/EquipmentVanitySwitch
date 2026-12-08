using System;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;
using Terraria.ModLoader.Default;

namespace EquipmentVanitySwitch.Common.Vanity;

// Read-only original-body preflight against the actual A1/A2 target.
// This is NOT a hook installer. B3 must separately match the incoming
// (possibly other-Mod-modified) IL, including branches/locals, before
// committing any coherent visibility patch group.
internal static class NativeVanityTarget
{
    private const string ReviewedMvid = "8805824b-0d0b-4ae4-a8c3-1512ad3fe91c";
    private const BindingFlags DeclaredMethods = BindingFlags.Public | BindingFlags.NonPublic |
        BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    private static Func<ModAccessorySlotPlayer, int, bool> readShared;
    internal static bool Ready { get; private set; }

    internal static bool TryInitialize(out string detail)
    {
        Clear();
        try
        {
            Guid actual = typeof(Player).Module.ModuleVersionId;
            if (actual != new Guid(ReviewedMvid))
            {
                detail = "unreviewed tML MVID " + actual;
                return false;
            }

            MethodInfo inventory = Require(typeof(Main), "DrawInventory", typeof(void), 0x04f3);
            MethodInfo drawSlot = Require(typeof(AccessorySlotLoader), "DrawSlot", typeof(void), 0x1adf,
                typeof(Item[]), typeof(int), typeof(int), typeof(bool), typeof(int), typeof(int), typeof(bool));
            Require(typeof(AccessorySlotLoader), "DrawVisibility", typeof(bool), 0x1ade,
                typeof(bool).MakeByRefType(), typeof(int), typeof(int), typeof(int),
                typeof(int).MakeByRefType(), typeof(int).MakeByRefType(), typeof(Texture2D).MakeByRefType());
            Require(typeof(AccessorySlotLoader), "DrawRedirect", typeof(void), 0,
                typeof(Item[]), typeof(int), typeof(int), typeof(Vector2), typeof(bool));
            Require(typeof(AccessorySlotLoader), "Draw", typeof(bool), 0,
                typeof(int), typeof(bool), typeof(int), typeof(Color));
            Require(typeof(AccessorySlotLoader), "ModdedIsSpecificItemSlotUnlockedAndUsable", typeof(bool), 0x1ae5,
                typeof(int), typeof(Player), typeof(bool));

            MethodInfo frame = Require(typeof(Player), "PlayerFrame", typeof(void), 0x0ae8);
            MethodInfo visible = Require(typeof(Player), "UpdateVisibleAccessories", typeof(void), 0x0aed);
            Require(typeof(ModAccessorySlotPlayer), "UpdateVisibleVanityAccessories", typeof(void), 0x2e89);
            MethodInfo dyes = Require(typeof(Player), "UpdateDyes", typeof(void), 0x09e6);
            Require(typeof(ModAccessorySlotPlayer), "UpdateDyes", typeof(void), 0, typeof(bool));
            Require(typeof(Player), "UpdateItemDye", typeof(void), 0x09e7,
                typeof(bool), typeof(bool), typeof(Item), typeof(Item));
            MethodInfo vanity = Require(typeof(Player), "ApplyEquipVanity", typeof(void), 0x0a19, typeof(Item));

            // Offsets are evidence checks for the one exact MVID only.
            // Never use them as patch offsets in an incoming ILContext.
            RequireCall(inventory, 0x179b, "Terraria.ModLoader.AccessorySlotLoader", "DrawAccSlots");
            RequireCall(drawSlot, 0x0178, "Terraria.ModLoader.AccessorySlotLoader", "DrawRedirect");
            RequireCall(frame, 0x00d7, "Terraria.Player", "UpdateVisibleAccessories");
            RequireCall(visible, 0x0020, "Terraria.Player", "UpdateVisibleAccessories");
            RequireCall(visible, 0x002f, "Terraria.ModLoader.PlayerLoader", "UpdateVisibleAccessories");
            RequireCall(visible, 0x0058, "Terraria.Player", "UpdateVisibleAccessory");
            RequireCall(visible, 0x0067, "Terraria.ModLoader.PlayerLoader", "UpdateVisibleVanityAccessories");
            RequireCall(dyes, 0x0229, "Terraria.ModLoader.Default.ModAccessorySlotPlayer", "UpdateDyes");
            RequireCall(dyes, 0x023a, "Terraria.ModLoader.Default.ModAccessorySlotPlayer", "UpdateDyes");
            RequireCall(vanity, 0x01b0, "Terraria.ModLoader.ItemLoader", "UpdateVanity");

            MethodInfo shared = Require(typeof(ModAccessorySlotPlayer), "IsSharedSlot", typeof(bool), 0, typeof(int));
            if (shared.IsStatic)
                throw new InvalidOperationException("IsSharedSlot is not an instance method");
            readShared = (Func<ModAccessorySlotPlayer, int, bool>)shared.CreateDelegate(
                typeof(Func<ModAccessorySlotPlayer, int, bool>));
            Ready = true;
            detail = "MVID " + actual + "; 14 signatures, 10 original call anchors, cached shared-slot reader";
            return true;
        }
        catch (Exception ex)
        {
            Clear();
            detail = ex.GetType().Name + ": " + ex.Message;
            return false;
        }
    }

    internal static void Clear()
    {
        Ready = false;
        readShared = null;
    }

    internal static bool TryReadShared(ModAccessorySlotPlayer slots, int type, out bool shared)
    {
        shared = false;
        if (!Ready || readShared == null || slots == null || type < 0 ||
            type >= slots.LoadedSlotCount || type >= slots.SlotCount)
            return false;
        try
        {
            shared = readShared(slots, type);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static MethodInfo Require(Type owner, string name, Type returns, int row, params Type[] parameters)
    {
        MethodInfo method = owner.GetMethod(name, DeclaredMethods, null, parameters, null);
        if (method == null || method.ReturnType != returns ||
            (row != 0 && method.MetadataToken != (0x06000000 | row)) ||
            method.GetMethodBody() == null)
            throw new InvalidOperationException("Target signature/body mismatch: " + owner.FullName + "." + name);
        return method;
    }

    private static void RequireCall(MethodInfo source, int offset, string owner, string name)
    {
        byte[] il = source.GetMethodBody()?.GetILAsByteArray();
        if (il == null || offset < 0 || offset > il.Length - 5 ||
            (il[offset] != 0x28 && il[offset] != 0x6f))
            throw new InvalidOperationException("Call anchor absent: " + source.DeclaringType.FullName + "." +
                source.Name + " IL_" + offset.ToString("x4"));
        int token = il[offset + 1] | (il[offset + 2] << 8) | (il[offset + 3] << 16) | (il[offset + 4] << 24);
        MethodBase called = source.Module.ResolveMethod(token);
        if (called?.DeclaringType?.FullName != owner || called.Name != name)
            throw new InvalidOperationException("Call anchor target mismatch: " + source.Name +
                " IL_" + offset.ToString("x4") + " expected " + owner + "." + name);
    }
}

internal sealed class NativeVanityTargetSystem : ModSystem
{
    public override void PostSetupContent()
    {
        bool ready = NativeVanityTarget.TryInitialize(out string detail);
        // One scoped evidence line per content load; no per-frame diagnostics.
        Mod.Logger.Info("[EVS] VII-B2b original target preflight: " +
            (ready ? "PASS" : "UNAVAILABLE") + " | " + detail + " | no hooks installed");
        ArmorVanityHooks.Install(Mod);
        AccessoryVanityHooks.Install(Mod);
        VanityCosmeticSync.Initialize(Mod);
    }

    public override void Unload()
    {
        VanityCosmeticSync.Unload();
        AccessoryVanityHooks.Uninstall(Mod);
        ArmorVanityHooks.Uninstall(Mod);
        NativeVanitySlotBoundary.Clear();
        NativeVanityTarget.Clear();
    }
}
