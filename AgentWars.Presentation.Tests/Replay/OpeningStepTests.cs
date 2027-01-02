using System.Collections.Immutable;
using AgentWars.Core.Timelines;
using AgentWars.Presentation.Replay;

namespace AgentWars.Presentation.Tests.Replay;

/// <summary>Tests the step on which a playback opens.</summary>
/// <remarks>
/// <para>Purpose: Fixes where playback starts from the world map, from a battle and over a finished match.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class OpeningStepTests
{
    /// <summary>A turn, a second turn, and a marker battle of two beats after it.</summary>
    private static readonly ImmutableArray<TimelineStep> Steps = [new(1, null, 0), new(2, null, 0), new(2, "a", 1), new(2, "a", 2)];

    /// <summary>The world map opens on the newest turn, a finished match on the last step, and a battle on its beat.</summary>
    [Fact]
    public void PlaybackOpensWherePlayerIs()
    {
        Assert.Equal(1, OpeningStep.Of(Steps, null, 0, isFinished: false));
        Assert.Equal(3, OpeningStep.Of(Steps, null, 0, isFinished: true));
        Assert.Equal(2, OpeningStep.Of(Steps, "a", 1, isFinished: false));
        Assert.Equal(3, OpeningStep.Of(Steps, "a", 3, isFinished: false));
        Assert.Equal(1, OpeningStep.Of(Steps, "b", 1, isFinished: false));
    }

    /// <summary>A recording opens on the named turn's own step, and on the last step when it names none or a turn that it lacks.</summary>
    /// <remarks>
    /// <para>Purpose: The launch option still names a turn when battles are steps too.</para>
    /// <para>When to use: Run it after a change to the opening step.</para>
    /// <para>Expected outcome: The turn's step, also after a battle that comes before it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turn">The turn asked for, or null.</param>
    /// <param name="expected">The place in the list.</param>
    [Theory]
    [InlineData(1, 0)]
    [InlineData(2, 3)]
    [InlineData(null, 6)]
    [InlineData(9, 6)]
    public void ARecordingOpensOnTheNamedTurn(int? turn, int expected)
    {
        ImmutableArray<TimelineStep> steps =
        [
            new(1, null, 0), new(2, "a", 1), new(2, "a", 2), new(2, null, 0), new(2, "b", 1), new(3, null, 0), new(4, "c", 1),
        ];

        Assert.Equal(expected, OpeningStep.OfTurn(steps, turn));
    }
}
