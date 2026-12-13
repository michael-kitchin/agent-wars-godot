using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Views;

namespace AgentWars.Core.Tests.Views;

/// <summary>Compares the views of the recorded match with fog to the views the port builds.</summary>
/// <remarks>
/// <para>Purpose: Each of the 52 recorded views (four seats on 13 turns) lists the units of other owners the seat was shown, and the recorded intel tables say what it had explored. The port's view must hold the same units and the same intel.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Same units, same hex intel and unit intel, and the controllers the user decided on. The user decided that every seat learns the controller of each hex it has explored, so a view has a controller exactly where the seat has explored the hex, controls it, or the hex is in a home region. The recorded views hold every controller on the map, 10984 entries in all, and the port's views hold 9980 of them with the recorded controller and leave out the 1004 that belong to hexes the seat has not explored. That is the decision and not a fault of the port.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RecordedViewTests
{
    /// <summary>Compares every recorded view.</summary>
    /// <remarks>
    /// <para>Purpose: Units of other owners, hex intel, unit intel and controllers.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No difference.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void EveryRecordedViewMatchesTheProjection()
    {
        GameMap map = RecordedStates.MapOf("global");
        int views = 0;
        int recordedControllers = 0;
        int projectedControllers = 0;
        foreach (RecordedTurn turn in RecordedMatches.FogOn())
        {
            MatchState planning = RecordedStates.Planning(turn);
            string[] names = [.. turn.Match.GetProperty("seats").EnumerateArray().Select(seat => seat[0].GetString() ?? string.Empty)];
            Dictionary<string, Owner> owners = names.Select((name, index) => (name, owner: Owner.Of(planning.Seats[index].Id))).ToDictionary(pair => pair.name, pair => pair.owner);
            owners["neutral"] = Owner.Neutral;
            Dictionary<HexCell, Owner> control = turn.Result.GetProperty("control").EnumerateArray().ToDictionary(row => HexCell.Parse(row[0].GetString() ?? string.Empty), row => owners[row[1].GetString() ?? string.Empty]);
            MatchState state = planning with { Control = control.ToImmutableSortedDictionary() };
            foreach (JsonElement recorded in turn.Result.GetProperty("views").EnumerateArray())
            {
                views++;
                string name = recorded[0].GetString() ?? string.Empty;
                MatchView view = MatchViewProjection.For(map, state, RecordedStates.SeatOf(turn, state, name).Id);
                string label = $"turn {turn.Turn} {name}";
                Assert.True(
                    recorded[1].EnumerateArray().Select(unit => unit.GetString() ?? string.Empty).Order(StringComparer.Ordinal).SequenceEqual(view.OtherUnits.Select(unit => unit.Id.ToString()).Order(StringComparer.Ordinal), StringComparer.Ordinal),
                    $"{label}: other units differ");
                Assert.Equal(
                    [.. turn.HexIntelBefore.Where(row => row[0].GetString() == name).Select(row => $"{row[1].GetString()}|{row[2].GetString()}|{row[3].GetInt32()}").Order(StringComparer.Ordinal)],
                    [.. view.HexSightings.Select(row => $"{row.Cell}|{(row.IsVisible ? "visible" : "stale")}|{row.LastSeenTurn}").Order(StringComparer.Ordinal)]);
                Assert.Equal(
                    [.. RecordedStates.UnitIntelBefore(turn).Where(row => row[0].GetString() == name).Select(row => $"{row[1].GetString()}|{row[2].GetString()}|{row[3].GetString()}|{row[4].GetInt32()}|{row[5].GetInt32()}").Order(StringComparer.Ordinal)],
                    [.. view.UnitSightings.Select(row => $"{row.Unit}|{row.Cell}|{(row.IsCurrent ? "current" : "stale")}|{row.LastSeenTurn}|{row.StaleUntilTurn}").Order(StringComparer.Ordinal)]);

                HashSet<HexCell> explored = [.. turn.HexIntelBefore.Where(row => row[0].GetString() == name).Select(row => HexCell.Parse(row[1].GetString() ?? string.Empty))];
                MatchSeat seat = state.Seats.First(candidate => candidate.Id == view.Seat);
                HashSet<HexCell> homes = [.. state.Seats.SelectMany(candidate => candidate.Home.Hexes)];
                Dictionary<HexCell, Owner> wanted = control.Where(pair => explored.Contains(pair.Key) || pair.Value == Owner.Of(seat.Id) || homes.Contains(pair.Key)).ToDictionary(pair => pair.Key, pair => pair.Value);
                Assert.True(wanted.Count == view.Controllers.Length && view.Controllers.All(row => wanted.GetValueOrDefault(row.Cell) == row.Owner), $"{label}: controllers differ");
                recordedControllers += control.Count;
                projectedControllers += view.Controllers.Length;
            }
        }

        Assert.Equal(52, views);
        Assert.Equal(10984, recordedControllers);
        Assert.Equal(9980, projectedControllers);
    }
}
