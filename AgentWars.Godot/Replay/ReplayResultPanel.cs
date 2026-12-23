using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Replay;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Replay;

/// <summary>The small panel that says who won, over the map of a recording's last turn.</summary>
/// <remarks>
/// <para>Purpose: A finished recording ends with its result. The panel has the heading "Match over", the winner's flag and the sentence of the live match's dialog, then the date, the result line and the standings of the new-game screen. It has nothing to press: no button and no backdrop, so the map under it still pans and zooms.</para>
/// <para>When to use: The replay screen owns one in the top left corner and shows it while the last turn is on screen.</para>
/// <para>Expected outcome: Hidden until <see cref="Present"/> is given a result, and it lets every mouse event through.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class ReplayResultPanel : PanelContainer
{
    /// <summary>The gap to the left edge and to the top bar, in pixels.</summary>
    public const float Margin = 12f;

    /// <summary>The width of the panel's body, so that its labels wrap.</summary>
    private const float BodyWidth = 408f;

    /// <summary>The flag and the sentence.</summary>
    private readonly MatchOverLine _line = new(200f);

    /// <summary>Holds the date, the result line and the standings, which are rebuilt each time the panel is shown.</summary>
    private readonly VBoxContainer _details = new() { MouseFilter = MouseFilterEnum.Ignore };

    /// <summary>Scrolls the date, the result line and the standings when the window is short.</summary>
    private readonly ScrollContainer _scroll = new() { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, MouseFilter = MouseFilterEnum.Pass };

    /// <summary>The column of the panel, whose parts above the list do not scroll.</summary>
    private readonly VBoxContainer _body;

    /// <summary>Limits the list to what the window leaves.</summary>
    /// <remarks>
    /// <para>Purpose: A match with many sides lists more standings than a short window holds, and the panel must stay under the top bar and inside the window.</para>
    /// <para>When to use: Each time the replay screen places the panel.</para>
    /// <para>Expected outcome: The list is as tall as its content, or as tall as <see cref="ResultPanelHeight.Max"/> allows and scrolls.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="windowHeight">The window's height.</param>
    public void Fit(float windowHeight)
    {
        if (!Visible)
        {
            return;
        }

        float fixedParts = _body.GetCombinedMinimumSize().Y - _scroll.GetCombinedMinimumSize().Y + (2f * 8f);
        float most = ResultPanelHeight.Max(windowHeight, TopBar.BarHeight, Margin, 14f, fixedParts);
        _scroll.CustomMinimumSize = new Vector2(0f, Math.Min(most, _details.GetCombinedMinimumSize().Y));
        ResetSize();
    }

    /// <summary>Builds the panel.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the look of a dialog panel, without its backdrop.</para>
    /// <para>When to use: Once, by the replay screen.</para>
    /// <para>Expected outcome: A hidden panel.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ReplayResultPanel()
    {
        Name = "ReplayResult";
        MouseFilter = MouseFilterEnum.Ignore;
        Visible = false;
        var box = new StyleBoxFlat { BgColor = ChromeTheme.ToColor(ChromeColors.Panel), BorderColor = ChromeTheme.ToColor(ChromeColors.Border) };
        box.SetBorderWidthAll(1);
        box.SetCornerRadiusAll(4);
        box.SetContentMarginAll(14f);
        AddThemeStyleboxOverride("panel", box);
        var body = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore, CustomMinimumSize = new Vector2(BodyWidth, 0f) };
        body.AddThemeConstantOverride("separation", 8);
        var heading = new Label { Text = "Match over", HorizontalAlignment = HorizontalAlignment.Center };
        heading.AddThemeFontSizeOverride("font_size", 18);
        heading.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        body.AddChild(heading);
        _line.MouseFilter = MouseFilterEnum.Ignore;
        body.AddChild(_line);
        _details.AddThemeConstantOverride("separation", 8);
        _details.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _scroll.AddChild(_details);
        body.AddChild(_scroll);
        _body = body;
        AddChild(body);
    }

    /// <summary>Shows or hides the result.</summary>
    /// <remarks>
    /// <para>Purpose: The replay shows it while the last turn is on screen and hides it on every other turn.</para>
    /// <para>When to use: Whenever a frame is shown.</para>
    /// <para>Expected outcome: The panel shows the words, or is hidden when <paramref name="text"/> is null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The words, or null to hide the panel.</param>
    /// <param name="result">The date, the result line and the standings, or null to show only the heading.</param>
    public void Present(MatchOverText? text, MatchResultText? result)
    {
        Visible = text is not null;
        foreach (Node old in _details.GetChildren())
        {
            _details.RemoveChild(old);
            old.QueueFree();
        }

        if (text is null)
        {
            return;
        }

        _line.Show(text);
        if (result is null)
        {
            return;
        }

        Label date = LobbyParts.MutedBody(result.DateLine);
        date.MouseFilter = MouseFilterEnum.Ignore;
        _details.AddChild(date);
        if (!result.Line.IsDefaultOrEmpty)
        {
            HFlowContainer line = FlagWords.Flow();
            line.MouseFilter = MouseFilterEnum.Ignore;
            FlagWords.AddRuns(line, result.Line, false);
            _details.AddChild(line);
        }

        _details.AddChild(StandingsList.Build(result));
    }
}
