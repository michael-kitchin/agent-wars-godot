using AgentWars.Core.Commanders;
using AgentWars.Core.Edits;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Playback;
using AgentWars.Presentation.Tests.Board;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Playback;

/// <summary>Plays real turns and checks the script's two ends.</summary>
/// <remarks>
/// <para>Purpose: The script must start from the board before and end on the board after, for every seat, whatever the turn held.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class RealTurnPlaybackTests
{
    /// <summary>The loaded maps.</summary>
    private readonly MapFixture _maps;

    /// <summary>Creates the tests with the shared maps.</summary>
    /// <remarks>
    /// <para>Purpose: Loading a map is slow.</para>
    /// <para>When to use: By the test runner.</para>
    /// <para>Expected outcome: A test object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="maps">The shared maps.</param>
    public RealTurnPlaybackTests(MapFixture maps) => _maps = maps;

    /// <summary>Lists what a board draws, as comparable values.</summary>
    /// <remarks>
    /// <para>Purpose: Compares the script's piles with a board.</para>
    /// <para>When to use: By the test.</para>
    /// <para>Expected outcome: Sorted tuples of unit, hex and owner.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="piles">The piles.</param>
    private static List<string> Flatten(IEnumerable<UnitPile> piles) =>
        [.. piles.SelectMany(pile => pile.Units).Select(unit => $"{unit.Id}|{unit.Cell}|{unit.Owner.Seat?.Number}").Order(StringComparer.Ordinal)];

    /// <summary>Several turns of a fogged three-sided match play from the board before to the board after.</summary>
    /// <remarks>
    /// <para>Purpose: At time 0 the script shows the board before and at its end the board after, for each seat.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Equal boards at both ends of every playback that has content, and at least one that does.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ScriptsStartAndEndOnTheBoards()
    {
        GameMap map = _maps.Map("western_europe");
        MatchState state = OpeningMatch.Start(map, true, SeatKind.Ai, SeatKind.Ai, SeatKind.Ai);
        var random = new SeededRandomSources();
        int withContent = 0;
        for (int turn = 0; turn < 8 && state.Seats.Count(seat => seat.IsActive) > 1; turn++)
        {
            Dictionary<SeatId, OrderSet> orders = [];
            foreach (MatchSeat seat in state.Seats.Where(candidate => candidate.IsActive))
            {
                CommanderPlan plan = ScriptedPlay.Plan(MatchViewProjection.For(map, state, seat.Id), map);
                state = plan.Edits.Aggregate(state, (edited, edit) => SeatEdits.Apply(map, edited, seat.Id, edit).State);
                orders[seat.Id] = plan.Orders;
            }

            Dictionary<SeatId, MapBoard> before = state.Seats.Where(seat => seat.IsActive).ToDictionary(seat => seat.Id, seat => MapBoard.Create(map, MatchViewProjection.For(map, state, seat.Id), seat.Id));
            TurnResult result = StrategicTurn.Resolve(state, map, orders, random);
            foreach (SeatPlayback row in result.Playbacks)
            {
                MapBoard after = MapBoard.Create(map, MatchViewProjection.For(map, result.State, row.Seat), row.Seat);
                var script = PlaybackScript.Create(before[row.Seat], after, row.Playback);
                Assert.Equal(Flatten(before[row.Seat].Piles), Flatten(script.At(0).Piles.Concat([]).Concat(script.At(0).Movers.Select(m => new UnitPile(m.Unit.Cell, [m.Unit])))));
                if (!script.HasContent)
                {
                    continue;
                }

                withContent++;
                Assert.Equal(Flatten(after.Piles), Flatten(script.At(script.TotalMs).Piles));
                Assert.Empty(script.At(script.TotalMs).Movers);
            }

            state = result.State;
        }

        Assert.True(withContent > 0);
    }
}
