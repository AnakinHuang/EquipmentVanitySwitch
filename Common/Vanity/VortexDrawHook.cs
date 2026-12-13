using System;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace EquipmentVanitySwitch.Common.Vanity;

// Vanilla applies armor tint and attenuation AFTER DrawEffects. Replace
// only the scalar on the evaluation stack in that branch, before quantization.
// Never change Player.stealth, setVortex, the toggle or unrelated stealth branches.
internal static class VortexDrawHook
{
    private delegate float ResolveStealth(float original, ref PlayerDrawSet info);
    private static bool attached;
    internal static bool ShroomiteReady { get; private set; }
    internal static bool Ready { get; private set; }

    internal static void Install(Mod mod)
    {
        try
        {
            IL_PlayerDrawSet.BoringSetup_2 += Edit;
            attached = true;
            if (!Ready)
                mod.Logger.Warn("[EVS][VORTEX] Unrecognized draw path. Keeping native stealth.");
            else
                mod.Logger.Info("[EVS][VORTEX] Native Vortex drawing branch matched.");
            if (!ShroomiteReady)
                mod.Logger.Warn("[EVS][SHROOMITE] Unrecognized draw path. Keeping native stealth.");
        }
        catch (Exception error)
        {
            Ready = ShroomiteReady = false;
            mod.Logger.Warn($"[EVS][VORTEX] Using native stealth: {error.Message}");
        }
    }

    internal static void Uninstall()
    {
        Ready = ShroomiteReady = false;
        if (attached)
            IL_PlayerDrawSet.BoringSetup_2 -= Edit;
        attached = false;
    }

    private static void Edit(ILContext il)
    {
        Ready = ShroomiteReady = false;
        var code = il.Body.Instructions;
        int vortex = VortexDrawAnchor.Find(code);
        int shroomite = VortexDrawAnchor.Find(code, "shroomiteStealth");
        // Capture instruction identities before either insertion shifts indices.
        var vortexRead = vortex >= 0 ? code[vortex] : null;
        var shroomiteRead = shroomite >= 0 ? code[shroomite] : null;
        Ready = Inject(il, vortexRead, ResolveVortex);
        ShroomiteReady = Inject(il, shroomiteRead, ResolveShroomite);
    }

    private static bool Inject(ILContext il, Instruction read, ResolveStealth resolve)
    {
        if (read == null)
            return false;

        var cursor = new ILCursor(il);
        cursor.Goto(read, MoveType.After);
        cursor.Emit(OpCodes.Ldarg_0);
        cursor.EmitDelegate<ResolveStealth>(resolve);
        return true;
    }

    private static float ResolveVortex(float original, ref PlayerDrawSet info) =>
        Resolve(original, ref info, false);

    private static float ResolveShroomite(float original, ref PlayerDrawSet info) =>
        Resolve(original, ref info, true);

    private static float Resolve(float original, ref PlayerDrawSet info, bool shroomite)
    {
        Player owner = info.drawPlayer;
        if (!(shroomite ? ShroomiteReady : Ready) || owner == null || !ReferenceEquals(owner, Main.LocalPlayer) ||
            !owner.TryGetModPlayer(out InvisibleAppearancePlayer player))
            return original;

        ref var pass = ref (shroomite ? ref player.Shroomite : ref player.Vortex);
        return pass.Resolve(original, info.shadow != 0f, info.headOnlyRender);
    }
}
