using AgentWars.Presentation.Map;

namespace AgentWars.Presentation.Tests.Map;

/// <summary>Checks the holder of the map palette.</summary>
/// <remarks>
/// <para>Purpose: The statics of the map read one palette that stays put while a match is on screen, so the holder must give the default before anything is applied, put a pick in force at once, and hold a pick back while a load runs.</para>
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

    /// <summary>A request takes force at once and raises the event once.</summary>
    /// <remarks>
    /// <para>Purpose: A palette picked in Settings recolors the map on screen at once.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The requested palette is in force, one event per change, and none for the same palette.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARequestTakesForceAtOnceAndRaisesOnce()
    {
        var choice = new MapPaletteChoice();
        var seen = new List<MapPalette>();
        choice.Changed += seen.Add;
        choice.Request(MapPalettes.Classic);
        choice.Request(MapPalettes.Classic);
        Assert.Same(MapPalettes.Classic, choice.Palette);
        choice.Request(MapPalettes.Calm);
        Assert.Equal([MapPalettes.Classic, MapPalettes.Calm], seen);
    }

    /// <summary>The default needs no event the first time.</summary>
    /// <remarks>
    /// <para>Purpose: Asking for the palette that is already drawn is no change.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No event for the default, and false from an apply with no request.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AskingForThePaletteInForceIsNoChange()
    {
        var choice = new MapPaletteChoice();
        int raised = 0;
        choice.Changed += _ => raised++;
        Assert.False(choice.Apply());
        choice.Request(MapPalettes.Default);
        Assert.Equal(0, raised);
        Assert.Same(MapPalettes.Default, choice.Palette);
    }

    /// <summary>A pick during a load waits for the load to end.</summary>
    /// <remarks>
    /// <para>Purpose: A load must not draw half in the old colors and half in the new.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The palette stays while any load runs, and the last load's end applies it with one event.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APickDuringALoadWaitsForTheEnd()
    {
        var choice = new MapPaletteChoice();
        int raised = 0;
        choice.Changed += _ => raised++;
        IDisposable first = choice.HoldForLoad();
        IDisposable second = choice.HoldForLoad();
        choice.Request(MapPalettes.Calm);
        Assert.Same(MapPalettes.Default, choice.Palette);
        first.Dispose();
        first.Dispose();
        Assert.Same(MapPalettes.Default, choice.Palette);
        second.Dispose();
        Assert.Same(MapPalettes.Calm, choice.Palette);
        Assert.Equal(1, raised);
    }

    /// <summary>A load with no pick raises nothing.</summary>
    /// <remarks>
    /// <para>Purpose: Each map load holds, and a load alone must not look like a change.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: No event.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALoadAloneRaisesNothing()
    {
        var choice = new MapPaletteChoice();
        int raised = 0;
        choice.Changed += _ => raised++;
        choice.HoldForLoad().Dispose();
        Assert.Equal(0, raised);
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

    /// <summary>A pick while a load on another thread holds waits for the load, whichever thread asks first.</summary>
    /// <remarks>
    /// <para>Purpose: The check and the change share one lock, so no pick can land between a hold and the load that reads the palette.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: While the hold lives, the palette in force never changes. The last pick takes force when it ends.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task APickNeverLandsInsideAHeldLoad()
    {
        var choice = new MapPaletteChoice();
        MapPalette other = MapPalettes.All.First(palette => !ReferenceEquals(palette, MapPalettes.Default));
        IDisposable hold = await Task.Run(choice.HoldForLoad);
        MapPalette during = choice.Palette;
        await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(() => choice.Request(other))));
        Assert.Same(during, choice.Palette);
        hold.Dispose();
        Assert.Same(other, choice.Palette);
    }
}
