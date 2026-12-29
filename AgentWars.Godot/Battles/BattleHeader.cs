using AgentWars.Presentation.Map;
using AgentWars.Presentation.Battles;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Tooltips;
using AgentWars.Godot.Chrome;
using Godot;

namespace AgentWars.Godot.Battles;

/// <summary>The top bar's contents while a battle is on screen.</summary>
/// <remarks>
/// <para>Purpose: Names the battle and its beat, shows the force bar and holds Exit Battle, in place of the match status, as the reference's battle header does. The sizes are those of the reference's style sheet.</para>
/// <para>When to use: One for each match. <see cref="BattleWiring"/> gives it to the top bar when a battle opens and takes it back when the battle closes.</para>
/// <para>Expected outcome: Follows <see cref="BattleHeaderModel"/> after each <see cref="Show"/>, and raises <see cref="ExitPressed"/> once for each press of an enabled button.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class BattleHeader : HBoxContainer
{
    /// <summary>The widest that the place block grows.</summary>
    private const float PlaceWidth = 430f;

    /// <summary>The side of the weather's icon, the size of the status text.</summary>
    private const float WeatherIconSize = 12f;

    /// <summary>The room between the weather's icon and its word.</summary>
    private const float WeatherIconGap = 3f;

    /// <summary>The title.</summary>
    private readonly Label _title = new();

    /// <summary>The tag that marks a watcher's header.</summary>
    private readonly Label _tag = new() { Name = "WatchingTag", Visible = false };

    /// <summary>The flags of the place's countries, before its name.</summary>
    private readonly HBoxContainer _flags = new() { MouseFilter = MouseFilterEnum.Ignore };

    /// <summary>The hex's place name.</summary>
    private readonly Label _caption = Muted(clip: true);

    /// <summary>The part of the status before the countdown.</summary>
    private readonly Label _before = Muted();

    /// <summary>The countdown.</summary>
    private readonly Label _left = Muted();

    /// <summary>The rest of the status, up to the weather's icon.</summary>
    private readonly Label _after = Muted(clip: true);

    /// <summary>The weather's icon, just before its word, as in the reference.</summary>
    private readonly TextureRect _weatherIcon = new() { Name = "WeatherIcon", Visible = false, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, CustomMinimumSize = new Vector2(WeatherIconSize, WeatherIconSize), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore };

    /// <summary>The weather's word, at the end of the status.</summary>
    private readonly Label _weatherWord = Muted();

    /// <summary>The place block.</summary>
    private readonly VBoxContainer _place = new();

    /// <summary>The force bar.</summary>
    private readonly BattleForceBar _force = new();

    /// <summary>The block that holds Exit Battle.</summary>
    private readonly PanelContainer _exitBlock = Divided(12);

    /// <summary>The Exit Battle button.</summary>
    private readonly Button _exit = new() { Text = "Exit Battle", Name = "ExitBattle", Icon = ChromeIcons.Exit, FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2(0f, 30f) };

    /// <summary>Raised when an enabled Exit Battle is pressed.</summary>
    public event Action? ExitPressed;

    /// <summary>Makes the header's three blocks.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the place block, the centered force bar and the exit block once.</para>
    /// <para>When to use: By <see cref="BattleWiring"/>.</para>
    /// <para>Expected outcome: An empty header.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BattleHeader()
    {
        Name = "BattleHeader";
        AddThemeConstantOverride("separation", 0);
        _title.AddThemeFontSizeOverride("font_size", 14);
        _title.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        _place.AddThemeConstantOverride("separation", 4);
        _place.Alignment = BoxContainer.AlignmentMode.Center;
        var titleLine = new HBoxContainer();
        titleLine.AddThemeConstantOverride("separation", 6);
        _caption.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _tag.AddThemeFontSizeOverride("font_size", 11);
        _tag.AddThemeColorOverride("font_color", ChromeTheme.ToColor(new RgbColor(0x10, 0x16, 0x1D)));
        var tagBox = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(ChromeColors.Attack), ContentMarginLeft = 8, ContentMarginRight = 8, ContentMarginTop = 1, ContentMarginBottom = 1 };
        tagBox.SetCornerRadiusAll(8);
        _tag.AddThemeStyleboxOverride("normal", tagBox);
        _tag.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _tag.MouseFilter = MouseFilterEnum.Stop;
        titleLine.AddChild(_title);
        titleLine.AddChild(_tag);
        _flags.AddThemeConstantOverride("separation", 3);
        titleLine.AddChild(_flags);
        titleLine.AddChild(_caption);
        var status = new HBoxContainer();
        status.AddThemeConstantOverride("separation", 0);
        status.AddChild(_before);
        status.AddChild(_left);
        status.AddChild(_after);
        status.AddChild(_weatherIcon);
        var wordMargin = new MarginContainer { MouseFilter = MouseFilterEnum.Ignore };
        wordMargin.AddThemeConstantOverride("margin_left", (int)WeatherIconGap);
        wordMargin.AddChild(_weatherWord);
        status.AddChild(wordMargin);
        _place.AddChild(titleLine);
        _place.AddChild(status);
        var placeMargin = new MarginContainer();
        placeMargin.AddThemeConstantOverride("margin_left", 14);
        placeMargin.AddThemeConstantOverride("margin_right", 14);
        placeMargin.AddChild(_place);
        AddChild(placeMargin);
        PanelContainer center = Divided(12);
        center.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        var centered = new CenterContainer();
        centered.AddChild(_force);
        center.AddChild(centered);
        AddChild(center);
        _exit.AddThemeFontSizeOverride("font_size", 12);
        foreach (string state in new[] { "normal", "focus", "pressed", "disabled" })
        {
            _exit.AddThemeStyleboxOverride(state, ChromeTheme.PaddedButtonBox(ChromeColors.ButtonFace, 12, 0));
        }

        _exit.AddThemeStyleboxOverride("hover", ChromeTheme.PaddedButtonBox(ChromeColors.ButtonHover, 12, 0));
        _exit.SetTip(BattleControlTips.ObserverExit);
        _exit.Pressed += () => ExitPressed?.Invoke();
        _exitBlock.AddChild(_exit);
        AddChild(_exitBlock);
    }

    /// <summary>Shows a model.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the title, the caption, the status with its countdown and the force bar, and sizes the place block to its text, up to 430 px.</para>
    /// <para>When to use: Whenever the model changes.</para>
    /// <para>Expected outcome: The header follows the model. The countdown is crimson when it is urgent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The header's model.</param>
    public void Show(BattleHeaderModel model)
    {
        _title.Text = model.Title;
        _tag.Visible = model.WatchTag is not null;
        _tag.Text = model.WatchTag ?? string.Empty;
        _tag.SetTip(model.Note ?? string.Empty);
        _exit.Text = model.ExitLabel;
        _exit.SetTip(model.ExitTip);
        _caption.Text = model.Caption;
        ShowFlags(model);
        _before.Text = model.BeforeBeatsLeft;
        _left.Text = model.BeatsLeft ?? string.Empty;
        _left.AddThemeColorOverride("font_color", ChromeTheme.ToColor(model.BeatsLeftUrgent ? ChromeColors.Attack : ChromeColors.MutedText));
        _after.Text = model.AfterBeforeWeather;
        ShowWeather(model);
        float lead = _before.GetMinimumSize().X + _left.GetMinimumSize().X;
        float weather = WeatherWidth();
        float limit = PlaceWidth - 28f;
        float natural = Math.Max(_title.GetMinimumSize().X + 6f + CaptionWidth() + _flags.GetMinimumSize().X, lead + AfterWidth() + weather);
        _place.CustomMinimumSize = new Vector2(Math.Min(limit, natural), 0f);
        // The status gives way with an ellipsis before the weather, so its label is as wide as its text or the room that is left.
        _after.CustomMinimumSize = new Vector2(Math.Max(0f, Math.Min(AfterWidth(), limit - lead - weather)), 0f);
        _force.Show(model);
    }

    /// <summary>Sets how Exit Battle shows.</summary>
    /// <remarks>
    /// <para>Purpose: The button is hidden while a result shows and disabled while the battle opens, plays or closes.</para>
    /// <para>When to use: Whenever the battle's stage changes.</para>
    /// <para>Expected outcome: The button, with its divider, shows or hides, and enables or disables.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="visible">Whether the button shows.</param>
    /// <param name="enabled">Whether a press counts.</param>
    public void SetExit(bool visible, bool enabled)
    {
        _exitBlock.Visible = visible;
        _exit.Disabled = !enabled;
    }

    /// <summary>Draws the flags of the caption's countries.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's caption carries the country flags, and the header draws them before the name.</para>
    /// <para>When to use: When the header shows a model.</para>
    /// <para>Expected outcome: One flag for each country, or none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The header's model.</param>
    private void ShowFlags(BattleHeaderModel model)
    {
        _flags.FreeChildren();

        if (model.Flags is null)
        {
            return;
        }

        foreach (string code in model.CaptionFlagCodes)
        {
            _flags.AddChild(new TextureRect { Texture = TipPictures.Flag(model.Flags, code), StretchMode = TextureRect.StretchModeEnum.Scale, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, CustomMinimumSize = new Vector2(TipPictures.ChipWidth, TipPictures.ChipHeight), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore });
        }
    }

    /// <summary>The width of the caption's text.</summary>
    private float CaptionWidth() => _caption.Text.Length == 0 ? 0f : _caption.GetThemeFont("font").GetStringSize(_caption.Text, HorizontalAlignment.Left, -1f, 12).X;

    /// <summary>Shows the weather's icon and word, or hides both.</summary>
    /// <param name="model">The header's model.</param>
    private void ShowWeather(BattleHeaderModel model)
    {
        Texture2D? icon = Enum.TryParse(model.WeatherIcon, out TipIcon kind) ? TipPictures.Of(kind) : null;
        _weatherIcon.Texture = icon;
        _weatherIcon.Visible = icon is not null;
        _weatherWord.Text = model.WeatherWord ?? string.Empty;
        _weatherWord.GetParent<Control>().Visible = model.WeatherWord is not null;
    }

    /// <summary>The width of the weather's icon and word, or 0 with no weather.</summary>
    private float WeatherWidth()
    {
        if (_weatherWord.Text.Length == 0)
        {
            return 0f;
        }

        float icon = _weatherIcon.Visible ? WeatherIconSize : 0f;
        return icon + WeatherIconGap + _weatherWord.GetThemeFont("font").GetStringSize(_weatherWord.Text, HorizontalAlignment.Left, -1f, 12).X;
    }

    /// <summary>The width of the status text after the countdown.</summary>
    private float AfterWidth() => _after.GetThemeFont("font").GetStringSize(_after.Text, HorizontalAlignment.Left, -1f, 12).X;

    /// <summary>Makes a muted label of the status line.</summary>
    /// <param name="clip">Whether the label gives way with an ellipsis.</param>
    private static Label Muted(bool clip = false)
    {
        Label label = ChromeLabels.Muted(string.Empty);
        if (clip)
        {
            label.ClipText = true;
            label.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        }

        return label;
    }

    /// <summary>Makes a block with a divider on its left.</summary>
    /// <param name="padding">The padding on both sides.</param>
    private static PanelContainer Divided(int padding)
    {
        var block = new PanelContainer();
        var box = new StyleBoxFlat { BgColor = Colors.Transparent, BorderColor = ChromeTheme.ToColor(ChromeColors.Divider), BorderWidthLeft = 1, ContentMarginLeft = padding, ContentMarginRight = padding };
        block.AddThemeStyleboxOverride("panel", box);
        return block;
    }
}
