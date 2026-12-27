using System;
using System.Reflection;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace EquipmentVanitySwitch.Common.Compatibility;

// Zenith Armor 0.8.7.6 indexes four layouts and two eight-element arrays
// in each crystal layer. A remote player may not have a drawable state.
// Skip just these layers for this draw, without changing combat shields.
internal sealed class ZenithCrystalGuard : ModPlayer
{
    private static ModPlayer armor;
    private static PlayerDrawLayer front, back;
    private static FieldInfo active, count, offsets, frames;

    public override bool IsLoadingEnabled(Mod mod) => !Main.dedServ &&
        ModLoader.HasMod("ZenithArmor");

    public override void SetStaticDefaults()
    {
        var zenith = ModLoader.GetMod("ZenithArmor");
        if (!zenith.TryFind("ArmorPlayer", out armor) ||
            !zenith.TryFind("ZenithShield", out front) || !zenith.TryFind("ZenithShield_Back", out back))
        {
            Mod.Logger.Warn("[EVS] Zenith crystal layers unavailable");
            return;
        }

        var type = armor.GetType();
        const BindingFlags fields = BindingFlags.Instance | BindingFlags.Public;
        active = type.GetField("Zenith", fields);
        count = type.GetField("ZenithShield", fields);
        offsets = type.GetField("ZenithShieldRands", fields);
        frames = type.GetField("ZenithShieldRandFrames", fields);
        if (active?.FieldType != typeof(bool) || count?.FieldType != typeof(int) ||
            offsets?.FieldType != typeof(int[]) || frames?.FieldType != typeof(int[]))
        {
            front = back = null;
            Mod.Logger.Warn("[EVS] Unrecognized Zenith crystal state");
        }
    }

    public override void HideDrawLayers(PlayerDrawSet drawInfo)
    {
        if (front == null || back == null || (!front.Visible && !back.Visible) ||
            !Player.TryGetModPlayer(armor, out var state)) return;

        // Vanity-only display uses layout 3 irrespective of the combat count.
        int layout = (bool)active.GetValue(state) ? (int)count.GetValue(state) : 3;
        if ((uint)layout < 4 && offsets.GetValue(state) is int[] { Length: >= 8 } &&
            frames.GetValue(state) is int[] { Length: >= 8 }) return;
        front.Hide();
        back.Hide();
    }

    public override void Unload()
    {
        armor = null;
        front = back = null;
        active = count = offsets = frames = null;
    }
}
