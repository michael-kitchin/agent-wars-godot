using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Godot.Play;
using AgentWars.Presentation.Commanders;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>Joins the new-game screen's rows to the commander popover, the keys and the model list.</summary>
/// <remarks>
/// <para>Purpose: Draws the commander button of each AI row, opens the popover under it, and turns what the popover raises into changes of the screen's model and of the keys.</para>
/// <para>When to use: By <see cref="LobbyScreen"/>, which owns one.</para>
/// <para>Expected outcome: A change in the popover reaches the model and the screen draws again. The keys stay in <see cref="CommanderKeys"/> and never reach the model.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class LobbyCommanders
{
    private readonly Func<LobbyModel?> _model;

    private readonly Action<LobbyModel> _use;

    private string _note = string.Empty;

    /// <summary>Makes the host for a screen.</summary>
    /// <remarks>
    /// <para>Purpose: Binds the popover's events.</para>
    /// <para>When to use: When the screen is made.</para>
    /// <para>Expected outcome: A closed popover, not yet in the tree.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">Gives the screen's model.</param>
    /// <param name="use">Shows a changed model.</param>
    public LobbyCommanders(Func<LobbyModel?> model, Action<LobbyModel> use)
    {
        _model = model;
        _use = use;
        Popover.Changed += choice =>
        {
            if (_model() is { } current && Popover.Row >= 0)
            {
                _use(current.WithCommander(Popover.Row, choice));
            }
        };
        Popover.KeyEntered = EnterKey;
        Popover.RefreshRequested += () => Models?.Refresh(Keys?.KeyOf(Popover.Row));
        Popover.CopyRequested += Copy;
    }

    /// <summary>The popover.</summary>
    /// <remarks>
    /// <para>Purpose: The screen puts it in its tree.</para>
    /// <para>When to use: When the screen is made.</para>
    /// <para>Expected outcome: The same popover each time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public CommanderPopover Popover { get; } = new();

    /// <summary>The commanders of the last game, set by the client.</summary>
    /// <remarks>
    /// <para>Purpose: The first AI row's Copy from Last Game button copies the first of them, and the model picked last is where new rows start.</para>
    /// <para>When to use: Read when the screen shows the maps, and set by the client at a start.</para>
    /// <para>Expected outcome: Empty until a match was started.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public LastGameCommanders LastGame { get; set; } = LastGameCommanders.Empty;

    /// <summary>The keys of the rows, set by the client.</summary>
    public CommanderKeys? Keys { get; set; }

    /// <summary>The model list, set by the client.</summary>
    public ModelList? Models
    {
        get;
        set
        {
            field = value;
            if (value is not null)
            {
                value.Updated += ShowModels;
            }
        }
    }

    /// <summary>Makes the commander button of an AI row.</summary>
    /// <remarks>
    /// <para>Purpose: A 28 px button that spans the row and shows "Select Model" or the model, the effort and the doctrine.</para>
    /// <para>When to use: When the rows are drawn.</para>
    /// <para>Expected outcome: A button that opens the popover under itself, or closes it when it is already open for this row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model.</param>
    /// <param name="index">The row's index from 0.</param>
    public Button ButtonFor(LobbyModel model, int index)
    {
        ArgumentNullException.ThrowIfNull(model);
        CommanderChoice choice = model.CommanderAt(index);
        string? label = choice.ModelId is { Length: > 0 } id ? Models?.Models.FirstOrDefault(candidate => string.Equals(candidate.Id, id, StringComparison.Ordinal)) is { } known ? ModelChoices.Label(known) : id : null;
        var button = new Button { Text = CommanderTexts.ButtonText(label, choice.Effort, choice.Doctrine), Name = "Commander" + (index + 1), FocusMode = Control.FocusModeEnum.None, ClipText = true, CustomMinimumSize = new Vector2(0f, 28f), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        button.AddThemeFontSizeOverride("font_size", 12);
        foreach (string state in new[] { "normal", "hover", "pressed", "focus" })
        {
            var box = new StyleBoxFlat { BgColor = new Color(0f, 0f, 0f, 0f), BorderColor = ChromeTheme.ToColor(state == "hover" ? ChromeColors.Accent : ChromeColors.Border), ContentMarginLeft = 8f, ContentMarginRight = 8f };
            box.SetBorderWidthAll(1);
            box.SetCornerRadiusAll(2);
            button.AddThemeStyleboxOverride(state, box);
        }

        button.Pressed += () => Toggle(button, index);
        return button;
    }

    /// <summary>Puts the keys and the popover in step with a model.</summary>
    /// <remarks>
    /// <para>Purpose: Rows were added, removed or rebuilt, or a field changed.</para>
    /// <para>When to use: Each time the screen shows a model.</para>
    /// <para>Expected outcome: The keys follow the rows, the open popover shows the row as it is now or closes when its row is gone, and the model list loads once when a row first has a key.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model.</param>
    public void Follow(LobbyModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        Keys?.Follow(model);
        if (Popover.Visible)
        {
            if (Popover.Row >= model.Rows.Length || model.Rows[Popover.Row].Kind != SeatKind.Ai)
            {
                Popover.Close();
            }
            else
            {
                Popover.Replace(ViewOf(model, Popover.Row));
            }
        }

        if (Models is { Started: false } list && Keys?.FirstKey is { } key)
        {
            list.Refresh(key);
        }
    }

    private void Toggle(Control anchor, int row)
    {
        if (Popover.Visible && Popover.Row == row)
        {
            Popover.Close();
            return;
        }

        if (_model() is not { } model)
        {
            return;
        }

        _note = model.CommanderAt(row).HasKey ? Keys?.WhereText ?? string.Empty : string.Empty;
        Popover.Open(anchor, row, ViewOf(model, row));
        ShowModels();
    }

    private CommanderPopoverView ViewOf(LobbyModel model, int row)
    {
        ImmutableArray<SeatKind> kinds = [.. model.Rows.Select(candidate => candidate.Kind)];
        string name = CommanderCopy.RowLabel(kinds, model.ObserveOnly, row);
        return new CommanderPopoverView(name + " commander", ShortSideName.Of(model.HomeNameOf(model.Rows[row])), model.CommanderAt(row), CommanderCopy.ButtonFor(kinds, model.ObserveOnly, row, model.LastGame.HasPreviousGame), _note);
    }

    private KeyReply EnterKey(string text)
    {
        int row = Popover.Row;
        if (Keys is null || row < 0)
        {
            return new KeyReply(false, string.Empty);
        }

        bool changed = Keys.Accept(row, text, out bool refused);
        bool has = Keys.KeyOf(row) is not null;
        _note = refused ? CommanderKeys.RefusedText : has ? Keys.WhereText : string.Empty;
        if (changed && has && Models is { Started: false } list)
        {
            list.Refresh(Keys.KeyOf(row));
        }

        return new KeyReply(has, _note);
    }

    private void Copy()
    {
        if (_model() is not { } model || Popover.Row < 0)
        {
            return;
        }

        int row = Popover.Row;
        Keys?.Copy(model, row);
        LobbyModel copied = model.CopyCommander(row);
        _note = copied.CommanderAt(row).HasKey ? Keys?.WhereText ?? string.Empty : string.Empty;
        _use(copied);
        Popover.Replace(ViewOf(copied, row), true);
    }

    private void ShowModels()
    {
        if (Popover.Visible && Models is { } list)
        {
            Popover.ShowModels(list.Models, list.Status, list.Loading);
        }

        if (_model() is { } model)
        {
            _use(model);
        }
    }
}
