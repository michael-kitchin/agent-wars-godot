using System.Collections.Immutable;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The panel that lists the newest saved matches and offers Browse….</summary>
/// <remarks>
/// <para>Purpose: Load game… opens it before any file dialog, by the user's decision, where the reference opens the system's Open dialog at once: a heading, up to eight saved matches each with a Load button, and Browse… and Cancel.</para>
/// <para>When to use: One for each screen that offers Load game….</para>
/// <para>Expected outcome: A press on a row's Load raises <see cref="LoadChosen"/> with the row's index. Escape is Cancel.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class LoadGamePanel : ModalDialog
{
    /// <summary>The place of the rows, or of the sentence that stands in for them.</summary>
    private readonly VBoxContainer _rows = new() { Name = "SavedMatchRows" };

    /// <summary>The sentence that shows a problem, or that the list is empty.</summary>
    private readonly Label _note = Copy();

    /// <summary>Raised with the place of the chosen row in the list that was shown.</summary>
    public event Action<int>? LoadChosen;

    /// <summary>Raised when Browse… is pressed.</summary>
    public event Action? BrowseRequested;

    /// <summary>Builds the panel.</summary>
    /// <remarks>
    /// <para>Purpose: Lays out the heading, the list, the note and the two buttons.</para>
    /// <para>When to use: When the screen is built.</para>
    /// <para>Expected outcome: A hidden panel.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public LoadGamePanel()
    {
        Name = "LoadGamePanel";
        Body.AddChild(Heading(SaveLoadMessages.PanelHeading));
        _rows.AddThemeConstantOverride("separation", 6);
        Body.AddChild(_rows);
        Body.AddChild(_note);
        var buttons = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        buttons.AddThemeConstantOverride("separation", 12);
        Button browse = DialogButton("Browse…", "BrowseSaved");
        browse.Pressed += () => BrowseRequested?.Invoke();
        Button cancel = DialogButton("Cancel", "CancelLoadPanel");
        cancel.Pressed += Close;
        buttons.AddChild(browse);
        buttons.AddChild(cancel);
        Body.AddChild(buttons);
    }

    /// <summary>Shows the panel while the list is being read.</summary>
    /// <remarks>
    /// <para>Purpose: The panel opens at once, and the rows follow when the worker ends.</para>
    /// <para>When to use: When Load game… is chosen.</para>
    /// <para>Expected outcome: The panel shows with no rows and no sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Begin()
    {
        Clear();
        _note.Text = string.Empty;
        Open();
    }

    /// <summary>Shows the rows, or the sentence for an empty list.</summary>
    /// <remarks>
    /// <para>Purpose: Fills the list when the read has ended.</para>
    /// <para>When to use: When the worker's list arrives.</para>
    /// <para>Expected outcome: One line for each row, with a Load button, or <see cref="SavedMatchRows.Empty"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rows">The rows to show.</param>
    public void ShowRows(ImmutableArray<SavedMatchRow> rows)
    {
        Clear();
        _note.Text = rows.IsEmpty ? SavedMatchRows.Empty : string.Empty;
        foreach (SavedMatchRow row in rows)
        {
            int index = row.Index;
            var line = new HBoxContainer();
            line.AddThemeConstantOverride("separation", 16);
            var text = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(300f, 0f) };
            text.AddChild(new Label { Text = row.Heading });
            var detail = new Label { Text = row.Detail };
            detail.AddThemeFontSizeOverride("font_size", 12);
            detail.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
            text.AddChild(detail);
            Button load = DialogButton("Load", $"LoadSaved{index}");
            load.Pressed += () =>
            {
                Close();
                LoadChosen?.Invoke(index);
            };
            line.AddChild(text);
            line.AddChild(load);
            _rows.AddChild(line);
        }
    }

    /// <summary>Shows a sentence in place of the list.</summary>
    /// <remarks>
    /// <para>Purpose: A file that was refused names its reason here, and the match under the screen is untouched.</para>
    /// <para>When to use: When a chosen file cannot be opened, or the list cannot be read.</para>
    /// <para>Expected outcome: The panel is open with the sentence and no rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="sentence">The sentence.</param>
    public void ShowProblem(string sentence)
    {
        Clear();
        _note.Text = sentence;
        Open();
    }

    /// <summary>Closes the panel on Escape.</summary>
    /// <remarks>
    /// <para>Purpose: Escape is Cancel, and nothing underneath sees it.</para>
    /// <para>When to use: Called by the engine for each input.</para>
    /// <para>Expected outcome: The panel closes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="event">The input.</param>
    public override void _Input(InputEvent @event)
    {
        if (Visible && @event is InputEventKey { Pressed: true, Echo: false, Keycode: global::Godot.Key.Escape })
        {
            Close();
            GetViewport().SetInputAsHandled();
        }
    }

    /// <summary>Removes the rows.</summary>
    private void Clear()
    {
        foreach (Node child in _rows.GetChildren())
        {
            _rows.RemoveChild(child);
            child.QueueFree();
        }
    }
}
