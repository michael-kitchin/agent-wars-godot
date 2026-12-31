using System.Collections.Immutable;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Service;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Combat;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;
using AgentWars.Core.Views;

namespace AgentWars.Core.Tests.Views;

/// <summary>Checks the birth records that go beside a view.</summary>
/// <remarks>
/// <para>Purpose: A human player reads the birthplace, formation date and hired state of every unit it sees, and the host works the facts out.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: A unit in the view has a record, a unit out of sight has none, a casualty has one only when the seat report names it, and the view itself holds no birth of another side.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class UnitBirthsTests
{
    /// <summary>No units that have been lost.</summary>
    private static readonly IReadOnlyDictionary<UnitId, MatchUnit> Nobody = new Dictionary<UnitId, MatchUnit>();

    /// <summary>Makes the view of the first seat of a scene.</summary>
    /// <remarks>
    /// <para>Purpose: The setup of every test here.</para>
    /// <para>When to use: After the units are placed.</para>
    /// <para>Expected outcome: The view of seat 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="scene">The scene.</param>
    private static MatchView ViewOf(CombatScene scene) => MatchViewProjection.For(scene.Map, scene.State, scene.State.Seats[0].Id);

    /// <summary>With fog off a view shows every unit, and each has a record.</summary>
    /// <remarks>
    /// <para>Purpose: A player reads an enemy unit tooltip like its own.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Records for own, enemy and Neutral units, with the fields of the unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task FogOffGivesARecordForEveryUnit()
    {
        var scene = new CombatScene(2);
        MatchUnit mine = scene.Place(1, UnitType.Infantry, scene.Land(0));
        MatchUnit enemy = scene.Place(2, UnitType.Armor, scene.Land(3));
        MatchUnit neutral = scene.Place(0, UnitType.Infantry, scene.Land(6));
        MatchView view = ViewOf(scene);

        ImmutableArray<UnitBirth> births = UnitBirths.Of(scene.Map, scene.State, view, Nobody, view.Seat);

        Assert.Equal(3, births.Length);
        UnitBirth record = births.Single(birth => birth.Unit == enemy.Id);
        Assert.Equal(enemy.Origin.StrategicCell, record.Cell);
        Assert.Equal(enemy.Origin.Terrain, record.Terrain);
        Assert.Equal(enemy.FormedTurn, record.FormedTurn);
        Assert.Contains(births, birth => birth.Unit == mine.Id);
        Assert.Contains(births, birth => birth.Unit == neutral.Id);
        await Task.CompletedTask;
    }

    /// <summary>With fog on, an enemy that the seat does not see gets no record.</summary>
    /// <remarks>
    /// <para>Purpose: A record would tell a seat that the unit exists.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Only the own unit has a record.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AUnitOutOfSightHasNoRecord()
    {
        var scene = new CombatScene(2);
        scene.Place(1, UnitType.Infantry, scene.Land(0));
        scene.Place(2, UnitType.Armor, scene.Land(9));
        scene.Change(state => state with { Settings = state.Settings with { FogOfWar = true } });
        MatchView view = ViewOf(scene);

        ImmutableArray<UnitBirth> births = UnitBirths.Of(scene.Map, scene.State, view, Nobody, view.Seat);

        Assert.Empty(view.OtherUnits);
        Assert.Equal(view.Own.Units.Length, births.Length);
        await Task.CompletedTask;
    }

    /// <summary>A record goes with the owner's unit, with every unit for an observer or an ended match, and never with a missile or a destroyed unit.</summary>
    [Fact]
    public void RecordsGoOnlyToThoseWhoMayReadThem()
    {
        var scene = new CombatScene(2);
        MatchUnit mine = scene.Place(1, UnitType.Infantry, scene.Land(0));
        MatchUnit enemy = scene.Place(2, UnitType.Armor, scene.Land(3));
        MatchUnit rocket = scene.Place(1, UnitType.Missile, scene.Land(6));
        MatchUnit lost = scene.Place(1, UnitType.Infantry, scene.Land(9));
        scene.Change(state => state with
        {
            Units = [.. state.Units.Where(unit => unit.Id != lost.Id)],
            ServiceRecords = state.ServiceRecords.SetItem(enemy.Id, new ServiceRecord { Kills = 3 }),
        });
        Dictionary<UnitId, MatchUnit> gone = new() { [lost.Id] = lost };
        scene.Change(state => state with { Seats = [.. state.Seats.Select(seat => seat with { LastTurn = ReportNaming(seat.Id, lost) })] });
        MatchView view = ViewOf(scene);
        ServiceRecord? Of(ImmutableArray<UnitBirth> births, MatchUnit unit) => births.Single(birth => birth.Unit == unit.Id).Service;

        ImmutableArray<UnitBirth> during = UnitBirths.Of(scene.Map, scene.State, view, gone, view.Seat);
        ImmutableArray<UnitBirth> observed = UnitBirths.Of(scene.Map, scene.State, view, gone, view.Seat, true);
        ImmutableArray<UnitBirth> all = UnitBirths.Of(scene.Map, scene.State, AllSidesView.For(scene.Map, scene.State), gone, null);
        scene.Change(state => state with { Result = new AgentWars.Core.Outcomes.MatchResult(AgentWars.Core.Outcomes.GameEndReason.LastSideStanding, null) });
        ImmutableArray<UnitBirth> ended = UnitBirths.Of(scene.Map, scene.State, view, gone, view.Seat);

        Assert.Equal(ServiceRecord.Empty, Of(during, mine));
        Assert.Null(Of(during, enemy));
        Assert.Null(Of(during, rocket));
        Assert.Null(Of(during, lost));
        Assert.All(new[] { observed, all, ended }, births => Assert.Equal(3, Of(births, enemy)!.Kills));
        Assert.Null(Of(all, rocket));
    }

    /// <summary>A mercenary of any side is marked hired.</summary>
    /// <remarks>
    /// <para>Purpose: The Mercenary row and the Forces count need it.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Both mercenaries are marked and the other unit is not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AHiredUnitIsMarkedAndAnEnemysToo()
    {
        var scene = new CombatScene(2);
        MatchUnit mine = scene.Place(1, UnitType.Infantry, scene.Land(0));
        MatchUnit enemy = scene.Place(2, UnitType.Infantry, scene.Land(3));
        MatchUnit regular = scene.Place(2, UnitType.Infantry, scene.Land(6));
        scene.Change(state => state with { Units = [.. state.Units.Select(unit => unit.Id == mine.Id || unit.Id == enemy.Id ? unit with { IsMercenary = true } : unit)] });
        MatchView view = ViewOf(scene);

        ImmutableArray<UnitBirth> births = UnitBirths.Of(scene.Map, scene.State, view, Nobody, view.Seat);

        Assert.True(births.Single(birth => birth.Unit == mine.Id).IsMercenary);
        Assert.True(births.Single(birth => birth.Unit == enemy.Id).IsMercenary);
        Assert.False(births.Single(birth => birth.Unit == regular.Id).IsMercenary);
        await Task.CompletedTask;
    }

    /// <summary>A Neutral infantry is offered for hire, and one aboard a carrier is not.</summary>
    /// <remarks>
    /// <para>Purpose: The reference offers only free units.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The free unit is for hire and the loaded one is not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ANeutralUnitIsForHireUnlessItIsLoaded()
    {
        var scene = new CombatScene(2);
        MatchUnit free = scene.Place(0, UnitType.Infantry, scene.Land(0));
        MatchUnit ship = scene.Place(0, UnitType.Naval, scene.Land(3));
        MatchUnit loaded = scene.Place(0, UnitType.Infantry, scene.Land(3));
        scene.SetCarrier(loaded.Id, ship.Id);
        MatchView view = ViewOf(scene);

        ImmutableArray<UnitBirth> births = UnitBirths.Of(scene.Map, scene.State, view, Nobody, view.Seat);

        Assert.True(births.Single(birth => birth.Unit == free.Id).ForHire);
        Assert.False(births.Single(birth => birth.Unit == loaded.Id).ForHire);
        Assert.False(births.Single(birth => birth.Unit == ship.Id).ForHire);
        await Task.CompletedTask;
    }

    /// <summary>A unit that the turn removed has a record when the seat report names it, and none when it does not.</summary>
    /// <remarks>
    /// <para>Purpose: The turn summary shows the flag and tooltip of a casualty that was never in sight.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One record, for the named casualty.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ACasualtyTheReportNamesHasARecord()
    {
        var scene = new CombatScene(2);
        scene.Place(1, UnitType.Infantry, scene.Land(0));
        MatchUnit named = scene.Place(2, UnitType.Armor, scene.Land(3));
        MatchUnit other = scene.Place(2, UnitType.Armor, scene.Land(6));
        Dictionary<UnitId, MatchUnit> gone = new() { [named.Id] = named, [other.Id] = other };
        scene.Change(state => state with { Units = [.. state.Units.Where(unit => unit.Id != named.Id && unit.Id != other.Id)] });
        MatchView view = ViewOf(scene);
        TurnReport report = new(view.Seat, new AgentWars.Core.Production.ProductionReport(view.Seat, ImmutableSortedDictionary<UnitType, int>.Empty, [], 0, 0, []), 0, 0, 0, [], [], [])
        {
            Combat = new CombatReport { EnemyLosses = [new UnitLoss(named.Id, named.Owner, named.Cell, LossCause.Melee, null)] },
        };
        view = view with { Own = view.Own with { LastTurn = report } };

        ImmutableArray<UnitBirth> births = UnitBirths.Of(scene.Map, scene.State, view, gone, view.Seat);

        Assert.Contains(births, birth => birth.Unit == named.Id);
        Assert.DoesNotContain(births, birth => birth.Unit == other.Id);
        await Task.CompletedTask;
    }

    /// <summary>An observer of every side gets a record for a casualty that any seat's report names.</summary>
    /// <remarks>
    /// <para>Purpose: The view of every side has no last report, so the first summary of a loaded match, built from the seats' reports, needs the casualties from the seats themselves.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Records for the casualties of both seats' reports, and none for a unit that no report names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AnObserverOfEverySideGetsTheCasualtiesOfEverySeatReport()
    {
        var scene = new CombatScene(2);
        scene.Place(1, UnitType.Infantry, scene.Land(0));
        MatchUnit first = scene.Place(2, UnitType.Armor, scene.Land(3));
        MatchUnit second = scene.Place(1, UnitType.Armor, scene.Land(6));
        MatchUnit other = scene.Place(2, UnitType.Armor, scene.Land(9));
        Dictionary<UnitId, MatchUnit> gone = new() { [first.Id] = first, [second.Id] = second, [other.Id] = other };
        scene.Change(state => state with { Units = [.. state.Units.Where(unit => !gone.ContainsKey(unit.Id))] });
        scene.Change(state => state with { Seats = [.. state.Seats.Select(seat => seat with { LastTurn = ReportNaming(seat.Id, seat.Id == scene.State.Seats[0].Id ? second : first) })] });

        ImmutableArray<UnitBirth> births = UnitBirths.Of(scene.Map, scene.State, AllSidesView.For(scene.Map, scene.State), gone, null);

        Assert.Contains(births, birth => birth.Unit == first.Id);
        Assert.Contains(births, birth => birth.Unit == second.Id);
        Assert.DoesNotContain(births, birth => birth.Unit == other.Id);
        await Task.CompletedTask;
    }

    /// <summary>Makes the report of a seat whose turn removed one unit.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the last report of a seat the loss that a record must name.</para>
    /// <para>When to use: After the unit is removed from the state.</para>
    /// <para>Expected outcome: A report with the unit as an own loss.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat of the report.</param>
    /// <param name="lost">The unit that was removed.</param>
    private static TurnReport ReportNaming(AgentWars.Core.Seats.SeatId seat, MatchUnit lost) =>
        new(seat, new AgentWars.Core.Production.ProductionReport(seat, ImmutableSortedDictionary<UnitType, int>.Empty, [], 0, 0, []), 0, 0, 0, [], [], [])
        {
            Combat = new CombatReport { OwnLosses = [new UnitLoss(lost.Id, lost.Owner, lost.Cell, LossCause.Melee, null)] },
        };

    /// <summary>The view as JSON names no birth of an enemy unit.</summary>
    /// <remarks>
    /// <para>Purpose: A scripted commander gets the view, and its briefing must not change.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The enemy unit is in the view only by its cell, and no member says where it was born.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task TheViewItselfHoldsNoBirthOfAnotherSide()
    {
        var scene = new CombatScene(2);
        scene.Place(1, UnitType.Infantry, scene.Land(0));
        MatchUnit enemy = scene.Place(2, UnitType.Armor, scene.Land(3));
        MatchView view = ViewOf(scene);

        SeenUnit seen = view.OtherUnits.Single(unit => unit.Id == enemy.Id);

        Assert.Equal(["Id", "Owner", "Cell", "DisplayOrder", "OriginCode", "StepsLost"], typeof(SeenUnit).GetProperties().Select(property => property.Name).Where(name => name != "EqualityContract"));
        Assert.NotNull(seen);
        await Task.CompletedTask;
    }
}
