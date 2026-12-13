using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Movement;

/// <summary>Checks that the port plans every recorded march over the same hexes.</summary>
/// <remarks>
/// <para>Purpose: Takes each march that the recorded commanders planned, avoids the units that stood on other hexes while they planned, and with fog on only those that the owner could see.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Every route has the recorded hexes. Turns are not compared, because weather slowed some armor and this test plans without weather.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class RecordedRouteTests
{
    /// <summary>The names of the two recordings.</summary>
    /// <remarks>
    /// <para>Purpose: Feeds the theory with one case for each recording.</para>
    /// <para>When to use: By the theory.</para>
    /// <para>Expected outcome: <c>fog-off</c> and <c>fog-on</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static TheoryData<string> Recordings => ["fog-off", "fog-on"];

    /// <summary>Checks the marches of one recording.</summary>
    /// <remarks>
    /// <para>Purpose: Plans each recorded march and lists the first ones whose hexes differ.</para>
    /// <para>When to use: One case for each recording.</para>
    /// <para>Expected outcome: 745 marches without fog and 692 with fog, all equal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The recording name.</param>
    [Theory]
    [MemberData(nameof(Recordings))]
    public void EveryRecordedMarchHasTheRecordedHexes(string name)
    {
        IReadOnlyList<RecordedTurn> turns = name == "fog-off" ? RecordedMatches.FogOff() : RecordedMatches.FogOn();
        GameMap map = GameMapLoader.Load(PackFolder.Root(), turns[0].Match.GetProperty("mapId").GetString() ?? "");
        int resolution = map.Profile.Resolutions.Strategic;
        List<string> differences = [];
        int count = 0;
        foreach (RecordedTurn turn in turns)
        {
            ImmutableDictionary<HexCell, HexInfrastructure> damage = turn.Result.GetProperty("damaged").EnumerateArray().ToImmutableDictionary(
                row => HexCell.Parse(row[0].GetString() ?? ""),
                row => new HexInfrastructure(row[1].GetInt32(), row[2].GetInt32(), row[3].GetInt32()));
            var ground = new MovementGround(map, damage);
            JsonElement[] planned = [.. turn.Result.GetProperty("plannedUnits").EnumerateArray()];
            foreach (JsonElement march in turn.Result.GetProperty("marches").EnumerateArray())
            {
                count++;
                string unitText = march.GetProperty("unit").GetString() ?? "";
                UnitId unit = UnitId.TryParse(unitText) ?? throw new InvalidDataException($"Unit ID {unitText} does not parse.");
                string owner = planned.First(row => row[0].GetString() == unitText)[1].GetString() ?? "";
                HexCell[] path = [.. march.GetProperty("path").EnumerateArray().Select(point => HexGrid.CellAt(new LatLng(point[0].GetDouble(), point[1].GetDouble()), resolution))];
                HexCell origin = HexCell.Parse(march.GetProperty("origin").GetString() ?? "");
                HashSet<string> seen = [.. turn.HexIntelBefore.Where(row => row[0].GetString() == owner && row[2].GetString() == "visible").Select(row => row[1].GetString() ?? "")];
                bool avoid = march.GetProperty("avoidEnemies").ValueKind == JsonValueKind.True;
                ImmutableHashSet<HexCell> avoided = avoid
                    ? [.. planned.Where(row => row[1].GetString() != owner && (!turn.HasFog || seen.Contains(row[2].GetString() ?? ""))).Select(row => HexCell.Parse(row[2].GetString() ?? ""))]
                    : [];
                RouteResult result = RoutePlanner.Plan(ground, new RouteRequest(unit.Type, origin, path[^1]) { Range = OneTurnMoves.RangeOf(unit.Type), Avoided = avoided });
                if (result.Route is null)
                {
                    differences.Add($"turn {turn.Turn} {unitText}: {result.Problem}");
                }
                else if (!result.Route.Cells.SequenceEqual(path))
                {
                    differences.Add($"turn {turn.Turn} {unitText}: {result.Route.Cells.Length} cells, not {path.Length}");
                }
            }
        }

        Assert.Equal(name == "fog-off" ? 745 : 692, count);
        Assert.True(differences.Count == 0, $"{name}: {differences.Count} of {count} marches differ. First: " + string.Join("; ", differences.Take(5)));
    }
}
