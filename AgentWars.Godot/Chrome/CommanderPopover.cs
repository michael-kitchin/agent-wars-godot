using System.Collections.Immutable;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;
using AgentWars.Presentation.Commanders;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Tooltips;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The popover of one AI row's commander: nickname, key, model, reasoning, provider and doctrine.</summary>
/// <remarks>
/// <para>Purpose: Lets the player give a side a model, as the reference's commander popover does, in its order: Nickname, API key, Model with its refresh button, Reasoning and Provider on one line, Doctrine with its description, and a copy button.</para>
/// <para>When to use: When the commander button of a row is pressed on the new-game screen.</para>
/// <para>Expected outcome: Every change is raised as the whole <see cref="CommanderChoice"/>. The key field is secret, with its menu and drag turned off, and what is typed goes to <see cref="KeyEntered"/> when the field is left or Enter is pressed, after which the field holds only dots.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class CommanderPopover : PanelContainer
{
    private const float PopoverWidth = 380f;

    private const float LabelWidth = 70f;

    private const string Dots = "••••••••";

    private readonly VBoxContainer _body = new();

    private readonly Label _keyNote = Note(false);

    private readonly Label _modelStatus = Note(true);

    private readonly Label _doctrineText = Note(false);

    private LineEdit _nickname = null!;

    private LineEdit _key = null!;

    private OptionButton _model = null!;

    private OptionButton _effort = null!;

    private Button _refresh = null!;

    private OptionPick<ProviderSort> _provider = null!;

    private OptionPick<DoctrineChoice> _doctrine = null!;

    private Control _copySlot = null!;

    private CommanderPopoverView _view = new(string.Empty, string.Empty, CommanderChoice.None, null, string.Empty);

    private ImmutableArray<OpenRouterModel> _models = [];

    private ImmutableArray<ModelChoice> _modelChoices = [];

    private ImmutableArray<EffortChoice> _effortChoices = [];

    private Rect2 _anchorRect;

    private bool _hasKey;

    private Label _title = null!;

    /// <summary>Raised with the whole choice after any change.</summary>
    public event Action<CommanderChoice>? Changed;

    /// <summary>Raised when the refresh button is pressed, after the key field was kept.</summary>
    public event Action? RefreshRequested;

    /// <summary>Raised when the copy button is pressed.</summary>
    public event Action? CopyRequested;

    /// <summary>Raised when the popover closes.</summary>
    public event Action? Closed;

    /// <summary>Takes the text of the key field and answers what became of it.</summary>
    /// <remarks>
    /// <para>Purpose: The key becomes an <see cref="ApiKey"/> in the client, never here.</para>
    /// <para>When to use: Set once by the owner.</para>
    /// <para>Expected outcome: Called when the field is left or Enter is pressed and its text changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Func<string, KeyReply>? KeyEntered { get; set; }

    /// <summary>The row that the popover is open for, or -1.</summary>
    public int Row { get; private set; } = -1;

    /// <summary>Opens the popover under an anchor, or above it when there is no room.</summary>
    /// <remarks>
    /// <para>Purpose: Shows a row's commander.</para>
    /// <para>When to use: When a commander button is pressed.</para>
    /// <para>Expected outcome: Visible at 380 px wide.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="anchor">The button that opened it.</param>
    /// <param name="row">The row's index from 0.</param>
    /// <param name="view">What to show.</param>
    public void Open(Control anchor, int row, CommanderPopoverView view)
    {
        _anchorRect = anchor.GetGlobalRect();
        Row = row;
        Replace(view, true);
        Visible = true;
        Callable.From(Settle).CallDeferred();
    }

    /// <summary>Closes the popover.</summary>
    /// <remarks>
    /// <para>Purpose: The close button, Escape, a click outside and the same button again.</para>
    /// <para>When to use: By the owner, and by the popover itself.</para>
    /// <para>Expected outcome: Hidden, with a key being typed kept first. <see cref="Closed"/> is raised once.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Close()
    {
        if (!Visible)
        {
            return;
        }

        CommitKey();
        Visible = false;
        Row = -1;
        Closed?.Invoke();
    }

    /// <summary>Replaces what the open popover shows.</summary>
    /// <remarks>
    /// <para>Purpose: A copy changes every field, and the model changes after a refresh.</para>
    /// <para>When to use: After the owner changed the row.</para>
    /// <para>Expected outcome: The fields show the view. A field being typed in keeps its text unless <paramref name="all"/> is true.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">What to show.</param>
    /// <param name="all">Whether to replace the text fields too.</param>
    public void Replace(CommanderPopoverView view, bool all = false)
    {
        ArgumentNullException.ThrowIfNull(view);
        _view = view;
        _title.Text = view.Title;
        string shown = CommanderTexts.NicknameField(view.Choice.Nickname, view.DefaultNickname);
        if (all || !_nickname.HasFocus())
        {
            _nickname.Text = shown;
        }

        if (all || !_key.HasFocus())
        {
            _hasKey = view.Choice.HasKey;
            ShowKey();
        }

        _keyNote.Text = view.KeyNote;
        _keyNote.Visible = view.KeyNote.Length > 0;
        FillModels();
        _provider.Set(view.Choice.Sort);
        _doctrine.Set(view.Choice.Doctrine);
        _doctrineText.Text = CommanderTexts.DoctrineDescription(view.Choice.Doctrine);
        FillCopy(view.Copy);
        if (Visible)
        {
            Callable.From(Settle).CallDeferred();
        }
    }

    /// <summary>Shows the model list and the line about loading it.</summary>
    /// <remarks>
    /// <para>Purpose: Every popover shares one list that loads on a worker.</para>
    /// <para>When to use: When the list or its status changed.</para>
    /// <para>Expected outcome: The model list and reasoning list are rebuilt for the chosen model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="models">The models of the last good load.</param>
    /// <param name="status">The line to show, or an empty text.</param>
    /// <param name="loading">Whether a load is running.</param>
    public void ShowModels(ImmutableArray<OpenRouterModel> models, string status, bool loading)
    {
        _models = models;
        _modelStatus.Text = status;
        _modelStatus.Visible = status.Length > 0;
        _refresh.Disabled = loading;
        FillModels();
    }

    public override void _Ready()
    {
        Name = "CommanderPopover";
        Visible = false;
        CustomMinimumSize = new Vector2(PopoverWidth, 0f);
        ZIndex = 21;
        var frame = new StyleBoxFlat
        {
            BgColor = ChromeTheme.ToColor(ChromeColors.Panel),
            BorderColor = ChromeTheme.ToColor(ChromeColors.Border),
            ContentMarginLeft = 10f,
            ContentMarginRight = 10f,
            ContentMarginTop = 10f,
            ContentMarginBottom = 10f,
            CornerRadiusBottomLeft = 6,
            CornerRadiusBottomRight = 6,
            CornerRadiusTopLeft = 6,
            CornerRadiusTopRight = 6,
            ShadowSize = 12,
            ShadowColor = new Color(0f, 0f, 0f, 0.35f),
        };
        frame.SetBorderWidthAll(1);
        AddThemeStyleboxOverride("panel", frame);
        _body.AddThemeConstantOverride("separation", 8);
        AddChild(_body);
        _body.AddChild(Header());
        _body.AddChild(Fields());
        _body.AddChild(Choices());
        _body.AddChild(DoctrineRow());
        _copySlot = new Control();
        _body.AddChild(_copySlot);
        Replace(_view, true);
    }

    public override void _Input(InputEvent @event)
    {
        if (!Visible || !IsVisibleInTree())
        {
            return;
        }

        if (@event is InputEventKey { Pressed: true, Echo: false, Keycode: global::Godot.Key.Escape })
        {
            Close();
            GetViewport().SetInputAsHandled();
        }
        else if (@event is InputEventMouseButton { Pressed: true } press && !GetGlobalRect().HasPoint(press.GlobalPosition) && !_anchorRect.HasPoint(press.GlobalPosition))
        {
            Close();
        }
    }

    /// <summary>Shrinks the popover to its content and places it.</summary>
    /// <remarks>
    /// <para>Purpose: Wrapped labels report a tall minimum before their first layout, so the size is reset again a frame later.</para>
    /// <para>When to use: After the popover opens or its content changed height.</para>
    /// <para>Expected outcome: The popover is as tall as its content, under or above the anchor.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private async void Settle()
    {
        ResetSize();
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        ResetSize();
        Place();
    }

    private static Label Note(bool error)
    {
        var label = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, Visible = false, CustomMinimumSize = new Vector2(120f, 0f) };
        label.AddThemeFontSizeOverride("font_size", 12);
        label.AddThemeColorOverride("font_color", ChromeTheme.ToColor(error ? ChromeColors.ErrorText : ChromeColors.MutedText));
        return label;
    }

    private static VBoxContainer WithNote(Control field, Label note)
    {
        var cell = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        cell.AddThemeConstantOverride("separation", 4);
        cell.AddChild(field);
        cell.AddChild(note);
        return cell;
    }

    private static Label FieldLabel(string text) => new() { Text = text, CustomMinimumSize = new Vector2(LabelWidth, 30f), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, SizeFlagsVertical = SizeFlags.ShrinkBegin };

    private static LineEdit Field(string name)
    {
        var edit = new LineEdit { Name = name, CustomMinimumSize = new Vector2(0f, 30f), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var box = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(ChromeColors.Field), BorderColor = ChromeTheme.ToColor(ChromeColors.FieldBorder), ContentMarginLeft = 8f, ContentMarginRight = 8f };
        box.SetBorderWidthAll(1);
        edit.AddThemeStyleboxOverride("normal", box);
        edit.AddThemeStyleboxOverride("focus", box);
        edit.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.FieldText));
        edit.AddThemeColorOverride("caret_color", ChromeTheme.ToColor(ChromeColors.FieldText));
        return edit;
    }

    private HBoxContainer Header()
    {
        var bar = new HBoxContainer();
        _title = new Label { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _title.AddThemeFontSizeOverride("font_size", 13);
        _title.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        bar.AddChild(_title);
        var cross = new Button { Icon = ChromeIcons.Cross, Flat = true, FocusMode = FocusModeEnum.None, Name = "CommanderClose" };
        cross.SetTip("Close the commander settings.");
        cross.Pressed += Close;
        bar.AddChild(cross);
        return bar;
    }

    private GridContainer Fields()
    {
        var grid = new GridContainer { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation", 8);
        grid.AddThemeConstantOverride("v_separation", 8);
        _nickname = Field("Nickname");
        _nickname.MaxLength = CommanderTexts.NicknameMaxLength;
        _nickname.SetTip(CommanderTexts.NicknameTip);
        _nickname.TextSubmitted += _ => CommitNickname();
        _nickname.FocusExited += CommitNickname;
        grid.AddChild(FieldLabel(CommanderTexts.NicknameLabel));
        grid.AddChild(_nickname);
        _key = Field("ApiKey");
        _key.Secret = true;
        _key.SecretCharacter = "•";
        _key.ContextMenuEnabled = false;
        _key.DragAndDropSelectionEnabled = false;
        _key.ShortcutKeysEnabled = true;
        _key.SetTip(CommanderTexts.ApiKeyTip);
        _key.TextSubmitted += _ => CommitKey();
        _key.FocusExited += CommitKey;
        _key.FocusEntered += () => _key.CallDeferred(TextEdit.MethodName.SelectAll);
        grid.AddChild(FieldLabel(CommanderTexts.ApiKeyLabel));
        grid.AddChild(WithNote(_key, _keyNote));
        _model = new OptionButton { Name = "Model", SizeFlagsHorizontal = SizeFlags.ExpandFill, FocusMode = FocusModeEnum.None, ClipText = true, FitToLongestItem = false, CustomMinimumSize = new Vector2(0f, 30f) };
        _model.ItemSelected += index => ChooseModel((int)index);
        _refresh = new Button { Text = "↻", Name = "RefreshModels", CustomMinimumSize = new Vector2(30f, 30f), FocusMode = FocusModeEnum.None };
        _refresh.SetTip(CommanderTexts.RefreshModelsTip);
        _refresh.Pressed += () =>
        {
            CommitKey();
            RefreshRequested?.Invoke();
        };
        var modelLine = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        modelLine.AddThemeConstantOverride("separation", 6);
        modelLine.AddChild(_model);
        modelLine.AddChild(_refresh);
        grid.AddChild(FieldLabel(CommanderTexts.ModelLabel));
        grid.AddChild(WithNote(modelLine, _modelStatus));
        return grid;
    }

    private HBoxContainer Choices()
    {
        var line = new HBoxContainer();
        line.AddThemeConstantOverride("separation", 8);
        _effort = new OptionButton { Name = "Reasoning", SizeFlagsHorizontal = SizeFlags.ExpandFill, FocusMode = FocusModeEnum.None, ClipText = true, FitToLongestItem = false, CustomMinimumSize = new Vector2(0f, 30f) };
        _effort.ItemSelected += index => ChooseEffort((int)index);
        line.AddChild(Pair(CommanderTexts.ReasoningLabel, _effort));
        _provider = new OptionPick<ProviderSort>(CommanderTexts.ProviderSorts, ProviderSort.Throughput, CommanderTexts.ProviderName, sort => Emit(_view.Choice with { Sort = sort }));
        _provider.Button.Name = "Provider";
        _provider.Button.CustomMinimumSize = new Vector2(0f, 30f);
        line.AddChild(Pair(CommanderTexts.ProviderLabel, _provider.Button));
        return line;
    }

    private HBoxContainer DoctrineRow()
    {
        var line = new HBoxContainer();
        line.AddThemeConstantOverride("separation", 8);
        _doctrine = new OptionPick<DoctrineChoice>(CommanderTexts.Doctrines, DoctrineChoice.Balanced, CommanderTexts.DoctrineName, choice => Emit(_view.Choice with { Doctrine = choice }));
        _doctrine.Button.Name = "Doctrine";
        _doctrine.Button.CustomMinimumSize = new Vector2(0f, 30f);
        line.AddChild(Pair(CommanderTexts.DoctrineLabel, _doctrine.Button));
        _doctrineText.Visible = true;
        _doctrineText.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _doctrineText.SizeFlagsStretchRatio = 1f;
        _doctrineText.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        line.AddChild(_doctrineText);
        return line;
    }

    private static HBoxContainer Pair(string label, Control field)
    {
        var pair = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkBegin };
        pair.AddThemeConstantOverride("separation", 8);
        pair.AddChild(FieldLabel(label));
        pair.AddChild(field);
        return pair;
    }

    private void FillCopy(CopyButton? copy)
    {
        foreach (Node child in _copySlot.GetChildren())
        {
            _copySlot.RemoveChild(child);
            child.QueueFree();
        }

        _copySlot.Visible = copy is not null;
        _copySlot.CustomMinimumSize = new Vector2(0f, copy is null ? 0f : 30f);
        if (copy is null)
        {
            return;
        }

        var button = new Button { Text = copy.Label, Disabled = copy.Disabled, Name = "CopyCommander", FocusMode = FocusModeEnum.None };
        button.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        button.Pressed += () => CopyRequested?.Invoke();
        _copySlot.AddChild(button);
    }

    private void FillModels()
    {
        _modelChoices = ModelChoices.List(_models, _view.Choice.ModelId);
        _model.Clear();
        int selected = 0;
        for (int index = 0; index < _modelChoices.Length; index++)
        {
            _model.AddItem(_modelChoices[index].Label, index);
            if (string.Equals(_modelChoices[index].Id, _view.Choice.ModelId ?? string.Empty, StringComparison.Ordinal))
            {
                selected = index;
            }
        }

        _model.Selected = selected;
        FillEfforts();
    }

    private void FillEfforts()
    {
        OpenRouterModel? model = _view.Choice.ModelId is { Length: > 0 } id ? _models.FirstOrDefault(candidate => string.Equals(candidate.Id, id, StringComparison.Ordinal)) : null;
        EffortChoices choices = ModelChoices.Efforts(model, _view.Choice.Effort);
        _effortChoices = choices.Items;
        _effort.Clear();
        int selected = 0;
        for (int index = 0; index < _effortChoices.Length; index++)
        {
            _effort.AddItem(_effortChoices[index].Label, index);
            if (string.Equals(_effortChoices[index].Value, choices.Selected, StringComparison.Ordinal))
            {
                selected = index;
            }
        }

        _effort.Selected = selected;
        _effort.Disabled = !choices.Enabled;
    }

    private void ChooseModel(int index)
    {
        string id = _modelChoices[index].Id;
        Emit(_view.Choice with { ModelId = id.Length > 0 ? id : null, Effort = null });
    }

    private void ChooseEffort(int index)
    {
        OpenRouterModel? model = _view.Choice.ModelId is { Length: > 0 } id ? _models.FirstOrDefault(candidate => string.Equals(candidate.Id, id, StringComparison.Ordinal)) : null;
        string picked = _effortChoices[index].Value;
        bool isDefault = string.Equals(picked, ModelChoices.Efforts(model, null).Selected, StringComparison.Ordinal);
        Emit(_view.Choice with { Effort = picked.Length == 0 || isDefault ? null : picked });
    }

    private void CommitNickname()
    {
        string cleaned = CommanderTexts.NicknameField(_nickname.Text, _view.DefaultNickname);
        _nickname.Text = cleaned;
        string stored = string.Equals(cleaned, _view.DefaultNickname, StringComparison.Ordinal) ? string.Empty : cleaned;
        if (!string.Equals(stored, _view.Choice.Nickname, StringComparison.Ordinal))
        {
            Emit(_view.Choice with { Nickname = stored });
        }
    }

    private void CommitKey()
    {
        if (KeyEntered is null || (_hasKey && _key.Text == Dots))
        {
            return;
        }

        if (!_hasKey && _key.Text.Length == 0)
        {
            return;
        }

        KeyReply reply = KeyEntered(_key.Text);
        _hasKey = reply.HasKey;
        ShowKey();
        _keyNote.Text = reply.Note;
        _keyNote.Visible = reply.Note.Length > 0;
        if (reply.HasKey != _view.Choice.HasKey)
        {
            Emit(_view.Choice with { HasKey = reply.HasKey });
        }
    }

    private void ShowKey()
    {
        // Clearing first drops the field's undo history, so the typed text cannot come back with Ctrl+Z.
        _key.Clear();
        _key.Text = _hasKey ? Dots : string.Empty;
    }

    private void Emit(CommanderChoice choice)
    {
        _view = _view with { Choice = choice };
        Changed?.Invoke(choice);
    }

    private void Place()
    {
        Vector2 room = GetViewportRect().Size;
        float left = Mathf.Clamp(_anchorRect.Position.X + (_anchorRect.Size.X - PopoverWidth) / 2f, 12f, Mathf.Max(12f, room.X - PopoverWidth - 12f));
        float below = _anchorRect.End.Y + 6f;
        float top = below + Size.Y <= room.Y - 12f ? below : Mathf.Max(12f, _anchorRect.Position.Y - 6f - Size.Y);
        GlobalPosition = new Vector2(left, top);
    }
}
