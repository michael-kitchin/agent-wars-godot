using System.Text.Json;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Tests.Support;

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
            GameMap map = GameMapLoader.Load(PackFolder.Root(), mapId);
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
}
