using AgentWars.Core.Units;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Tooltips;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The list of the units in one hex.</summary>
/// <remarks>
/// <para>Purpose: Draws a <see cref="StackCalloutModel"/>: a header with "+ All", a "- All" that shows while Shift is held, and a close control, then one row for each unit with its toggle (own units only), origin flag and name, and for another seat's unit the numbered seat flag. It decides nothing: presses go out as events and the chrome asks the model what they mean.</para>
/// <para>When to use: The chrome builds one for each opening, and opens it in the popup layer.</para>
/// <para>Expected outcome: A panel at least 200 pixels wide. Holding Shift shows "- All" beside "+ All".</para>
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
    /// <param name="transport">The Transport tab's model, or null where the hex has none.</param>
    /// <param name="tab">The tab to open on.</param>
    public StackCallout(StackCalloutModel model, UnitFlags atlas, TransportTabModel? transport = null, StackCalloutTab tab = StackCalloutTab.Select)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(atlas);
        _model = model;
        Name = "StackCallout";
        AddToGroup(ButtonFloor.PopupGroup);
        CustomMinimumSize = new Vector2(200f, 0f);
        var frame = ChromeTheme.PanelBox(margins: PanelMargins.All(ChromeMetrics.CompactInset), shadow: new PanelShadow(new Color(0f, 0f, 0f, 0.35f), 4, new Vector2(0f, 2f)));
        this.OverrideStylebox("panel", frame);
        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", ChromeMetrics.CompactGap);
        var listPart = new VBoxContainer { Name = "Select" };
        listPart.AddThemeConstantOverride("separation", 4);
        var header = new HBoxContainer();
        header.AddThemeConstantOverride("separation", 6);
        header.AddChild(new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill });
        if (model.HasAll)
        {
            _all.SetTip(() => ControlTips.Text(_shift ? ControlTipKind.StackAddAll : ControlTipKind.StackSelectAll));
            _removeAll.SetTip(ControlTipKind.StackRemoveAll);
            _all.Pressed += () => AllPressed?.Invoke(Input.IsKeyPressed(Key.Shift));
            _removeAll.Pressed += () => RemoveAllPressed?.Invoke();
            foreach (Button all in new[] { _removeAll, _all })
            {
                StyleSmall(all, 6, 1);
                header.AddChild(all);
            }
        }

        // The header holds the All buttons and, without tabs, the close control. A header with neither is left out, so no empty strip stands above the rows.
        if (model.HasAll || transport is null)
        {
            var headerMargin = new MarginContainer();
            headerMargin.AddThemeConstantOverride("margin_bottom", 2);
            headerMargin.AddChild(header);
            listPart.AddChild(headerMargin);
        }
        else
        {
            header.QueueFree();
        }
        foreach (CalloutRow row in model.Rows)
        {
            listPart.AddChild(BuildRow(row, atlas));
        }

        // The close control stands at the upper-right corner: level with the tabs, or at the end of the header without them.
        string closeTip = ControlTips.Text(ControlTipKind.StackClose);
        if (transport is not null)
        {
            AddTabs(content, listPart, (transport, atlas), tab, closeTip);
        }
        else
        {
            Button close = SquareButton("\u00d7", "Close");
            close.SetTip(closeTip);
            close.Pressed += () => CloseRequested?.Invoke();
            header.AddChild(close);
            content.AddChild(listPart);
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

    /// <summary>Raised when a slot of the Transport tab is changed.</summary>
    /// <remarks>
    /// <para>Purpose: The chrome sends the host the edit.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the carrier's row, the slot from 1 and the unit or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<TransportRow, int, UnitId?>? SlotChosen;

    /// <summary>Raised when a tab is pressed.</summary>
    /// <remarks>
    /// <para>Purpose: The chrome remembers the tab for the hex and builds the callout again on it.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the tab pressed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<StackCalloutTab>? TabChosen;

    /// <summary>Raised when the close control is pressed.</summary>
    /// <remarks>
    /// <para>Purpose: The chrome closes the popup.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised once per press.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? CloseRequested;

    /// <summary>Adds the tab bar and the two tabs' contents.</summary>
    /// <remarks>
    /// <para>Purpose: Select and Transport, with the unchosen one hidden. The callout is a little wider with tabs.</para>
    /// <para>When to use: By the constructor, when the hex has a Transport tab.</para>
    /// <para>Expected outcome: The content holds the bar, the list and the Transport tab.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="content">The column that holds the callout's parts.</param>
    /// <param name="listPart">The Select tab's content.</param>
    /// <param name="transport">The Transport tab's model.</param>
    /// <param name="closeTip">The close control's tip.</param>
    /// <param name="tab">The tab to open on.</param>
    private void AddTabs(VBoxContainer content, VBoxContainer listPart, (TransportTabModel Model, UnitFlags Units) transport, StackCalloutTab tab, string closeTip)
    {
        CustomMinimumSize = new Vector2(240f, 0f);
        var bar = new PopupTabBar();
        bar.Add("Select", ControlTips.Text(ControlTipKind.StackSelectTab));
        bar.Add("Transport", ControlTips.Text(ControlTipKind.StackTransportTab));
        bar.Choose((int)tab);
        bar.Chosen += index => TabChosen?.Invoke((StackCalloutTab)index);
        var cargo = new TransportTab(transport.Model, transport.Units);
        cargo.SlotChosen += (row, slot, unit) => SlotChosen?.Invoke(row, slot, unit);
        listPart.Visible = tab == StackCalloutTab.Select;
        cargo.Visible = tab == StackCalloutTab.Transport;
        content.AddChild(BuildPopupParts.CloseRow(() => CloseRequested?.Invoke(), closeTip, bar));
        content.AddChild(listPart);
        content.AddChild(cargo);
    }

    /// <summary>Follows the Shift key for the "- All" control.</summary>
    /// <remarks>
    /// <para>Purpose: "+ All" always shows, and Shift decides whether "- All" shows beside it.</para>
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

    /// <summary>Shows or hides "- All" by Shift.</summary>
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

    /// <summary>Makes a small square button.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's close and toggle buttons are 1.1 rem square, with no padding and a bold 11 px glyph.</para>
    /// <para>When to use: For the close control and each row's toggle.</para>
    /// <para>Expected outcome: An 18 px square button.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The glyph.</param>
    /// <param name="name">The control's name.</param>
    internal static Button SquareButton(string text, string name)
    {
        var button = new Button { Name = name, Text = text, FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2((float)ChromeMetrics.PopupButtonSide, (float)ChromeMetrics.PopupButtonSide) };
        StyleSmall(button, 0, 0);
        button.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        return button;
    }

    /// <summary>Gives a button the callout's 11 px text and padding.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>.unit-select</c> is 11 px with 0.15 rem and 0.4 rem of padding.</para>
    /// <para>When to use: For each button of the callout.</para>
    /// <para>Expected outcome: Flat boxes in the button colors with the given padding.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="button">The button.</param>
    /// <param name="horizontal">The room at the sides.</param>
    /// <param name="vertical">The room above and below.</param>
    internal static void StyleSmall(Button button, int horizontal, int vertical)
    {
        button.AddThemeFontSizeOverride("font_size", 11);
        ChromeTheme.PaddedButton(button, horizontal, vertical);
    }

    /// <summary>The mark of a unit the weather may wear down.</summary>
    /// <remarks>
    /// <para>Purpose: Draws the weather of its hex with a tip.</para>
    /// <para>When to use: For an exposed unit of the viewer.</para>
    /// <para>Expected outcome: A small picture.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="weather">The weather icon.</param>
    private static TextureRect AttritionMark(TipIcon weather)
    {
        var mark = new TextureRect
        {
            Name = "Attrition",
            Texture = TipPictures.Of(weather),
            CustomMinimumSize = new Vector2(TipPictures.IconSize, TipPictures.IconSize),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
            MouseFilter = MouseFilterEnum.Pass,
        };
        mark.SetTip(ControlTips.AttritionMarkTip);
        return mark;
    }

    /// <summary>Builds the picture of a unit's damage.</summary>
    /// <remarks>
    /// <para>Purpose: A check, or one or two crosses in yellow or red, drawn at the size of the row's other icons, with no tip and no click.</para>
    /// <para>When to use: By <see cref="BuildRow"/> with step losses on.</para>
    /// <para>Expected outcome: A small picture that keeps the row's height and lets clicks pass.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="damage">The mark.</param>
    private static TextureRect DamageMark(TipIcon damage) => new()
    {
        Name = "Damage",
        Texture = TipPictures.Of(damage),
        CustomMinimumSize = new Vector2(TipPictures.IconSize, TipPictures.IconSize),
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        SizeFlagsVertical = SizeFlags.ShrinkCenter,
        MouseFilter = MouseFilterEnum.Pass,
    };

    /// <summary>Builds one row.</summary>
    /// <remarks>
    /// <para>Purpose: The origin flag, the seat flag for another seat's unit, the name, the marks, the bonus icons and the toggle. Resting anywhere on the row shows the unit's Bonuses tip, except on the weather mark and the toggle, which have tips of their own.</para>
    /// <para>When to use: Once for each row of the model.</para>
    /// <para>Expected outcome: A row of the callout.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    /// <param name="atlas">The flag index.</param>
    private HBoxContainer BuildRow(CalloutRow row, UnitFlags atlas)
    {
        var box = new HBoxContainer();
        box.AddThemeConstantOverride("separation", 6);
        OriginFlag flag = atlas.Make(row.Unit.Id, row.Unit.OriginCode);
        flag.ClearTip();
        box.AddChild(flag);
        if (row.SeatFlag is { } seat)
        {
            var badge = new SeatBadge();
            badge.Show(seat.Number);
            box.AddChild(badge);
        }

        box.AddChild(new Label { Text = row.Text });
        if (row.DamageMark != TipIcon.None)
        {
            box.AddChild(DamageMark(row.DamageMark));
        }

        if (row.WeatherMark is { } weather)
        {
            box.AddChild(AttritionMark(weather));
        }

        var icons = new HBoxContainer { Name = "Bonuses", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        icons.AddThemeConstantOverride("separation", 2);
        foreach (Control icon in atlas.Icons(row.Unit.Id))
        {
            icon.ClearTip();
            icons.AddChild(icon);
        }

        box.AddChild(icons);

        // One tip for the whole row, gaps included. A flag or icon with its own copy would be a second target, which closes the tip and starts its delay again.
        box.SetTip(() => atlas.TipFor(row.Unit.Id));
        if (row.HasToggle)
        {
            Button toggle = SquareButton(row.IsSelected ? "-" : "+", "Toggle");
            toggle.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            toggle.SetTip(ControlTips.StackUnit(row.IsSelected));
            toggle.Pressed += () => RowPressed?.Invoke(row, Input.IsKeyPressed(Key.Shift));
            box.AddChild(toggle);
        }

        return box;
    }
}
