using AgentWars.Core.Maps;
using AgentWars.Core.Units;
using AgentWars.Presentation.Lobby;
using AgentWars.Presentation.Tests.Support;
using AgentWars.Presentation.Tests.Surface;
using System.Collections.Immutable;

namespace AgentWars.Presentation.Tests.Lobby;

/// <summary>Checks the Forces section of the new-game screen.</summary>
/// <remarks>
/// <para>Purpose: The caps follow the size, and the prices and the Advanced line come from the chosen map.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Rows in the reference order, prices from the map rules and an empty line without rules.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class ForcesSectionTests
{
    /// <summary>The loaded maps.</summary>
    private readonly MapFixture _maps;

    /// <summary>Creates the tests with the shared maps.</summary>
    /// <remarks>
    /// <para>Purpose: Loading a map is slow, so the tests share it.</para>
    /// <para>When to use: By the test runner.</para>
    /// <para>Expected outcome: A test object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="maps">The shared maps.</param>
    public ForcesSectionTests(MapFixture maps) => _maps = maps;

    /// <summary>Default doubles the Small caps and Large triples them.</summary>
    /// <remarks>
    /// <para>Purpose: The reference says so in the size tip.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The five caps at each size.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheCapsFollowTheSize()
    {
        Assert.Equal([12, 8, 8, 6, 2], ForcesSection.Of(null, PlainSettings.Off with { Size = GameSize.Small }).Rows.Select(row => row.Cap));
        Assert.Equal([24, 16, 16, 12, 4], ForcesSection.Of(null, PlainSettings.Off with { Size = GameSize.Medium }).Rows.Select(row => row.Cap));
        Assert.Equal([36, 24, 24, 18, 6], ForcesSection.Of(null, PlainSettings.Off with { Size = GameSize.Large }).Rows.Select(row => row.Cap));
        Assert.Equal([UnitType.Infantry, UnitType.Armor, UnitType.Naval, UnitType.Air, UnitType.Missile], ForcesSection.Of(null, PlainSettings.Off with { Size = GameSize.Medium }).Rows.Select(row => row.Type));
    }

    /// <summary>The prices and the Advanced threshold are the map rules.</summary>
    /// <remarks>
    /// <para>Purpose: A regional map has its own prices, and nothing is copied into a table.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The prices equal the rules, and the line names the threshold.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ThePricesAndTheLineComeFromTheChosenMap()
    {
        MapRules rules = _maps.Map("western_europe").Profile.Rules;
        var summary = new MapSummary("western_europe", "Western Europe", 4, []) { Rules = rules };
        ForcesSection section = ForcesSection.Of(summary, PlainSettings.Off with { Size = GameSize.Medium });
        Assert.Equal([rules.InfantryCost, rules.ArmorCost, rules.NavalCost, rules.AirCost, rules.MissileCost], section.Rows.Select(row => row.Price!.Value));
        Assert.StartsWith("Advanced tech: ", section.AdvancedLine, StringComparison.Ordinal);
        Assert.EndsWith(rules.AdvancedMinUrbanCells + "+ hexes", section.AdvancedLine, StringComparison.Ordinal);
    }

    /// <summary>A map whose rules were not read has no prices and an empty line.</summary>
    /// <remarks>
    /// <para>Purpose: The reference clears the line when the map is missing.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Null prices and an empty line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMapWithoutRulesShowsNoPricesAndNoLine()
    {
        ForcesSection section = ForcesSection.Of(new MapSummary("x", "X", 2, []), PlainSettings.Off with { Size = GameSize.Medium });
        Assert.Equal(string.Empty, section.AdvancedLine);
        Assert.All(section.Rows, row => Assert.Null(row.Price));
    }
}
