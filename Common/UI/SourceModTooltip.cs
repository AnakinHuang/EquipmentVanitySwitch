using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Terraria;
using Terraria.GameContent;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.UI.Chat;

namespace EquipmentVanitySwitch.Common.UI;

// Mirror SBM BuffHudPreviewState.OwnerLine / SafeCaption. Wrap only our
// footer using the common series helper; retain native item tooltip drawing.
internal static class SourceModTooltip
{
    private static readonly Regex ColorTag = new(@"\[c/[0-9a-fA-F]{6,8}:([^\[\]\r\n]+)\]", RegexOptions.Compiled);

    private static string L(string key) =>
        Language.GetTextValue("Mods.EquipmentVanitySwitch.SetTooltip." + key);

    private static string Plain(string text) => ChatManager.Regexes.Format.Replace(text ?? "", match =>
    {
        var color = ColorTag.Match(match.Value);
        return color.Success && color.Length == match.Length ? color.Groups[1].Value : " ";
    }).Trim();

    private static string SafeCaption(string title, string fallback)
    {
        title = ChatManager.Regexes.Format.Replace((title ?? "").Replace('\r', ' ').Replace('\n', ' '), match =>
        {
            var color = ColorTag.Match(match.Value);
            if (!color.Success || color.Length != match.Length)
                return " ";
            string rgb = match.Value.Substring(3, match.Value.IndexOf(':') - 3);
            return "[c/" + rgb[^6..] + ":" + color.Groups[1].Value + "]";
        }).Trim();
        return string.IsNullOrWhiteSpace(title) ? fallback : title;
    }

    internal static string Format(Mod owner, Mod source)
    {
        if (source != null && string.Equals(source.Name, owner.Name, StringComparison.Ordinal))
            return "";
        string title = source == null ? L("VanillaSource") : SafeCaption(source.DisplayName, source.Name);
        string heading = "[c/E3C989:" + L("SourceMod") + "]";
        foreach (Match boundary in Regex.Matches(title, @"(?<=\]) +(?=\[c/[0-9a-fA-F]{6}:[\u3400-\u9FFF])"))
        {
            string first = title[..boundary.Index];
            string plainFirst = Plain(first);
            if (Regex.IsMatch(plainFirst, "[A-Za-z]") && !Regex.IsMatch(plainFirst, @"[\u3400-\u9FFF]"))
                return heading + "\n" + first + "\n" + title[(boundary.Index + boundary.Length)..];
        }
        if (ColorTag.IsMatch(title))
            return heading + "\n" + title;
        return heading + " " + title.Replace('[', '［').Replace(']', '］');
    }

    internal static void AppendLines(Mod owner, List<TooltipLine> tooltips, string name, string footer)
    {
        if (string.IsNullOrEmpty(footer)) return;
        var font = FontAssets.MouseText.Value;
        float scale = Math.Max(0.1f, Main.UIScale);
        int width = Math.Clamp((int)(Main.screenWidth / scale) - 100, 100, 480);
        float lineHeight = Math.Max(20f, font.MeasureString("Ag").Y + 4f);
        int lines = Math.Clamp((int)((Main.screenHeight / scale - 100) / lineHeight), 2, 24);
        string wrapped = HudTooltipText.Wrap(footer, font, width, lines);
        int index = 0;
        foreach (string line in wrapped.Split('\n'))
            if (line.Length > 0)
                tooltips.Add(new TooltipLine(owner, name + index++, line));
    }
}
