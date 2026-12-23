using System.Collections.Immutable;
using AgentWars.Core.Combat;
using AgentWars.Core.Fog;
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
    /// <summary>The state before and after the turn.</summary>
    /// <remarks>
    /// <para>Purpose: Holds two units, so each seat sees only the hexes around its own.</para>
    /// <para>When to use: By every case, as the state of the ledger and of both perspectives.</para>
    /// <para>Expected outcome: One infantry of seat A at the middle, one of seat C three hexes away, and no controlled hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly MatchState _state;

    /// <summary>The hex of seat A's unit.</summary>
    /// <remarks>
    /// <para>Purpose: A place that seat A sees.</para>
    /// <para>When to use: Where a case needs a hex that seat A knows.</para>
    /// <para>Expected outcome: The center of the fixture.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly HexCell _middle;

    /// <summary>The hex of seat C's unit.</summary>
    /// <remarks>
    /// <para>Purpose: A place that seat C sees.</para>
    /// <para>When to use: Where a case needs a hex that seat C holds a unit in.</para>
    /// <para>Expected outcome: A hex three away from the middle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly HexCell _near;

    /// <summary>A hex on the far side of the ring.</summary>
    /// <remarks>
    /// <para>Purpose: A place where nobody may learn of a fight by sight.</para>
    /// <para>When to use: Where a case needs a hex that no seat sees.</para>
    /// <para>Expected outcome: A hex that neither unit sees and no seat has explored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly HexCell _hidden;

    /// <summary>A hex beside seat C's unit.</summary>
    /// <remarks>
    /// <para>Purpose: A place that one seat knows and the others do not.</para>
    /// <para>When to use: Where a case needs a row that only seat C may get by sight.</para>
    /// <para>Expected outcome: A hex that seat C sees and has explored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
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
        _state = _state.WithSeat(C, seat => seat with { Intel = new SeatIntel(seat.Intel.Hexes.SetItem(_seenByC, new HexIntel(true, 1)), seat.Intel.Units) });
    }

    /// <summary>The first seat.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the cases short.</para>
    /// <para>When to use: As the seat that causes most of the rows.</para>
    /// <para>Expected outcome: The ID of seat 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private SeatId A => _state.Seats[0].Id;

    /// <summary>The second seat.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the cases short.</para>
    /// <para>When to use: As the seat that has no unit and sees nothing.</para>
    /// <para>Expected outcome: The ID of seat 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private SeatId B => _state.Seats[1].Id;

    /// <summary>The third seat.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the cases short.</para>
    /// <para>When to use: As the bystander that sees some of the hexes.</para>
    /// <para>Expected outcome: The ID of seat 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private SeatId C => _state.Seats[2].Id;

    /// <summary>Makes an empty ledger on the state.</summary>
    /// <remarks>
    /// <para>Purpose: Each case writes its own rows.</para>
    /// <para>When to use: At the start of a case.</para>
    /// <para>Expected outcome: A ledger with no losses, and dice that fail when drawn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private CombatLedger Ledger() => new(FogFixture.Map, _state, new ScriptedRandomSource());

    /// <summary>Builds the report of one seat.</summary>
    /// <remarks>
    /// <para>Purpose: The state does not change in these cases, so only the rows decide what a seat learns.</para>
    /// <para>When to use: After the rows of a case are in the ledger.</para>
    /// <para>Expected outcome: The report that the seat would get.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The ledger with the rows.</param>
    /// <param name="seat">The seat that reads the report.</param>
    /// <param name="fortifications">The fortification losses, or null for none.</param>
    private CombatReport Report(CombatLedger ledger, SeatId seat, IReadOnlyList<FortificationReport>? fortifications = null) =>
        CombatReports.For(FogFixture.Map, ledger, fortifications ?? [], _state, ledger.State, seat);

    /// <summary>Makes the loss of an infantry unit of seat B.</summary>
    /// <remarks>
    /// <para>Purpose: Most cases ask who hears of the same loss.</para>
    /// <para>When to use: For a row of a ledger.</para>
    /// <para>Expected outcome: A melee loss, which a case can change to another cause.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex where the unit was lost.</param>
    /// <param name="by">The seat that destroyed it.</param>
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

    /// <summary>An enemy loss is known to the seat whose missile caused it, one that fought in the hex and one that sees it.</summary>
    /// <remarks>
    /// <para>Purpose: Each rule has a seat that knows it, and a seat that sees nothing does not.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A knows by its missile, C knows by sight, and C does not know a loss in the hidden hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnEnemyLossIsKnownByTheCauseTheFightAndSight()
    {
        CombatLedger hidden = Ledger();
        hidden.Losses.Add(BsLoss(_hidden, A) with { Cause = LossCause.Missile });
        hidden.Launches.Add(new MissileLaunchRecord { Unit = new UnitId(_state.Seats[0].Code, UnitType.Missile, 1), Owner = Owner.Of(A), From = _middle, Target = _hidden, TargetController = null });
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
    /// <para>Expected outcome: A owns both hexes and gets both rows, C gets only the hex it has explored, and B gets none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AFortificationLossGoesToTheOwnerAndTheExplorers()
    {
        CombatLedger ledger = Ledger();
        FortificationReport[] rows = [new FortificationReport(_hidden, Owner.Of(A), 1, 2), new FortificationReport(_seenByC, Owner.Of(A), 1, 2)];
        Assert.Equal(2, Report(ledger, A, rows).Fortifications.Length);
        Assert.Equal(_seenByC, Assert.Single(Report(ledger, C, rows).Fortifications).Cell);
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
        ledger.HeadOnContacts = [new HeadOnRecord { Low = _middle, High = _near, Held = _middle, Seed = 1, Roll = 0.1, Holding = [held], Entering = [] }];
        CombatReport own = Report(ledger, A);
        Assert.Single(own.Ferries);
        Assert.Single(own.AirDrops);
        Assert.Equal([held], own.HeadOnHeld);
        CombatReport other = Report(ledger, C);
        Assert.Empty(other.Ferries);
        Assert.Empty(other.AirDrops);
        Assert.Empty(other.HeadOnHeld);
    }

    /// <summary>A seat that destroys an attacker out of its sight is not told the unit or its hex.</summary>
    /// <remarks>
    /// <para>Purpose: Return fire can hit an attacker in a hex that the defender does not see, and the infantry of a drop that was shot down is recorded at its base.</para>
    /// <para>When to use: After a change to the report or to the losses.</para>
    /// <para>Expected outcome: The seat gets neither row, the owner of the units gets both, and a seat that sees the hex gets them too.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAttackerDestroyedOutOfSightIsNotNamed()
    {
        CombatLedger ledger = Ledger();
        ledger.Losses.Add(BsLoss(_hidden, A) with { Cause = LossCause.ReturnFire });
        ledger.Losses.Add(BsLoss(_hidden, A) with { Cause = LossCause.DropLost });
        ledger.Losses.Add(BsLoss(_hidden, A) with { Cause = LossCause.CarrierLost });
        Assert.Empty(Report(ledger, A).EnemyLosses);
        Assert.Equal(3, Report(ledger, B).OwnLosses.Length);
        CombatLedger seen = Ledger();
        seen.Losses.Add(BsLoss(_seenByC, C) with { Cause = LossCause.ReturnFire });
        Assert.Single(Report(seen, C).EnemyLosses);
    }
}
