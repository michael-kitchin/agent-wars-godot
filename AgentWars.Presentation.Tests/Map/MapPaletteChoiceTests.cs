using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Tests.Map;

/// <summary>Checks the holder of the map palette.</summary>
/// <remarks>
/// <para>Purpose: The statics of the map read one palette that stays put while a match is on screen, so the holder must give the default before anything is applied, keep a request apart from the palette in force, and put the request in force only when told.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Every test passes. Each test makes its own holder and never touches the program's one.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MapPaletteChoiceTests
{
    /// <summary>Before anything is applied the holder gives the default palette.</summary>
    /// <remarks>
    /// <para>Purpose: Tests and tools that never choose get the default colors.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The default palette.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BeforeAnythingIsAppliedThePaletteIsTheDefault() => Assert.Same(MapPalettes.Default, new MapPaletteChoice().Palette);

    /// <summary>A request changes nothing until it is applied.</summary>
    /// <remarks>
    /// <para>Purpose: A palette picked in Settings must not recolor the map of a match that is on screen.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The palette in force stays the same after a request, and is the requested one after an apply that reports the change.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARequestTakesForceOnlyWhenApplied()
    {
        var choice = new MapPaletteChoice();
        choice.Request(MapPalettes.Classic);
        Assert.Same(MapPalettes.Default, choice.Palette);

        Assert.True(choice.Apply());
        Assert.Same(MapPalettes.Classic, choice.Palette);

        choice.Request(MapPalettes.Calm);
        Assert.Same(MapPalettes.Classic, choice.Palette);
        Assert.True(choice.Apply());
        Assert.Same(MapPalettes.Calm, choice.Palette);
    }

    /// <summary>Applying with nothing new changes nothing.</summary>
    /// <remarks>
    /// <para>Purpose: Each map load applies, and a load with the same palette must not look like a change.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: False for a repeat and for an apply with no request, and the default stays in force.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ApplyingTheSamePaletteAgainIsNoChange()
    {
        var choice = new MapPaletteChoice();
        Assert.False(choice.Apply());
        Assert.Same(MapPalettes.Default, choice.Palette);

        choice.Request(MapPalettes.Calm);
        Assert.True(choice.Apply());
        Assert.False(choice.Apply());
    }

    /// <summary>No palette cannot be requested.</summary>
    /// <remarks>
    /// <para>Purpose: A null request would hide a bug in the caller.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: An argument null exception.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NoPaletteIsRefused() => Assert.Throws<ArgumentNullException>(() => new MapPaletteChoice().Request(null!));
}
