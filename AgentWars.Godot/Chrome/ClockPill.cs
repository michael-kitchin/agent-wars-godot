using AgentWars.Presentation.Map;
using AgentWars.Presentation.Players;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The pill of a running clock in the top bar.</summary>
/// <remarks>
/// <para>Purpose: Shows the clock's kind and time left, red in the last 15 seconds and gray while the clock waits. It draws a <see cref="ClockView"/> and decides nothing.</para>
/// <para>When to use: Add it to the top bar, call <see cref="Show"/> when the clock's text or state changes.</para>
/// <para>Expected outcome: Hidden while there is no clock or while the bar shows a battle header.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class ClockPill : PanelContainer
{
    /// <summary>The kind and the time, such as "Turn 1:59".</summary>
    private readonly Label _text = new() { VerticalAlignment = VerticalAlignment.Center };

    /// <summary>The pill's look, whose border and fill follow the state.</summary>
    private readonly StyleBoxFlat _box = new();

    /// <summary>The last view shown, so a frame with no change redraws nothing.</summary>
    private ClockView? _shown;

    /// <summary>Whether the bar's battle header hides the pill.</summary>
    private bool _suppressed;

    /// <summary>Builds the pill.</summary>
    /// <remarks>
    /// <para>Purpose: A rounded pill with 12 px type.</para>
    /// <para>When to use: Once, when the bar is built.</para>
    /// <para>Expected outcome: A hidden control.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ClockPill()
    {
        Name = "ClockPill";
        Visible = false;
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _box.ContentMarginLeft = 10f;
        _box.ContentMarginRight = 10f;
        _box.ContentMarginTop = 3f;
        _box.ContentMarginBottom = 3f;
        _box.SetBorderWidthAll(1);
        _box.SetCornerRadiusAll(11);
        AddThemeStyleboxOverride("panel", _box);
        _text.AddThemeFontSizeOverride("font_size", 12);
        _text.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        AddChild(_text);
    }

    /// <summary>Hides the pill while a battle header takes the bar.</summary>
    /// <remarks>
    /// <para>Purpose: The header has its own clock text.</para>
    /// <para>When to use: When the bar swaps its header.</para>
    /// <para>Expected outcome: The pill follows the last view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="suppressed">Whether the header is up.</param>
    public void Suppress(bool suppressed)
    {
        _suppressed = suppressed;
        Visible = _shown is not null && !_suppressed;
    }

    /// <summary>Shows a clock, or hides the pill.</summary>
    /// <remarks>
    /// <para>Purpose: Copies the model's words and state.</para>
    /// <para>When to use: When the clock's second or state changes.</para>
    /// <para>Expected outcome: Urgent is red, a stopped clock is gray with "(waiting)".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The clock, or null for none.</param>
    public void Show(ClockView? view)
    {
        if (view == _shown)
        {
            return;
        }

        _shown = view;
        Visible = view is not null && !_suppressed;
        if (view is null)
        {
            return;
        }

        _text.Text = view.Paused ? $"{view.Label} {view.Text} (waiting)" : $"{view.Label} {view.Text}";
        RgbColor border = view.Urgent ? ChromeColors.Loss : view.Paused ? ChromeColors.DisabledGray : ChromeColors.Border;
        _box.BgColor = ChromeTheme.ToColor(view.Urgent ? ChromeColors.Attack : ChromeColors.Raised);
        _box.BorderColor = ChromeTheme.ToColor(border);
        _text.AddThemeColorOverride("font_color", ChromeTheme.ToColor(view.Paused ? ChromeColors.MutedText : ChromeColors.Text));
        this.SetTip(view.Tip);
    }
}
