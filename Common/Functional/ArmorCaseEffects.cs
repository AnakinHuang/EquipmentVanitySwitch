using System.Collections.Generic;
using EquipmentVanitySwitch.Common.Items;
using Terraria;
using Terraria.ModLoader;

namespace EquipmentVanitySwitch.Common.Functional;

internal sealed partial class FunctionalArmorSetPlayer
{
    private List<ArmorCase> cases;
    private List<ArmorSetFrameworkBridge> registrations;

    internal void ObserveCase(ArmorCase item)
    {
        cases ??= new();
        if (!cases.Contains(item)) cases.Add(item);
    }

    private void ApplyCases(EVSServerConfig config)
    {
        if (config.EnableArmorCases)
        {
            // One free set from the main backpack. Additional cases must
            // actually receive an accessory callback, including inside AccBag.
            for (int i = 0; i < 58 && i < Player.inventory.Length; i++)
            {
                if (Player.inventory[i]?.ModItem is not ArmorCase carried || Player.inventory[i].IsAir) continue;
                ObserveCase(carried);
                break;
            }
        }
        else cases?.Clear();

        int count = cases?.Count ?? 0;
        for (int i = 0; i < count; i++)
        {
            var pieces = cases[i].Pieces;
            bool complete = true;
            for (int slot = 0; slot < 3; slot++)
            {
                var piece = pieces[slot];
                if (piece.IsAir || !ArmorTriple.Fits(piece, slot) ||
                    !NativeAccessoryEligibility.DifficultyAllowed(piece) || FunctionalArmorRuntime.Excluded(config, piece))
                {
                    complete = false;
                    continue;
                }
                if (piece.prefix > 0) Player.GrantPrefixBenefits(piece);
                Player.GrantArmorBenefits(piece);
            }

            if (ArmorSetFrameworkBridge.Active)
            {
                registrations ??= new();
                if (i == registrations.Count) registrations.Add(new ArmorSetFrameworkBridge(i));
                registrations[i].SyncCase(Player, complete ? pieces : null);
            }
            // Keep bookkeeping local to this equipment pass. Only complete
            // triples are eligible for a later native set callback.
            if (!complete) cases[i] = null;
        }
        if (registrations == null) return;
        for (int i = registrations.Count - 1; i >= count; i--)
        {
            registrations[i].SyncCase(Player, null);
            registrations.RemoveAt(i);
        }
    }

    private void ApplyCaseSets()
    {
        if (cases == null || ArmorSetFrameworkBridge.Active) return;
        foreach (var item in cases)
            if (item != null) FunctionalArmorSetRuntime.ApplyCase(Player, item.Pieces);
    }
}
