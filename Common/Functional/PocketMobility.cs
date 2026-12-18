using Terraria;

namespace EquipmentVanitySwitch.Common.Functional;

// Snapshot one GrantArmorBenefits call. Prefixes have already run; sets and
// other items have not. Never rescale the player's final movement or flight time.
internal readonly struct PocketMobility
{
    private readonly float move, jump, run, sprint, acceleration, flight, flightAcceleration;

    internal PocketMobility(Player player)
    {
        move = player.moveSpeed;
        jump = player.jumpSpeedBoost;
        run = player.maxRunSpeed;
        sprint = player.accRunSpeed;
        acceleration = player.runAcceleration;
        flight = player.wingAccRunSpeed;
        flightAcceleration = player.wingRunAccelerationMult;
    }

    internal void Retain(Player player, int percent)
    {
        float factor = percent * 0.01f;
        float Scale(float before, float after) => after > before ? before + (after - before) * factor : after;

        player.moveSpeed = Scale(move, player.moveSpeed);
        player.jumpSpeedBoost = Scale(jump, player.jumpSpeedBoost);
        player.maxRunSpeed = Scale(run, player.maxRunSpeed);
        player.accRunSpeed = Scale(sprint, player.accRunSpeed);
        player.runAcceleration = Scale(acceleration, player.runAcceleration);
        player.wingRunAccelerationMult = Scale(flightAcceleration, player.wingRunAccelerationMult);
        // A negative value means no flight override, not a negative speed.
        if (flight >= 0f)
            player.wingAccRunSpeed = Scale(flight, player.wingAccRunSpeed);
        else if (player.wingAccRunSpeed > sprint)
            player.wingAccRunSpeed = percent == 0 ? flight : Scale(sprint, player.wingAccRunSpeed);
    }
}
