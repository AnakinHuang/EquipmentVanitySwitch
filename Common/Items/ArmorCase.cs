using System;
using System.Collections.Generic;
using System.IO;
using EquipmentVanitySwitch.Common.Functional;
using Terraria;
using Microsoft.Xna.Framework.Input;
using Terraria.ID;
using Terraria.GameContent.UI.Chat;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace EquipmentVanitySwitch.Common.Items;

// The item owns all three slots. No separate per-player inventory or bot save.
internal sealed class ArmorCase : ModItem
{
    internal Item[] Pieces = { new(), new(), new() };
    private string activeBonus;
    private ulong observedAt;
    internal void ObserveSet(string text)
    {
        activeBonus = text;
        observedAt = Main.GameUpdateCount;
    }

    private bool Empty => Pieces[0].IsAir && Pieces[1].IsAir && Pieces[2].IsAir;

    public override void SetDefaults()
    {
        Item.DefaultToAccessory();
        Item.rare = ItemRarityID.Gray;
        Item.value = Item.sellPrice(0, 16, 42);
        Item.maxStack = 1;
    }

    public override void AddRecipes()
    {
        foreach (int chest in new[] { ItemID.GoldChainmail, ItemID.PlatinumChainmail })
            CreateRecipe().AddIngredient(chest).AddIngredient(ItemID.Silk, 12)
                .AddIngredient(ItemID.FallenStar, 5).AddRecipeGroup(RecipeGroupID.IronBar, 2)
                .AddTile(TileID.Loom).DisableDecraft().Register();
    }

    public override bool CanReforge() => Empty;
    public override bool CanResearch() => Empty;
    public override bool ConsumeItem(Player player) => false;

    private static bool Unpacking => Main.keyState.IsKeyDown(Keys.LeftShift) || Main.keyState.IsKeyDown(Keys.RightShift);

    private static int Destination(Item cursor)
    {
        for (int i = 0; i < 3; i++)
            if (ArmorTriple.Accepts(cursor, i)) return i;
        return -1;
    }

    public override bool CanRightClick() => Unpacking ? !Empty : Destination(Main.mouseItem) >= 0;

    internal bool Unpack(Item[] inventory)
    {
        int at = 0;
        bool changed = false;
        for (int i = 0; i < Pieces.Length; i++)
        {
            if (Pieces[i].IsAir) continue;
            while (at < 50 && !inventory[at].IsAir) at++;
            if (at == 50) break;
            Utils.Swap(ref inventory[at], ref Pieces[i]);
            inventory[at++].NetStateChanged();
            changed = true;
        }
        return changed;
    }

    public override void RightClick(Player player)
    {
        if (Main.dedServ || player.whoAmI != Main.myPlayer || player.HasLockedInventory()) return;
        if (Unpacking)
        {
            if (!Unpack(player.inventory)) return;
        }
        else
        {
            int index = Destination(Main.mouseItem);
            if (index < 0) return;
            Utils.Swap(ref Main.mouseItem, ref Pieces[index]);
            // As in Armor Pockets, return the replaced piece to inventory.
            // If full, leave it on the cursor instead of dropping or cloning it.
            if (!Main.mouseItem.IsAir)
            {
                for (int i = 0; i < 50; ++i)
                {
                    if (!player.inventory[i].IsAir) continue;
                    Utils.Swap(ref player.inventory[i], ref Main.mouseItem);
                    player.inventory[i].NetStateChanged();
                    break;
                }
            }
        }
        activeBonus = null;
        Item.NetStateChanged();
    }

    public override ModItem Clone(Item newEntity)
    {
        var copy = (ArmorCase)base.Clone(newEntity);
        copy.Pieces = Array.ConvertAll(Pieces, piece => piece.Clone());
        return copy;
    }

    public override void SaveData(TagCompound tag)
    {
        for (int i = 0; i < 3; i++)
            if (!Pieces[i].IsAir) tag["piece" + i] = Pieces[i];
    }

    public override void LoadData(TagCompound tag)
    {
        var pieces = new Item[3];
        for (int i = 0; i < 3; i++)
            pieces[i] = tag.TryGet("piece" + i, out Item item) ? item : new Item();
        activeBonus = null;
        Pieces = pieces;
    }

    public override void NetSend(BinaryWriter writer) => ArmorTriple.Write(Pieces, writer);
    public override void NetReceive(BinaryReader reader)
    {
        Pieces = ArmorTriple.Read(reader);
        activeBonus = null;
    }

    public override void UpdateAccessory(Player player, bool hideVisual)
    {
        if (ModContent.GetInstance<EVSServerConfig>().EnableArmorCases)
            player.GetModPlayer<FunctionalArmorSetPlayer>().ObserveCase(this);
    }

    public override void ModifyTooltips(List<TooltipLine> tooltips)
    {
        const string root = "Mods.EquipmentVanitySwitch.ArmorCases.";
        var client = ModContent.GetInstance<EVSClientConfig>();
        var settings = ModContent.GetInstance<EVSServerConfig>();
        int defense = settings.PocketBaseDefense ? settings.PocketDefense : 0;
        bool enabled = settings.EnableArmorCases && (settings.PocketStats || settings.PocketSets || defense > 0);
        string mode = !enabled ? "Disabled" : !settings.PocketStats && defense == 0 ? "SetsOnly" : "Enabled";
        if (!client.CompactPockets)
            tooltips.Add(new TooltipLine(Mod, "Instructions", Language.GetTextValue(root + "Instructions")));
        tooltips.Add(new TooltipLine(Mod, "CaseMode", Language.GetTextValue(root + mode,
            defense, settings.PocketStats ? settings.PocketMobility : 0)));
        for (int i = 0; i < 3; i++)
        {
            var piece = Pieces[i];
            bool plus = CatalystArmor.IsPlus(piece);
            // A type-only tag resets per-item toggles such as Auric flight
            // and Zenith stride. Preserve the stored leg item's draw state.
            bool stateful = plus || (i == 2 && piece.ModItem != null);
            string icon = client.HidePocketIcons || piece.IsAir ? "" :
                (stateful ? ItemTagHandler.GenerateTag(piece) : $"[i:{piece.type}]") + " ";
            string name = piece.IsAir ? Language.GetTextValue(root + "Empty") :
                icon + piece.AffixName() + (plus ? "+" : "");
            tooltips.Add(new TooltipLine(Mod, "Piece" + i, Language.GetTextValue(root + "Slot" + i, name)));
        }
        // Use the real equipment pass. Simulating a player inside a tooltip
        // can spawn projectiles or invoke hotkeys on an invalid player index.
        ArmorBonusText.Append(Mod, tooltips, enabled && settings.PocketSets &&
            Main.GameUpdateCount - observedAt <= 1 ? CatalystArmor.Describe(Pieces, 0, activeBonus) : null);
    }
}
