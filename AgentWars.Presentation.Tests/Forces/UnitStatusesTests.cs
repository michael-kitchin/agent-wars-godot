using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Presentation.Forces;
using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Tests.Board;
using AgentWars.Presentation.Tests.Surface;

namespace AgentWars.Presentation.Tests.Forces;

/// <summary>Checks the status table of the Forces tab.</summary>
/// <remarks>
/// <para>Purpose: The idle rule is the user's: not embarked, nothing drafted this turn, and no standing order or one holding on the unit's own hex, with Defend and Hold fire named.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: Each case gives the status kind and text of the table.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
[Collection(LoadedMapsGroup.Name)]
public sealed class UnitStatusesTests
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
    public UnitStatusesTests(MapFixture maps) => _maps = maps;

    /// <summary>Starts a match and gives the map, the view and a unit with no order.</summary>
    /// <remarks>
    /// <para>Purpose: Every test starts from a real opening with its orders cleared.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The map, a view with no standing orders, and an infantry unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private (GameMap Map, MatchView View, OwnUnit Unit) Start()
    {
        GameMap map = _maps.Map("western_europe");
        MatchView view = OpeningMatch.ViewOf(map, OpeningMatch.Start(map, false, SeatKind.Human, SeatKind.Ai, SeatKind.Ai), 1);
        view = view with { Own = view.Own with { StandingOrders = [] } };
        return (map, view, view.Own.Units.First(unit => unit.Id.Type == UnitType.Infantry && unit.Carrier is null));
    }

    /// <summary>Makes a standing order for a unit.</summary>
    /// <remarks>
    /// <para>Purpose: The tests set orders of chosen type, status and target.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: An order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    /// <param name="type">The type.</param>
    /// <param name="status">The status.</param>
    /// <param name="target">The target, or null.</param>
    private static StandingOrder Order(OwnUnit unit, StandingOrderType type, StandingOrderStatus status, HexCell? target) => new()
    {
        Unit = unit.Id,
        Owner = Owner.Of(new SeatId(1)),
        Type = type,
        Status = status,
        Origin = unit.Cell,
        CreatedTurn = 1,
        Target = target,
        TargetUnit = null,
        MaxDistance = null,
        AvoidsEnemies = false,
        Waypoints = [],
        WaypointIndex = 0,
        TurnEnds = [],
        TurnsRemaining = 0,
        NextMove = null,
    };

    /// <summary>Gives the status of a unit under a view and drafts.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens the tests.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The unit's status.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="view">The view.</param>
    /// <param name="unit">The unit.</param>
    /// <param name="drafts">The drafts.</param>
    private static UnitStatus StatusOf(GameMap map, MatchView view, OwnUnit unit, OrderDrafts? drafts = null) => UnitStatuses.Of(map, view, drafts ?? OrderDrafts.Empty)[unit.Id];

    /// <summary>Gives a view the standing order.</summary>
    /// <remarks>
    /// <para>Purpose: Shortens the tests.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: The view with the order as its only one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The view.</param>
    /// <param name="order">The order.</param>
    private static MatchView WithOrder(MatchView view, StandingOrder order) => view with { Own = view.Own with { StandingOrders = [order] } };

    /// <summary>A unit with no order and a march holding on its own hex are idle.</summary>
    /// <remarks>
    /// <para>Purpose: The user's idle rule.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Idle with the text Idle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AUnitWithNoOrderOrAHoldingMarchIsIdle()
    {
        (GameMap map, MatchView view, OwnUnit unit) = Start();
        Assert.Equal(new UnitStatus(UnitStatusKind.Idle, "Idle"), StatusOf(map, view, unit));
        MatchView holding = WithOrder(view, Order(unit, StandingOrderType.March, StandingOrderStatus.Holding, unit.Cell));
        Assert.Equal(new UnitStatus(UnitStatusKind.Idle, "Idle"), StatusOf(map, holding, unit));
    }

    /// <summary>A march on its way shows its target.</summary>
    /// <remarks>
    /// <para>Purpose: Moving units name the hex they go to.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Moving with the target's code.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMarchEnRouteShowsMovingWithTheTargetCode()
    {
        (GameMap map, MatchView view, OwnUnit unit) = Start();
        HexCell target = HexGrid.Disk(unit.Cell, 2).First(cell => cell != unit.Cell && map.Hexes.ContainsKey(cell));
        UnitStatus status = StatusOf(map, WithOrder(view, Order(unit, StandingOrderType.March, StandingOrderStatus.EnRoute, target)), unit);
        Assert.Equal(UnitStatusKind.Moving, status.Kind);
        Assert.Equal("Moving → " + HexCodes.For(map)[target], status.Text);
    }

    /// <summary>Defend and Hold fire keep their own names when holding.</summary>
    /// <remarks>
    /// <para>Purpose: They are not idle, and a Defend of another hex names it.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Holding kinds with the names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void DefendAndHoldFireAreHoldingAndNotIdle()
    {
        (GameMap map, MatchView view, OwnUnit unit) = Start();
        Assert.Equal(new UnitStatus(UnitStatusKind.Holding, "Defend"), StatusOf(map, WithOrder(view, Order(unit, StandingOrderType.Defend, StandingOrderStatus.Holding, unit.Cell)), unit));
        Assert.Equal(new UnitStatus(UnitStatusKind.Holding, "Hold fire"), StatusOf(map, WithOrder(view, Order(unit, StandingOrderType.HoldFire, StandingOrderStatus.Holding, null)), unit));
        HexCell other = HexGrid.Disk(unit.Cell, 2).First(cell => cell != unit.Cell && map.Hexes.ContainsKey(cell));
        UnitStatus elsewhere = StatusOf(map, WithOrder(view, Order(unit, StandingOrderType.Defend, StandingOrderStatus.Holding, other)), unit);
        Assert.Equal(UnitStatusKind.Holding, elsewhere.Kind);
        Assert.Equal("Defend → " + HexCodes.For(map)[other], elsewhere.Text);
    }

    /// <summary>A carried unit is embarked, and a draft makes a unit not idle.</summary>
    /// <remarks>
    /// <para>Purpose: Embarked wins over everything, and drafts win over the standing order.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The carrier's name, and Fire with a target code.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ACarriedUnitIsEmbarkedAndADraftMakesAUnitActing()
    {
        (GameMap map, MatchView view, OwnUnit unit) = Start();
        UnitId carrier = view.Own.Units.First(other => other.Id != unit.Id).Id;
        OwnUnit carried = unit with { Carrier = carrier };
        MatchView aboard = view with { Own = view.Own with { Units = [.. view.Own.Units.Select(other => other.Id == unit.Id ? carried : other)] } };
        Assert.Equal(new UnitStatus(UnitStatusKind.Embarked, "Embarked, " + UnitLabels.Of(carrier)), StatusOf(map, aboard, carried));
        HexCell target = HexGrid.Disk(unit.Cell, 1).First(cell => cell != unit.Cell && map.Hexes.ContainsKey(cell));
        OrderDrafts drafts = OrderDrafts.Empty.With(new RangedAttack(unit.Id, target));
        UnitStatus firing = StatusOf(map, view, unit, drafts);
        Assert.Equal(UnitStatusKind.Acting, firing.Kind);
        Assert.Equal("Fire → " + HexCodes.For(map)[target], firing.Text);
    }
}
