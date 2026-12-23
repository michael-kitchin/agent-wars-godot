using AgentWars.Presentation.Progress;

namespace AgentWars.Presentation.Tests.Progress;

/// <summary>Tests the weights of a load's steps.</summary>
/// <remarks>
/// <para>Purpose: Proves the overall fraction never goes back and reaches 1 at the end, for every kind of load.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class LoadStepsTests
{
    /// <summary>The steps of each kind in order, with the fraction at the start of each growing and ending at 1.</summary>
    [Theory]
    [InlineData(LoadKind.Match, new[] { "Reading the map data", "Building the terrain", "Starting the match" })]
    [InlineData(LoadKind.SavedGame, new[] { "Reading the saved game", "Opening the saved game", "Reading the map data", "Building the terrain", "Starting the match" })]
    [InlineData(LoadKind.Recording, new[] { "Reading the recording", "Reading the first turn" })]
    public void TheFractionNeverGoesBackAndEndsAtOne(LoadKind kind, string[] steps)
    {
        double previous = -1.0;
        foreach (string step in steps)
        {
            double start = LoadSteps.Fraction(kind, step)!.Value;
            double end = LoadSteps.Fraction(kind, step, 1.0)!.Value;
            Assert.True(start > previous - 1e-9, step);
            Assert.True(end >= start);
            previous = end;
        }

        Assert.Equal(1.0, previous, 6);
        Assert.Equal(1.0, LoadSteps.Fraction(kind, LoadSteps.Done));
    }

    /// <summary>The first step starts at 0, and a step that the load does not know gives no fraction.</summary>
    [Fact]
    public void TheFirstStepStartsAtZeroAndAnUnknownStepHasNoFraction()
    {
        Assert.Equal(0.0, LoadSteps.Fraction(LoadKind.Match, "Reading the map data"));
        Assert.Null(LoadSteps.Fraction(LoadKind.Match, "Something else"));
        Assert.Null(LoadSteps.Fraction(LoadKind.Match, "the match"));
    }

    /// <summary>An amount within a step that is not a number counts as none of the step.</summary>
    [Fact]
    public void ANotANumberAmountCountsAsTheStepsStart() =>
        Assert.Equal(LoadSteps.Fraction(LoadKind.Match, "Reading the map data"), LoadSteps.Fraction(LoadKind.Match, "Reading the map data", double.NaN));
}
