using System.Collections.Immutable;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The dialog that opens a saved match in the host's lobby, after board 07.</summary>
/// <remarks>
/// <para>Purpose: Lists each seat of the file with a drop-down, so the host player says who sits where before the lobby opens. A file that cannot be opened shows its sentence and only Cancel.</para>
/// <para>When to use: After a saved match was picked in the system's file dialog and its header was read.</para>
/// <para>Expected outcome: Open lobby raises <see cref="Confirmed"/> with a choice for each row. Cancel closes it. The file's path is never shown.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class LoadSavedDialog : ModalDialog
{
    /// <summary>The heading, which differs between the lobby's load and a solo load.</summary>
    private readonly Label _headingLabel = Heading("Load saved match");

    /// <summary>Whether the dialog asks a solo player which seat to take.</summary>
    private bool _solo;

    /// <summary>The line under the heading.</summary>
    private readonly Label _subtitle = Copy();

    /// <summary>The refusal, or the warning that the lobby is replaced.</summary>
    private readonly Label _note = Copy();

    /// <summary>The seat rows.</summary>
    private readonly VBoxContainer _rows = new() { Name = "LoadRows" };

    /// <summary>Opens the lobby with the choices.</summary>
    private readonly Button _open = DialogButton("Open lobby", "OpenLoadedLobby");

    /// <summary>The rows now shown.</summary>
    private ImmutableArray<LoadDialogRow> _model = [];

    /// <summary>The choices now picked.</summary>
    private ImmutableArray<LoadSeatChoice> _choices = [];

    /// <summary>The drop-downs, one for each row.</summary>
    private readonly List<OptionButton> _pickers = [];

    /// <summary>Raised with a choice for each row when Open lobby is pressed.</summary>
    public event Action<ImmutableArray<LoadSeatChoice>>? Confirmed;

    /// <summary>Builds the hidden dialog.</summary>
    /// <remarks>
    /// <para>Purpose: Lays out the heading, the rows and the two buttons.</para>
    /// <para>When to use: Once, by the owner of the lobby screen.</para>
    /// <para>Expected outcome: A hidden dialog.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public LoadSavedDialog()
    {
        Name = "LoadSavedDialog";
        Body.AddChild(_headingLabel);
        _subtitle.HorizontalAlignment = HorizontalAlignment.Center;
        _subtitle.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
        Body.AddChild(_subtitle);
        _rows.AddThemeConstantOverride("separation", 8);
        Body.AddChild(_rows);
        Body.AddChild(_note);
        var buttons = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        buttons.AddThemeConstantOverride("separation", 12);
        var cancel = DialogButton("Cancel", "CancelLoad");
        cancel.Pressed += Close;
        _open.Pressed += () =>
        {
            Close();
            Confirmed?.Invoke(_choices);
        };
        buttons.AddChild(cancel);
        buttons.AddChild(_open);
        Body.AddChild(buttons);
    }

    /// <summary>Shows the seats of a file that can be opened.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the host player decide about each seat.</para>
    /// <para>When to use: When the header of the picked file was read.</para>
    /// <para>Expected outcome: One drop-down for each row, with the defaults picked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="subtitle">The line under the heading.</param>
    /// <param name="rows">The rows.</param>
    /// <param name="wasHuman">Whether each row's seat was held by a human, for the wording.</param>
    public void ShowRows(string subtitle, ImmutableArray<LoadDialogRow> rows, ImmutableArray<bool> wasHuman)
    {
        _subtitle.Text = subtitle;
        _model = rows;
        _choices = LoadHandoverModel.Defaults(rows);
        foreach (Node child in _rows.GetChildren())
        {
            _rows.RemoveChild(child);
            child.QueueFree();
        }

        _pickers.Clear();
        for (int index = 0; index < rows.Length; index++)
        {
            int row = index;
            var line = new HBoxContainer();
            line.AddThemeConstantOverride("separation", 16);
            var badge = new SeatBadge();
            badge.Show(rows[row].Seat);
            line.AddChild(badge);
            line.AddChild(new Label { Text = rows[row].Label, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(220f, 0f) });
            var picker = new OptionButton { Name = $"LoadSeat{rows[row].Seat}", CustomMinimumSize = new Vector2(170f, 32f) };
            foreach (LoadSeatChoice choice in rows[row].Choices)
            {
                picker.AddItem(LoadHandoverModel.TextOf(choice, wasHuman[row]));
            }

            picker.Selected = rows[row].Choices.IndexOf(rows[row].Default);
            picker.ItemSelected += selected =>
            {
                _choices = LoadHandoverModel.With(_model, _choices, row, _model[row].Choices[(int)selected]);
                Sync();
                _open.Disabled = _solo && !LoadHandoverModel.SoloConfirmable(_choices);
            };
            _pickers.Add(picker);
            line.AddChild(picker);
            _rows.AddChild(line);
        }

        _solo = false;
        _headingLabel.Text = "Load saved match";
        _open.Text = "Open lobby";
        _note.Text = "Opening it closes this lobby. People who joined must join again.";
        _open.Disabled = false;
        Open();
    }

    /// <summary>Shows the seats of a file for a solo player.</summary>
    /// <remarks>
    /// <para>Purpose: A file with several human seats needs to know which one this player takes. The choices are Me and the AI only.</para>
    /// <para>When to use: When <see cref="LoadHandoverModel.NeedsSoloChoice"/> is true for the picked file.</para>
    /// <para>Expected outcome: The button is enabled only while exactly one seat is Me.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="subtitle">The line under the heading.</param>
    /// <param name="rows">The solo rows.</param>
    /// <param name="wasHuman">Whether each row's seat was held by a human, for the wording.</param>
    public void ShowSolo(string subtitle, ImmutableArray<LoadDialogRow> rows, ImmutableArray<bool> wasHuman)
    {
        ShowRows(subtitle, rows, wasHuman);
        _solo = true;
        _headingLabel.Text = "Load game";
        _open.Text = "Load game";
        _note.Text = "Choose the seat you play. The AI plays the other human seats.";
    }

    /// <summary>Shows a problem in place of the seats.</summary>
    /// <remarks>
    /// <para>Purpose: A refused file names its reason here.</para>
    /// <para>When to use: When a file cannot be opened.</para>
    /// <para>Expected outcome: The dialog shows the sentence and Open stays disabled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="sentence">The sentence.</param>
    public void ShowProblem(string sentence)
    {
        _subtitle.Text = string.Empty;
        foreach (Node child in _rows.GetChildren())
        {
            _rows.RemoveChild(child);
            child.QueueFree();
        }

        _pickers.Clear();
        _model = [];
        _choices = [];
        _note.Text = sentence;
        _open.Disabled = true;
        Open();
    }

    /// <summary>Shows the drop-downs as the choices now stand.</summary>
    /// <remarks>
    /// <para>Purpose: Choosing Me on one row changes the row that had it.</para>
    /// <para>When to use: After a drop-down changed.</para>
    /// <para>Expected outcome: Each drop-down shows its choice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Sync()
    {
        for (int index = 0; index < _pickers.Count; index++)
        {
            _pickers[index].Selected = _model[index].Choices.IndexOf(_choices[index]);
        }
    }
}
