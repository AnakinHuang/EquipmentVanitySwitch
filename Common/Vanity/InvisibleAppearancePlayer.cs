using System;
using System.Collections.Generic;
using System.Reflection;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace EquipmentVanitySwitch.Common.Vanity;

// Only the local player's draw data is changed. The real invisibility state is
// held off for the full renderer call and restored by its try/finally scope.
public sealed class InvisibleAppearancePlayer : ModPlayer
{
    private static readonly Vector2[] OutlineOffsets =
    {
        new(-1f, -1f), new(0f, -1f), new(1f, -1f),
        new(-1f, 0f),                    new(1f, 0f),
        new(-1f, 1f),  new(0f, 1f),  new(1f, 1f)
    };

    private readonly List<DrawData> outlineData = new(256);
    private readonly Stack<float> existingOpacityScopes = new();
    private bool observedInvisible;

    internal bool ObservedInvisible => observedInvisible;
    internal bool HasInvisibleDrawScope => existingOpacityScopes.Count > 0;
    internal float CurrentExistingOpacity => existingOpacityScopes.Count > 0
        ? existingOpacityScopes.Peek()
        : 1f;

    public override void PostUpdate()
    {
        // The renderer hook normally closes every scope in finally. Clear a
        // stale scope defensively if another mod aborts the draw pipeline.
        if (existingOpacityScopes.Count > 0)
            existingOpacityScopes.Clear();

        if (Player.whoAmI == Main.myPlayer)
            observedInvisible = Player.invis;
    }

    internal bool IsInvisibleDraw(Player drawPlayer) =>
        ReferenceEquals(drawPlayer, Player) &&
        InvisibleAppearancePolicy.ShouldReveal(
            drawPlayer.whoAmI == Main.myPlayer,
            drawPlayer.invis || observedInvisible,
            false,
            false);

    internal void BeginInvisibleDraw(float existingOpacity) =>
        existingOpacityScopes.Push(existingOpacity);

    internal void EndInvisibleDraw()
    {
        if (existingOpacityScopes.Count > 0)
            existingOpacityScopes.Pop();
    }

    public override void TransformDrawData(ref PlayerDrawSet drawInfo)
    {
        if (!ReferenceEquals(drawInfo.drawPlayer, Player) ||
            drawInfo.shadow != 0f || drawInfo.headOnlyRender || existingOpacityScopes.Count == 0)
            return;

        ApplyInvisibleAppearance(ref drawInfo, existingOpacityScopes.Peek());
    }

    private void ApplyInvisibleAppearance(ref PlayerDrawSet drawInfo, float existingOpacity)
    {
        EVSClientConfig config = ModContent.GetInstance<EVSClientConfig>();
        int opacityPercent = InvisibleAppearancePolicy.NormalizeOpacityPercent(config.InvisiblePlayerOpacity);
        float opacityCorrection = InvisibleAppearancePolicy.GetCorrectionFactor(opacityPercent, existingOpacity);
        float outlineCorrection = InvisibleAppearancePolicy.GetOutlineCorrectionFactor(existingOpacity);

        List<DrawData> cache = drawInfo.DrawDataCache;
        int originalCount = cache.Count;
        outlineData.Clear();

        if (config.ShowInvisibleOutline && config.InvisibleOutlineColor.A > 0)
        {
            Color outlineColor = config.InvisibleOutlineColor;
            for (int i = 0; i < originalCount; i++)
            {
                DrawData source = cache[i];
                if (source.texture == null || source.color.A == 0)
                    continue;

                byte outlineAlpha = InvisibleAppearancePolicy.ScaleChannel(source.color.A, outlineCorrection);
                outlineAlpha = InvisibleAppearancePolicy.ScaleChannel(outlineAlpha, outlineColor.A / 255f);
                if (outlineAlpha == 0)
                    continue;

                Color tint = new(outlineColor.R, outlineColor.G, outlineColor.B, outlineAlpha);
                foreach (Vector2 offset in OutlineOffsets)
                {
                    DrawData outline = source;
                    if (outline.useDestinationRectangle)
                        outline.destinationRectangle.Offset((int)offset.X, (int)offset.Y);
                    else
                        outline.position += offset;

                    // Draw the tinted copy without the equipment dye shader.
                    outline.color = tint;
                    outline.shader = 0;
                    outlineData.Add(outline);
                }
            }
        }

        if (outlineData.Count > 0)
            cache.InsertRange(0, outlineData);

        int firstOriginal = outlineData.Count;
        for (int i = 0; i < originalCount; i++)
        {
            int index = firstOriginal + i;
            DrawData original = cache[index];
            original.color = ScaleColor(original.color, opacityCorrection);
            cache[index] = original;
        }
    }

    private static Color ScaleColor(Color color, float factor) => new(
        InvisibleAppearancePolicy.ScaleChannel(color.R, factor),
        InvisibleAppearancePolicy.ScaleChannel(color.G, factor),
        InvisibleAppearancePolicy.ScaleChannel(color.B, factor),
        InvisibleAppearancePolicy.ScaleChannel(color.A, factor));
}

// QoT's invisibility slider is public, but EVS has no compile-time dependency on it.
// Reflection is limited to this exact setting and is reset when EVS unloads.
internal static class InvisibleAppearanceCompatibility
{
    private const string QotConfigTypeName = "ImproveGame.Common.Configs.UIConfigs";
    private static bool lookupComplete;
    private static PropertyInfo qotInstance;
    private static FieldInfo qotOpacity;

    internal static bool TryGetOpacity(out float opacity)
    {
        opacity = 1f;
        EnsureLookup();
        if (qotInstance == null || qotOpacity == null)
            return false;

        try
        {
            object config = qotInstance.GetValue(null);
            if (config == null || qotOpacity.GetValue(config) is not float value ||
                !float.IsFinite(value) || value <= 0f || value > 1f)
                return false;

            opacity = value;
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static void EnsureLookup()
    {
        if (lookupComplete)
            return;

        lookupComplete = true;
        foreach (Mod mod in ModLoader.Mods)
        {
            try
            {
                Type configType = mod.Code?.GetType(QotConfigTypeName, false);
                if (configType == null)
                    continue;

                qotInstance = configType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static);
                qotOpacity = configType.GetField("InvisibleTransparency", BindingFlags.Public | BindingFlags.Instance);
                if (qotInstance != null && qotOpacity?.FieldType == typeof(float))
                    return;

                qotInstance = null;
                qotOpacity = null;
            }
            catch
            {
                // An unrelated mod must never interrupt player drawing.
            }
        }
    }

    internal static void Reset()
    {
        lookupComplete = false;
        qotInstance = null;
        qotOpacity = null;
    }
}
