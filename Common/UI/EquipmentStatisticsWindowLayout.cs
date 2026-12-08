using System;
using System.IO;
using Newtonsoft.Json;
using Terraria;
using Terraria.ModLoader;

namespace EquipmentVanitySwitch.Common.UI;

// Local UI preferences, never part of ModConfig or multiplayer packets.
internal sealed class EquipmentStatisticsWindowLayout
{
    public float X = -1;
    public float Y = -1;
    public int Opacity = 75;
    public bool Locked;

    private static string FilePath => Path.Combine(Main.SavePath, "EquipmentVanitySwitch", "statistics-layout.json");

    internal static EquipmentStatisticsWindowLayout Load(Mod owner)
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var layout = JsonConvert.DeserializeObject<EquipmentStatisticsWindowLayout>(File.ReadAllText(FilePath));
                if (layout != null)
                {
                    layout.X = float.IsFinite(layout.X) ? Math.Clamp(layout.X, -1, 10000) : -1;
                    layout.Y = float.IsFinite(layout.Y) ? Math.Clamp(layout.Y, -1, 10000) : -1;
                    layout.Opacity = Math.Clamp(layout.Opacity, 10, 100);
                    return layout;
                }
            }
        }
        catch (Exception ex)
        {
            owner.Logger.Warn($"Statistics layout read failed: {ex.GetType().Name}");
        }
        return new();
    }

    internal void Save(Mod owner)
    {
        string temp = FilePath + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            string json = JsonConvert.SerializeObject(this, Formatting.Indented);
            if (File.Exists(FilePath) && File.ReadAllText(FilePath) == json)
                return;
            File.WriteAllText(temp, json);
            File.Move(temp, FilePath, true);
        }
        catch (Exception ex)
        {
            owner.Logger.Warn($"Statistics layout save failed: {ex.GetType().Name}");
            try { if (File.Exists(temp)) File.Delete(temp); } catch { }
        }
    }
}
