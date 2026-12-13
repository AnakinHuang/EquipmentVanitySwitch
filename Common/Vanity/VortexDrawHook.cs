using System;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace EquipmentVanitySwitch.Common.Vanity;

// Vanilla applies Vortex tint and squared attenuation AFTER DrawEffects. Replace
// only the scalar on the evaluation stack in that branch, before quantization.
// Never change Player.stealth, setVortex, the toggle or another stealth branch.
internal static class VortexDrawHook
{
    private delegate float ResolveStealth(float original, ref PlayerDrawSet info);
    private static bool attached;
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
        }
        catch (Exception error)
        {
            Ready = false;
            mod.Logger.Warn($"[EVS][VORTEX] Using native stealth: {error.Message}");
        }
    }

    internal static void Uninstall()
    {
        Ready = false;
        if (attached)
            IL_PlayerDrawSet.BoringSetup_2 -= Edit;
        attached = false;
    }

    private static void Edit(ILContext il)
    {
        Ready = false;
        int index = VortexDrawAnchor.Find(il.Body.Instructions);
        if (index < 0)
            return;

        var cursor = new ILCursor(il) { Index = index + 1 };
        cursor.Emit(OpCodes.Ldarg_0);
        cursor.EmitDelegate<ResolveStealth>(Resolve);
        Ready = true;
    }

    private static float Resolve(float original, ref PlayerDrawSet info)
    {
        Player owner = info.drawPlayer;
        if (!Ready || owner == null || !ReferenceEquals(owner, Main.LocalPlayer) ||
            !owner.TryGetModPlayer(out InvisibleAppearancePlayer player))
            return original;

        return player.Vortex.Resolve(original, info.shadow != 0f, info.headOnlyRender);
    }
}
