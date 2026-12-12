using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Randomness;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Fog;

/// <summary>Replays the fog match that the reference recorded.</summary>
/// <remarks>
/// <para>Purpose: Checks what each seat knows while it plans, and what it holds after each of the 13 turns.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RecordedFogTests
{
    /// <summary>While the seats plan, what each seat can see, has explored and sees of other owners equals the recording.</summary>
    /// <remarks>
    /// <para>Purpose: Replays every turn of the fog match from the units planned and the intel held before the turn.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The visible hexes are the recorded visible ones, the explored hexes are all recorded ones, and the other owners' units are those in the recorded views.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WhatSeatsKnowWhilePlanningMatchesTheRecording()
    {
        foreach (RecordedTurn turn in RecordedMatches.FogOn())
        {
            MatchState state = RecordedStates.Planning(turn);
            foreach (JsonElement view in turn.Result.GetProperty("views").EnumerateArray())
            {
                MatchSeat seat = RecordedStates.SeatOf(turn, state, view[0].GetString() ?? string.Empty);
                SeatPerspective perspective = SeatPerspective.For(RecordedStates.MapOf("global"), state, seat.Id);
                JsonElement[] rows = [.. turn.HexIntelBefore.Where(row => row[0].GetString() == view[0].GetString())];
                string[] visible = [.. rows.Where(row => row[2].GetString() == "visible").Select(row => row[1].GetString() ?? string.Empty).Order(StringComparer.Ordinal)];
                string[] explored = [.. rows.Select(row => row[1].GetString() ?? string.Empty).Order(StringComparer.Ordinal)];
                string[] others = [.. view[1].EnumerateArray().Select(unit => unit.GetString() ?? string.Empty).Order(StringComparer.Ordinal)];
                Assert.Equal(visible, perspective.Visible.Select(cell => cell.ToString()).Order(StringComparer.Ordinal).ToArray());
                Assert.Equal(explored, perspective.Explored.Select(cell => cell.ToString()).Order(StringComparer.Ordinal).ToArray());
                Assert.Equal(others, perspective.Units.Where(unit => unit.Owner.Seat != seat.Id).Select(unit => unit.Id.ToString()).Order(StringComparer.Ordinal).ToArray());
            }
        }
    }

    /// <summary>The refresh after a turn gives exactly the recorded hex intel and unit intel.</summary>
    /// <remarks>
    /// <para>Purpose: Replays every turn of the fog match: the units that stand after combat and formation, the hexes crossed by the moves, and the intel held before.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The hex rows and the unit rows after the refresh equal hexIntelAfter and unitIntelAfter.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void IntelAfterEachTurnMatchesTheRecording()
    {
        foreach (RecordedTurn turn in RecordedMatches.FogOn())
        {
            MatchState planning = RecordedStates.Planning(turn);
            GameMap map = RecordedStates.MapOf("global");
            MatchState start = RecordedStates.Start(turn);
            MatchUnit[] before = [.. turn.Result.GetProperty("units").EnumerateArray().Select(row => RecordedStates.UnitOf(turn, start, row))];
            UnitMove[] moves = [.. turn.Result.GetProperty("moves").EnumerateArray().Select(row => new UnitMove(UnitId.TryParse(row[0].GetString())!.Value, HexCell.Parse(row[3].GetString() ?? string.Empty)))];
            IReadOnlyDictionary<Owner, ImmutableSortedSet<HexCell>> traversed = Traversal.Collect(map.Hexes.Keys.ToHashSet(), before, moves);
            MatchUnit[] after =
            [
                .. turn.Result.GetProperty("occupants").EnumerateArray().Concat(turn.Result.GetProperty("formed").EnumerateArray()).Select(row => RecordedStates.UnitOf(turn, start, row)),
            ];
            MatchState next = IntelRefresh.Apply(map, planning with { TurnNumber = turn.Turn + 1, Units = [.. after] }, traversed);
            string[] seatNames = [.. turn.Match.GetProperty("seats").EnumerateArray().Select(seat => seat[0].GetString() ?? string.Empty)];
            string[] hexes = [.. next.Seats.SelectMany((seat, index) => seat.Intel.Hexes.Select(pair => $"{seatNames[index]}|{pair.Key}|{(pair.Value.IsVisible ? "visible" : "stale")}|{pair.Value.LastSeenTurn}")).Order(StringComparer.Ordinal)];
            string[] units = [.. next.Seats.SelectMany((seat, index) => seat.Intel.Units.Values.Select(intel => $"{seatNames[index]}|{intel.Unit}|{intel.Cell}|{(intel.IsCurrent ? "current" : "stale")}|{intel.LastSeenTurn}|{intel.StaleUntilTurn}")).Order(StringComparer.Ordinal)];
            Assert.Equal([.. turn.Result.GetProperty("hexIntelAfter").EnumerateArray().Select(row => $"{row[0].GetString()}|{row[1].GetString()}|{row[2].GetString()}|{row[3].GetInt32()}").Order(StringComparer.Ordinal)], hexes);
            Assert.Equal([.. turn.Result.GetProperty("unitIntelAfter").EnumerateArray().Select(row => $"{row[0].GetString()}|{row[1].GetString()}|{row[2].GetString()}|{row[3].GetString()}|{row[4].GetInt32()}|{row[5].GetInt32()}").Order(StringComparer.Ordinal)], units);
        }
    }
}
