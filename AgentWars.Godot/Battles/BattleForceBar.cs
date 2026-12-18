using AgentWars.Presentation.Battles;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Tooltips;
using AgentWars.Godot.Chrome;
using Godot;

namespace AgentWars.Godot.Battles;

/// <summary>The force bar of the battle header: each side's count and the lead's share.</summary>
/// <remarks>
/// <para>Purpose: Shows at a glance how the two sides compare. The caption sits between the two counts, the track is 8 px high with a radius of 4 px, and the lead's fill has a light edge where the sides meet. A narrow window keeps the counts and the bar and drops the words and the caption.</para>
/// <para>When to use: One in the battle header.</para>
/// <para>Expected outcome: Follows <see cref="BattleHeaderModel"/> after each <see cref="Show"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class BattleForceBar : VBoxContainer
{
    /// <summary>The width of the bar in a wide window.</summary>
    private const float WideWidth = 320f;

    /// <summary>The width of the bar in a narrow window.</summary>
    private const float NarrowWidth = 160f;

    /// <summary>The window width at and under which the bar is narrow.</summary>
    private const float NarrowWindow = 1099f;

    /// <summary>The lead's count.</summary>
    private readonly Label _leadCount = Count();

    /// <summary>The lead's name.</summary>
    private readonly Label _leadName = Word();

    /// <summary>The opposing side's count.</summary>
    private readonly Label _opposingCount = Count();

    /// <summary>The opposing side's name.</summary>
    private readonly Label _opposingName = Word();

    /// <summary>The caption between the counts.</summary>
    private readonly Label _caption = new() { Text = BattleHeaderModel.ForceBarCaption.ToUpperInvariant(), HorizontalAlignment = HorizontalAlignment.Center, SizeFlagsHorizontal = SizeFlags.ExpandFill };

    /// <summary>The dot before the opposing name.</summary>
    private readonly ColorRect _dot = new() { CustomMinimumSize = new Vector2(8f, 8f), SizeFlagsVertical = SizeFlags.ShrinkCenter };

    /// <summary>The track and the fill.</summary>
    private readonly Control _track = new() { CustomMinimumSize = new Vector2(0f, 8f) };

    /// <summary>The lead's color.</summary>
    private Color _leadColor;

    /// <summary>The opposing side's color.</summary>
    private Color _opposingColor;

    /// <summary>The lead's share of the bar.</summary>
    private double _share;

    /// <summary>Makes the bar's labels and track.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the three rows once.</para>
    /// <para>When to use: By the header.</para>
    /// <para>Expected outcome: An empty bar with its tip.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BattleForceBar()
    {
        Name = "ForceBar";
        AddThemeConstantOverride("separation", 5);
        this.SetTip(ControlTipKind.BattleForceBar);
        _caption.AddThemeFontSizeOverride("font_size", 10);
        _caption.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        _caption.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
        var labels = new HBoxContainer();
        labels.AddThemeConstantOverride("separation", 8);
        var left = new HBoxContainer();
        left.AddThemeConstantOverride("separation", 5);
        left.AddChild(_leadCount);
        left.AddChild(_leadName);
        var right = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End };
        right.AddThemeConstantOverride("separation", 5);
        right.AddChild(_dot);
        right.AddChild(_opposingName);
        right.AddChild(_opposingCount);
        labels.AddChild(left);
        labels.AddChild(_caption);
        labels.AddChild(right);
        AddChild(labels);
        AddChild(_track);
        _track.Draw += DrawTrack;
    }

    /// <summary>Shows a model.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the words, the counts, the colors and the share, and fits the bar to the window.</para>
    /// <para>When to use: Whenever the header changes.</para>
    /// <para>Expected outcome: The bar follows the model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The header's model.</param>
    public void Show(BattleHeaderModel model)
    {
        _leadCount.Text = model.LeadCount;
        _leadName.Text = model.LeadName;
        _opposingCount.Text = model.OpposingCount;
        _opposingName.Text = model.OpposingName;
        _leadColor = ChromeTheme.ToColor(SeatPalettes.Of(model.Lead).Bar);
        _opposingColor = ChromeTheme.ToColor(SeatPalettes.Of(model.Opposing).Bar);
        _dot.Color = _opposingColor;
        _share = model.LeadShare;
        bool narrow = GetViewport() is { } viewport && viewport.GetVisibleRect().Size.X <= NarrowWindow;
        _leadName.Visible = !narrow;
        _opposingName.Visible = !narrow;
        _caption.Visible = !narrow;
        CustomMinimumSize = new Vector2(narrow ? NarrowWidth : WideWidth, 0f);
        _track.QueueRedraw();
    }

    /// <summary>Draws the track and the lead's fill.</summary>
    private void DrawTrack()
    {
        Vector2 size = _track.Size;
        var track = new StyleBoxFlat { BgColor = _opposingColor, BorderColor = new Color(1f, 1f, 1f, 0.12f) };
        track.SetBorderWidthAll(1);
        track.SetCornerRadiusAll(4);
        _track.DrawStyleBox(track, new Rect2(Vector2.Zero, size));
        float width = (float)(size.X * _share);
        if (width <= 0f)
        {
            return;
        }

        var fill = new StyleBoxFlat { BgColor = _leadColor };
        fill.CornerRadiusTopLeft = 4;
        fill.CornerRadiusBottomLeft = 4;
        bool whole = _share >= 1.0;
        if (whole)
        {
            fill.SetCornerRadiusAll(4);
        }

        _track.DrawStyleBox(fill, new Rect2(Vector2.Zero, new Vector2(width, size.Y)));
        if (!whole)
        {
            _track.DrawRect(new Rect2(width - 2f, 0f, 2f, size.Y), ChromeTheme.ToColor(ChromeColors.Text));
        }
    }

    /// <summary>Makes a count label.</summary>
    private static Label Count()
    {
        var label = new Label();
        label.AddThemeFontSizeOverride("font_size", 13);
        label.AddThemeFontOverride("font", ChromeTheme.SemiBold);
        return label;
    }

    /// <summary>Makes a name label.</summary>
    private static Label Word()
    {
        var label = new Label();
        label.AddThemeFontSizeOverride("font_size", 11);
        label.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.MutedText));
        return label;
    }
}
