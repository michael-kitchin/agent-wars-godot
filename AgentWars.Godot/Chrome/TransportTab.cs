using AgentWars.Core.Units;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Tooltips;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The Transport tab of the stack callout.</summary>
/// <remarks>
/// <para>Purpose: One row for each ship or air unit of the hex: its name on the left, then a choice list and a landing button for each cargo slot, as the reference draws them. A choice loads a unit and "(none)" empties the slot. An armor unit also shows in its second slot, off.</para>
/// <para>When to use: The stack callout adds one under its tab bar while the Transport tab is chosen.</para>
/// <para>Expected outcome: A press raises <see cref="SlotChosen"/> with the carrier's row, the slot and the unit, and the host applies it at once.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class TransportTab : VBoxContainer
{
    /// <summary>The widest a carrier's name may be, in pixels.</summary>
    private const float NameWidth = 110f;

    /// <summary>Builds the rows from a model.</summary>
    /// <remarks>
    /// <para>Purpose: Draws the model once. The callout is built again after each change, because the host answers with a new view.</para>
    /// <para>When to use: When the callout is built with its Transport tab.</para>
    /// <para>Expected outcome: A column of rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model.</param>
    /// <param name="units">Gives each carrier's tip.</param>
    public TransportTab(TransportTabModel model, UnitFlags units)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(units);
        Name = "Transport";
        AddThemeConstantOverride("separation", 5);
        foreach (TransportRow row in model.Rows)
        {
            AddChild(RowOf(row, units));
        }
    }

    /// <summary>Raised when a choice or a landing button asks to change a slot.</summary>
    /// <remarks>
    /// <para>Purpose: The host applies the edit at once and answers with a new view.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the carrier's row, the slot from 1, and the unit to load or null to empty it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<TransportRow, int, UnitId?>? SlotChosen;

    /// <summary>Builds the row of one carrier.</summary>
    /// <remarks>
    /// <para>Purpose: The carrier's name, which shows the carrier's Bonuses tip, then its slots in a column.</para>
    /// <para>When to use: By the constructor.</para>
    /// <para>Expected outcome: A row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The carrier's row.</param>
    /// <param name="units">Gives the carrier's tip.</param>
    private HBoxContainer RowOf(TransportRow row, UnitFlags units)
    {
        var box = new HBoxContainer { Name = "Carrier" };
        box.AddThemeConstantOverride("separation", 6);
        var name = new Label { Text = UnitLabels.Of(row.Carrier), ClipText = true, SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0f, 20f) };
        name.AddThemeFontSizeOverride("font_size", 12);
        name.MouseFilter = MouseFilterEnum.Pass;
        name.SetTip(() => units.TipFor(row.Carrier));
        box.AddChild(name);
        var slots = new VBoxContainer();
        slots.AddThemeConstantOverride("separation", 3);
        foreach (TransportSlotRow slot in row.Slots)
        {
            slots.AddChild(SlotOf(row, slot));
        }

        box.AddChild(slots);
        return box;
    }

    /// <summary>Builds one slot.</summary>
    /// <remarks>
    /// <para>Purpose: A choice list of "(none)" and the units that may go in, and a landing button that shows only while there is someone to land.</para>
    /// <para>When to use: By <see cref="RowOf"/>.</para>
    /// <para>Expected outcome: A line with the list and the button.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The carrier's row.</param>
    /// <param name="slot">The slot.</param>
    private HBoxContainer SlotOf(TransportRow row, TransportSlotRow slot)
    {
        var line = new HBoxContainer { Name = $"Slot{slot.Slot}" };
        line.AddThemeConstantOverride("separation", 3);
        var choice = new OptionButton { Name = "Choice", Disabled = slot.Disabled, FocusMode = FocusModeEnum.None, FitToLongestItem = false, ClipText = true, CustomMinimumSize = new Vector2(98f, 0f) };
        choice.AddThemeFontSizeOverride("font_size", 11);
        if (slot.CoveredBy is { } cover)
        {
            choice.AddItem(UnitLabels.Of(cover));
        }
        else
        {
            choice.AddItem(TransportTabModel.NoUnit);
            foreach (UnitId option in slot.Options)
            {
                choice.AddItem(UnitLabels.Of(option));
            }

            int selected = slot.Unit is { } unit ? Array.IndexOf([.. slot.Options], unit) + 1 : 0;
            choice.Select(Math.Max(selected, 0));
        }

        choice.ItemSelected += index => SlotChosen?.Invoke(row, slot.Slot, index == 0 ? null : slot.Options[(int)index - 1]);
        choice.SetTip(() => slot.Disabled && row.DisabledReason is { } reason ? TipText.Plain(reason) : slot.CoveredBy is not null ? null : TipText.Plain(ControlTips.Text(ControlTipKind.SealiftSlot)));
        line.AddChild(choice);
        Button debark = StackCallout.SquareButton("-", "Land");
        debark.Disabled = !slot.DebarkEnabled;
        debark.Modulate = slot.DebarkEnabled ? Colors.White : new Color(1f, 1f, 1f, 0f);
        debark.MouseFilter = slot.DebarkEnabled ? MouseFilterEnum.Stop : MouseFilterEnum.Ignore;
        debark.SetTip(ControlTipKind.SealiftDebark);
        debark.Pressed += () => SlotChosen?.Invoke(row, slot.Slot, null);
        line.AddChild(debark);
        return line;
    }
}
