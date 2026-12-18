using System;
using System.Collections.Generic;
using EquipmentVanitySwitch.Common.Items;
using Terraria;

namespace EquipmentVanitySwitch.Common.Functional;

internal sealed partial class FunctionalArmorSetPlayer
{
    private List<ArmorCase> cases;
    private List<(Item[] Pieces, ArmorCase Pocket, int Column)> extraSets;
    private List<ArmorSetFrameworkBridge> registrations;

    internal void ObserveCase(ArmorCase item)
    {
        cases ??= new();
        // A bag provider may forward the same accessory more than once.
        // Two separately equipped pockets with identical contents still count.
        if (!cases.Contains(item)) cases.Add(item);
    }

    private void ApplyCases(EVSServerConfig config)
    {
        extraSets?.Clear();
        int count = Math.Clamp(config.ExtraArmorColumns, 0, ExtraArmorPlayer.Maximum);
        if (count != 0)
        {
            var columns = Player.GetModPlayer<ExtraArmorPlayer>().Columns;
            for (int i = 0; i < count; i++)
                ApplyTriple(columns[i], config, config.ColumnStats, config.ColumnDefense ? 100 : 0, config.ColumnSets, column: i);
        }
        if (config.EnableArmorCases && cases != null)
        {
            int percent = config.PocketBaseDefense ? Math.Clamp(config.PocketDefense, 0, 100) : 0;
            foreach (var pocket in cases)
                ApplyTriple(pocket.Pieces, config, config.PocketStats, percent, config.PocketSets, pocket);
        }

        int active = ArmorSetFrameworkBridge.Active ? extraSets?.Count ?? 0 : 0;
        if (active > 0) registrations ??= new();
        for (int i = 0; i < active; i++)
        {
            if (i == registrations.Count) registrations.Add(new ArmorSetFrameworkBridge(i));
            registrations[i].SyncCase(Player, extraSets[i].Pieces);
        }
        if (registrations == null) return;
        for (int i = registrations.Count - 1; i >= active; i--)
        {
            registrations[i].SyncCase(Player, null);
            registrations.RemoveAt(i);
        }
    }

    private void ApplyTriple(Item[] pieces, EVSServerConfig config, bool stats, int percent,
        bool set, ArmorCase pocket = null, int column = -1)
    {
        int mobility = pocket == null ? 100 : Math.Clamp(config.PocketMobility, 0, 100);
        int defense = 0, augmentedDefense = 0;
        int observed = 0;
        for (int slot = 0; slot < 3; slot++)
        {
            var piece = pieces[slot];
            if (piece == null || piece.IsAir || piece.stack != 1 || !ArmorTriple.Fits(piece, slot) ||
                !NativeAccessoryEligibility.DifficultyAllowed(piece) || FunctionalArmorRuntime.Excluded(config, piece))
            {
                set = false;
                continue;
            }
            if (stats || percent != 0) observed |= 1 << slot;
            defense += piece.defense;
            if (percent != 0) augmentedDefense += CatalystArmor.Defense(piece);
            if (!stats) continue;
            if (piece.prefix > 0) Player.GrantPrefixBenefits(piece);
            var before = mobility == 100 ? default : new PocketMobility(Player);
            CatalystArmor.GrantExtra(Player, piece);
            if (mobility != 100) before.Retain(Player, mobility);
        }
        // GrantArmorBenefits includes base defense. Scale the sum once, leaving
        // prefix, special effect and set defense under their own controls.
        // Catalyst grants its extra defense later, only for primary armor.
        Player.statDefense += (int)(((long)defense + augmentedDefense) * percent / 100) - (stats ? defense : 0);
        if (column >= 0) Player.GetModPlayer<ExtraArmorPlayer>().ObservePieces(column, observed);
        if (set) (extraSets ??= new()).Add((pieces, pocket, column));
    }

    private void ApplyCaseSets()
    {
        if (extraSets == null) return;
        for (int i = 0; i < extraSets.Count; ++i)
        {
            var (pieces, pocket, column) = extraSets[i];
            if (ArmorSetFrameworkBridge.Active) registrations[i].ApplyScoped(Player);
            string description = ArmorSetFrameworkBridge.Active
                ? registrations[i].ExtraDescription(pieces[0])
                : FunctionalArmorSetRuntime.ApplyCase(Player, pieces);
            if (pocket != null) pocket.ObserveSet(description);
            else Player.GetModPlayer<ExtraArmorPlayer>().ObserveColumn(column, description);
        }
    }
}
