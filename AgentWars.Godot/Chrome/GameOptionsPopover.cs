using AgentWars.Core.Battles;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Tooltips;
using Godot;
using static AgentWars.Godot.Chrome.LobbyParts;

namespace AgentWars.Godot.Chrome;

/// <summary>The Game Options popover of the new-game screen.</summary>
/// <remarks>
/// <para>Purpose: Nickname, victory rule and turn limit, the four bonuses, fog of war, and the choices that this version cannot offer yet, shown disabled with the reason. It opens below the Game Options button.</para>
/// <para>When to use: One per new-game screen, bound to the screen's options.</para>
/// <para>Expected outcome: Each choice calls back with the changed options. A press outside it, Escape or the close button closes it, and the nickname is kept when it closes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class GameOptionsPopover : PanelContainer
{
    /// <summary>The popover's width, as in the reference.</summary>
    private const float PopoverWidth = 400f;

    /// <summary>Holds the header and the sections.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the header and the sections.</para>
    /// <para>When to use: Inside this popover only.</para>
    /// <para>Expected outcome: As the summary says.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly VBoxContainer _body = new();

    /// <summary>The options the controls show.</summary>
    private LobbyOptions _options = LobbyOptions.Default;

    /// <summary>Applies a changed set of options.</summary>
    private Action<LobbyOptions> _change = _ => { };

    /// <summary>Where the button that opened the popover was, so a press on it is its own.</summary>
    private Rect2 _anchorRect;

    /// <summary>The nickname field.</summary>
    private LineEdit _nickname = null!;

    /// <summary>The victory rule list.</summary>
    private OptionButton _rule = null!;

    /// <summary>The turn limit list.</summary>
    private OptionButton _limit = null!;

    /// <summary>The fog of war box.</summary>
    private CheckBox _fog = null!;
    /// <summary>The Sight cues box, which is locked while fog of war is off.</summary>
    private CheckBox _cues = null!;

    /// <summary>The AI-only battles picker.</summary>
    private OptionPick<AiOnlyBattles>? _modePick;

    /// <summary>The beat limit list.</summary>
    private OptionButton _beatLimit = null!;

    /// <summary>The victory rule's picker.</summary>
    private OptionPick<VictoryRule>? _rulePick;

    /// <summary>The four bonus pickers by name.</summary>
    private readonly Dictionary<string, OptionPick<BonusLevel>> _levels = [];

    /// <summary>The five agreement lists.</summary>
    private readonly Dictionary<AgreementKind, OptionPick<AgreementAllowance>> _allowances = [];

    /// <summary>The AI-to-AI messages check.</summary>
    private CheckBox _aiMessages = null!;

    private readonly List<Control> _soloOnly = [];

    private Control _nicknameRow = null!;

    /// <summary>Raised when the nickname is kept, on submit, on losing focus and on closing.</summary>
    /// <remarks>
    /// <para>Purpose: The client saves it in the settings file.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: The text as typed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<string>? NicknameKept;

    /// <summary>The nickname last kept, so the same one is not kept twice in a row.</summary>
    private string? _kept;

    /// <summary>Tells the popover how to apply a change.</summary>
    /// <remarks>
    /// <para>Purpose: The popover holds no state of its own beyond what it draws.</para>
    /// <para>When to use: Once, when the screen is built.</para>
    /// <para>Expected outcome: Later choices call <paramref name="change"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="change">Applies new options.</param>
    public void Bind(Action<LobbyOptions> change) => _change = change;

    /// <summary>Leaves out what only a match on this computer uses.</summary>
    /// <remarks>
    /// <para>Purpose: The multiplayer lobby edits the same options, but a player sits at a seat, so the nickname (the lobby has its own name field), the AI-only battles with their beat limit, and the automatic start of AI commanders do not apply there.</para>
    /// <para>When to use: Once, by a screen that is not the new-game screen, after the pop-over is in the tree.</para>
    /// <para>Expected outcome: Those rows are hidden and everything else works as on the new-game screen.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void ForLobby()
    {
        _nicknameRow.Visible = false;
        foreach (Control control in _soloOnly)
        {
            control.Visible = false;
        }
    }

    /// <summary>Opens the popover below a button, or closes it when it is open.</summary>
    /// <remarks>
    /// <para>Purpose: The Game Options button toggles it.</para>
    /// <para>When to use: When the button is pressed.</para>
    /// <para>Expected outcome: Shown just below the button, or above it when there is no room.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="anchor">The button.</param>
    public void Toggle(Control anchor)
    {
        if (Visible)
        {
            Close();
            return;
        }

        _anchorRect = anchor.GetGlobalRect();
        Visible = true;
        ResetSize();
        Vector2 room = GetViewportRect().Size;
        float left = Mathf.Clamp(_anchorRect.Position.X + (_anchorRect.Size.X - PopoverWidth) / 2f, 12f, Mathf.Max(12f, room.X - PopoverWidth - 12f));
        float below = _anchorRect.End.Y + 6f;
        float top = below + Size.Y <= room.Y - 12f ? below : Mathf.Max(12f, _anchorRect.Position.Y - 6f - Size.Y);
        GlobalPosition = new Vector2(left, top);
    }

    /// <summary>Closes the popover.</summary>
    /// <remarks>
    /// <para>Purpose: A press outside, Escape and the close button end it.</para>
    /// <para>When to use: When one of them happens, or the screen goes away.</para>
    /// <para>Expected outcome: Hidden, and the nickname kept.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Close()
    {
        if (!Visible)
        {
            return;
        }

        Visible = false;
        if (!string.Equals(_kept, _nickname.Text, StringComparison.Ordinal))
        {
            _kept = _nickname.Text;
            NicknameKept?.Invoke(_kept);
        }
    }

    /// <summary>Shows the current options without raising any choice.</summary>
    /// <remarks>
    /// <para>Purpose: The screen's options may change under the popover, for example when the screen opens again.</para>
    /// <para>When to use: Whenever the screen's model changes.</para>
    /// <para>Expected outcome: Every control shows the options, and the turn limit is Unlimited and disabled under Deathmatch.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="options">The options.</param>
    public void Sync(LobbyOptions options)
    {
        _options = options;
        if (_nickname.Text != options.Nickname && !_nickname.HasFocus())
        {
            _nickname.Text = options.Nickname;
        }

        _rulePick!.Set(options.Rule);
        _fog.SetPressedNoSignal(options.FogOfWar);
        ShowCues(options);
        _levels["Origin"].Set(options.Origin);
        _levels["Tech"].Set(options.Tech);
        _levels["Terrain"].Set(options.Terrain);
        _levels["Weather"].Set(options.Weather);
        _aiMessages.SetPressedNoSignal(options.AiMessages);
        foreach ((AgreementKind kind, OptionPick<AgreementAllowance> pick) in _allowances)
        {
            pick.Set(options.Agreements.For(kind));
            pick.Button.Disabled = !options.AiMessages;
        }

        _limit.Clear();
        bool limited = options.Rule == VictoryRule.MostCityHexesAtTurnLimit;
        if (limited)
        {
            foreach (int turns in LobbyOptionTexts.TurnLimits)
            {
                _limit.AddItem(LobbyOptionTexts.TurnLimitLabel(turns), turns);
            }

            _limit.Selected = Math.Max(LobbyOptionTexts.TurnLimits.IndexOf(options.TurnLimit), 0);
        }
        else
        {
            _limit.AddItem(LobbyOptionTexts.Unlimited);
            _limit.Selected = 0;
        }

        _limit.Disabled = !limited;
        _modePick!.Set(options.AiOnlyBattles);
        SyncBeatLimit(options);
    }

    /// <summary>Fills the beat limit list for the mode.</summary>
    /// <remarks>
    /// <para>Purpose: With no AI-only battles the list shows Unlimited and is off, and the limit chosen before is kept in the options for when a mode is chosen again.</para>
    /// <para>When to use: When the options change.</para>
    /// <para>Expected outcome: The list shows the limits with the chosen one, or Unlimited alone and disabled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="options">The options.</param>
    private void SyncBeatLimit(LobbyOptions options)
    {
        bool on = options.AiOnlyBattles != AiOnlyBattles.None;
        _beatLimit.Clear();
        if (on)
        {
            foreach (int? beats in LobbyOptionTexts.BeatLimits)
            {
                _beatLimit.AddItem(LobbyOptionTexts.BeatLimitLabel(beats));
            }

            _beatLimit.Selected = Math.Max(LobbyOptionTexts.BeatLimits.IndexOf(options.BeatLimit), 0);
        }
        else
        {
            _beatLimit.AddItem(LobbyOptionTexts.Unlimited);
            _beatLimit.Selected = 0;
        }

        _beatLimit.Disabled = !on;
    }

    /// <summary>Builds the popover.</summary>
    /// <remarks>
    /// <para>Purpose: Lays out the header and the four sections.</para>
    /// <para>When to use: When the node enters the tree.</para>
    /// <para>Expected outcome: Hidden until opened.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        Name = "GameOptions";
        Visible = false;
        CustomMinimumSize = new Vector2(PopoverWidth, 0f);
        ZIndex = 20;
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
        _body.AddThemeConstantOverride("separation", 0);
        AddChild(_body);
        _body.AddChild(Title());
        _nicknameRow = NicknameRow();
        _body.AddChild(_nicknameRow);
        _body.AddChild(Part("VICTORY", Victory()));
        _body.AddChild(Part("RULES", Rules()));
        _body.AddChild(Part("AGREEMENTS", Agreements()));
        _body.AddChild(Part("OTHER", Other(), last: true));
        Sync(_options);
    }

    /// <summary>Closes the popover on a press outside it, or on Escape.</summary>
    /// <remarks>
    /// <para>Purpose: Like the reference's anchored popover.</para>
    /// <para>When to use: By the engine, for every input.</para>
    /// <para>Expected outcome: A press on the button that opened it is left to the button.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="event">The input.</param>
    public override void _Input(InputEvent @event)
    {
        if (!Visible || !IsVisibleInTree())
        {
            return;
        }

        if (@event is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape })
        {
            Close();
            GetViewport().SetInputAsHandled();
        }
        else if (@event is InputEventMouseButton { Pressed: true } press && !GetGlobalRect().HasPoint(press.GlobalPosition) && !_anchorRect.HasPoint(press.GlobalPosition))
        {
            Close();
        }
    }

    /// <summary>Builds the header with the close button.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the header with the close button.</para>
    /// <para>When to use: Inside this popover only.</para>
    /// <para>Expected outcome: As the summary says.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private HBoxContainer Title()
    {
        var bar = new HBoxContainer();
        var label = new Label { Text = "Game Options", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        label.AddThemeFontSizeOverride("font_size", 15);
        label.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        bar.AddChild(label);
        var cross = new Button { Icon = ChromeIcons.Cross, Flat = true, FocusMode = FocusModeEnum.None, Name = "OptionsClose" };
        cross.SetTip("Close Game Options.");
        cross.Pressed += Close;
        bar.AddChild(cross);
        return bar;
    }

    /// <summary>Builds the nickname row.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the nickname row.</para>
    /// <para>When to use: Inside this popover only.</para>
    /// <para>Expected outcome: As the summary says.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private HBoxContainer NicknameRow()
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        row.AddChild(new Label { Text = "Nickname" });
        _nickname = new LineEdit { MaxLength = Nicknames.MaxLength, PlaceholderText = "Human", SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0f, 30f), Name = "Nickname" };
        var field = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(ChromeColors.Field), BorderColor = ChromeTheme.ToColor(ChromeColors.FieldBorder), ContentMarginLeft = 8f, ContentMarginRight = 8f };
        field.SetBorderWidthAll(1);
        _nickname.AddThemeStyleboxOverride("normal", field);
        _nickname.AddThemeStyleboxOverride("focus", field);
        _nickname.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.FieldText));
        _nickname.AddThemeColorOverride("font_placeholder_color", ChromeTheme.ToColor(ChromeColors.MutedText));
        _nickname.AddThemeColorOverride("caret_color", ChromeTheme.ToColor(ChromeColors.FieldText));
        _nickname.TextSubmitted += text => Keep(text);
        _nickname.FocusExited += () => Keep(_nickname.Text);
        row.AddChild(_nickname);
        var margin = new MarginContainer();
        margin.AddThemeConstantOverride("margin_bottom", 10);
        margin.AddChild(row);
        var box = new HBoxContainer();
        box.AddChild(margin);
        margin.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        return box;
    }

    /// <summary>Keeps the nickname as options and tells the client.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the nickname as options and tells the client.</para>
    /// <para>When to use: Inside this popover only.</para>
    /// <para>Expected outcome: As the summary says.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Keep(string text)
    {
        // Closing the popover hides a focused field, whose loss of focus would keep the same nickname a second time.
        if (string.Equals(_kept, text, StringComparison.Ordinal))
        {
            return;
        }

        _kept = text;
        _options = _options with { Nickname = text };
        _change(_options);
        NicknameKept?.Invoke(text);
    }

    /// <summary>Builds the victory pairs.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the victory pairs.</para>
    /// <para>When to use: Inside this popover only.</para>
    /// <para>Expected outcome: As the summary says.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private GridContainer Victory()
    {
        var grid = new GridContainer { Columns = 4 };
        grid.AddThemeConstantOverride("h_separation", 6);
        grid.AddThemeConstantOverride("v_separation", 8);
        grid.AddChild(new Label { Text = "Rule" });
        _rulePick = new OptionPick<VictoryRule>([VictoryRule.LastSideStanding, VictoryRule.MostCityHexesAtTurnLimit], _options.Rule, LobbyOptionTexts.RuleLabel, rule => _change(_options with { Rule = rule }));
        _rule = _rulePick.Button;
        _rule.Name = "Rule";
        _rule.SetTip(LobbyOptionTexts.RuleTip);
        grid.AddChild(_rule);
        grid.AddChild(new Label { Text = "Turn limit" });
        _limit = new OptionButton { SizeFlagsHorizontal = SizeFlags.ExpandFill, FocusMode = FocusModeEnum.None, ClipText = true, Name = "TurnLimit" };
        _limit.ItemSelected += index => _change(_options with { TurnLimit = (int)_limit.GetItemId((int)index) });
        _limit.SetTip(LobbyOptionTexts.TurnLimitTip);
        grid.AddChild(_limit);
        var modeLabel = new Label { Text = "AI-only battles" };
        _soloOnly.Add(modeLabel);
        grid.AddChild(modeLabel);
        _modePick = new OptionPick<AiOnlyBattles>(LobbyOptionTexts.AiOnlyModes, _options.AiOnlyBattles, AiOnlyBattleModes.Label, mode => _change(_options with { AiOnlyBattles = mode }));
        _modePick.Button.Name = "AiOnlyBattles";
        _modePick.Button.SetTip(LobbyOptionTexts.AiOnlyBattlesTip);
        grid.AddChild(_modePick.Button);
        _soloOnly.Add(_modePick.Button);
        var beatLabel = new Label { Text = "Beat limit" };
        _soloOnly.Add(beatLabel);
        grid.AddChild(beatLabel);
        _beatLimit = new OptionButton { SizeFlagsHorizontal = SizeFlags.ExpandFill, FocusMode = FocusModeEnum.None, ClipText = true, Name = "BeatLimit" };
        _beatLimit.ItemSelected += index => _change(_options with { BeatLimit = LobbyOptionTexts.BeatLimits[(int)index] });
        _beatLimit.SetTip(LobbyOptionTexts.BeatLimitTip);
        grid.AddChild(_beatLimit);
        _soloOnly.Add(_beatLimit);
        return grid;
    }

    /// <summary>Builds the four bonus lists.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the four bonus lists.</para>
    /// <para>When to use: Inside this popover only.</para>
    /// <para>Expected outcome: As the summary says.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private GridContainer Rules()
    {
        var grid = new GridContainer { Columns = 4 };
        grid.AddThemeConstantOverride("h_separation", 6);
        grid.AddThemeConstantOverride("v_separation", 8);
        Level(grid, "Origin", _options.Origin, (options, level) => options with { Origin = level });
        Level(grid, "Tech", _options.Tech, (options, level) => options with { Tech = level });
        Level(grid, "Terrain", _options.Terrain, (options, level) => options with { Terrain = level });
        Level(grid, "Weather", _options.Weather, (options, level) => options with { Weather = level });
        return grid;
    }

    /// <summary>Adds one bonus list to the grid.</summary>
    /// <remarks>
    /// <para>Purpose: Adds one bonus list to the grid.</para>
    /// <para>When to use: Inside this popover only.</para>
    /// <para>Expected outcome: As the summary says.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private void Level(GridContainer grid, string name, BonusLevel current, Func<LobbyOptions, BonusLevel, LobbyOptions> apply)
    {
        grid.AddChild(new Label { Text = name + " bonus" });
        var pick = new OptionPick<BonusLevel>(LobbyOptionTexts.Levels, current, LobbyOptionTexts.LevelLabel, level => _change(apply(_options, level)));
        pick.Button.SetTip(LobbyOptionTexts.BonusTip(name));
        pick.Button.Name = name + "Bonus";
        _levels[name] = pick;
        grid.AddChild(pick.Button);
    }

    /// <summary>Builds the five agreement lists.</summary>
    /// <remarks>
    /// <para>Purpose: Off, Exclusive, Default and Unlimited for each kind, as the reference's new-game screen has them. They are disabled while AI-to-AI messages are off, with the reference's sentence as the tip.</para>
    /// <para>When to use: When the popover is built.</para>
    /// <para>Expected outcome: A grid of the five lists.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <returns>The grid.</returns>
    private GridContainer Agreements()
    {
        var grid = new GridContainer { Columns = 4 };
        grid.AddThemeConstantOverride("h_separation", 6);
        grid.AddThemeConstantOverride("v_separation", 8);
        foreach (AgreementKind kind in AgreementTexts.Kinds)
        {
            AgreementKind own = kind;
            grid.AddChild(new Label { Text = AgreementNames.Label(own) });
            var pick = new OptionPick<AgreementAllowance>(AgreementTexts.Allowances, _options.Agreements.For(own), AgreementTexts.AllowanceLabel, allowance => _change(_options with { Agreements = _options.Agreements.With(own, allowance) }));
            pick.Button.Name = "Agreement" + own;
            pick.Button.Disabled = !_options.AiMessages;
            pick.Button.SetTip(() => _options.AiMessages ? AgreementTexts.Tip(own) : AgreementTexts.NeedMessagesTip);
            _allowances[own] = pick;
            grid.AddChild(pick.Button);
        }

        return grid;
    }

    /// <summary>Shows the Sight cues box as fog of war allows.</summary>
    /// <remarks>
    /// <para>Purpose: With fog of war off the box is unchecked and disabled, and the chosen value returns with fog.</para>
    /// <para>When to use: When the options change under the popover.</para>
    /// <para>Expected outcome: The box follows <see cref="SightCuesFogRule"/>, with no signal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="options">The options.</param>
    private void ShowCues(LobbyOptions options)
    {
        SightCuesFogRule rule = SightCuesFogRule.Of(options.FogOfWar, options.SightCues);
        _cues.Disabled = rule.Disabled;
        _cues.SetPressedNoSignal(rule.Checked);
    }

    /// <summary>Builds the Other section.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the Other section.</para>
    /// <para>When to use: Inside this popover only.</para>
    /// <para>Expected outcome: As the summary says.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private VBoxContainer Other()
    {
        var box = new VBoxContainer();
        _fog = new CheckBox { Text = "Fog of war", ButtonPressed = _options.FogOfWar, Name = "Fog" };
        _fog.Toggled += on => _change(_options with { FogOfWar = on });
        _fog.SetTip(LobbyOptionTexts.FogTip);
        box.AddChild(_fog);
        SightCuesFogRule rule = SightCuesFogRule.Of(_options.FogOfWar, _options.SightCues);
        _cues = new CheckBox { Text = "Sight cues", Disabled = rule.Disabled, ButtonPressed = rule.Checked, Name = "SightCues" };
        _cues.Toggled += on => _change(_options with { SightCues = on });
        _cues.SetTip(() => SightCuesFogRule.Of(_options.FogOfWar, _options.SightCues).Tip);
        box.AddChild(_cues);
        _aiMessages = new CheckBox { Text = AgreementTexts.AiMessagesLabel, ButtonPressed = _options.AiMessages, Name = "AiMessages" };
        _aiMessages.Toggled += on => _change(_options with { AiMessages = on });
        _aiMessages.SetTip(AgreementTexts.AiMessagesTip);
        box.AddChild(_aiMessages);
        var autoStart = new CheckBox { Text = "Auto-start AI", ButtonPressed = _options.AutoStartAi, Name = "AutoStartAi" };
        autoStart.Toggled += on => _change(_options with { AutoStartAi = on });
        autoStart.SetTip(LobbyOptionTexts.AutoStartTip);
        box.AddChild(autoStart);
        _soloOnly.Add(autoStart);
        return box;
    }

    /// <summary>Wraps a section with its rule and title.</summary>
    /// <remarks>
    /// <para>Purpose: Wraps a section with its rule and title.</para>
    /// <para>When to use: Inside this popover only.</para>
    /// <para>Expected outcome: As the summary says.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static VBoxContainer Part(string title, Control inner, bool last = false)
    {
        var box = new VBoxContainer();
        box.AddChild(Rule());
        box.AddChild(new Control { CustomMinimumSize = new Vector2(0f, 12f) });
        var label = new Label { Text = title };
        label.AddThemeFontSizeOverride("font_size", 11);
        label.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        label.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
        box.AddChild(label);
        box.AddChild(new Control { CustomMinimumSize = new Vector2(0f, 8f) });
        box.AddChild(inner);
        box.AddChild(new Control { CustomMinimumSize = new Vector2(0f, last ? 0f : 12f) });
        return box;
    }
}
