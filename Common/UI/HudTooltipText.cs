using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Xna.Framework;
using ReLogic.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader.UI;
using Terraria.ModLoader;
using Terraria.UI.Chat;

namespace EquipmentVanitySwitch.Common.UI;

// Only our overlay's tooltips: preserve native drawing and complete chat tags.
internal static class HudTooltipText
{
    private const int PreferredWidth = 480;
    private const int MaxLines = 24;
    private const string EastAsian = @"\u3000-\u30ff\u3400-\u9fff\uf900-\ufaff\uff00-\uffef";
    private static readonly Regex PlainTokens = new(
        @"\r\n|\r|\n|[^\S\r\n]+|[" + EastAsian + @"]|[^\s" + EastAsian + @"]+",
        RegexOptions.Compiled);

    private static string lastText, lastWarning, lastFooter, lastResult;
    private static DynamicSpriteFont lastFont;
    private static int lastWidth, lastLines;

    internal static void Show(string text, string warning = null, string warningColor = "FF6E6E") =>
        ShowWithHeadings(text, string.IsNullOrEmpty(warning) ? "" :
            "[c/" + warningColor + ":［" + warning + "］]");

    // Only caller-authored complete localized heading tags; never user markup.
    internal static void ShowWithHeadings(string text, string headings, string footer = null)
    {
        if (string.IsNullOrEmpty(text) && string.IsNullOrEmpty(headings) && string.IsNullOrEmpty(footer))
            return;

        text ??= "";
        var font = FontAssets.MouseText.Value;
        float scale = Math.Max(0.1f, Main.UIScale);
        int width = Math.Clamp((int)(Main.screenWidth / scale) - 100, 100, PreferredWidth);
        float lineHeight = Math.Max(20f, font.MeasureString("Ag").Y + 4f);
        int lines = Math.Clamp((int)((Main.screenHeight / scale - 100) / lineHeight), 2, MaxLines);
        if (!string.IsNullOrEmpty(headings))
            lines = Math.Max(1, lines - headings.Split('\n').Length);

        if (text != lastText || headings != lastWarning || footer != lastFooter || font != lastFont ||
            width != lastWidth || lines != lastLines)
        {
            // Reserve the footer before shortening the body. On extremely small
            // viewports prioritize ownership, keeping at least one body line
            // when space permits. Never split an existing chat tag.
            string tail = string.IsNullOrEmpty(footer) ? "" : Wrap(footer, font, width, lines);
            int tailLines = tail.Length == 0 ? 0 : tail.Split('\n').Length;
            int bodyLines = Math.Max(0, lines - tailLines);
            string body = bodyLines == 0 ? "" : Wrap(text, font, width, bodyLines);
            if (tail.Length > 0)
                body = body.Length == 0 ? tail : body + "\n" + tail;
            // The vanilla tag parser treats ASCII ']' as the closing
            // delimiter. Fullwidth brackets keep the entire heading red.
            lastResult = string.IsNullOrEmpty(headings) ? body : headings + "\n" + body;
            lastText = text;
            lastWarning = headings;
            lastFooter = footer;
            lastFont = font;
            lastWidth = width;
            lastLines = lines;
        }
        UICommon.TooltipMouseText(lastResult);
    }

    private static IEnumerable<(string Text, bool Tag)> Tokens(string text)
    {
        int start = 0;
        foreach (Match tag in ChatManager.Regexes.Format.Matches(text))
        {
            foreach (Match token in PlainTokens.Matches(text.Substring(start, tag.Index - start)))
                yield return (token.Value, false);
            yield return (tag.Value, true);
            start = tag.Index + tag.Length;
        }
        foreach (Match token in PlainTokens.Matches(text.Substring(start)))
            yield return (token.Value, false);
    }

    internal static string Wrap(string text, DynamicSpriteFont font, int width, int maxLines)
    {
        var lines = new List<string>();
        var line = new StringBuilder();
        float used = 0f;
        bool pendingSpace = false;
        bool truncated = false;
        float spaceWidth = font.MeasureString(" ").X;

        bool FinishLine()
        {
            lines.Add(line.ToString());
            line.Clear();
            used = 0f;
            pendingSpace = false;
            return lines.Count < maxLines;
        }

        bool AppendPart(string part, float size)
        {
            float gap = pendingSpace && line.Length > 0 ? spaceWidth : 0f;
            if (line.Length > 0 && used + gap + size > width)
            {
                if (!FinishLine())
                    return false;
                gap = 0f;
            }
            if (gap > 0f)
                line.Append(' ');
            line.Append(part);
            used += gap + size;
            pendingSpace = false;
            return true;
        }

        foreach (var token in Tokens(text))
        {
            string part = token.Text;
            if (!token.Tag && (part is "\n" or "\r" or "\r\n"))
            {
                if (!FinishLine())
                {
                    truncated = true;
                    break;
                }
                continue;
            }
            if (!token.Tag && string.IsNullOrWhiteSpace(part))
            {
                pendingSpace = true;
                continue;
            }

            // A complete rich tag is indivisible, even if an external
            // mod supplies an unusually wide tag. Never expose tag syntax.
            float size = token.Tag
                ? ChatManager.GetStringSize(font, part, Vector2.One).X
                : font.MeasureString(part).X;
            if (token.Tag || size <= width)
            {
                if (!AppendPart(part, size))
                {
                    truncated = true;
                    break;
                }
                continue;
            }

            // Long unbroken words / CJK text: use Unicode text elements,
            // not synthetic hyphens or raw UTF-16 character cuts.
            var elements = StringInfo.GetTextElementEnumerator(part);
            while (elements.MoveNext())
            {
                string element = elements.GetTextElement();
                if (!AppendPart(element, font.MeasureString(element).X))
                {
                    truncated = true;
                    break;
                }
            }
            if (truncated)
                break;
        }

        if (lines.Count < maxLines && (line.Length > 0 || lines.Count == 0))
            lines.Add(line.ToString());
        if (truncated && lines.Count > 0)
            lines[lines.Count - 1] = "...";
        return string.Join("\n", lines);
    }

    // Append only EVS-owned lines. Full native set descriptions are never
    // truncated to the overlay's 24-line budget. Native item drawing is retained.
    internal static void AppendNativeLines(Mod owner, List<TooltipLine> target, string name,
        string text, bool full = false, string color = null)
    {
        if (string.IsNullOrEmpty(text)) return;
        var font = FontAssets.MouseText?.Value;
        if (font == null)
        {
            // Keep the native text available even before font assets are ready.
            target.Add(new TooltipLine(owner, name + "0", text));
            return;
        }
        float scale = Math.Max(0.1f, Main.UIScale);
        int width = Math.Clamp((int)(Main.screenWidth / scale) - 100, 100, PreferredWidth);
        float lineHeight = Math.Max(20f, font.MeasureString("Ag").Y + 4f);
        int limit = full ? int.MaxValue :
            Math.Clamp((int)((Main.screenHeight / scale - 100) / lineHeight), 2, MaxLines);
        // A multiline native chat tag must stay intact. Also leave unknown
        // registered tag handlers to Terraria rather than invoking them here.
        foreach (Match tag in ChatManager.Regexes.Format.Matches(text))
        {
            if (tag.Value.Contains('\n') || tag.Value.Contains('\r') ||
                !Regex.IsMatch(tag.Value, @"^\[c/[0-9a-fA-F]{6,8}:[^\[\]\r\n]+\]$"))
            {
                target.Add(new TooltipLine(owner, name + "0", text));
                return;
            }
        }
        string wrapped = Wrap(text, font, width, limit);
        int index = 0;
        foreach (string line in wrapped.Split('\n'))
        {
            if (!full && line.Length == 0) continue;
            var entry = new TooltipLine(owner, name + index++, line);
            if (color != null && color == "AAAAAA")
                entry.OverrideColor = new Color(170, 170, 170);
            target.Add(entry);
        }
    }

    internal static void Clear()
    {
        lastText = lastWarning = lastFooter = lastResult = null;
        lastFont = null;
        lastWidth = lastLines = 0;
    }
}
