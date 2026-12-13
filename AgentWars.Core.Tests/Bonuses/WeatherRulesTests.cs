using System.Collections.Frozen;
using System.Collections.Immutable;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Bonuses;

/// <summary>Ports the strategic cases of the reference's weather bonus tests.</summary>
/// <remarks>
/// <para>Purpose: Guards the tags, the slowed movement, the attack penalties and the ferry hop.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The results of <c>weatherBonusRules.test.ts</c>, without the tactical and label cases.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class WeatherRulesTests
{
    /// <summary>No tags.</summary>
    /// <remarks>
    /// <para>Purpose: Names the empty tag list.</para>
    /// <para>When to use: In the cases below.</para>
    /// <para>Expected outcome: An empty array.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly ImmutableArray<WeatherState> None = [];

    /// <summary>Builds a map whose first hex has the given year of weather.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the tag cases use a year of their own.</para>
    /// <para>When to use: By the tag cases.</para>
    /// <para>Expected outcome: The map and its hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="months">The twelve months of the hex.</param>
    private static (GameMap Map, HexCell Cell) MapWith(params WeatherMonth[] months)
    {
        GameMap map = TestMaps.Create();
        HexCell cell = map.Hexes.Keys.First();
        return (map with { Weather = new Dictionary<HexCell, ImmutableArray<WeatherMonth>> { [cell] = [.. months] }.ToFrozenDictionary() }, cell);
    }

    /// <summary>Makes a month of one state.</summary>
    /// <remarks>
    /// <para>Purpose: Short form for the years below.</para>
    /// <para>When to use: By the tag cases.</para>
    /// <para>Expected outcome: A month that counts as heat only when it is heat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The weather word.</param>
    /// <param name="count">How many months to make.</param>
    private static IEnumerable<WeatherMonth> Months(WeatherState state, int count) =>
        Enumerable.Repeat(new WeatherMonth(state, state == WeatherState.Heat), count);

    /// <summary>A winter hex gets the snow tag, a desert the heat tag, and a mild year none.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the climates of the reference's classification test.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No tags, snow, and heat. A hot wet month counts as heat and shows as rain.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TagsFollowTheClimateOfTheBirthHex()
    {
        (GameMap mild, HexCell mildCell) = MapWith([.. Months(WeatherState.Mild, 12)]);
        (GameMap moscow, HexCell moscowCell) = MapWith([.. Months(WeatherState.Snow, 5), .. Months(WeatherState.Mild, 7)]);
        (GameMap cairo, HexCell cairoCell) = MapWith([.. Months(WeatherState.Mild, 4), .. Months(WeatherState.Heat, 6), .. Months(WeatherState.Mild, 2)]);
        (GameMap mumbai, HexCell mumbaiCell) = MapWith([.. Enumerable.Repeat(new WeatherMonth(WeatherState.Rain, true), 12)]);
        Assert.Empty(WeatherRules.TagsFor(mild, mildCell));
        Assert.Equal([WeatherState.Snow], WeatherRules.TagsFor(moscow, moscowCell));
        Assert.Equal([WeatherState.Heat], WeatherRules.TagsFor(cairo, cairoCell));
        Assert.Equal([WeatherState.Rain, WeatherState.Heat], WeatherRules.TagsFor(mumbai, mumbaiCell));
        Assert.Empty(WeatherRules.TagsFor(mild, null));
    }

    /// <summary>Three qualifying states keep the two with more months, and ties prefer snow, then heat.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the tag limit of two and the tie order.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Snow and heat, listed in the order snow, rain, heat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ThreeQualifyingStatesKeepTwoWithTiesPreferringSnowThenHeat()
    {
        (GameMap map, HexCell cell) = MapWith([.. Months(WeatherState.Snow, 4), .. Months(WeatherState.Heat, 4), .. Months(WeatherState.Rain, 4)]);
        Assert.Equal([WeatherState.Snow, WeatherState.Heat], WeatherRules.TagsFor(map, cell));
    }

    /// <summary>Movement stays printed unless an unacclimated armor or naval unit is in bad weather.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the low level cases of the reference's movement test.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Armor is slowed in snow and rain, naval only in snow, infantry never.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void LowSlowsArmorInSnowAndRainAndNavalInSnow()
    {
        Assert.False(WeatherRules.Slows(UnitType.Armor, WeatherState.Snow, None, BonusLevel.Off));
        Assert.True(WeatherRules.Slows(UnitType.Armor, WeatherState.Snow, None, BonusLevel.Low));
        Assert.False(WeatherRules.Slows(UnitType.Armor, WeatherState.Snow, [WeatherState.Snow], BonusLevel.Low));
        Assert.True(WeatherRules.Slows(UnitType.Naval, WeatherState.Snow, None, BonusLevel.Low));
        Assert.False(WeatherRules.Slows(UnitType.Infantry, WeatherState.Snow, None, BonusLevel.Low));
        Assert.False(WeatherRules.Slows(UnitType.Armor, WeatherState.Mild, None, BonusLevel.Low));
        Assert.True(WeatherRules.Slows(UnitType.Armor, WeatherState.Rain, None, BonusLevel.Low));
        Assert.False(WeatherRules.Slows(UnitType.Armor, WeatherState.Heat, None, BonusLevel.Low));
        Assert.False(WeatherRules.Slows(UnitType.Naval, WeatherState.Rain, None, BonusLevel.Low));
    }

    /// <summary>High slows armor in heat and naval in rain, and a tag still cancels it.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the high level cases.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Slowed without a tag, free with the tag.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void HighSlowsArmorInHeatAndNavalInRain()
    {
        Assert.True(WeatherRules.Slows(UnitType.Armor, WeatherState.Heat, None, BonusLevel.High));
        Assert.True(WeatherRules.Slows(UnitType.Naval, WeatherState.Rain, None, BonusLevel.High));
        Assert.False(WeatherRules.Slows(UnitType.Armor, WeatherState.Heat, [WeatherState.Heat], BonusLevel.High));
    }

    /// <summary>Ranged armor loses three points in snow and heat, and none in rain or with the tag.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the ranged penalty at low, and that high makes it 5.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 3, 3, 0, 0 at low and 5 at high.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void RangedArmorSuffersInSnowAndHeatOnly()
    {
        Assert.Equal(3, WeatherRules.RangedPenalty(UnitType.Armor, WeatherState.Snow, None, BonusLevel.Low));
        Assert.Equal(3, WeatherRules.RangedPenalty(UnitType.Armor, WeatherState.Heat, None, BonusLevel.Low));
        Assert.Equal(0, WeatherRules.RangedPenalty(UnitType.Armor, WeatherState.Rain, None, BonusLevel.Low));
        Assert.Equal(0, WeatherRules.RangedPenalty(UnitType.Armor, WeatherState.Heat, [WeatherState.Heat], BonusLevel.Low));
        Assert.Equal(0, WeatherRules.RangedPenalty(UnitType.Infantry, WeatherState.Snow, None, BonusLevel.Low));
        Assert.Equal(5, WeatherRules.RangedPenalty(UnitType.Armor, WeatherState.Snow, None, BonusLevel.High));
    }

    /// <summary>An air strike is penalized once, for the base or the target.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that two bad hexes do not add two penalties.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 3 at low and 5 at high, never 6 or 10.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AirStrikesArePenalizedOnce()
    {
        Assert.Equal(3, WeatherRules.AirStrikePenalty(WeatherState.Mild, WeatherState.Snow, None, BonusLevel.Low));
        Assert.Equal(3, WeatherRules.AirStrikePenalty(WeatherState.Rain, WeatherState.Heat, None, BonusLevel.Low));
        Assert.Equal(5, WeatherRules.AirStrikePenalty(WeatherState.Mild, WeatherState.Rain, None, BonusLevel.High));
        Assert.Equal(5, WeatherRules.AirStrikePenalty(WeatherState.Rain, WeatherState.Heat, None, BonusLevel.High));
        Assert.Equal(0, WeatherRules.AirStrikePenalty(WeatherState.Rain, WeatherState.Rain, [WeatherState.Rain], BonusLevel.High));
        Assert.Equal(3, WeatherRules.AirStrikePenalty(WeatherState.Rain, WeatherState.Heat, [WeatherState.Rain], BonusLevel.Low));
        Assert.Equal(0, WeatherRules.AirStrikePenalty(WeatherState.Snow, WeatherState.Snow, None, BonusLevel.Off));
    }

    /// <summary>A ferry hop is 4 hexes, or 2 into snow for a unit without the snow tag.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the hop range.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 2 into snow, 4 with the tag, 4 when the bonus is off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AFerryHopIsShortIntoSnow()
    {
        Assert.Equal(2, WeatherRules.FerryHopRange(WeatherState.Snow, None, BonusLevel.Low));
        Assert.Equal(4, WeatherRules.FerryHopRange(WeatherState.Snow, [WeatherState.Snow], BonusLevel.Low));
        Assert.Equal(4, WeatherRules.FerryHopRange(WeatherState.Snow, None, BonusLevel.Off));
        Assert.Equal(4, WeatherRules.FerryHopRange(WeatherState.Rain, None, BonusLevel.High));
    }

    /// <summary>Every penalty is 0, 3 or 5.</summary>
    /// <remarks>
    /// <para>Purpose: Guards that no level or weather gives another penalty.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Only the three values.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ThePenaltiesAreOneOfTheThreeLevelValues()
    {
        foreach (BonusLevel level in Enum.GetValues<BonusLevel>())
        {
            foreach (WeatherState weather in Enum.GetValues<WeatherState>())
            {
                Assert.True(WeatherRules.AirStrikePenalty(weather, weather, None, level) is 0 or 3 or 5);
                Assert.True(WeatherRules.RangedPenalty(UnitType.Armor, weather, None, level) is 0 or 3 or 5);
            }
        }
    }

    /// <summary>A hex without a record is mild, and the month follows the calendar.</summary>
    /// <remarks>
    /// <para>Purpose: Guards <see cref="WeatherRules.StateAt"/>.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Mild for an unknown hex, and the month's state on a known one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheStateFollowsTheMonthOfTheTurn()
    {
        (GameMap map, HexCell cell) = MapWith([.. Months(WeatherState.Snow, 1), .. Months(WeatherState.Rain, 11)]);
        HexCell other = map.Hexes.Keys.Last();
        Assert.Equal(WeatherState.Snow, WeatherRules.StateAt(map, cell, 1, 1));
        Assert.Equal(WeatherState.Rain, WeatherRules.StateAt(map, cell, 6, 1));
        Assert.Equal(WeatherState.Rain, WeatherRules.StateAt(map, cell, 1, 2));
        Assert.Equal(WeatherState.Mild, WeatherRules.StateAt(map, other, 1, 1));
    }
}
