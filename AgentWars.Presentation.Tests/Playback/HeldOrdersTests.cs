using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;
using AgentWars.Presentation.Playback;

namespace AgentWars.Presentation.Tests.Playback;

/// <summary>Tests which orders stay drawn while units move.</summary>
/// <remarks>
/// <para>Purpose: Ports the cases of the reference's <c>ordersHeldForPlayback.test.ts</c> that apply here.</para>
/// <para>When to use: Runs with the presentation tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HeldOrdersTests
{
    /// <summary>The start hex.</summary>
    private static readonly HexCell A = HexCell.Parse("831f25fffffffff");

    /// <summary>The end hex.</summary>
    private static readonly HexCell B = HexCell.Parse("831f24fffffffff");

    /// <summary>The owner.</summary>
    private static readonly Owner Mine = Owner.Of(new SeatId(1));

    /// <summary>The unit.</summary>
    private static readonly UnitId Unit = new(new SideCode(SeatKind.Human, 1), UnitType.Infantry, 1);

    /// <summary>Makes a march that ends in a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the tests short.</para>
    /// <para>When to use: By the tests.</para>
    /// <para>Expected outcome: A standing order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="target">The target, or null.</param>
    private static StandingOrder March(HexCell? target) => new()
    {
        Unit = Unit,
        Owner = Mine,
        Type = StandingOrderType.March,
        Status = StandingOrderStatus.EnRoute,
        Origin = A,
        CreatedTurn = 1,
        Target = target,
        TargetUnit = null,
        MaxDistance = null,
        AvoidsEnemies = false,
        Waypoints = [],
        WaypointIndex = 0,
        TurnEnds = [],
        TurnsRemaining = 1,
        NextMove = null,
    };

    /// <summary>A march is held when its unit arrived this turn.</summary>
    /// <remarks>
    /// <para>Purpose: The line must not vanish before the unit gets there.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: One held order that starts where the unit started.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AMarchIsHeldWhenItsUnitArrived()
    {
        var playback = new TurnPlayback(1) { Moves = [new PlaybackMove(Unit, Mine, A, B, [])] };
        HeldOrder held = Assert.Single(HeldOrders.Marches([March(B)], _ => B, playback));
        Assert.Equal((Unit, A, B), (held.Unit, held.From, held.Destination));
    }

    /// <summary>A march is not held when the unit did not arrive or did not leave.</summary>
    /// <remarks>
    /// <para>Purpose: Only arrivals keep their lines.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: Nothing held for an unfinished march, an order with no target and a move that stayed in place.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OtherMarchesAreNotHeld()
    {
        var moved = new TurnPlayback(1) { Moves = [new PlaybackMove(Unit, Mine, A, B, [])] };
        Assert.Empty(HeldOrders.Marches([March(B)], _ => A, moved));
        Assert.Empty(HeldOrders.Marches([March(null)], _ => B, moved));
        var stayed = new TurnPlayback(1) { Moves = [new PlaybackMove(Unit, Mine, B, B, [])] };
        Assert.Empty(HeldOrders.Marches([March(B)], _ => B, stayed));
        Assert.Empty(HeldOrders.Marches([March(B)], _ => null, moved));
    }

    /// <summary>A ferry is held with its flown path.</summary>
    /// <remarks>
    /// <para>Purpose: A ferry's line follows the path that was flown, else the whole move.</para>
    /// <para>When to use: Runs with the presentation tests.</para>
    /// <para>Expected outcome: The flown path when there is one, the two ends when there is none, and nothing when it ended elsewhere.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AFerryIsHeldWithItsPath()
    {
        HexCell middle = HexCell.Parse("83194bfffffffff");
        var flown = new TurnPlayback(1) { Moves = [new PlaybackMove(Unit, Mine, A, B, [A, middle, B])] };
        Assert.Equal([A, middle, B], Assert.Single(HeldOrders.Ferries([new FerryOrder(Unit, B)], flown)).Path);
        var plain = new TurnPlayback(1) { Moves = [new PlaybackMove(Unit, Mine, A, B, [])] };
        Assert.Equal([A, B], Assert.Single(HeldOrders.Ferries([new FerryOrder(Unit, B)], plain)).Path);
        Assert.Empty(HeldOrders.Ferries([new FerryOrder(Unit, middle)], plain));
    }
}
