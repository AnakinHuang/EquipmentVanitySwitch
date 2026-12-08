using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace EquipmentVanitySwitch.Common.Vanity;

// Character-owned preference storage only. No gameplay, rendering, input,
// network or world-tick behavior is attached to this candidate.
internal sealed class VanityPreferencePlayer : ModPlayer
{
    private const string StorageKey = "vanityVisibility";
    private VanityPreferences preferences = new();
    private TagCompound preservedData;

    public override void Initialize()
    {
        preferences = new VanityPreferences();
        preservedData = null;
    }

    public override ModPlayer Clone(Player newEntity)
    {
        var copy = (VanityPreferencePlayer)base.Clone(newEntity);
        copy.preferences = preferences.Copy();
        copy.preservedData = preservedData == null ? null : (TagCompound)preservedData.Clone();
        return copy;
    }

    internal bool CanEdit => preservedData == null;

    internal bool IsHidden(VanitySlotKey key) => preservedData == null && preferences.IsHidden(key);

    // Input integration must separately validate owner and native slot.
    internal bool TrySetHidden(VanitySlotKey key, bool hidden) =>
        preservedData == null && preferences.SetHidden(key, hidden);

    public override void SaveData(TagCompound tag)
    {
        if (preservedData != null)
        {
            // Unknown/future/corrupt EVS payloads round-trip unchanged instead
            // of silently being overwritten with visible defaults.
            foreach (var entry in (TagCompound)preservedData.Clone())
                tag.Add(entry);
            return;
        }

        if (!preferences.HasHidden)
            return;

        var keys = new List<TagCompound>();
        foreach (VanitySlotKey key in preferences.CaptureModKeys())
        {
            keys.Add(new TagCompound
            {
                ["loadout"] = key.Loadout,
                ["name"] = key.ModSlotFullName
            });
        }

        tag[StorageKey] = new TagCompound
        {
            ["schema"] = VanityPreferences.SaveSchema,
            ["nativeMasks"] = preferences.CaptureNativeMasks().Select(mask => (int)mask).ToArray(),
            ["modKeys"] = keys
        };
    }

    public override void LoadData(TagCompound tag)
    {
        Initialize();
        if (tag.Count == 0)
            return;
        if (TryRead(tag, preferences))
            return;

        // Only this ModPlayer's own tag is preserved, never player equipment
        // or another Mod's save. Active state remains visible and read-only.
        preservedData = (TagCompound)tag.Clone();
        Mod.Logger.Warn("Unrecognized EVS vanity preferences; preserved without applying or modifying them.");
    }

    private static bool TryRead(TagCompound tag, VanityPreferences destination)
    {
        // Raw NBT values are already decoded by tML. Inspect types before
        // conversion and reject unknown fields rather than lose future data.
        if (tag.Count != 1 || !tag.ContainsKey(StorageKey) ||
            tag[StorageKey] is not TagCompound payload || payload.Count != 3 ||
            !payload.ContainsKey("schema") || payload["schema"] is not int schema ||
            schema != VanityPreferences.SaveSchema ||
            !payload.ContainsKey("nativeMasks") || payload["nativeMasks"] is not int[] masks ||
            masks.Length != VanitySlotKey.LoadoutCount ||
            !payload.ContainsKey("modKeys") || payload["modKeys"] is not IList<TagCompound> entries ||
            entries.Count > VanityPreferences.MaxSavedModKeys)
            return false;

        var keys = new List<VanitySlotKey>(entries.Count);
        foreach (TagCompound entry in entries)
        {
            if (entry == null || entry.Count != 2 ||
                !entry.ContainsKey("loadout") || entry["loadout"] is not int loadout ||
                !entry.ContainsKey("name") || entry["name"] is not string name ||
                !VanitySlotKey.TryStoredMod(loadout, name, out VanitySlotKey key))
                return false;
            keys.Add(key);
        }

        return destination.TryRestoreSaved(schema, masks, keys);
    }
}
