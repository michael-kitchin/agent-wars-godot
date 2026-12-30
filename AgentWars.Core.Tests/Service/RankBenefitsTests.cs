using AgentWars.Core.Maps;
using AgentWars.Core.Service;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Service;

/// <summary>The rank thresholds and what each rank gives.</summary>
public sealed class RankBenefitsTests
{
    /// <summary>Each count of fights under fire gives its rank.</summary>
    [Theory]
    [InlineData(0, Rank.Green)]
    [InlineData(1, Rank.Green)]
    [InlineData(2, Rank.Seasoned)]
    [InlineData(4, Rank.Seasoned)]
    [InlineData(5, Rank.Veteran)]
    [InlineData(9, Rank.Veteran)]
    [InlineData(10, Rank.OldGuard)]
    [InlineData(40, Rank.OldGuard)]
    public void EachCountGivesItsRank(int fights, Rank rank) => Assert.Equal(rank, ServiceRanks.Of(fights));

    /// <summary>Veterans on foot ignore weather, only Old Guard pays half, rounded up, and nothing is given with step losses off.</summary>
    [Fact]
    public void RankGivesItsBenefitsOnlyWithStepLosses()
    {
        MatchSettings on = PlainSettings.On;
        MatchSettings off = PlainSettings.Off;
        MapRules rules = RecordedStates.MapOf("global").Profile.Rules;
        var veteran = new ServiceRecord { FightsUnderFire = 5 };
        var seasoned = new ServiceRecord { FightsUnderFire = 4 };
        var old = new ServiceRecord { FightsUnderFire = 10 };

        Assert.True(RankBenefits.IgnoresWeather(on, UnitType.Armor, veteran));
        Assert.False(RankBenefits.IgnoresWeather(on, UnitType.Armor, seasoned));
        Assert.False(RankBenefits.IgnoresWeather(on, UnitType.Air, old));
        Assert.False(RankBenefits.IgnoresWeather(off, UnitType.Armor, old));
        Assert.False(RankBenefits.HalvesRepair(on, UnitType.Air, veteran));
        Assert.False(RankBenefits.HalvesRepair(off, UnitType.Air, old));
        Assert.Equal(45, RankBenefits.RepairPrice(rules, on, UnitType.Air, veteran));
        Assert.Equal(23, RankBenefits.RepairPrice(rules, on, UnitType.Air, old));
        Assert.False(RankBenefits.WeatherCanTakeSteps(off));
    }
}
