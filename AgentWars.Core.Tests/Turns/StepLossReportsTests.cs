using System.Collections.Immutable;
using System.Text.Json.Nodes;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Production;
using AgentWars.Core.Randomness;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Strength;
using AgentWars.Core.Tests.Fog;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Turns;

/// <summary>Tests what turn reports say about damage, repair and weather.</summary>
/// <remarks>
/// <para>Purpose: A seat reads its own damage, repairs and weather losses, and only the enemy damage it may know.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: Nothing about a unit the seat cannot see, and old reports read empty.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class StepLossReportsTests
{
    /// <summary>A hit on an enemy unit is told only to a seat that knows the hex.</summary>
    [Fact]
    public void EnemyDamageInAnUnseenHexIsNotReported()
    {
        MatchState start = FogFixture.Start([SeatKind.Ai, SeatKind.Ai]);
        HexCell middle = FogFixture.Center(start);
        HexCell hidden = FogFixture.Ring(middle, 3)[0];
        MatchState state = start with
        {
            Units = [FogFixture.Unit(start.Seats[0], UnitType.Armor, 1, middle)],
            Control = ImmutableSortedDictionary<HexCell, Owner>.Empty,
        };
        Owner own = Owner.Of(start.Seats[0].Id);
        Owner other = Owner.Of(start.Seats[1].Id);
        var mine = new UnitDamage(state.Units[0].Id, own, middle, LossCause.ReturnFire, other);
        var seen = new UnitDamage(new UnitId(start.Seats[1].Code, UnitType.Armor, 1), other, middle, LossCause.Melee, own);
        var unseen = new UnitDamage(new UnitId(start.Seats[1].Code, UnitType.Armor, 2), other, hidden, LossCause.ReturnFire, own);
        var ledger = new CombatLedger(FogFixture.Map, state, new ScriptedRandomSource());
        ledger.Damage.AddRange([mine, seen, unseen]);

        CombatReport report = CombatReports.For(FogFixture.Map, ledger, [], state, state, start.Seats[0].Id);

        Assert.Equal([mine], report.OwnDamage);
        Assert.Equal([seen], report.EnemyDamage);
    }

    /// <summary>A resolved turn tells a seat its repairs and weather losses, and no other seat.</summary>
    [Fact]
    public void ATurnReportsRepairsAndWeatherToTheirOwnSeatOnly()
    {
        GameMap map = RecordedStates.MapOf("global");
        var request = new NewMatchRequest(PlainSettings.On, [new SeatRequest(SeatKind.Human), new SeatRequest(SeatKind.Ai)], 12345);
        MatchState opening = MatchSetup.Create(map, request, new SeededRandomSources());
        HexCell city = opening.Seats[0].Home.Hexes.First(cell => map.Hexes[cell].Role != HexRole.NeutralBorder);
        (HexCell snowy, int month) = map.Hexes.Keys.Order()
            .Where(cell => cell != city && !opening.Control.ContainsKey(cell))
            .SelectMany(cell => Enumerable.Range(1, 12).Select(month => (Cell: cell, Month: month)))
            .First(row => WeatherRules.StateAt(map, row.Cell, opening.TurnNumber, row.Month) == WeatherState.Snow);
        HexCell plain = map.Hexes.Keys.Order().First(cell => WeatherRules.TagsFor(map, cell).IsEmpty);
        Owner own = Owner.Of(opening.Seats[0].Id);
        MatchUnit repaired = MercenaryFixture.Unit(opening, own, opening.Seats[0].Code, UnitType.Infantry, city, 71) with { StepsLost = 1 };
        MatchUnit worn = MercenaryFixture.Unit(opening, own, opening.Seats[0].Code, UnitType.Infantry, snowy, 72)
            with { Origin = new UnitOrigin(plain, null, AgentWars.Core.Terrain.TerrainKind.Plains, false) };
        MatchState state = opening with
        {
            Units = [repaired, worn],
            Control = opening.Control.SetItem(city, own),
            Infrastructure = opening.Infrastructure.SetItem(city, new HexInfrastructure(20, 0, 0)),
            Settings = opening.Settings with { Bonuses = opening.Settings.Bonuses with { Weather = BonusLevel.High, StartMonth = month } },
        };

        TurnResult result = StrategicTurn.Resolve(state, map, new Dictionary<SeatId, OrderSet>(), new SeededRandomSources());

        TurnReport mine = result.Reports.Single(report => report.Seat == opening.Seats[0].Id);
        Assert.Equal(repaired.Id, Assert.Single(mine.Repaired).Unit);
        Assert.Equal(worn.Id, Assert.Single(mine.Weathered).Unit);
        TurnReport theirs = result.Reports.Single(report => report.Seat == opening.Seats[1].Id);
        Assert.Empty(theirs.Repaired);
        Assert.Empty(theirs.Weathered);
    }

    /// <summary>The new lists are stored and read, and a report stored before they existed reads with them empty.</summary>
    [Fact]
    public void StoredReportsKeepTheNewListsAndOldOnesReadEmpty()
    {
        var seat = new SeatId(1);
        var report = new TurnReport(seat, new ProductionReport(seat, ImmutableSortedDictionary<UnitType, int>.Empty, [], 0, 0, []), 0, 0, 0, [], [], []);
        var unit = new UnitId(new SideCode(SeatKind.Ai, 1), UnitType.Armor, 1);
        HexCell cell = HexCell.Parse("831f9dfffffffff");
        TurnReport full = report with
        {
            Repaired = [new RepairedUnit(unit, Owner.Of(seat), cell, 15)],
            Weathered = [new WeatherStepLoss(unit, Owner.Of(seat), cell, WeatherState.Snow, 3, 10)],
            Combat = new CombatReport { OwnDamage = [new UnitDamage(unit, Owner.Of(seat), cell, LossCause.Melee, null)] },
        };
        TurnReport read = StoredJson.Read<TurnReport>(StoredJson.Write(full));
        Assert.Equal(full.Repaired, read.Repaired);
        Assert.Equal(full.Weathered, read.Weathered);
        Assert.Equal(full.Combat.OwnDamage, read.Combat.OwnDamage);

        JsonObject stored = JsonNode.Parse(StoredJson.Write(report))!.AsObject();
        Assert.True(stored.Remove("repaired"));
        Assert.True(stored.Remove("weathered"));
        JsonObject combat = stored["combat"]!.AsObject();
        Assert.True(combat.Remove("ownDamage"));
        Assert.True(combat.Remove("enemyDamage"));

        TurnReport old = StoredJson.Read<TurnReport>(stored.ToJsonString());

        Assert.Empty(old.Repaired);
        Assert.Empty(old.Weathered);
        Assert.Empty(old.Combat.OwnDamage);
        Assert.Empty(old.Combat.EnemyDamage);
    }
}
