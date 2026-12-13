using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Bonuses;

/// <summary>Compares the weather, tags and tech level of the 18 exported weather cases.</summary>
/// <remarks>
/// <para>Purpose: Proves the calendar, the pack and the tag rules give what the running reference gave.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Every hex's state, and every sampled hex's tags and tech level, equal the reference's.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ExportedWeatherTests
{
    /// <summary>The maps that the cases name, each loaded once.</summary>
    /// <remarks>
    /// <para>Purpose: Eighteen cases name three maps, and loading a map takes about two seconds.</para>
    /// <para>When to use: By <see cref="Map"/>.</para>
    /// <para>Expected outcome: One entry for each map ID that a case named.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly ConcurrentDictionary<string, GameMap> Loaded = new(StringComparer.Ordinal);

    /// <summary>Gives a map, loading it on first use.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the two tests from loading the same map again and again.</para>
    /// <para>When to use: In place of the loader.</para>
    /// <para>Expected outcome: The same map object for the same ID.</para>
    /// <para>Exceptions: Whatever the loader throws.</para>
    /// </remarks>
    /// <param name="mapId">The map ID.</param>
    private static GameMap Map(string mapId) => Loaded.GetOrAdd(mapId, id => GameMapLoader.Load(PackFolder.Root(), id));

    /// <summary>The weather of every hex and the tags of the sampled hexes equal the reference.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the weather lookup and the acclimation tags on three maps.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No difference over 18 cases.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WeatherAndTagsMatchTheReference()
    {
        foreach (GoldenCase entry in ExportedCombat.Weather())
        {
            string mapId = entry.Text(0);
            int month = entry.Number(2);
            int turn = entry.Number(3);
            GameMap map = Map(mapId);
            string[] expected = [.. entry.Answer.GetProperty("weather").EnumerateArray().Select(item => item.GetString() ?? string.Empty)];
            string[] actual = [.. map.Hexes.Keys.Select(cell => WeatherRules.StateAt(map, cell, turn, month).ToString().ToLowerInvariant())];
            Assert.Equal(expected, actual);
            foreach (JsonElement row in entry.Answer.GetProperty("tags").EnumerateArray())
            {
                HexCell cell = HexCell.Parse(row[0].GetString() ?? string.Empty);
                string[] tags = [.. row[1].EnumerateArray().Select(item => item.GetString() ?? string.Empty)];
                Assert.Equal(tags, WeatherRules.TagsFor(map, cell).Select(tag => tag.ToString().ToLowerInvariant()));
                Assert.Equal(row[2].GetString() == "advanced", TechRules.IsAdvanced(map, cell));
            }
        }
    }

    /// <summary>Units move as far as the weather allows, and routes count their turns that way.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the slowed range of armor and ships in destinations and in routes, from a unit without a birth hex and so without tags.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The same destinations, and the same number of turns or the same error, for every probe of the 18 cases.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void UnitsMoveAsFarAsWeatherAllows()
    {
        List<string> differences = [];
        foreach (GoldenCase entry in ExportedCombat.Weather())
        {
            GameMap map = Map(entry.Text(0));
            BonusLevel level = Enum.Parse<BonusLevel>(entry.Text(1), ignoreCase: true);
            var pace = new MovementPace(map, new MatchBonuses(BonusLevel.Off, BonusLevel.Off, level, level, entry.Number(2)), entry.Number(3));
            var ground = new MovementGround(map, ImmutableDictionary<HexCell, HexInfrastructure>.Empty);
            foreach (JsonElement row in entry.Answer.GetProperty("moves").EnumerateArray())
            {
                UnitType type = Enum.Parse<UnitType>(row[0].GetString() ?? string.Empty, ignoreCase: true);
                HexCell cell = HexCell.Parse(row[1].GetString() ?? string.Empty);
                int range = pace.RangeOf(type, cell, null);
                string[] expected = [.. row[2].EnumerateArray().Select(item => item.GetString() ?? string.Empty)];
                string[] actual = [.. OneTurnMoves.Destinations(ground, type, cell, range).Select(destination => destination.ToString())];
                if (!expected.SequenceEqual(actual))
                {
                    differences.Add($"{entry.Text(0)} {type} {cell}: destinations differ");
                }

                RouteResult route = RoutePlanner.Plan(ground, new RouteRequest(type, cell, HexCell.Parse(row[3].GetString() ?? string.Empty)) { Range = range });
                bool same = row[4].ValueKind == JsonValueKind.Number ? route.Route?.Turns == row[4].GetInt32() : string.Equals(route.Problem, row[4].GetString(), StringComparison.Ordinal);
                if (!same)
                {
                    differences.Add($"{entry.Text(0)} {type} {cell}: route differs");
                }
            }
        }

        Assert.True(differences.Count == 0, $"{differences.Count} differences. First: " + string.Join("; ", differences.Take(5)));
    }
}
