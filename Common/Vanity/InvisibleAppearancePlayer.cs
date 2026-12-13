using System;
using System.Collections.Generic;
using System.Reflection;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace EquipmentVanitySwitch.Common.Vanity;

// This only changes the local player's draw data. The real invisibility state is
// restored before the cached sprites are rendered and is never networked.
public sealed class InvisibleAppearancePlayer : ModPlayer
{
    private static readonly Vector2[] OutlineOffsets =
    {
        new(-1f, -1f), new(0f, -1f), new(1f, -1f),
        new(-1f, 0f),                    new(1f, 0f),
        new(-1f, 1f),  new(0f, 1f),  new(1f, 1f)
    };

    private readonly List<DrawData> outlineData = new(256);
    private readonly Stack<DrawScope> drawScopes = new();
    private bool observedInvisible;

    private readonly record struct DrawScope(bool RestoreInvisibility, float ExistingOpacity);

    public override void PostUpdate()
    {
        // If another draw hook aborts before TransformDrawData, the next player
        // update rebuilds invisibility from buffs/equipment and clears stale scope.
        if (drawScopes.Count > 0)
            drawScopes.Clear();

        if (Player.whoAmI == Main.myPlayer)
            observedInvisible = Player.invis;
    }

    public override void ModifyDrawInfo(ref PlayerDrawSet drawInfo)
    {
        if (!ReferenceEquals(drawInfo.drawPlayer, Player) ||
            !InvisibleAppearancePolicy.ShouldReveal(
                drawInfo.drawPlayer.whoAmI == Main.myPlayer,
                drawInfo.drawPlayer.invis || observedInvisible,
                drawInfo.shadow != 0f,
                drawInfo.headOnlyRender))
            return;

        float existingOpacity = 1f;
        // QoT clears Player.invis in its renderer hook and applies its own alpha
        // in DrawEffects. Detect that path and compensate it in the final cache.
        if (!drawInfo.drawPlayer.invis && observedInvisible &&
            InvisibleAppearanceCompatibility.TryGetOpacity(out float qotOpacity))
            existingOpacity = qotOpacity;

        drawScopes.Push(new DrawScope(true, existingOpacity));
        drawInfo.drawPlayer.invis = false;
    }

    public override void TransformDrawData(ref PlayerDrawSet drawInfo)
    {
        if (!ReferenceEquals(drawInfo.drawPlayer, Player) ||
            drawInfo.shadow != 0f || drawInfo.headOnlyRender || drawScopes.Count == 0)
            return;

        DrawScope scope = drawScopes.Pop();
        try
        {
            ApplyInvisibleAppearance(ref drawInfo, scope.ExistingOpacity);
        }
        finally
        {
            if (scope.RestoreInvisibility)
                drawInfo.drawPlayer.invis = true;
        }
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
