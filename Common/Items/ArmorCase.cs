using System;
using System.Collections.Generic;
using System.IO;
using EquipmentVanitySwitch.Common.Functional;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace EquipmentVanitySwitch.Common.Items;

// The item owns all three slots. No separate per-player inventory or bot save.
internal sealed class ArmorCase : ModItem
{
    internal Item[] Pieces = { new(), new(), new() };
    public override string Texture => "Terraria/Images/Item_" + ItemID.HerbBag;
    private bool Empty => Pieces[0].IsAir && Pieces[1].IsAir && Pieces[2].IsAir;

    public override void SetDefaults()
    {
        Item.DefaultToAccessory();
        Item.rare = ItemRarityID.Blue;
        Item.maxStack = 1;
    }

    public override void AddRecipes() => CreateRecipe()
        .AddIngredient(ItemID.Silk, 5).AddRecipeGroup(RecipeGroupID.IronBar, 3)
        .AddTile(TileID.WorkBenches).DisableDecraft().Register();

    public override bool CanReforge() => Empty;
    public override bool CanResearch() => Empty;
    public override bool ConsumeItem(Player player) => false;

    private int Destination(Item cursor)
    {
        if (cursor == null) return -1;
        if (!cursor.IsAir && (cursor.stack != 1 || cursor.ModItem is ArmorCase)) return -1;
        for (int i = 0; i < 3; i++)
            if (cursor.IsAir ? !Pieces[i].IsAir : ArmorTriple.Fits(cursor, i)) return i;
        return -1;
    }

    public override bool CanRightClick() => Destination(Main.mouseItem) >= 0;

    public override void RightClick(Player player)
    {
        if (Main.dedServ || player.whoAmI != Main.myPlayer) return;
        int index = Destination(Main.mouseItem);
        if (index < 0) return;
        // Exchange the real item, including its prefix and mod state.
        Utils.Swap(ref Main.mouseItem, ref Pieces[index]);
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
        Pieces = pieces;
    }

    public override void NetSend(BinaryWriter writer) => ArmorTriple.Write(Pieces, writer);
    public override void NetReceive(BinaryReader reader) => Pieces = ArmorTriple.Read(reader);

    public override void UpdateAccessory(Player player, bool hideVisual)
    {
        if (ModContent.GetInstance<EVSServerConfig>().EnableArmorCases)
            player.GetModPlayer<FunctionalArmorSetPlayer>().ObserveCase(this);
    }

    public override void ModifyTooltips(List<TooltipLine> tooltips)
    {
        const string root = "Mods.EquipmentVanitySwitch.ArmorCases.";
        bool enabled = ModContent.GetInstance<EVSServerConfig>().EnableArmorCases;
        tooltips.Add(new TooltipLine(Mod, "CaseMode", Language.GetTextValue(root + (enabled ? "Enabled" : "Disabled"))));
        for (int i = 0; i < 3; i++)
        {
            var piece = Pieces[i];
            string name = piece.IsAir ? Language.GetTextValue(root + "Empty") : $"[i:{piece.type}] {piece.AffixName()}";
            tooltips.Add(new TooltipLine(Mod, "Piece" + i, Language.GetTextValue(root + "Slot" + i, name)));
        }
    }
}
