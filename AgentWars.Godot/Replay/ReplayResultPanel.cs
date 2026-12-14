using AgentWars.Godot.Chrome;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Replay;

/// <summary>The small panel that says who won, over the map of a recording's last turn.</summary>
/// <remarks>
/// <para>Purpose: A finished recording ends with its result. The panel has the heading "Match over", the winner's flag and the sentence of the live match's dialog, and nothing to press: no button and no backdrop, so the map under it still pans and zooms.</para>
/// <para>When to use: The replay screen owns one in the top left corner and shows it while the last turn is on screen.</para>
/// <para>Expected outcome: Hidden until <see cref="Present"/> is given a result, and it lets every mouse event through.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class ReplayResultPanel : PanelContainer
{
    /// <summary>The gap to the left edge and to the top bar, in pixels.</summary>
    public const float Margin = 12f;

    /// <summary>The flag and the sentence.</summary>
    private readonly MatchOverLine _line = new(200f);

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
        var body = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        body.AddThemeConstantOverride("separation", 8);
        var heading = new Label { Text = "Match over", HorizontalAlignment = HorizontalAlignment.Center };
        heading.AddThemeFontSizeOverride("font_size", 18);
        heading.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        body.AddChild(heading);
        _line.MouseFilter = MouseFilterEnum.Ignore;
        body.AddChild(_line);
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
    public void Present(MatchOverText? text)
    {
        Visible = text is not null;
        if (text is not null)
        {
            _line.Show(text);
        }
    }
}
