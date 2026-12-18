using Terraria;
using Terraria.ID;

namespace EquipmentVanitySwitch.Common.Functional;

// Vanilla assumes one armor set check per tick. A non-matching check can clear
// state from a different set. Keep only this player's current equipment pass,
// after input and before the first vanilla check. Never grant a set here.
internal struct NativeSetProgress
{
    private bool vortex, pending, solarApplied;
    private int solar, guardianTime, leafTime;
    private float beetle;

    internal NativeSetProgress(Player player)
    {
        vortex = player.vortexStealthActive;
        solar = player.solarCounter;
        beetle = player.beetleCounter;
    }

    internal void BeginExtra(Player player)
    {
        // Once detected, respect the live state (including cancellation by a
        // ModItem). Otherwise the ordinary check already cleared the input.
        if (player.setVortex) vortex = player.vortexStealthActive;
        solarApplied = player.setSolar;
        if (solarApplied) solar = player.solarCounter;
        if (player.setStardust && guardianTime == 0)
            guardianTime = Remaining(player, BuffID.StardustGuardianMinion);
        if (player.crystalLeaf && leafTime == 0)
            leafTime = Remaining(player, BuffID.LeafCrystal);

        // A second copy must not charge the same shield twice in one tick.
        player.solarCounter = solarApplied ? 0 : solar;
        if (!player.beetleDefense && !player.beetleOffense)
            player.beetleCounter = beetle;
        pending = true;
    }

    internal void EndExtra(Player player)
    {
        if (!pending) return;
        pending = false;
        if (player.setVortex && vortex && !player.mount.Active)
            player.vortexStealthActive = true;
        if (solarApplied) player.solarCounter = solar;
    }

    // Only retain buffs observed on the current pass. Do this once after the
    // final triple so a long chain of pockets cannot keep reapplying them.
    internal void Finish(Player player)
    {
        if (guardianTime > 0 && player.setStardust && !player.HasBuff(BuffID.StardustGuardianMinion))
            player.AddBuff(BuffID.StardustGuardianMinion, guardianTime);
        if (leafTime > 0 && player.crystalLeaf && !player.HasBuff(BuffID.LeafCrystal))
            player.AddBuff(BuffID.LeafCrystal, leafTime);
    }

    private static int Remaining(Player player, int buff)
    {
        int index = player.FindBuffIndex(buff);
        return index < 0 ? 0 : player.buffTime[index];
    }
}
