using AgentWars.Godot.Chrome.Progress;
using AgentWars.Presentation.Map;
using AgentWars.Presentation.Progress;
using AgentWars.Presentation.Splash;
using AgentWars.Presentation.Style;
using Godot;

namespace AgentWars.Godot.Chrome;

/// <summary>The startup splash's picture: the logo, the subtitle and the progress bar on a solid ground.</summary>
/// <remarks>
/// <para>Purpose: Fills the window and takes the mouse, so nothing behind it can be clicked or scrolled.</para>
/// <para>When to use: One inside the startup splash layer.</para>
/// <para>Expected outcome: A centered column over the ground, and a bar that <see cref="SetFraction"/> moves.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed partial class SplashScreen : Control
{
    /// <summary>The side of the square that holds the logo, in pixels.</summary>
    private const float LogoSide = 360f;

    /// <summary>The progress bar.</summary>
    private readonly WorkBar _bar = new(320f, 8f) { SizeFlagsHorizontal = SizeFlags.ShrinkCenter };

    /// <summary>Builds the screen.</summary>
    /// <remarks>
    /// <para>Purpose: Draws the ground, then the logo, the subtitle and the bar.</para>
    /// <para>When to use: Once, by the startup splash.</para>
    /// <para>Expected outcome: A screen ready to add to the tree.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="subtitle">The line under the logo.</param>
    public SplashScreen(string subtitle)
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;
        MouseForcePassScrollEvents = false;
        var ground = new ColorRect { Color = ChromeTheme.ToColor(RgbColor.FromHex(SplashModel.BackgroundHex)), MouseFilter = MouseFilterEnum.Stop, MouseForcePassScrollEvents = false };
        ground.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(ground);
        var center = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var column = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        column.AddThemeConstantOverride("separation", 0);
        column.AddChild(Logo());
        column.AddChild(new Control { CustomMinimumSize = new Vector2(0f, 24f), MouseFilter = MouseFilterEnum.Ignore });
        column.AddChild(Subtitle(subtitle));
        column.AddChild(new Control { CustomMinimumSize = new Vector2(0f, 20f), MouseFilter = MouseFilterEnum.Ignore });
        column.AddChild(_bar);
        center.AddChild(column);
        AddChild(center);
    }

    /// <summary>Moves the bar.</summary>
    /// <remarks>
    /// <para>Purpose: Shows how much of the startup work is done.</para>
    /// <para>When to use: Each frame by the splash.</para>
    /// <para>Expected outcome: The bar is filled to the fraction, from the first call.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fraction">The fraction from 0 to 1.</param>
    public void SetFraction(double fraction) => _bar.Show(new ProgressLook(ProgressKind.Bar, fraction));

    /// <summary>Makes the square that shows the 3D logo.</summary>
    /// <remarks>
    /// <para>Purpose: The container stretches the viewport to its own size.</para>
    /// <para>When to use: While the screen is built.</para>
    /// <para>Expected outcome: A centered square.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <returns>The container.</returns>
    private static SubViewportContainer Logo()
    {
        var container = new SubViewportContainer
        {
            Stretch = true,
            CustomMinimumSize = new Vector2(LogoSide, LogoSide),
            SizeFlagsHorizontal = SizeFlags.ShrinkCenter,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        container.AddChild(new SplashLogo());
        return container;
    }

    /// <summary>Makes the line under the logo, spaced out.</summary>
    /// <remarks>
    /// <para>Purpose: The same family as the title screen's name and buttons, with letter spacing.</para>
    /// <para>When to use: While the screen is built.</para>
    /// <para>Expected outcome: A centered label.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The line.</param>
    /// <returns>The label.</returns>
    private static Label Subtitle(string text)
    {
        var label = new Label { Text = text, HorizontalAlignment = HorizontalAlignment.Center };
        label.AddThemeFontOverride("font", new FontVariation { BaseFont = ChromeTheme.SemiBold, SpacingGlyph = 4 });
        label.AddThemeFontSizeOverride("font_size", 20);
        label.AddThemeColorOverride("font_color", ChromeTheme.ToColor(ChromeColors.Text));
        return label;
    }
}
