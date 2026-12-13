using System.Collections.Immutable;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Fog;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Turns;

/// <summary>Checks what each seat may know about the fights of a turn.</summary>
/// <remarks>
/// <para>Purpose: For each visibility rule, a seat that knows and a seat that does not. Seat A sits at the middle, seat C three hexes away, and the hidden hex is on the far side of the ring, seen by neither.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: A report holds a row only for the seat that caused it, fought in the hex, controlled the hex or sees it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class CombatReportsTests
{
    private readonly MatchState _state;

    private readonly HexCell _middle;

    private readonly HexCell _near;

    private readonly HexCell _hidden;

    private readonly HexCell _seenByC;

    /// <summary>Sets up three seats on a quiet part of the map.</summary>
    /// <remarks>
    /// <para>Purpose: Seat A's infantry stands at the middle and seat C's three hexes away.</para>
    /// <para>When to use: Before each case.</para>
    /// <para>Expected outcome: The hexes and the state are ready.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public CombatReportsTests()
    {
        MatchState start = FogFixture.Start([SeatKind.Ai, SeatKind.Ai, SeatKind.Ai]);
        _middle = FogFixture.Center(start);
        HexCell[] ring = FogFixture.Ring(_middle, 3);
        _near = ring[0];
        _hidden = ring[ring.Length / 2];
        _seenByC = HexGrid.Disk(_near, 1).First(cell => cell != _near && cell != _middle && FogFixture.Map.Hexes.ContainsKey(cell));
        _state = start with
        {
            Units = [FogFixture.Unit(start.Seats[0], UnitType.Infantry, 1, _middle), FogFixture.Unit(start.Seats[2], UnitType.Infantry, 1, _near)],
            Control = ImmutableSortedDictionary<HexCell, Owner>.Empty,
        };
    }

    private SeatId A => _state.Seats[0].Id;

    private SeatId B => _state.Seats[1].Id;

    private SeatId C => _state.Seats[2].Id;

    private CombatLedger Ledger() => new(FogFixture.Map, _state, new ScriptedRandomSource());

    private CombatReport Report(CombatLedger ledger, SeatId seat, IReadOnlyList<FortificationReport>? fortifications = null) =>
        CombatReports.For(FogFixture.Map, ledger, fortifications ?? [], _state, ledger.State, seat);

    private UnitLoss BsLoss(HexCell cell, SeatId by) => new(new UnitId(_state.Seats[1].Code, UnitType.Infantry, 7), Owner.Of(B), cell, LossCause.Melee, Owner.Of(by));

    /// <summary>A seat always gets its own losses with the owner responsible, and others do not get them as their own.</summary>
    /// <remarks>
    /// <para>Purpose: The reference tells its commanders who was responsible, whatever fog hides.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: B has the row as its own, in a hex it cannot see.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASeatAlwaysKnowsItsOwnLossesAndWhoCausedThem()
    {
        CombatLedger ledger = Ledger();
        ledger.Losses.Add(BsLoss(_hidden, A));
        CombatReport own = Report(ledger, B);
        Assert.Equal(Owner.Of(A), Assert.Single(own.OwnLosses).By);
        Assert.Empty(own.EnemyLosses);
    }

    /// <summary>An enemy loss is known to the seat that caused it, one that fought in the hex and one that sees it.</summary>
    /// <remarks>
    /// <para>Purpose: Each rule has a seat that knows it, and a seat that sees nothing does not.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A knows by cause, C knows by sight, and C does not know a loss in the hidden hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnEnemyLossIsKnownByTheCauseTheFightAndSight()
    {
        CombatLedger hidden = Ledger();
        hidden.Losses.Add(BsLoss(_hidden, A));
        Assert.Single(Report(hidden, A).EnemyLosses);
        Assert.Empty(Report(hidden, C).EnemyLosses);
        CombatLedger fought = Ledger();
        fought.Losses.Add(BsLoss(_middle, C));
        Assert.Single(Report(fought, A).EnemyLosses);
        CombatLedger seen = Ledger();
        seen.Losses.Add(BsLoss(_seenByC, A));
        Assert.Single(Report(seen, C).EnemyLosses);
    }

    /// <summary>An infrastructure loss is known to the cause, the controller before the turn and a seat that sees the hex.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the three rules and a seat that has none of them.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A knows by cause, C by control, and B by neither in the hidden hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnInfrastructureLossIsKnownByTheCauseTheControllerAndSight()
    {
        CombatLedger ledger = Ledger();
        ledger.InfrastructureLosses.Add(new InfrastructureLoss(_hidden, StrikeTarget.Urban, 2, 0, Owner.Of(A)));
        Assert.Single(Report(ledger, A).Infrastructure);
        Assert.Empty(Report(ledger, B).Infrastructure);
        Assert.Empty(Report(ledger, C).Infrastructure);
        MatchState controlled = _state with { Control = _state.Control.SetItem(_hidden, Owner.Of(C)) };
        Assert.Single(CombatReports.For(FogFixture.Map, ledger, [], controlled, ledger.State, C).Infrastructure);
        CombatLedger seen = Ledger();
        seen.InfrastructureLosses.Add(new InfrastructureLoss(_seenByC, StrikeTarget.Airport, 1, 0, Owner.Of(B)));
        Assert.Single(Report(seen, C).Infrastructure);
    }

    /// <summary>Only the launching seat gets a missile's ID and origin.</summary>
    /// <remarks>
    /// <para>Purpose: Others who know of the strike get the owner and the target.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A gets both, C sees the target and gets neither, and B hears nothing of a strike in the hidden hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyTheLauncherGetsTheMissileAndItsOrigin()
    {
        CombatLedger ledger = Ledger();
        var missile = new UnitId(_state.Seats[0].Code, UnitType.Missile, 1);
        ledger.Launches.Add(new MissileLaunchRecord { Unit = missile, Owner = Owner.Of(A), From = _middle, Target = _seenByC, TargetController = null, UrbanDestroyed = 1 });
        MissileStrikeReport own = Assert.Single(Report(ledger, A).MissileStrikes);
        Assert.Equal((missile, _middle), (own.Missile, own.From));
        MissileStrikeReport seen = Assert.Single(Report(ledger, C).MissileStrikes);
        Assert.Equal((Owner.Of(A), _seenByC, null, null), (seen.Owner, seen.Target, seen.Missile, seen.From));
        Assert.Empty(Report(ledger, B).MissileStrikes);
    }

    /// <summary>A fortification loss goes to the owner of the hex and to a seat that has explored it.</summary>
    /// <remarks>
    /// <para>Purpose: A seat that neither owns nor has explored the hex hears nothing.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A owns the hex and knows, and B does not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AFortificationLossGoesToTheOwnerAndTheExplorers()
    {
        CombatLedger ledger = Ledger();
        FortificationReport[] rows = [new FortificationReport(_hidden, Owner.Of(A), 1, 2)];
        Assert.Single(Report(ledger, A, rows).Fortifications);
        Assert.Empty(Report(ledger, B, rows).Fortifications);
    }

    /// <summary>Ferries, drops and head-on holds are the seat's own.</summary>
    /// <remarks>
    /// <para>Purpose: Another seat's flights are not in a report.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A has its own ferry, drop and held unit, and C has none of them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void FerriesDropsAndHeadOnHoldsAreTheSeatsOwn()
    {
        CombatLedger ledger = Ledger();
        var air = new UnitId(_state.Seats[0].Code, UnitType.Air, 1);
        ledger.Ferries.Add(new FerryMove(air, Owner.Of(A), _middle, _near, [_near]));
        ledger.Drops.Add(new AirDropRecord(air, Owner.Of(A), _middle, _near, true, []));
        UnitId held = _state.Units[0].Id;
        ledger.HeadOnContacts = [new HeadOnRecord(_middle, _near, _middle, 1, 0.1, [held], [])];
        CombatReport own = Report(ledger, A);
        Assert.Single(own.Ferries);
        Assert.Single(own.AirDrops);
        Assert.Equal([held], own.HeadOnHeld);
        CombatReport other = Report(ledger, C);
        Assert.Empty(other.Ferries);
        Assert.Empty(other.AirDrops);
        Assert.Empty(other.HeadOnHeld);
    }
}
