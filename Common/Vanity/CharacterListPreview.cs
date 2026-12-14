using System;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.ModLoader;

namespace EquipmentVanitySwitch.Common.Vanity;

// UICharacter uses a serialized clone and sets Main.CurrentPlayer only inside
// its native calls. Never use Main.LocalPlayer or the list's original save.
[Autoload(Side = ModSide.Client)]
public sealed class CharacterListPreview : ModSystem
{
    [ThreadStatic] private static bool inRow;

    internal static bool Matches(Player player) =>
        inRow && Main.gameMenu && !Main.dedServ && player != null &&
        ReferenceEquals(player, Main.CurrentPlayer);

    public override void Load()
    {
        On_UICharacterListItem.ctor += CreateRow;
        On_UICharacter.Update += UpdatePreview;
        On_UICharacter.DrawSelf += Draw;
    }

    public override void Unload()
    {
        On_UICharacterListItem.ctor -= CreateRow;
        On_UICharacter.Update -= UpdatePreview;
        On_UICharacter.DrawSelf -= Draw;
        inRow = false;
    }

    // The first PlayerFrame runs before the UICharacter has a parent.
    private static void CreateRow(On_UICharacterListItem.orig_ctor orig, UICharacterListItem self,
        Terraria.IO.PlayerFileData data, int index)
    {
        bool previous = inRow;
        inRow = true;
        try { orig(self, data, index); }
        finally { inRow = previous; }
    }

    private static void UpdatePreview(On_UICharacter.orig_Update orig, UICharacter self,
        Microsoft.Xna.Framework.GameTime time)
    {
        bool previous = inRow;
        inRow = self.Parent is UICharacterListItem;
        try { orig(self, time); }
        finally { inRow = previous; }
    }

    private static void Draw(On_UICharacter.orig_DrawSelf orig, UICharacter self, SpriteBatch batch)
    {
        bool previous = inRow;
        inRow = self.Parent is UICharacterListItem;
        try { orig(self, batch); }
        finally { inRow = previous; }
    }
}
