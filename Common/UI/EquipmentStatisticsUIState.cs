using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.GameInput;
using Terraria.ModLoader;
using Terraria.ModLoader.UI;
using Terraria.UI;
using EquipmentVanitySwitch.Common.Diagnostics;

namespace EquipmentVanitySwitch.Common.UI;

internal sealed class EquipmentStatisticsUIState : UIState
{
    private readonly Mod modOwner;
    private readonly Action close;
    private readonly Func<Vector2> pointer;
    private readonly EquipmentStatisticsWindowLayout layout;
    private readonly List<EquipmentStatisticsRow> values = new();
    private readonly List<string> ids = new();
    private readonly List<string> sections = new();
    private string cultureName;
    private UIPanel panel;
    private UIList entries;
    private UIScrollbar scrollbar;
    private UIText opacityText;
    private UIAutoScaleTextTextPanel<string> lockButton;
    private bool dragging;
    private Vector2 offset;
    private ulong lastRefresh;
    private UIAutoScaleTextTextPanel<string> titleButton, resetButton;
    private float previousWidth = -1, previousHeight = -1;

    internal EquipmentStatisticsUIState(Mod modOwner, Action close, Func<Vector2> pointer)
    {
        this.modOwner = modOwner;
        this.close = close;
        this.pointer = pointer;
        layout = EquipmentStatisticsWindowLayout.Load(modOwner);
    }

    internal bool FitsViewport => EquipmentStatisticsPolicy.Fits(Main.screenWidth / Math.Max(.1f, Main.UIScale),
        Main.screenHeight / Math.Max(.1f, Main.UIScale));
    internal bool OwnsPointer => panel != null && (dragging || panel.ContainsPoint(pointer()));
    private static string L(string key) => EquipmentDiagnostics.L(key);

    public override void OnInitialize()
    {
        panel = new UIPanel { BorderColor = new Color(190, 155, 75) };
        panel.SetPadding(8);
        Append(panel);

        var title = titleButton = new UIAutoScaleTextTextPanel<string>(L("Title"), 1f) { TextColor = new Color(242, 154, 174) };
        title.SetPadding(3);
        title.Width.Set(-40, 1);
        title.Height.Set(30, 0);
        title.OnLeftMouseDown += (evt, _) =>
        {
            if (layout.Locked)
                return;
            dragging = true;
            var bounds = panel.GetDimensions();
            offset = evt.MousePosition - new Vector2(bounds.X, bounds.Y);
        };
        title.OnLeftMouseUp += (_, _) => EndDrag();
        panel.Append(title);
        var dismiss = Button("X", 0, 34, close, 0);
        dismiss.Left.Set(-34, 1);

        Button("-", 0, 30, () => ChangeOpacity(-5));
        opacityText = new UIText("", 0.75f) { IgnoresMouseInteraction = true };
        opacityText.Left.Set(35, 0);
        opacityText.Top.Set(43, 0);
        panel.Append(opacityText);
        Button("+", 118, 30, () => ChangeOpacity(5));
        lockButton = Button("", 0, 94, () =>
        {
            EndDrag();
            layout.Locked = !layout.Locked;
            ApplyAppearance();
            layout.Save(modOwner);
        });
        lockButton.Left.Set(-194, 1);
        var resetLayout = resetButton = Button(L("Reset"), 0, 94, () =>
        {
            dragging = false;
            layout.X = layout.Y = -1;
            layout.Opacity = 75;
            layout.Locked = false;
            ApplyBounds();
            ApplyAppearance();
            layout.Save(modOwner);
        });

        resetLayout.Left.Set(-94, 1);

        entries = new UIList { ListPadding = 4, ManualSortMethod = _ => { } };
        entries.Top.Set(76, 0);
        entries.Width.Set(-23, 1);
        entries.Height.Set(-76, 1);
        panel.Append(entries);
        scrollbar = new UIScrollbar();
        scrollbar.Top.Set(76, 0);
        scrollbar.Left.Set(-16, 1);
        scrollbar.Height.Set(-76, 1);
        panel.Append(scrollbar);
        entries.SetScrollbar(scrollbar);
        ApplyAppearance();
        ApplyBounds();
        lastRefresh = Main.GameUpdateCount;
        Refresh();
    }

    private UIAutoScaleTextTextPanel<string> Button(string label, float left, float width, Action action, float top = 36)
    {
        UIAutoScaleTextTextPanel<string> button = label is "+" or "-"
            ? new StepButton(label == "+")
            : new UIAutoScaleTextTextPanel<string>(label, 0.75f);
        button.SetPadding(3);
        button.Left.Set(left, 0);
        button.Top.Set(top, 0);
        button.Width.Set(width, 0);
        button.Height.Set(30, 0);
        button.OnLeftClick += (_, _) => action();
        panel.Append(button);
        return button;
    }

    private void ChangeOpacity(int delta)
    {
        layout.Opacity = EquipmentStatisticsPolicy.Opacity(layout.Opacity + delta);
        ApplyAppearance();
        layout.Save(modOwner);
    }

    private void ApplyAppearance()
    {
        panel.BackgroundColor = new Color(23, 34, 56) * (layout.Opacity / 100f);
        opacityText.SetText(layout.Opacity + "%");
        lockButton.SetText(L(layout.Locked ? "Unlock" : "Lock"));
    }

    private Vector2 ViewSize()
    {
        float scale = Math.Max(.1f, Main.UIScale);
        return new Vector2(Main.screenWidth / scale, Main.screenHeight / scale);
    }

    private void ApplyBounds()
    {
        Vector2 viewport = ViewSize();
        var bounds = EquipmentStatisticsPolicy.Bounds(viewport.X, viewport.Y, layout.X, layout.Y);
        float w = bounds.Width, h = bounds.Height;
        layout.X = bounds.X;
        layout.Y = bounds.Y;
        panel.Left.Set(layout.X, 0);
        panel.Top.Set(layout.Y, 0);
        panel.Width.Set(w, 0);
        panel.Height.Set(h, 0);
        panel.Recalculate();
        previousWidth = viewport.X;
        previousHeight = viewport.Y;
    }

    private void EndDrag()
    {
        if (!dragging)
            return;
        dragging = false;
        layout.Save(modOwner);
    }

    internal void Persist()
    {
        dragging = false;
        layout.Save(modOwner);
    }

    internal void Suspend() => EndDrag();

    public override void Update(GameTime gameTime)
    {
        Vector2 viewport = ViewSize();
        if (viewport.X != previousWidth || viewport.Y != previousHeight)
            ApplyBounds();
        if (dragging)
        {
            if (!Main.hasFocus || Mouse.GetState().LeftButton != ButtonState.Pressed)
                EndDrag();
            else
            {
                Vector2 position = pointer() - offset;
                layout.X = Math.Max(0, position.X);
                layout.Y = Math.Max(0, position.Y);
                ApplyBounds();
            }
        }
        if (OwnsPointer)
        {
            Main.LocalPlayer.mouseInterface = true;
            PlayerInput.LockVanillaMouseScroll("EquipmentVanitySwitch/Statistics");
        }

        ulong now = Main.GameUpdateCount;
        if (EquipmentStatisticsPolicy.RefreshDue(lastRefresh, now) || cultureName != Terraria.Localization.Language.ActiveCulture.Name)
        {
            lastRefresh = now;
            Refresh();
        }
        base.Update(gameTime);
    }

    private void Refresh()
    {
        string[][] rows = AnakinsQoL.Internal.ReadOnlyStatisticsLayout.GroupRows(EquipmentDiagnostics.GetRowsV2());
        string culture = Terraria.Localization.Language.ActiveCulture.Name;
        bool cultureChanged = culture != cultureName;
        if (cultureChanged)
        {
            cultureName = culture;
            titleButton.SetText(L("Title"));
            resetButton.SetText(L("Reset"));
            ApplyAppearance();
        }
        bool rebuild = cultureChanged || rows.Length != ids.Count;
        if (!rebuild)
            for (int i = 0; i < rows.Length; i++)
                if (rows[i][0] != ids[i] || rows[i][1] != sections[i])
                {
                    rebuild = true;
                    break;
                }
        if (rebuild)
        {
            entries.Clear();
            values.Clear();
            ids.Clear();
            sections.Clear();
            string group = null;
            bool afterGroup = false;
            foreach (string[] row in rows)
            {
                if (group != row[1])
                {
                    group = row[1];
                    if (!string.IsNullOrEmpty(group)) entries.Add(AnakinsQoL.Internal.ReadOnlyStatisticsLayout.Section(new ReadOnlySection(group), afterGroup));
                }
                var text = new EquipmentStatisticsRow();
                entries.Add(text);
                values.Add(text);
                ids.Add(row[0]);
                sections.Add(row[1]);
                afterGroup = true;
            }
        }
        for (int i = 0; i < rows.Length; i++)
            values[i].SetRow(rows[i]);
    }
}
