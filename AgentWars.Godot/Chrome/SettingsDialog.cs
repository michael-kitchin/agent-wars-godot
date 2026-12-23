using AgentWars.Godot.Play;
using AgentWars.Presentation.Settings;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Surface;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The Settings dialog, with the Relief exaggeration choice.</summary>
/// <remarks>
/// <para>Purpose: Lets the player choose Off, Default or High at any time in a match. It is a display setting of this client.</para>
/// <para>When to use: The top bar's Settings button toggles it, and Escape closes it before anything else.</para>
/// <para>Expected outcome: A choice is applied at once through <see cref="ReliefChosen"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class SettingsDialog : Control
{
    /// <summary>The This computer tab's controls, once built.</summary>
    private ThisComputerPage? _page;

    /// <summary>The Match tab's rows of match options.</summary>
    private readonly MatchOptionsPage _matchOptions = new() { Name = "MatchOptions" };

    /// <summary>The Match tab's page, which holds the match options.</summary>
    private VBoxContainer _matchPage = null!;

    /// <summary>The This computer tab's page.</summary>
    private VBoxContainer _computerPage = null!;

    /// <summary>The button of the Match tab.</summary>
    private Button _matchTab = null!;

    /// <summary>The button of the This computer tab.</summary>
    private Button _computerTab = null!;

    /// <summary>The About tab's page.</summary>
    private VBoxContainer _aboutPage = null!;

    /// <summary>The button of the About tab.</summary>
    private Button _aboutTab = null!;

    /// <summary>The tabs of the dialog.</summary>
    internal enum SettingsPage
    {
        /// <summary>The match's options.</summary>
        Match,

        /// <summary>The choices of this computer.</summary>
        ThisComputer,

        /// <summary>The version and the log folder.</summary>
        About,
    }

    /// <summary>Whether a match is shown, which makes the dialog open on the Match tab.</summary>
    private bool _hasMatch;

    /// <summary>The saved choices that the This computer tab changes.</summary>
    /// <remarks>
    /// <para>Purpose: Each control of the tab saves through it.</para>
    /// <para>When to use: Set before the dialog enters the tree.</para>
    /// <para>Expected outcome: Required for the tab to build.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ClientSettings Preferences { get; init; }

    /// <summary>Raised when the player picks a relief value.</summary>
    /// <remarks>
    /// <para>Purpose: The client applies and saves it.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: Raised only for a pick by the player.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<ReliefExaggeration>? ReliefChosen;

    /// <summary>Raised when the player picks on an open row of the Match tab.</summary>
    /// <remarks>
    /// <para>Purpose: The edit of the match options takes the value.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: Raised for each pick with the option and its value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<MatchField, int>? MatchChosen;

    /// <summary>Raised when Apply is pressed on the Match tab.</summary>
    /// <remarks>
    /// <para>Purpose: The client sends what changed.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: Raised once for each press.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? MatchApplied;

    /// <summary>Raised when the dialog opens.</summary>
    /// <remarks>
    /// <para>Purpose: The edit of the match options starts afresh, as the reference's dialog does.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: Raised before the dialog shows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? Opened;

    /// <summary>Builds the dialog, closed.</summary>
    /// <remarks>
    /// <para>Purpose: Lays out the title, the choice and the close control.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: A hidden dialog in the middle of the window, over a 55% backdrop. A click on the backdrop closes it, as in the reference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        Visible = false;
        var backdrop = new ColorRect { Color = new Color(0f, 0f, 0f, 0.55f), MouseFilter = MouseFilterEnum.Stop };
        backdrop.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        backdrop.GuiInput += @event =>
        {
            if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
            {
                Visible = false;
            }
        };
        AddChild(backdrop);
        var center = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(center);
        var panel = new PanelContainer { CustomMinimumSize = new Vector2(440f, 0f) };
        var frame = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(ChromeColors.Panel), BorderColor = ChromeTheme.ToColor(ChromeColors.Border), ContentMarginLeft = 18f, ContentMarginRight = 18f, ContentMarginTop = 14f, ContentMarginBottom = 18f };
        frame.SetBorderWidthAll(1);
        frame.SetCornerRadiusAll(6);
        frame.ShadowColor = new Color(0f, 0f, 0f, 0.35f);
        frame.ShadowSize = 12;
        frame.ShadowOffset = new Vector2(0f, 8f);
        panel.AddThemeStyleboxOverride("panel", frame);
        center.AddChild(panel);
        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 12);
        var head = new HBoxContainer();
        var title = new Label { Text = "Settings", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        title.AddThemeFontSizeOverride("font_size", 14);
        head.AddChild(title);
        var close = new Button { Icon = ChromeIcons.Cross, Flat = true, FocusMode = FocusModeEnum.None };
        close.Pressed += () => Visible = false;
        head.AddChild(close);
        content.AddChild(head);
        var tabs = new HBoxContainer();
        tabs.AddThemeConstantOverride("separation", 0);
        _matchPage = new VBoxContainer { Visible = false };
        _matchPage.AddChild(_matchOptions);
        _matchOptions.CloseRequested += () => Visible = false;
        _matchOptions.Chosen += (field, value) => MatchChosen?.Invoke(field, value);
        _matchOptions.ApplyRequested += () => MatchApplied?.Invoke();
        _computerPage = new VBoxContainer();
        _matchTab = TabButton("Match");
        _matchTab.Visible = false;
        _computerTab = TabButton("This computer");
        _aboutTab = TabButton(AboutTexts.Tab);
        _aboutPage = new VBoxContainer { Visible = false };
        _aboutPage.AddChild(new AboutPage());
        _matchTab.Pressed += () => Choose(SettingsPage.Match);
        _computerTab.Pressed += () => Choose(SettingsPage.ThisComputer);
        _aboutTab.Pressed += () => Choose(SettingsPage.About);
        tabs.AddChild(_matchTab);
        tabs.AddChild(_computerTab);
        tabs.AddChild(_aboutTab);
        content.AddChild(tabs);
        content.AddChild(_matchPage);
        content.AddChild(_computerPage);
        content.AddChild(_aboutPage);
        Choose(SettingsPage.ThisComputer);
        _page = new ThisComputerPage(Preferences);
        _page.ReliefChosen += relief => ReliefChosen?.Invoke(relief);
        _computerPage.AddChild(_page);
        panel.AddChild(content);
    }

    private static Button TabButton(string text) => new() { Text = text, ToggleMode = true, FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2(0f, 30f) };

    private static void StyleTab(Button tab, bool on)
    {
        tab.SetPressedNoSignal(on);
        var box = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(on ? ChromeColors.ButtonFace : ChromeColors.ButtonDisabled), BorderColor = ChromeTheme.ToColor(ChromeColors.ButtonBorder), ContentMarginLeft = 12f, ContentMarginRight = 12f, ContentMarginTop = 4f, ContentMarginBottom = 4f };
        box.BorderWidthBottom = on ? 2 : 0;
        foreach (string state in new[] { "normal", "hover", "pressed", "hover_pressed" })
        {
            tab.AddThemeStyleboxOverride(state, box);
        }
    }

    /// <summary>Shows the current choice without raising the event.</summary>
    /// <remarks>
    /// <para>Purpose: The list must match what the map draws.</para>
    /// <para>When to use: When a match starts.</para>
    /// <para>Expected outcome: The list shows the value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="relief">The value in use.</param>
    public void Show(ReliefExaggeration relief) => _page?.ShowRelief(relief);

    /// <summary>Opens the dialog on the tab that fits, or closes it.</summary>
    /// <remarks>
    /// <para>Purpose: In a match Settings opens on the Match tab, and without one on This computer.</para>
    /// <para>When to use: When Settings is pressed.</para>
    /// <para>Expected outcome: The dialog toggles. An opening picks the tab.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Toggle()
    {
        if (!Visible)
        {
            BeginOpening();
            Choose(_hasMatch ? SettingsPage.Match : SettingsPage.ThisComputer);
        }

        Visible = !Visible;
    }

    /// <summary>Opens the dialog on a chosen tab.</summary>
    /// <remarks>
    /// <para>Purpose: A picture of one tab needs the dialog open on it, whatever a match would have chosen.</para>
    /// <para>When to use: By the opener of the <c>panel=</c> launch option.</para>
    /// <para>Expected outcome: The dialog shows the tab, and the match options editor hears that it opened.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="page">The tab to show.</param>
    internal void OpenAt(SettingsPage page)
    {
        if (!Visible)
        {
            BeginOpening();
        }

        Choose(page);
        Visible = true;
    }

    /// <summary>Does what an opening starts with: tells the editor and scrolls the Match tab to the top.</summary>
    private void BeginOpening()
    {
        Opened?.Invoke();
        _matchOptions.ScrollToTop();
    }

    /// <summary>Closes the dialog.</summary>
    /// <remarks>
    /// <para>Purpose: The client closes it when the host has accepted an Apply.</para>
    /// <para>When to use: When the options were applied.</para>
    /// <para>Expected outcome: The dialog is hidden. Nothing happens when it is.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Close() => Visible = false;

    /// <summary>Shows the options of the match in play on the Match tab.</summary>
    /// <remarks>
    /// <para>Purpose: The tab reads the settings of the latest view.</para>
    /// <para>When to use: When a view arrives, and null when no match is in play.</para>
    /// <para>Expected outcome: The tab follows the settings and is rebuilt only when they change.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model, or null.</param>
    public void ShowMatch(MatchTabModel? model)
    {
        _hasMatch = SettingsTabs.ShowsMatch(model is not null, model?.Sections.Sum(section => section.Rows.Length) ?? 0);
        _matchOptions.Show(model);
        _matchTab.Visible = _hasMatch;
        if (!_hasMatch && _matchPage.Visible)
        {
            Choose(SettingsPage.ThisComputer);
        }
    }

    /// <summary>Chooses the tab that shows.</summary>
    /// <remarks>
    /// <para>Purpose: Both the tab buttons and the opening use it.</para>
    /// <para>When to use: On a press of a tab and on opening.</para>
    /// <para>Expected outcome: One page shows and its tab is marked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="page">The tab to show.</param>
    private void Choose(SettingsPage page)
    {
        if (page == SettingsPage.Match && !_hasMatch)
        {
            page = SettingsPage.ThisComputer;
        }

        _matchPage.Visible = page == SettingsPage.Match;
        _computerPage.Visible = page == SettingsPage.ThisComputer;
        _aboutPage.Visible = page == SettingsPage.About;
        StyleTab(_matchTab, page == SettingsPage.Match);
        StyleTab(_computerTab, page == SettingsPage.ThisComputer);
        StyleTab(_aboutTab, page == SettingsPage.About);
    }

    /// <summary>Closes the dialog on Escape.</summary>
    /// <remarks>
    /// <para>Purpose: Settings is the first thing that Escape closes.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: An open dialog closes and the key goes no further.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="event">The input event.</param>
    public override void _Input(InputEvent @event)
    {
        if (Visible && @event is InputEventKey { Pressed: true, Keycode: Key.Escape })
        {
            Visible = false;
            GetViewport().SetInputAsHandled();
        }
    }
}
