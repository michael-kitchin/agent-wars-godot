using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The list of the units in one hex.</summary>
/// <remarks>
/// <para>Purpose: Draws a <see cref="StackCalloutModel"/>: a header with "+ All" or "- All" and a close control, then one row for each unit with its toggle (own units only), origin flag and name, and for another seat's unit the numbered seat flag. It decides nothing: presses go out as events and the chrome asks the model what they mean.</para>
/// <para>When to use: The chrome builds one for each opening, and opens it in the popup layer.</para>
/// <para>Expected outcome: A panel at least 200 pixels wide. Holding Shift turns "+ All" into "- All" when every selectable unit is selected.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class StackCallout : PanelContainer
{
    /// <summary>The model that the rows were built from.</summary>
    private readonly StackCalloutModel _model;

    /// <summary>The control that selects the hex's selectable units.</summary>
    private readonly Button _all = new() { Name = "All", Text = "+ All", FocusMode = FocusModeEnum.None };

    /// <summary>The "- All" control, shown beside "+ All" while Shift is held.</summary>
    private readonly Button _removeAll = new() { Name = "RemoveAll", Text = "- All", FocusMode = FocusModeEnum.None, Visible = false };

    /// <summary>Whether Shift was held at the last frame.</summary>
    private bool _shift;

    /// <summary>Builds the callout.</summary>
    /// <remarks>
    /// <para>Purpose: Creates the header and the rows once from the model.</para>
    /// <para>When to use: When a click opens a callout.</para>
    /// <para>Expected outcome: A callout that shows the hex's units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model of the hex's units.</param>
    /// <param name="atlas">The flag index for the match's map.</param>
    public StackCallout(StackCalloutModel model, FlagAtlas atlas)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(atlas);
        _model = model;
        Name = "StackCallout";
        CustomMinimumSize = new Vector2(200f, 0f);
        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 6);
        var header = new HBoxContainer();
        header.AddThemeConstantOverride("separation", 8);
        var close = new Button { Icon = ChromeIcons.Cross, Name = "Close", FocusMode = FocusModeEnum.None, TooltipText = "Close" };
        close.Pressed += () => CloseRequested?.Invoke();
        header.AddChild(close);
        header.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        if (model.HasAll)
        {
            _all.Pressed += () => AllPressed?.Invoke(Input.IsKeyPressed(Key.Shift));
            _removeAll.Pressed += () => RemoveAllPressed?.Invoke();
            header.AddChild(_all);
            header.AddChild(_removeAll);
        }

        content.AddChild(header);
        foreach (CalloutRow row in model.Rows)
        {
            content.AddChild(BuildRow(row, atlas));
        }

        AddChild(content);
        UpdateAllLabel();
    }

    /// <summary>Raised when "+ All" or "- All" is pressed.</summary>
    /// <remarks>
    /// <para>Purpose: The chrome applies <see cref="StackCalloutModel.PressAll"/>.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with whether Shift was held.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<bool>? AllPressed;

    /// <summary>Raised when "- All" is pressed.</summary>
    /// <remarks>
    /// <para>Purpose: Takes every selectable unit out of the selection.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised on a press.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? RemoveAllPressed;

    /// <summary>Raised when a row's toggle is pressed.</summary>
    /// <remarks>
    /// <para>Purpose: The chrome applies <see cref="StackCalloutModel.PressToggle"/>.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the row and whether Shift was held.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<CalloutRow, bool>? RowPressed;

    /// <summary>Raised when the close control is pressed.</summary>
    /// <remarks>
    /// <para>Purpose: The chrome closes the popup.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised once per press.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? CloseRequested;

    /// <summary>Follows the Shift key for the label of the all control.</summary>
    /// <remarks>
    /// <para>Purpose: "+ All" and "- All" are never shown together, and Shift decides which one shows.</para>
    /// <para>When to use: Called by the engine each frame.</para>
    /// <para>Expected outcome: The label changes when Shift goes down or up.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public override void _Process(double delta)
    {
        if (Input.IsKeyPressed(Key.Shift) != _shift)
        {
            UpdateAllLabel();
        }
    }

    /// <summary>Sets the label of the all control from Shift.</summary>
    /// <remarks>
    /// <para>Purpose: Shows "- All" beside "+ All" while Shift is held.</para>
    /// <para>When to use: At the start and whenever Shift changes.</para>
    /// <para>Expected outcome: "- All" is visible only with Shift.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void UpdateAllLabel()
    {
        _shift = Input.IsKeyPressed(Key.Shift);
        _removeAll.Visible = _shift;
    }

    /// <summary>Builds one row.</summary>
    /// <remarks>
    /// <para>Purpose: The toggle or a spacer of its size, the seat flag for another seat's unit, the origin flag and the name.</para>
    /// <para>When to use: Once for each row of the model.</para>
    /// <para>Expected outcome: A row of the callout.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    /// <param name="atlas">The flag index.</param>
    private HBoxContainer BuildRow(CalloutRow row, FlagAtlas atlas)
    {
        var box = new HBoxContainer();
        box.AddThemeConstantOverride("separation", 8);
        var flag = new OriginFlag();
        flag.Show(atlas, row.Unit.OriginCode);
        box.AddChild(flag);
        if (row.SeatFlag is { } seat)
        {
            var badge = new SeatBadge();
            badge.Show(seat.Number);
            box.AddChild(badge);
        }

        box.AddChild(new Label { Text = row.Text, SizeFlagsHorizontal = SizeFlags.ExpandFill });
        if (row.HasToggle)
        {
            var toggle = new Button { Name = "Toggle", Text = row.IsSelected ? "-" : "+", FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2(28f, 0f) };
            toggle.Pressed += () => RowPressed?.Invoke(row, Input.IsKeyPressed(Key.Shift));
            box.AddChild(toggle);
        }

        return box;
    }
}
