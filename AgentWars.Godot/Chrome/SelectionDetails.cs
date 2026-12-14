using AgentWars.Core.Units;
using AgentWars.Godot.Terrain;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Tooltips;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>Builds the expanded part of the selection panel.</summary>
/// <remarks>
/// <para>Purpose: Fills a container with the hex's chips, one row for each selected unit and the reasons that an aim button is off, from a <see cref="SelectionPanelModel"/>. Presses leave through the two callbacks.</para>
/// <para>When to use: By <see cref="SelectionPanel"/> each time a model is shown.</para>
/// <para>Expected outcome: The container holds the details of the model and nothing else.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class SelectionDetails
{
    /// <summary>Fills the details.</summary>
    /// <remarks>
    /// <para>Purpose: Removes what the container held and builds the notes, the chips and the rows again.</para>
    /// <para>When to use: Each time a model is shown.</para>
    /// <para>Expected outcome: The container matches the model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="body">The container to fill.</param>
    /// <param name="model">The model.</param>
    /// <param name="atlas">The flag index.</param>
    /// <param name="dismissBusy">Whether a dismiss waits for the host.</param>
    /// <param name="cancelOrder">Called with the unit when a row's cancel control is pressed.</param>
    /// <param name="dismiss">Called with the unit and the step that a Dismiss control asks for.</param>
    public static void Fill(VBoxContainer body, SelectionPanelModel model, FlagAtlas atlas, bool dismissBusy, Action<UnitId> cancelOrder, Action<UnitId, DismissStep> dismiss)
    {
        foreach (Node child in body.GetChildren())
        {
            body.RemoveChild(child);
            child.QueueFree();
        }

        var chips = new HFlowContainer();
        chips.AddThemeConstantOverride("h_separation", 6);
        foreach (PanelChip chip in model.Chips)
        {
            chips.AddChild(ChipOf(chip));
        }

        body.AddChild(chips);
        foreach (SelectionPanelRow row in model.Rows)
        {
            body.AddChild(RowOf(row, atlas, dismissBusy, cancelOrder, dismiss));
        }

        // The reference lists the reasons that an aim button is off under the unit rows.
        foreach (string reason in new[] { model.Support.Reason, model.Drop.Reason }.OfType<string>())
        {
            var note = new Label { Text = reason, AutowrapMode = TextServer.AutowrapMode.WordSmart };
            note.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.ErrorText));
            body.AddChild(note);
        }
    }

    /// <summary>Builds one chip.</summary>
    /// <remarks>
    /// <para>Purpose: A small rounded label for terrain, home or neutral.</para>
    /// <para>When to use: By <see cref="Fill"/>.</para>
    /// <para>Expected outcome: A chip with the text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="chip">The chip.</param>
    private static PanelContainer ChipOf(PanelChip chip)
    {
        var box = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(ChromeColors.Divider), BorderColor = ChromeTheme.ToColor(ChromeColors.Border), ContentMarginLeft = 8f, ContentMarginRight = 8f, ContentMarginTop = 2f, ContentMarginBottom = 2f };
        box.SetCornerRadiusAll(9);
        box.SetBorderWidthAll(1);
        var panel = new PanelContainer { Name = chip.Kind };
        panel.AddThemeStyleboxOverride("panel", box);
        panel.AddChild(new Label { Text = chip.Text });
        return panel;
    }

    /// <summary>Builds the row of one selected unit.</summary>
    /// <remarks>
    /// <para>Purpose: The type's symbol, the origin flag and name with the hex code of another hex, the queued order and its cancel control or "No orders", and the Dismiss controls of a mercenary.</para>
    /// <para>When to use: By <see cref="Fill"/> for each row.</para>
    /// <para>Expected outcome: One row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    /// <param name="atlas">The flag index.</param>
    /// <param name="busy">Whether a dismiss waits for the host.</param>
    /// <param name="cancelOrder">Called when the cancel control is pressed.</param>
    /// <param name="dismiss">Called when a Dismiss control is pressed.</param>
    private static HBoxContainer RowOf(SelectionPanelRow row, FlagAtlas atlas, bool busy, Action<UnitId> cancelOrder, Action<UnitId, DismissStep> dismiss)
    {
        var box = new HBoxContainer { Name = "Row" };
        box.AddThemeConstantOverride("separation", 8);
        box.AddChild(new TextureRect
        {
            Texture = GD.Load<Texture2D>($"res://Assets/Units/{UnitCoinKit.NameOf(row.Unit.Type)}.svg"),
            CustomMinimumSize = new Vector2(20f, 20f),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        });
        var flag = new OriginFlag();
        flag.Show(atlas, row.Unit.OriginCode);
        box.AddChild(flag);
        string name = row.ElsewhereCode is { } code ? $"{row.Unit.Name} ({code})" : row.Unit.Name;
        box.AddChild(new Label { Text = name, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, ClipText = true });
        var order = new Label { Text = row.OrderText, ClipText = true, CustomMinimumSize = new Vector2(120f, 0f) };
        order.AddThemeColorOverride("font_color", ChromeTheme.ToColor(row.HasOrder ? ChromeColors.Text : ChromeColors.MutedText));
        box.AddChild(order);
        UnitId unit = row.Unit.Id;
        if (row.HasOrder)
        {
            var cancel = new Button { Icon = ChromeIcons.Cross, FocusMode = Control.FocusModeEnum.None, Name = "CancelOrder" };
            cancel.Pressed += () => cancelOrder(unit);
            box.AddChild(cancel);
        }

        switch (row.Dismiss)
        {
            case DismissStep.Available:
                var start = new Button { Text = "Dismiss", FocusMode = Control.FocusModeEnum.None, Name = "Dismiss" };
                start.SetTip(ControlTipKind.DismissMercenary);
                start.Pressed += () => dismiss(unit, DismissStep.Confirming);
                box.AddChild(start);
                break;
            case DismissStep.Confirming:
                var back = new Button { Text = "Cancel", FocusMode = Control.FocusModeEnum.None, Disabled = busy, Name = "DismissCancel" };
                back.SetTip(ControlTipKind.DismissCancel);
                back.Pressed += () => dismiss(unit, DismissStep.None);
                var confirm = new Button { Text = "Confirm", FocusMode = Control.FocusModeEnum.None, Disabled = busy, Name = "DismissConfirm" };
                confirm.SetTip(ControlTipKind.DismissConfirm);
                confirm.Pressed += () => dismiss(unit, DismissStep.Available);
                box.AddChild(back);
                box.AddChild(confirm);
                break;
            default:
                break;
        }

        return box;
    }
}
