using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Production;
using AgentWars.Core.Scenarios;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.State;

/// <summary>Checks rubble, the recount of a hex and the counts of the exported and recorded turns.</summary>
/// <remarks>
/// <para>Purpose: Guards that a hit keeps the features that were not hit, and that a hex recounted from its cells equals the reference's counts.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The cases below.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class InfrastructureDamageTests
{
    /// <summary>Finds the first cell of the test map that is urban and has an airport.</summary>
    /// <remarks>
    /// <para>Purpose: The test map's first home hex has such a cell.</para>
    /// <para>When to use: By the cases below.</para>
    /// <para>Expected outcome: The map, the hex and the cell.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static (GameMap Map, HexCell Hex, HexCell Cell) CityWithAirport()
    {
        GameMap map = TestMaps.Create();
        HexCell cell = map.TacticalCells.Where(pair => pair.Value.IsUrban && pair.Value.IsAirport).Select(pair => pair.Key).Order().First();
        return (map, map.Profile.Resolutions.StrategicParentCell(cell), cell);
    }

    /// <summary>A city cell that loses its airport is rubble, still urban, and cannot be fortified.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the features that a hit leaves.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The airport count drops, the urban count stays, and the cell is not fortifiable.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACityCellThatLosesItsAirportIsStillUrbanRubble()
    {
        (GameMap map, HexCell hex, HexCell cell) = CityWithAirport();
        MatchState opening = MatchStateTemplate(map, hex);
        MatchState hit = InfrastructureDamage.Destroy(map, opening, cell, new TacticalFeatures(false, true, false));
        Assert.Equal(new TacticalFeatures(true, false, false), hit.Rubble[cell]);
        Assert.Equal(opening.Infrastructure[hex].UrbanCells, hit.Infrastructure[hex].UrbanCells);
        Assert.Equal(opening.Infrastructure[hex].Airports - 1, hit.Infrastructure[hex].Airports);
        Assert.DoesNotContain(cell, Fortifications.FortifiableCells(map, hit, hex));
        MatchState again = InfrastructureDamage.Destroy(map, hit, cell, new TacticalFeatures(true, false, false));
        Assert.Equal(new TacticalFeatures(false, false, false), again.Rubble[cell]);
        Assert.Equal(opening.Infrastructure[hex].UrbanCells - 1, again.Infrastructure[hex].UrbanCells);
    }

    /// <summary>Builds a state that has only the counts of one hex.</summary>
    /// <remarks>
    /// <para>Purpose: The damage rules read nothing else of the state.</para>
    /// <para>When to use: By the cases above.</para>
    /// <para>Expected outcome: A state with the hex's printed counts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="hex">The strategic hex.</param>
    private static MatchState MatchStateTemplate(GameMap map, HexCell hex) =>
        new("test_map", 1, new MatchSettings(AgentWars.Core.Units.GameSize.Small, new AgentWars.Core.Outcomes.VictorySettings(AgentWars.Core.Outcomes.VictoryRule.LastSideStanding, null), false), [], [])
        {
            Infrastructure = ImmutableSortedDictionary<HexCell, HexInfrastructure>.Empty.Add(hex, CellFeatures.Count(map, ImmutableSortedDictionary<HexCell, TacticalFeatures>.Empty, hex)),
        };

    /// <summary>The counts of every damaged hex of the 60 exported turns equal the counts that the cells give.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the recount, which takes each flag whether or not its cell is rubble.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No difference before or after any turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheExportedDamagedCountsEqualTheRecount()
    {
        List<string> differences = [];
        Dictionary<string, GameMap> maps = [];
        foreach (GoldenCase entry in ExportedCombat.Turns())
        {
            string mapId = entry.Args[0].GetProperty("mapId").GetString() ?? string.Empty;
            if (!maps.TryGetValue(mapId, out GameMap? map))
            {
                maps[mapId] = map = GameMapLoader.Load(PackFolder.Root(), mapId);
            }

            foreach (string state in new[] { "before", "after" })
            {
                JsonElement side = entry.Answer.GetProperty(state);
                ImmutableSortedDictionary<HexCell, TacticalFeatures> rubble = RubbleOf(side.GetProperty("rubble"));
                foreach (JsonElement row in side.GetProperty("damaged").EnumerateArray())
                {
                    HexCell hex = HexCell.Parse(row[0].GetString() ?? string.Empty);
                    HexInfrastructure counted = CellFeatures.Count(map, rubble, hex);
                    if (counted != new HexInfrastructure(row[1].GetInt32(), row[2].GetInt32(), row[3].GetInt32()))
                    {
                        differences.Add($"{mapId} {state} {hex}");
                    }
                }

                HashSet<HexCell> damaged = [.. side.GetProperty("damaged").EnumerateArray().Select(row => HexCell.Parse(row[0].GetString() ?? string.Empty))];
                Assert.True(rubble.Keys.Select(cell => map.Profile.Resolutions.StrategicParentCell(cell)).ToHashSet().SetEquals(damaged), $"{mapId} {state}: the damaged hexes are not those of the rubble");
            }
        }

        Assert.True(differences.Count == 0, $"{differences.Count} differences. First: " + string.Join("; ", differences.Take(5)));
    }

    /// <summary>The rubble after each recorded turn gives the first three counts of the recorded damaged hexes.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the recount against both recorded matches, whose damaged lists were read after the turn.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No difference over 27 turns.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheRecordedDamagedCountsEqualTheRecount()
    {
        List<string> differences = [];
        GameMap map = GameMapLoader.Load(PackFolder.Root(), "global");
        foreach ((IReadOnlyList<RecordedTurn> matches, IReadOnlyList<RecordedCombatTurn> combat) in new[] { (RecordedMatches.FogOff(), RecordedCombat.FogOff()), (RecordedMatches.FogOn(), RecordedCombat.FogOn()) })
        {
            for (int index = 0; index < matches.Count; index++)
            {
                ImmutableSortedDictionary<HexCell, TacticalFeatures> rubble = RubbleOf(combat[index].Result.GetProperty("rubbleAfter"));
                foreach (JsonElement row in matches[index].Result.GetProperty("damaged").EnumerateArray())
                {
                    HexCell hex = HexCell.Parse(row[0].GetString() ?? string.Empty);
                    if (CellFeatures.Count(map, rubble, hex) != new HexInfrastructure(row[1].GetInt32(), row[2].GetInt32(), row[3].GetInt32()))
                    {
                        differences.Add($"turn {matches[index].Turn} {hex}");
                    }
                }
            }
        }

        Assert.True(differences.Count == 0, $"{differences.Count} differences. First: " + string.Join("; ", differences.Take(5)));
    }

    /// <summary>Reads a recorded rubble list.</summary>
    /// <remarks>
    /// <para>Purpose: Turns <c>[cell, isUrban, isAirport, isSeaport]</c> rows into the state's rubble.</para>
    /// <para>When to use: By the replay cases above.</para>
    /// <para>Expected outcome: One entry for each row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rows">The recorded rows.</param>
    internal static ImmutableSortedDictionary<HexCell, TacticalFeatures> RubbleOf(JsonElement rows) =>
        rows.EnumerateArray().ToImmutableSortedDictionary(
            row => HexCell.Parse(row[0].GetString() ?? string.Empty),
            row => new TacticalFeatures(row[1].GetInt32() == 1, row[2].GetInt32() == 1, row[3].GetInt32() == 1));
}
