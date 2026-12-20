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
    /// <summary>The popover's fixed width in pixels, as in the reference.</summary>
    private const float PopoverWidth = 380f;

    /// <summary>The width of the right-aligned field labels, so the fields line up.</summary>
    private const float LabelWidth = 70f;

    /// <summary>What the key field shows once a key is kept, in place of the key.</summary>
    private const string Dots = "••••••••";

    /// <summary>The column that holds the header, fields, choices, doctrine and copy slot.</summary>
    private readonly VBoxContainer _body = new();

    /// <summary>The muted note under the key field, such as where the key is kept.</summary>
    private readonly Label _keyNote = Note(false);

    /// <summary>The error-colored line under the model list about loading the models.</summary>
    private readonly Label _modelStatus = Note(true);

    /// <summary>The description of the chosen doctrine beside its list.</summary>
    private readonly Label _doctrineText = Note(false);

    /// <summary>The nickname field, kept when it is left or Enter is pressed.</summary>
    private LineEdit _nickname = null!;

    /// <summary>The secret key field, which never shows a kept key.</summary>
    private LineEdit _key = null!;

    /// <summary>The list of models, with the empty "select a model" entry first.</summary>
    private OptionButton _model = null!;

    /// <summary>The list of reasoning efforts that the chosen model allows.</summary>
    private OptionButton _effort = null!;

    /// <summary>The button that loads the model list again.</summary>
    private Button _refresh = null!;

    /// <summary>The list of provider sorts.</summary>
    private OptionPick<ProviderSort> _provider = null!;

    /// <summary>The list of doctrines.</summary>
    private OptionPick<DoctrineChoice> _doctrine = null!;

    /// <summary>The slot that holds the copy button, empty when the row offers no copy.</summary>
    private Control _copySlot = null!;

    /// <summary>What the popover shows, with the choice updated by each change.</summary>
    private CommanderPopoverView _view = new(string.Empty, string.Empty, CommanderChoice.None, null, string.Empty);

    /// <summary>The models of the last good load.</summary>
    private ImmutableArray<OpenRouterModel> _models = [];

    /// <summary>The entries of the model list, in its order.</summary>
    private ImmutableArray<ModelChoice> _modelChoices = [];

    /// <summary>The entries of the reasoning list, in its order.</summary>
    private ImmutableArray<EffortChoice> _effortChoices = [];

    /// <summary>Where the button that opened the popover is, so a click on it does not count as outside.</summary>
    private Rect2 _anchorRect;

    /// <summary>Whether the row has a kept key, which makes the key field show dots.</summary>
    private bool _hasKey;

    /// <summary>The header's title, which names the row's side.</summary>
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

    /// <summary>Makes a wrapped note label, hidden until it has text.</summary>
    /// <remarks>
    /// <para>Purpose: The key note, the model status and the doctrine description share one look.</para>
    /// <para>When to use: When the note fields are made.</para>
    /// <para>Expected outcome: A hidden 12 px label in the muted or error color.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static Label Note(bool error)
    {
        var label = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, Visible = false, CustomMinimumSize = new Vector2(120f, 0f) };
        label.AddThemeFontSizeOverride("font_size", 12);
        label.AddThemeColorOverride("font_color", ChromeTheme.ToColor(error ? ChromeColors.ErrorText : ChromeColors.MutedText));
        return label;
    }

    /// <summary>Stacks a field over its note.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the note under its own field in the grid's second column.</para>
    /// <para>When to use: For the key field and the model line.</para>
    /// <para>Expected outcome: A filling column with the field and the note.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static VBoxContainer WithNote(Control field, Label note)
    {
        var cell = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        cell.AddThemeConstantOverride("separation", 4);
        cell.AddChild(field);
        cell.AddChild(note);
        return cell;
    }

    /// <summary>Makes a right-aligned field label of the shared width.</summary>
    /// <remarks>
    /// <para>Purpose: Lines the fields up behind their labels as the reference does.</para>
    /// <para>When to use: For every labeled field.</para>
    /// <para>Expected outcome: A 30 px tall label aligned to the right.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static Label FieldLabel(string text) => new() { Text = text, CustomMinimumSize = new Vector2(LabelWidth, 30f), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, SizeFlagsVertical = SizeFlags.ShrinkBegin };

    /// <summary>Makes a text field in the console's field style.</summary>
    /// <remarks>
    /// <para>Purpose: The nickname and key fields share one look.</para>
    /// <para>When to use: When the fields are built.</para>
    /// <para>Expected outcome: A named, filling text field with its frame and colors.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>Builds the title line with its close button.</summary>
    /// <remarks>
    /// <para>Purpose: Names the side and gives a way to close the popover.</para>
    /// <para>When to use: Once, when the popover is made.</para>
    /// <para>Expected outcome: A line with the title and a cross that closes the popover.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>Builds the nickname, key and model fields.</summary>
    /// <remarks>
    /// <para>Purpose: Wires each field to keep its value when it is left, and the refresh button to keep the key before it asks for a load.</para>
    /// <para>When to use: Once, when the popover is made.</para>
    /// <para>Expected outcome: A two-column grid of labels and fields.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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
        _key.FocusEntered += () => _key.CallDeferred(LineEdit.MethodName.SelectAll);
        grid.AddChild(FieldLabel(CommanderTexts.ApiKeyLabel));
        grid.AddChild(WithNote(_key, _keyNote));
        _model = new OptionButton { Name = "Model", SizeFlagsHorizontal = SizeFlags.ExpandFill, FocusMode = FocusModeEnum.None, ClipText = true, FitToLongestItem = false, CustomMinimumSize = new Vector2(0f, 30f) };
        _model.ItemSelected += index => ChooseModel((int)index);
        // The list takes no focus, so a click on it does not leave the key field. A key that was just typed must count here, because the list of models needs it.
        _model.ButtonDown += CommitKey;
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

    /// <summary>Builds the reasoning and provider lists on one line.</summary>
    /// <remarks>
    /// <para>Purpose: Follows the reference's layout, with each pick raising the whole choice.</para>
    /// <para>When to use: Once, when the popover is made.</para>
    /// <para>Expected outcome: A line with the two labeled lists.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>Builds the doctrine list with its description.</summary>
    /// <remarks>
    /// <para>Purpose: Shows what the chosen doctrine means beside the list.</para>
    /// <para>When to use: Once, when the popover is made.</para>
    /// <para>Expected outcome: A line with the labeled list and the wrapped description.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>Puts a label before a field.</summary>
    /// <remarks>
    /// <para>Purpose: Shares the layout of the labeled lists.</para>
    /// <para>When to use: For the reasoning, provider and doctrine lists.</para>
    /// <para>Expected outcome: A filling line with the label and the field.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static HBoxContainer Pair(string label, Control field)
    {
        var pair = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkBegin };
        pair.AddThemeConstantOverride("separation", 8);
        pair.AddChild(FieldLabel(label));
        pair.AddChild(field);
        return pair;
    }

    /// <summary>Replaces the copy button with the one the view describes.</summary>
    /// <remarks>
    /// <para>Purpose: Only some rows offer a copy, with their own label and state.</para>
    /// <para>When to use: Each time the view is replaced.</para>
    /// <para>Expected outcome: The slot holds the button, or is hidden and flat when there is none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>Rebuilds the model list and selects the chosen model.</summary>
    /// <remarks>
    /// <para>Purpose: The list depends on the last load and the row's choice.</para>
    /// <para>When to use: When the view or the loaded models change.</para>
    /// <para>Expected outcome: The model list selects the choice, and the reasoning list is rebuilt for it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>Rebuilds the reasoning list for the chosen model.</summary>
    /// <remarks>
    /// <para>Purpose: Only the efforts that the model allows can be picked.</para>
    /// <para>When to use: After the model list is rebuilt.</para>
    /// <para>Expected outcome: The list selects the chosen effort, or the model's default, and is disabled when the model has no choice.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>Raises the choice with the picked model.</summary>
    /// <remarks>
    /// <para>Purpose: A new model drops the old effort.</para>
    /// <para>When to use: When an entry of the model list is picked.</para>
    /// <para>Expected outcome: The choice is raised with the model's ID, or none for the empty entry, and no effort.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void ChooseModel(int index)
    {
        string id = _modelChoices[index].Id;
        Emit(_view.Choice with { ModelId = id.Length > 0 ? id : null, Effort = null });
    }

    /// <summary>Raises the choice with the picked effort.</summary>
    /// <remarks>
    /// <para>Purpose: Stores no effort when the model's default is picked, so the default follows the model.</para>
    /// <para>When to use: When an entry of the reasoning list is picked.</para>
    /// <para>Expected outcome: The choice is raised with the effort, or with none for the default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void ChooseEffort(int index)
    {
        OpenRouterModel? model = _view.Choice.ModelId is { Length: > 0 } id ? _models.FirstOrDefault(candidate => string.Equals(candidate.Id, id, StringComparison.Ordinal)) : null;
        string picked = _effortChoices[index].Value;
        bool isDefault = string.Equals(picked, ModelChoices.Efforts(model, null).Selected, StringComparison.Ordinal);
        Emit(_view.Choice with { Effort = picked.Length == 0 || isDefault ? null : picked });
    }

    /// <summary>Cleans the nickname field and raises it when it changed.</summary>
    /// <remarks>
    /// <para>Purpose: A nickname equal to the default is stored as empty.</para>
    /// <para>When to use: When the field is left or Enter is pressed.</para>
    /// <para>Expected outcome: The field shows the cleaned name, and the choice is raised only when the stored name changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>Hands the typed key to the owner and shows what became of it.</summary>
    /// <remarks>
    /// <para>Purpose: The key leaves the field at once, so the popover never keeps it.</para>
    /// <para>When to use: When the key field is left or Enter is pressed, and before a refresh or close.</para>
    /// <para>Expected outcome: Nothing when the field holds only the dots or nothing new, otherwise the field shows dots or nothing, the note shows the reply, and the choice is raised when whether a key is kept changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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

    /// <summary>Shows dots or an empty key field.</summary>
    /// <remarks>
    /// <para>Purpose: Clears the field first so its undo history cannot bring a typed key back.</para>
    /// <para>When to use: After a key is kept or the view is replaced.</para>
    /// <para>Expected outcome: The field holds the dots when a key is kept, or nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void ShowKey()
    {
        // Clearing first drops the field's undo history, so the typed text cannot come back with Ctrl+Z.
        _key.Clear();
        _key.Text = _hasKey ? Dots : string.Empty;
    }

    /// <summary>Stores a new choice and raises it.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps what the popover shows in step with what it raised.</para>
    /// <para>When to use: After every change of a field or list.</para>
    /// <para>Expected outcome: The view holds the choice and Changed is raised with it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Emit(CommanderChoice choice)
    {
        _view = _view with { Choice = choice };
        Changed?.Invoke(choice);
    }

    /// <summary>Places the popover centered under the anchor, or above it when there is no room.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the popover inside the window with a 12 px margin.</para>
    /// <para>When to use: After the popover's size settled.</para>
    /// <para>Expected outcome: The popover's global position is set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Place()
    {
        Vector2 room = GetViewportRect().Size;
        float left = Mathf.Clamp(_anchorRect.Position.X + (_anchorRect.Size.X - PopoverWidth) / 2f, 12f, Mathf.Max(12f, room.X - PopoverWidth - 12f));
        float below = _anchorRect.End.Y + 6f;
        float top = below + Size.Y <= room.Y - 12f ? below : Mathf.Max(12f, _anchorRect.Position.Y - 6f - Size.Y);
        GlobalPosition = new Vector2(left, top);
    }
}
