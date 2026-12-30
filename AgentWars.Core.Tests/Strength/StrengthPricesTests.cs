using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Production;
using AgentWars.Core.Randomness;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Strength;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Strength;

/// <summary>Tests how step losses change prices, and that nothing changes without them.</summary>
/// <remarks>
/// <para>Purpose: Holds the build cost, the upkeep, the fees and the raise capacity with the option on and off.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: The adjusted numbers with the option on and today's numbers with it off.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class StrengthPricesTests
{
    /// <summary>The unit types in the order of the price rows below.</summary>
    private static readonly UnitType[] Types = [UnitType.Infantry, UnitType.Armor, UnitType.Naval, UnitType.Air, UnitType.Missile];

    /// <summary>The types that can be hired.</summary>
    private static readonly UnitType[] Hireable = [UnitType.Infantry, UnitType.Armor, UnitType.Naval, UnitType.Air];

    /// <summary>With the option off every price is the one the game charged before.</summary>
    /// <remarks>
    /// <para>Purpose: Guards the rule that a match without step losses keeps its build costs, upkeep, fees and raise capacity.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The literal global numbers, and each catalog map's own costs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WithoutStepLossesEveryPriceIsUnchanged()
    {
        MatchSettings off = PlainSettings.Off;
        Assert.Equal([20, 40, 100, 60, 200], Types.Select(type => BuildRules.UnitCost(MapCatalog.Global.Rules, off, type)));
        Assert.Equal([5, 10, 25, 15], Hireable.Select(type => MercenaryPrices.Upkeep(off, type, false)));
        Assert.Equal([10, 20, 50, 30], Hireable.Select(type => MercenaryPrices.Upkeep(off, type, true)));
        foreach (UnitType type in Hireable)
        {
            Assert.Equal(MercenaryPrices.Upkeep(off, type, false), MercenaryPrices.Fee(HireKind.Raise, MercenaryPrices.Upkeep(off, type, false)));
            Assert.Equal(2 * MercenaryPrices.Upkeep(off, type, false), MercenaryPrices.Fee(HireKind.Rehire, MercenaryPrices.Upkeep(off, type, false)));
        }

        Assert.Equal(20, MercenaryPrices.RaiseCapacity(off, 10, false));
        foreach (string mapId in MapCatalog.Ids)
        {
            MapRules rules = GameMapLoader.ReadSummary(PackFolder.Root(), mapId).Rules!;
            Assert.Equal([rules.InfantryCost, rules.ArmorCost, rules.NavalCost, rules.AirCost, rules.MissileCost], Types.Select(type => BuildRules.UnitCost(rules, off, type)));
        }
    }

    /// <summary>With the option on each cost is its percent of the map's cost, halves rounded up.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the percents and the rounding.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 30, 80, 150, 90 and 200 on the global map, 17 to 26 and 11 to 17.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WithStepLossesCostsRiseByTheirPercent()
    {
        Assert.Equal([30, 80, 150, 90, 200], Types.Select(type => BuildRules.UnitCost(MapCatalog.Global.Rules, PlainSettings.On, type)));
        Assert.Equal(26, StrengthPrices.Adjusted(PlainSettings.On, UnitType.Infantry, 17));
        Assert.Equal(17, StrengthPrices.Adjusted(PlainSettings.On, UnitType.Air, 11));
    }

    /// <summary>A fortification and a credits item keep the unadjusted price.</summary>
    /// <remarks>
    /// <para>Purpose: Checks the two items that step losses do not touch.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 20 each on the global map, and 30 for an infantry item.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void FortificationsAndCreditsKeepTheInfantryPrice()
    {
        MapRules rules = MapCatalog.Global.Rules;
        Assert.Equal(20, BuildRules.ItemCost(rules, PlainSettings.On, QueueItem.Fortification));
        Assert.Equal(20, BuildRules.ItemCost(rules, PlainSettings.On, QueueItem.Credits));
        Assert.Equal(30, BuildRules.ItemCost(rules, PlainSettings.On, QueueItem.Infantry));
    }

    /// <summary>A hex pays the adjusted price for a unit.</summary>
    /// <remarks>
    /// <para>Purpose: Checks that the production pass reads the match's settings.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One infantry from 40 city cells on the global map, with 10 points kept.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHexBuildsInfantryForThirtyPoints()
    {
        GameMap map = RecordedStates.MapOf("global");
        SeatId one = new(1);
        var request = new NewMatchRequest(PlainSettings.On, [new SeatRequest(SeatKind.Human), new SeatRequest(SeatKind.Ai)], 12345);
        MatchState opening = MatchSetup.Create(map, request, new SeededRandomSources());
        var hex = opening.Seats[0].Home.Hexes.First(cell => map.Hexes[cell].Role != HexRole.NeutralBorder && map.Hexes[cell].Infrastructure.UrbanCells > 0);
        MatchState state = opening with
        {
            Control = opening.Control.SetItem(hex, Owner.Of(one)),
            Infrastructure = opening.Infrastructure.SetItem(hex, new HexInfrastructure(40, 0, 0)),
            Units = [],
        };
        state = state.WithProduction(hex, new HexProduction(ImmutableArray.Create(new QueueEntry(QueueItem.Infantry, 2)), 0, null));

        (MatchState after, _) = ProductionPass.Run(map, state, new SeededRandomSources(), System.Collections.Immutable.ImmutableDictionary<HexCell, int>.Empty);

        Assert.Single(after.Units, unit => unit.Type == UnitType.Infantry);
        Assert.Equal(10, after.Production[hex].StoredPoints);
    }

    /// <summary>Upkeep reads the adjusted global cost.</summary>
    /// <remarks>
    /// <para>Purpose: Checks upkeep for plain and advanced births with the option on.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 8, 20, 38, 23 and 15, 40, 75, 45.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WithStepLossesUpkeepRises()
    {
        Assert.Equal([8, 20, 38, 23], Hireable.Select(type => MercenaryPrices.Upkeep(PlainSettings.On, type, false)));
        Assert.Equal([15, 40, 75, 45], Hireable.Select(type => MercenaryPrices.Upkeep(PlainSettings.On, type, true)));
    }

    /// <summary>A hex raises three times its city cells with the option on.</summary>
    /// <remarks>
    /// <para>Purpose: Checks that a hex can still raise a unit that costs more.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: 10 city cells raise one infantry and not one armor.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void WithStepLossesAHexRaisesThreeTimesItsCells()
    {
        int capacity = MercenaryPrices.RaiseCapacity(PlainSettings.On, 10, false);
        Assert.Equal(30, capacity);
        Assert.True(BuildRules.UnitCost(MapCatalog.Global.Rules, PlainSettings.On, UnitType.Infantry) <= capacity);
        Assert.True(BuildRules.UnitCost(MapCatalog.Global.Rules, PlainSettings.On, UnitType.Armor) > capacity);
    }
}
