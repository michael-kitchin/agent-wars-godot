using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Tests.Map;

/// <summary>Checks the holder that fixes the map palette once.</summary>
/// <remarks>
/// <para>Purpose: The statics of the map read one palette that is chosen at the start, so the holder must give the current one before a choice, accept one choice, and refuse a change.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Every test passes. Each test makes its own holder and never touches the program's one.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MapPaletteChoiceTests
{
    /// <summary>Makes a palette that differs from the current one.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test choose something other than the default.</para>
    /// <para>When to use: By the tests below.</para>
    /// <para>Expected outcome: A copy of the current palette under another name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static MapPalette Other() => MapPalettes.Current with { Name = "other" };

    /// <summary>Before a choice the holder gives the current palette.</summary>
    /// <remarks>
    /// <para>Purpose: Tests and tools that never choose get today's colors.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The current palette.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BeforeAChoiceThePaletteIsTheCurrentOne() => Assert.Same(MapPalettes.Current, new MapPaletteChoice().Palette);

    /// <summary>A choice is kept, and the same palette again is accepted.</summary>
    /// <remarks>
    /// <para>Purpose: The client may name the palette it already runs with.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The chosen palette is read back, and choosing it again does not throw.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AChoiceIsKeptAndTheSamePaletteAgainIsAccepted()
    {
        var choice = new MapPaletteChoice();
        MapPalette other = Other();

        choice.Choose(other);
        choice.Choose(other);

        Assert.Same(other, choice.Palette);
    }

    /// <summary>A different palette cannot replace the one chosen or read.</summary>
    /// <remarks>
    /// <para>Purpose: The shaders and caches already hold the first palette's colors, so a later change would mix two palettes. The throw says that something drew before the choice.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: An invalid operation exception after a choice, and after a read of the default.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADifferentPaletteIsRefusedAfterAChoiceOrAFirstRead()
    {
        var chosen = new MapPaletteChoice();
        chosen.Choose(Other());
        var read = new MapPaletteChoice();
        _ = read.Palette;

        Assert.Throws<InvalidOperationException>(() => chosen.Choose(MapPalettes.Current));
        Assert.Throws<InvalidOperationException>(() => read.Choose(Other()));
        read.Choose(MapPalettes.Current);
        Assert.Throws<ArgumentNullException>(() => read.Choose(null!));
    }
}
