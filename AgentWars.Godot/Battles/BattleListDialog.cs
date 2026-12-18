using AgentWars.Core.Geometry;
using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Battles.Entry;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Tooltips;
using Godot;

namespace AgentWars.Godot.Battles;

/// <summary>The Tactical Battles list: choose one battle to fight, or ignore them all.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's melee intercept dialog. One row for each offered hex with a radio, the hex, the player's units and the enemy, then the hexes that resolve on the world map. Fight is disabled until a row is picked. Ignore, Escape and a click on the dimmed area all ignore the list, and Escape then does nothing else. It answers once.</para>
/// <para>When to use: When a battle offer arrives for a player and the "Offer tactical battles" tick is on.</para>
/// <para>Expected outcome: <see cref="Answered"/> is raised once, with the chosen hex or null.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class BattleListDialog : ModalDialog
{
    private readonly Label _title = Heading();

    private readonly Label _intro = Copy();

    private readonly GridContainer _table = new() { Columns = 4 };

    private readonly VBoxContainer _world = new();

    private readonly Button _fight = DialogButton("Fight", "Fight");

    private readonly Button _ignore = DialogButton("Ignore", "Ignore");

    private HexCell? _picked;

    private bool _answered = true;

    /// <summary>Makes the dialog and its parts.</summary>
    /// <remarks>
    /// <para>Purpose: Lays out the title, the intro, the table, the world-map part and the two buttons.</para>
    /// <para>When to use: Once, with the end dialogs.</para>
    /// <para>Expected outcome: A hidden dialog.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BattleListDialog()
    {
        Name = "BattleList";
        _table.AddThemeConstantOverride("h_separation", 16);
        _table.AddThemeConstantOverride("v_separation", 6);
        Body.AddChild(_title);
        Body.AddChild(_intro);
        Body.AddChild(_table);
        Body.AddChild(_world);
        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End };
        row.AddThemeConstantOverride("separation", 8);
        row.AddChild(_fight);
        row.AddChild(_ignore);
        Body.AddChild(row);
        _fight.Disabled = true;
        _fight.SetTip(BattleControlTips.Fight);
        _ignore.SetTip(BattleControlTips.Ignore);
        _fight.Pressed += () => Answer(_picked);
        _ignore.Pressed += () => Answer(null);
    }

    /// <summary>Raised once for each list, with the chosen hex to fight or null to ignore.</summary>
    /// <remarks>
    /// <para>Purpose: Carries the player's answer to the host.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: One event for each opening.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<HexCell?>? Answered;

    /// <summary>Shows the list.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the rows from the model and opens the dialog.</para>
    /// <para>When to use: When the list is offered.</para>
    /// <para>Expected outcome: The dialog is open with nothing picked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model.</param>
    public void Offer(BattleListModel model)
    {
        _picked = null;
        _answered = false;
        _title.Text = model.Title;
        _intro.Text = model.Intro;
        foreach (Node child in _table.GetChildren())
        {
            child.QueueFree();
        }

        foreach (Node child in _world.GetChildren())
        {
            child.QueueFree();
        }

        foreach (string head in new[] { string.Empty, "Hex", "Yours", "Enemy" })
        {
            _table.AddChild(new Label { Text = head });
        }

        var group = new ButtonGroup();
        CheckBox? first = null;
        foreach (BattleListRow row in model.Rows)
        {
            var radio = new CheckBox { ButtonGroup = group, FocusMode = FocusModeEnum.All };
            radio.Toggled += on =>
            {
                if (on)
                {
                    _picked = row.Hex;
                    _fight.Disabled = false;
                }
            };
            first ??= radio;
            _table.AddChild(radio);
            _table.AddChild(new Label { Text = row.Code });
            _table.AddChild(new Label { Text = row.Yours });
            _table.AddChild(EnemyCell(row));
        }

        if (model.WorldMapHeading is { } heading)
        {
            _world.AddChild(new Label { Text = heading });
            foreach (WorldMapLine line in model.WorldMap)
            {
                _world.AddChild(WorldRow(line));
            }
        }

        _fight.Disabled = true;
        Open();

        // The first row has the focus as in the reference, so that Enter or Space cannot ignore the list by accident.
        ((Control?)first ?? _ignore).GrabFocus();
    }

    /// <summary>Builds the Enemy cell: the owner's colored dot, the name and the unit summary.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's list shows a dot in the owner's map color before the enemy's name.</para>
    /// <para>When to use: For each row of <see cref="Offer"/>.</para>
    /// <para>Expected outcome: A cell with the dot and name on one line and the summary under it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    private static VBoxContainer EnemyCell(BattleListRow row)
    {
        var cell = new VBoxContainer();
        cell.AddChild(NamedSide(row.Enemy, row.EnemyOwner));
        cell.AddChild(new Label { Text = row.EnemySummary });
        return cell;
    }

    /// <summary>Builds one line of the world-map part: the hex's code, and each side with its colored dot.</summary>
    /// <param name="line">The line.</param>
    private static HBoxContainer WorldRow(WorldMapLine line)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 0);
        row.AddChild(new Label { Text = line.Code + " " });
        foreach (WorldMapSide side in line.Sides)
        {
            if (side.Before.Length > 0)
            {
                row.AddChild(new Label { Text = side.Before });
            }

            row.AddChild(NamedSide(side.Name, side.Owner));
        }

        return row;
    }

    /// <summary>Builds a side's colored dot and its name. A side with no known owner gets the reference's fallback color.</summary>
    /// <param name="name">The name.</param>
    /// <param name="owner">The owner, or null.</param>
    private static HBoxContainer NamedSide(string name, AgentWars.Core.State.Owner? owner)
    {
        var dot = new Panel { CustomMinimumSize = new Vector2(10f, 10f), SizeFlagsVertical = SizeFlags.ShrinkCenter };
        var box = new StyleBoxFlat { BgColor = owner is { } known ? ChromeTheme.ToColor(SeatPalettes.Of(known).Map) : new Color("9D174D") };
        box.SetCornerRadiusAll(5);
        dot.AddThemeStyleboxOverride("panel", box);
        var line = new HBoxContainer();
        line.AddThemeConstantOverride("separation", 6);
        line.AddChild(dot);
        line.AddChild(new Label { Text = name });
        return line;
    }

    /// <summary>Whether a list is open and waits for an answer.</summary>
    /// <remarks>
    /// <para>Purpose: A battle offer that arrives while one is open must wait or be answered.</para>
    /// <para>When to use: Read by the match.</para>
    /// <para>Expected outcome: True between <see cref="Offer"/> and the answer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Waiting => !_answered && Visible;

    /// <summary>Takes Escape and a click on the dimmed area as Ignore.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's two ways to ignore the list besides the button. Escape then does nothing else.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: The list is answered with Ignore.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="event">The input event.</param>
    public override void _Input(InputEvent @event)
    {
        if (!Waiting)
        {
            return;
        }

        if (@event.IsActionPressed("ui_cancel"))
        {
            GetViewport().SetInputAsHandled();
            Answer(null);
        }
    }

    /// <summary>Takes a click outside the panel as Ignore.</summary>
    /// <remarks>
    /// <para>Purpose: The dimmed area around the list is a click target in the reference. The panel stops its own clicks, so any click that reaches the dialog is outside it.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: The list is answered with Ignore.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="event">The GUI event.</param>
    public override void _GuiInput(InputEvent @event)
    {
        if (Waiting && @event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
        {
            Answer(null);
        }
    }

    private void Answer(HexCell? fight)
    {
        if (_answered)
        {
            return;
        }

        _answered = true;
        Close();
        Answered?.Invoke(fight);
    }
}
