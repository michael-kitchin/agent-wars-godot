using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;
using AgentWars.Presentation.Playback;

namespace AgentWars.Presentation.Tests.Playback;

/// <summary>Tests the timing of the stages of a playback.</summary>
/// <remarks>
/// <para>Purpose: A stage with nothing to show must take no time, and the others take 1,500 ms each in order.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class PlaybackPhaseTests
{
    /// <summary>A hex to point rows at.</summary>
    private static readonly HexCell Hex = HexCell.Parse("831f24fffffffff");

    /// <summary>An empty playback takes no time.</summary>
    /// <remarks>
    /// <para>Purpose: A playback never starts when it has nothing to show.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: A total of zero.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void NothingToShowTakesNoTime() => Assert.Equal(0, new PlaybackPhase(new TurnPlayback(1)).TotalMs);

    /// <summary>Only the stages with rows take time, in order.</summary>
    /// <remarks>
    /// <para>Purpose: A march and a melee loss take two stages. The reference also played the ranged casualty stage for a melee loss when no ranged loss happened, 1.5 seconds of nothing, and the port leaves it out.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The ranged casualty stage has no length, movement runs from 0 to 1,500 and the melee casualty stage to 3,000.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyStagesWithRowsTakeTime()
    {
        UnitId unit = new(new SideCode(SeatKind.Ai, 1), UnitType.Infantry, 1);
        Owner owner = Owner.Of(new SeatId(1));
        var playback = new TurnPlayback(1)
        {
            Moves = [new PlaybackMove(unit, owner, Hex, Hex, [])],
            Losses = [new PlaybackLoss(PlaybackStage.Melee, unit, owner, Hex)],
        };
        var phase = new PlaybackPhase(playback);
        Assert.Equal(0, phase.RangedCasualtyStart);
        Assert.Equal(0, phase.MovementStart);
        Assert.Equal(1500, phase.MovementEnd);
        Assert.Equal(1500, phase.MeleeCasualtyStart);
        Assert.Equal(3000, phase.TotalMs);
        Assert.Equal(3000, phase.LossEnd(PlaybackStage.Melee));
        Assert.Equal(1500, phase.LossEnd(PlaybackStage.Movement));
    }

    /// <summary>Progress runs from 0 to 1 inside a stage.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>progressAtStage</c>.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: 0 before, a fraction inside, 1 after and 1 for a stage of no length.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ProgressRunsAcrossAStage()
    {
        Assert.Equal(0, PlaybackPhase.Progress(50, 100, 200));
        Assert.Equal(0.25, PlaybackPhase.Progress(125, 100, 200));
        Assert.Equal(1, PlaybackPhase.Progress(200, 100, 200));
        Assert.Equal(1, PlaybackPhase.Progress(300, 100, 100));
    }
}
