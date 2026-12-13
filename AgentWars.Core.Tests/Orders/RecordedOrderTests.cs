using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Orders;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Tests.Movement;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Orders;

/// <summary>Replays the marches of the two recorded matches as standing orders.</summary>
/// <remarks>
/// <para>Purpose: Checks that every recorded march becomes a standing order that gives a move along the recorded path.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RecordedOrderTests
{
    /// <summary>The names of the two recordings.</summary>
    /// <remarks>
    /// <para>Purpose: Runs the same check on both recorded matches.</para>
    /// <para>When to use: As the data of the theory below.</para>
    /// <para>Expected outcome: The fog-off and the fog-on recording.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static TheoryData<string> Recordings => ["fog-off", "fog-on"];

    /// <summary>Every recorded march gives a move along its recorded path.</summary>
    /// <remarks>
    /// <para>Purpose: Gives each unit in a turn's marches its march order in the planning state, follows the orders of each seat, and checks that every order gives a move to a hex of the recorded path and stays en route. The recorded moves are not compared, because a commander's own move replaces a generated one and weather shortens some.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Every march of every turn of both recordings gives a move on its path.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Theory]
    [MemberData(nameof(Recordings))]
    public void EveryRecordedMarchGivesAMoveOnItsPath(string name)
    {
        IReadOnlyList<RecordedTurn> turns = name == "fog-off" ? RecordedMatches.FogOff() : RecordedMatches.FogOn();
        List<string> differences = [];
        int count = 0;
        foreach (RecordedTurn turn in turns)
        {
            MatchState state = RecordedStates.Planning(turn);
            GameMap map = RecordedStates.MapOf(turn.Match.GetProperty("mapId").GetString() ?? string.Empty);
            int resolution = map.Profile.Resolutions.Strategic;
            Dictionary<UnitId, HexCell[]> paths = [];
            foreach (JsonElement march in turn.Result.GetProperty("marches").EnumerateArray())
            {
                UnitId unit = UnitId.TryParse(march.GetProperty("unit").GetString())!.Value;
                HexCell[] path = [.. march.GetProperty("path").EnumerateArray().Select(point => HexGrid.CellAt(new LatLng(point[0].GetDouble(), point[1].GetDouble()), resolution))];
                MatchUnit owner = state.Units.First(candidate => candidate.Id == unit);
                StateChange assigned = StandingOrderAssignment.Assign(map, state, owner.Owner, new StandingOrderRequest(unit, StandingOrderType.March) { Target = path[^1], AvoidsEnemies = march.GetProperty("avoidEnemies").ValueKind == JsonValueKind.True });
                if (assigned.State is null)
                {
                    differences.Add($"turn {turn.Turn} {unit}: refused: {assigned.Refusal}");
                    continue;
                }

                state = assigned.State;
                paths[unit] = path;
                count++;
            }

            foreach (Owner owner in paths.Keys.Select(unit => state.Units.First(candidate => candidate.Id == unit).Owner).Distinct())
            {
                GeneratedOrders generated = StandingOrderActions.Generate(map, state, owner);
                foreach (UnitId unit in paths.Keys.Where(unit => state.StandingOrders[unit].Owner == owner))
                {
                    UnitMove[] moves = [.. generated.Orders.Moves.Where(move => move.Unit == unit)];
                    if (moves.Length != 1 || !paths[unit].Contains(moves[0].To) || generated.State.StandingOrders[unit].Status != StandingOrderStatus.EnRoute)
                    {
                        differences.Add($"turn {turn.Turn} {unit}: {moves.Length} moves, status {generated.State.StandingOrders.GetValueOrDefault(unit)?.Status}");
                    }
                }
            }
        }

        Assert.Equal(name == "fog-off" ? 745 : 692, count);
        Assert.True(differences.Count == 0, $"{name}: {differences.Count} differences. First: " + string.Join("; ", differences.Take(5)));
    }
}
