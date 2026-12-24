using AgentWars.Presentation.Names;

namespace AgentWars.Presentation.Tests.Names;

/// <summary>Tests the engine's sizes of a name.</summary>
/// <remarks>
/// <para>Purpose: A name is drawn at twice its size with a linear filter, and its spacing, halo and pixel size follow. The numbers are pinned here so that the layer cannot drift from the measurement that chose them.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class NameTextSizeTests
{
    /// <summary>The font size is twice the style's size</summary>
    /// <remarks>
    /// <para>Purpose: The measured best is a font at twice its size</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: 26 for the country size of 13, 39 for 19.5 and 33 for 16.5.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheFontSizeIsTwiceTheStylesSize()
    {
        Assert.Equal(26, NameTextSize.FontSize(PlaceNameRules.StyleForView(PlaceNameKind.Country, 5, false)));
        Assert.Equal(39, NameTextSize.FontSize(PlaceNameRules.StyleForView(PlaceNameKind.Country, 8, true)));
        Assert.Equal(33, NameTextSize.FontSize(new PlaceNameStyle(16.5, 600, false, 0, 2, false)));
    }

    /// <summary>The letter spacing is rounded at twice the size</summary>
    /// <remarks>
    /// <para>Purpose: The engine takes whole pixels, and rounding at the larger size halves the error</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Continent 13, country 6, state 1, ocean 7, large sea 1 and small water 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheLetterSpacingIsRoundedAtTwiceTheSize()
    {
        PlaceNameStyle Style(PlaceNameKind kind) => PlaceNameRules.StyleForView(kind, 3, false);
        Assert.Equal(13, NameTextSize.LetterSpacing(Style(PlaceNameKind.Continent)));
        Assert.Equal(3, NameTextSize.LetterSpacing(Style(PlaceNameKind.Country)));
        Assert.Equal(1, NameTextSize.LetterSpacing(Style(PlaceNameKind.State)));
        Assert.Equal(7, NameTextSize.LetterSpacing(Style(PlaceNameKind.Ocean)));
        Assert.Equal(1, NameTextSize.LetterSpacing(Style(PlaceNameKind.MajorWater)));
        Assert.Equal(1, NameTextSize.LetterSpacing(Style(PlaceNameKind.MinorWater)));
    }

    /// <summary>The outline is the halo width at twice the size</summary>
    /// <remarks>
    /// <para>Purpose: The halo of the reference is a stroke as wide as its width</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: 2 for a halo of 1 and 3 for a continent's 1.5.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheOutlineIsTheHaloWidthAtTwiceTheSize()
    {
        Assert.Equal(2, NameTextSize.Outline(PlaceNameRules.StyleForView(PlaceNameKind.Country, 5, false)));
        Assert.Equal(3, NameTextSize.Outline(PlaceNameRules.StyleForView(PlaceNameKind.Continent, 1, false)));
    }

    /// <summary>The pixel size covers half a screen pixel for each font pixel</summary>
    /// <remarks>
    /// <para>Purpose: A fixed size label with a font of twice the size</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: At 1080 pixels and 45 degrees it is 2 tan(22.5) / 1080 / 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ThePixelSizeCoversHalfAScreenPixelForEachFontPixel()
    {
        Assert.Equal(2.0 * Math.Tan(22.5 * Math.PI / 180.0) / 1080.0 / 2.0, NameTextSize.PixelSize(45, 1080), 12);
        Assert.Equal(NameTextSize.PixelSize(45, 1080) * 2.0, NameTextSize.PixelSize(45, 540), 12);
        Assert.Equal(24.0, NameTextSize.Offset(12));
    }
}
