using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.Views;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Tests.Board;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Panels;

/// <summary>Checks the seat chips of a match between several people.</summary>
/// <remarks>
/// <para>Purpose: Checks the seat chips of a match between several people.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Every test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TopBarSeveralHumansTests : IClassFixture<MapFixture>
{
    /// <summary>The maps the tests draw on.</summary>
    private readonly MapFixture _maps;

    /// <summary>Takes the shared maps.</summary>
    /// <remarks>
    /// <para>Purpose: A map loads once for all tests.</para>
    /// <para>When to use: By the test framework.</para>
    /// <para>Expected outcome: The fixture is kept.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="maps">The fixture.</param>
    public TopBarSeveralHumansTests(MapFixture maps) => _maps = maps;

    /// <summary>Builds the top bar of a three-seat opening with seat 1 as the viewer.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the tests to the readiness they set.</para>
    /// <para>When to use: By the tests of this class.</para>
    /// <para>Expected outcome: A model with one chip for each seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private TopBarModel Bar(params SeatReadiness[] seats)
    {
        GameMap map = _maps.Map("western_europe");
        MatchView view = OpeningMatch.ViewOf(map, OpeningMatch.Start(map, false, [.. seats.Select(seat => seat.Kind)]), 1);
        return TopBarModel.Create(map, view, seats, new SeatId(1), _ => 65);
    }

    /// <summary>A stand-in seat reads as playing, marked, and not as a human yet to press Ready.</summary>
    /// <remarks>
    /// <para>Purpose: A stand-in seat reads as playing, marked, and not as a human yet to press Ready.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStandInSeatIsAPersonsChipWithAMark()
    {
        TopBarModel bar = Bar(new(new SeatId(1), SeatKind.Human, false, false), new(new SeatId(2), SeatKind.Human, false, false) { IsStandIn = true }, new(new SeatId(3), SeatKind.Ai, true, false));
        TopBarChip chip = bar.Chips.Single(item => item.Seat.Number == 2);
        Assert.Equal(SeatStatusKind.StandIn, chip.Status);
        Assert.Equal("Stand-in playing", chip.StatusText);
        Assert.True(chip.IsStandIn);
        Assert.False(bar.Chips.Single(item => item.Seat.Number == 1).IsStandIn);
        Assert.Equal([false, true, true], bar.Chips.Select(item => item.IsAi));
        Assert.NotEqual(chip, chip with { IsAi = false });
    }

    /// <summary>Away and vacant chips have their words.</summary>
    /// <remarks>
    /// <para>Purpose: Away and vacant chips have their words.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAwaySeatAndAVacantSeatSayWhatTheirSidesDo()
    {
        TopBarModel bar = Bar(new(new SeatId(1), SeatKind.Human, false, false), new(new SeatId(2), SeatKind.Human, false, false) { Presence = SeatPresence.Away }, new(new SeatId(3), SeatKind.Human, false, false) { Presence = SeatPresence.Vacant });
        Assert.Equal(["Planning", "Away · standing orders", "Vacant seat"], bar.Chips.Select(chip => chip.StatusText));
        Assert.Equal([SeatStatusKind.Planning, SeatStatusKind.Away, SeatStatusKind.Vacant], bar.Chips.Select(chip => chip.Status));
    }

    /// <summary>A stand-in that has answered shows Ready.</summary>
    /// <remarks>
    /// <para>Purpose: A stand-in that has answered shows Ready.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AReadyStandInSeatReadsReady()
    {
        TopBarModel bar = Bar(new(new SeatId(1), SeatKind.Human, false, false), new(new SeatId(2), SeatKind.Human, true, false) { IsStandIn = true }, new(new SeatId(3), SeatKind.Ai, false, false));
        Assert.Equal(SeatStatusKind.Ready, bar.Chips.Single(chip => chip.Seat.Number == 2).Status);
    }

    /// <summary>With no absent seat and no stand-in the chips are as before.</summary>
    /// <remarks>
    /// <para>Purpose: With no absent seat and no stand-in the chips are as before.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The assertions hold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASoloMatchKeepsItsOldChips()
    {
        TopBarModel bar = Bar(new(new SeatId(1), SeatKind.Human, false, false), new(new SeatId(2), SeatKind.Ai, false, false), new(new SeatId(3), SeatKind.Ai, true, false));
        Assert.Equal(["Planning", "Thinking 1:05", "Ready"], bar.Chips.Select(chip => chip.StatusText));
        Assert.All(bar.Chips, chip => Assert.False(chip.IsStandIn));
    }
}
