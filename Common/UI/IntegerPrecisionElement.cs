using System;
using System.Collections.Generic;
using AnakinsQoL.Internal;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader.Config.UI;
using Terraria.UI;

namespace EquipmentVanitySwitch.Common.UI;

// Same precision controls and real pending member as before. The EVS-only
// dependency gate prevents writes through text, buttons and native slider.
public sealed class IntegerPrecisionElement : ConfigElement
{
    private readonly Dictionary<UIElement, bool> originalMouse = new();
    private bool Editable => MemberInfo.CanWrite && (
        Item is EVSClientConfig && MemberInfo.Name is nameof(EVSClientConfig.InvisiblePlayerOpacity)
            or nameof(EVSClientConfig.ArmorColumnOffsetX) or nameof(EVSClientConfig.ArmorColumnOffsetY) ||
        Item is EVSServerConfig && MemberInfo.Name is nameof(EVSServerConfig.ExtraArmorColumns)
            or nameof(EVSServerConfig.PocketDefense) or nameof(EVSServerConfig.PocketMobility) ||
        Item is EVSServerConfig config &&
        (MemberInfo.Name == nameof(EVSServerConfig.NativeAccessoryLimit)
            ? !config.UnlimitedNativeAccessorySlots
            : MemberInfo.Name == nameof(EVSServerConfig.ModAccessoryLimit) &&
                config.EnableModSlotEffects && !config.UnlimitedModAccessorySlots));

    public override void OnBind()
    {
        base.OnBind();
        DrawLabel = false;
        Height.Set(66f, 0f);
        if (RangeAttribute?.Min is not int min || RangeAttribute.Max is not int max ||
            IncrementAttribute?.Increment is not int step || max <= min || step <= 0)
            throw new InvalidOperationException("EVS integer range missing.");
        int Read() => IntegerPrecisionPolicy.Normalize((int)GetObject(), min, max, step);
        void Write(int value)
        {
            if (!Editable) return;
            int normalized = IntegerPrecisionPolicy.Normalize(value, min, max, step);
            if ((int)GetObject() != normalized) SetObject(normalized);
        }
        NativeIntegerPrecision.Attach(this, Read, Write, min, max, step, MemberInfo.CanWrite,
            plus => new StepButton(plus));
        var slider = new GuardedSlider(() => Editable);
        slider.Bind(MemberInfo, Item, List, Index);
        slider.OnBind();
        slider.Top.Set(34f, 0f);
        slider.Height.Set(30f, 0f);
        slider.Width.Set(0f, 1f);
        Append(slider);
        originalMouse.Clear();
        foreach (var child in Children) Capture(child);
        UpdateMouse();
    }

    private void Capture(UIElement child)
    {
        originalMouse[child] = child.IgnoresMouseInteraction;
        foreach (var element in child.Children) Capture(element);
    }

    private void UpdateMouse()
    {
        bool editable = Editable;
        foreach (var entry in originalMouse)
            entry.Key.IgnoresMouseInteraction = !editable || entry.Value;
    }

    public override void Update(GameTime gameTime)
    {
        UpdateMouse();
        base.Update(gameTime);
    }

    protected override void DrawSelf(SpriteBatch spriteBatch)
    {
        base.DrawSelf(spriteBatch);
        NativePrecisionLabel.Draw(spriteBatch, GetDimensions(), TextDisplayFunction(), Editable, ReloadRequired && ValueChanged);
    }

    private sealed class GuardedSlider : PrimitiveRangeElement<int>
    {
        private readonly Func<bool> editable;
        internal GuardedSlider(Func<bool> editable) => this.editable = editable;
        public override void OnBind()
        {
            base.OnBind();
            DrawLabel = false;
        }
        public override int NumberTicks => (Max - Min) / Increment + 1;
        public override float TickIncrement => (float)Increment / (Max - Min);
        protected override float Proportion
        {
            get => (GetValue() - Min) / (float)(Max - Min);
            set
            {
                if (editable() && float.IsFinite(value))
                    SetValue(IntegerPrecisionPolicy.Normalize((long)Math.Round(Min + Math.Clamp(value, 0f, 1f) * (Max - Min)), Min, Max, Increment));
            }
        }
        protected override int GetValue() => IntegerPrecisionPolicy.Normalize(base.GetValue(), Min, Max, Increment);
        protected override void SetValue(object value)
        {
            if (editable() && MemberInfo.CanWrite && value is int number)
            {
                int normalized = IntegerPrecisionPolicy.Normalize(number, Min, Max, Increment);
                if ((int)GetObject() != normalized) base.SetValue(normalized);
            }
        }
    }
}
