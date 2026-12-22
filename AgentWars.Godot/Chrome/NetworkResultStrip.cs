using AgentWars.Presentation.Network;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The strip below the results of a match between computers.</summary>
/// <remarks>
/// <para>Purpose: Says that everyone is still connected and offers the host player New match, or tells a guest to wait for the host's lobby. It decides nothing; <see cref="NetworkResultBar"/> holds the words.</para>
/// <para>When to use: Add it to the client's interface root, call <see cref="Show"/> when the result shows, and <see cref="Clear"/> when the lobby comes back or the match is left.</para>
/// <para>Expected outcome: <see cref="NewMatchPressed"/> is raised when the host player presses the button.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class NetworkResultStrip : PanelContainer
{
    /// <summary>The sentence.</summary>
    private readonly Label _text = new() { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(440f, 0f), VerticalAlignment = VerticalAlignment.Center };

    /// <summary>The New match button.</summary>
    private readonly Button _button = new() { Name = "NewMatch", Text = "New match" };

    /// <summary>Gives the words each frame while the result shows, or null for no strip. Set by the owner.</summary>
    /// <remarks>
    /// <para>Purpose: A guest's wait ends when the connection does, so the words are asked again each frame.</para>
    /// <para>When to use: Set it when the result shows, and clear it with <see cref="Clear"/>.</para>
    /// <para>Expected outcome: The strip follows the provider.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Func<NetworkResultBar?>? Source { get; set; }

    /// <summary>Tells whether the strip steps aside for now, or null when it never does. Set by the owner.</summary>
    /// <remarks>
    /// <para>Purpose: The replay of a finished match sets the result aside, and the strip below it must not stay over a past turn.</para>
    /// <para>When to use: Set it with <see cref="Source"/>, and clear it with <see cref="Clear"/>.</para>
    /// <para>Expected outcome: While it says true the strip is hidden, and its words stay as they were.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Func<bool>? Aside { get; set; }

    /// <summary>The words last shown, so a frame that changes nothing draws nothing.</summary>
    private NetworkResultBar? _shown;

    /// <summary>Raised when the host player presses New match.</summary>
    /// <remarks>
    /// <para>Purpose: The owner asks the hosted game to open the next lobby.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised once for each press.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action? NewMatchPressed;

    /// <summary>Raised when the strip shows, changes or hides.</summary>
    /// <remarks>
    /// <para>Purpose: The result panel above keeps its solo setup only while no strip is on offer.</para>
    /// <para>When to use: Listen to it once.</para>
    /// <para>Expected outcome: Raised with the new words, or null when the strip hides.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public event Action<NetworkResultBar?>? BarChanged;

    /// <summary>Builds the strip, hidden, at the bottom centre of the screen.</summary>
    /// <remarks>
    /// <para>Purpose: Sits where the board draws the results' buttons, on the panel colour with the border, placed each frame at the bottom centre.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: A hidden strip.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public override void _Ready()
    {
        Name = "NetworkResultStrip";
        Visible = false;
        var box = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(ChromeColors.Panel), BorderColor = ChromeTheme.ToColor(ChromeColors.Border), ContentMarginLeft = 16, ContentMarginRight = 16, ContentMarginTop = 10, ContentMarginBottom = 10 };
        box.SetBorderWidthAll(1);
        box.SetCornerRadiusAll(6);
        AddThemeStyleboxOverride("panel", box);
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 16);
        _text.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.Text));
        row.AddChild(_text);
        row.AddChild(_button);
        AddChild(row);
        _button.Pressed += () => NewMatchPressed?.Invoke();
    }

    /// <summary>Follows the source of the words.</summary>
    /// <remarks>
    /// <para>Purpose: Draws what <see cref="Source"/> says now.</para>
    /// <para>When to use: Called by the engine.</para>
    /// <para>Expected outcome: The strip shows, changes or hides with the source, and hides while <see cref="Aside"/> says so.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="delta">The seconds since the last frame.</param>
    public override void _Process(double delta)
    {
        if (Source is { } source)
        {
            Show(source());
        }

        Visible = _shown is not null && Aside?.Invoke() != true;

        if (Visible)
        {
            Vector2 screen = GetViewportRect().Size;
            Position = new Vector2(Mathf.Max(460f, Mathf.Round((screen.X - Size.X) / 2f)), screen.Y - Size.Y - 100f);
        }
    }

    /// <summary>Shows or hides the strip for a bar.</summary>
    /// <remarks>
    /// <para>Purpose: Follows <see cref="NetworkResultBar.Of"/> as the connection changes.</para>
    /// <para>When to use: When the result shows, and each frame while it does.</para>
    /// <para>Expected outcome: Hidden for null, otherwise the sentence and, for the host player, the button.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="bar">The words, or null for none.</param>
    public void Show(NetworkResultBar? bar)
    {
        if (bar == _shown)
        {
            return;
        }

        _shown = bar;
        BarChanged?.Invoke(bar);
        Visible = bar is not null && Aside?.Invoke() != true;
        _text.Text = bar?.Text ?? string.Empty;
        _button.Visible = bar?.HasNewMatch == true;
        _button.Disabled = false;
        ResetSize();
    }

    /// <summary>Hides the strip and forgets the words.</summary>
    /// <remarks>
    /// <para>Purpose: The lobby came back or the match was left.</para>
    /// <para>When to use: When the next lobby shows or the match is freed.</para>
    /// <para>Expected outcome: The strip is hidden.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Clear()
    {
        Source = null;
        Aside = null;
        Show(null);
    }

    /// <summary>Greys the button after a press, until the lobby comes.</summary>
    /// <remarks>
    /// <para>Purpose: A second press would ask the host for a lobby that is already opening.</para>
    /// <para>When to use: After <see cref="NewMatchPressed"/> was handled.</para>
    /// <para>Expected outcome: The button cannot be pressed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Busy() => _button.Disabled = true;
}
