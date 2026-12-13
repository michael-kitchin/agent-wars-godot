using System.Collections.Immutable;
using System.Text;
using AgentWars.Core.Combat;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Orders;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Host.Protocol;
using AgentWars.Host.Sessions;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions;

/// <summary>Checks that the host takes every kind of order from every seat through one checked path.</summary>
/// <remarks>
/// <para>Purpose: A human's Ready with a bad row is refused whole, an AI's bad rows are dropped one by one, and an answer about an unseen target never differs with a hidden unit there.</para>
/// <para>When to use: Runs with the host tests.</para>
/// <para>Expected outcome: Legal orders of any kind are accepted and resolved for a human in the first seat and in the third.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HostSessionOrderTests(MapFixture maps) : IClassFixture<MapFixture>
{
    /// <summary>The kinds of order besides moves.</summary>
    /// <remarks>
    /// <para>Purpose: A case runs once for each kind.</para>
    /// <para>When to use: With <see cref="BadRow"/>.</para>
    /// <para>Expected outcome: Five names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly string[] Kinds = ["ranged", "strike", "launch", "drop", "ferry"];

    /// <summary>Finds a hex beside another.</summary>
    /// <remarks>
    /// <para>Purpose: The fights need a target within armor range.</para>
    /// <para>When to use: By the scene and by the attacks on it.</para>
    /// <para>Expected outcome: The same neighbor for the same hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex.</param>
    private HexCell Neighbor(HexCell cell) => HexGrid.Disk(cell, 1).First(near => near != cell && maps.Map.Hexes.ContainsKey(near));

    /// <summary>Names the armor that the scene gives a seat.</summary>
    /// <remarks>
    /// <para>Purpose: The scene and the cases agree on the unit without passing it around.</para>
    /// <para>When to use: By the scene and by the attacks on it.</para>
    /// <para>Expected outcome: An ID that the opening does not use.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="seat">The index of the seat.</param>
    private static UnitId ArmorOf(MatchState state, int seat) => new(state.Seats[seat].Code, UnitType.Armor, 90 + seat);

    /// <summary>Puts a fight in front of the first and the third seat.</summary>
    /// <remarks>
    /// <para>Purpose: The opening units are too far apart for an attack on the first turn.</para>
    /// <para>When to use: As the <c>prepare</c> function of a harness.</para>
    /// <para>Expected outcome: Each of the two seats has an armor at its home with an enemy infantry beside it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The opening state.</param>
    private MatchState WithFight(MatchState state)
    {
        MatchState current = state;
        foreach (int seat in new[] { 0, 2 })
        {
            MatchUnit home = current.Units.First(unit => unit.Owner == Owner.Of(current.Seats[seat].Id));
            HexCell target = Neighbor(home.Cell);
            MatchUnit armor = new(ArmorOf(current, seat), home.Owner, home.Cell, home.Origin, 90 + seat);
            MatchUnit enemy = new(new UnitId(current.Seats[1].Code, UnitType.Infantry, 80 + seat), Owner.Of(current.Seats[1].Id), target, home.Origin, 80 + seat);
            current = current with { Units = [.. current.Units, armor, enemy] };
        }

        return current;
    }

    /// <summary>Orders a seat's armor to fire at the enemy beside it.</summary>
    /// <remarks>
    /// <para>Purpose: Gives a case one legal order.</para>
    /// <para>When to use: On a state from <see cref="WithFight"/>.</para>
    /// <para>Expected outcome: A legal ranged attack.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="seat">The index of the seat.</param>
    private RangedAttack Attack(MatchState state, int seat) => new(ArmorOf(state, seat), Neighbor(state.Units.First(unit => unit.Id == ArmorOf(state, seat)).Cell));

    /// <summary>Makes a set with one bad row of a kind.</summary>
    /// <remarks>
    /// <para>Purpose: The unit of the row does not exist, which is wrong for every kind.</para>
    /// <para>When to use: With each of <see cref="Kinds"/>.</para>
    /// <para>Expected outcome: A set with one row, which the host refuses.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="kind">The kind of order.</param>
    /// <param name="seat">The index of the seat.</param>
    private static OrderSet BadRow(MatchState state, string kind, int seat)
    {
        var missing = new UnitId(state.Seats[seat].Code, UnitType.Naval, 99);
        HexCell cell = state.Units[0].Cell;
        return kind switch
        {
            "ranged" => OrderSet.Empty with { RangedAttacks = [new RangedAttack(missing, cell)] },
            "strike" => OrderSet.Empty with { AirStrikes = [new AirStrike(missing, cell, StrikeTarget.Units)] },
            "launch" => OrderSet.Empty with { MissileLaunches = [new MissileLaunch(missing, cell)] },
            "drop" => OrderSet.Empty with { AirDrops = [new AirDropOrder(missing, cell)] },
            _ => OrderSet.Empty with { Ferries = [new FerryOrder(missing, cell)] },
        };
    }

    /// <summary>A Ready with a legal ranged attack is accepted and resolved, for a human in the first seat and in the third.</summary>
    /// <remarks>
    /// <para>Purpose: Every seat takes the same path, whatever its number.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The turn resolves and the fight shows in the next turn's view of each human.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ALegalRangedAttackIsAcceptedForTheFirstAndTheThirdSeat()
    {
        // With this seed both attacks hit. A hit is unlikely, because the targets stand in cities.
        const uint Seed = 17;
        await using var harness = new SessionTestHarness(maps.Map, "HAH", seed: Seed, prepare: WithFight);
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        TestClient third = await harness.ConnectSeatedClientAsync(3);
        MatchState state = WithFight(new HostedMatch(maps.Map, harness.Seats, Seed, new SeededRandomSources()).State);
        await first.SendAsync(new ReadyRequest(1, OrderSet.Empty with { RangedAttacks = [Attack(state, 0)] }));
        await third.SendAsync(new ReadyRequest(1, OrderSet.Empty with { RangedAttacks = [Attack(state, 2)] }));
        foreach (TestClient client in new[] { first, third })
        {
            SeatViewUpdate next = await client.WaitForViewAsync(update => update.View.TurnNumber == 2);
            CombatReport fights = next.View.Own.LastTurn!.Combat;
            Assert.Contains([.. fights.OwnLosses.Select(loss => loss.Cause), .. fights.EnemyLosses.Select(loss => loss.Cause)], cause => cause == LossCause.RangedAttack);
        }
    }

    /// <summary>A Ready with one bad row of each kind is refused whole, and the seat can send another.</summary>
    /// <remarks>
    /// <para>Purpose: A human fixes the plan instead of losing rows silently.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Each kind gets an invalid orders refusal with a text, and a good Ready is then accepted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task OneBadRowOfAnyKindRefusesTheWholeReady()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HAH", prepare: WithFight);
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        MatchState state = WithFight(new HostedMatch(maps.Map, harness.Seats, 1, new SeededRandomSources()).State);
        foreach (string kind in Kinds)
        {
            OrderSet bad = BadRow(state, kind, 0) with { RangedAttacks = [.. BadRow(state, kind, 0).RangedAttacks, Attack(state, 0)] };
            await first.SendAsync(new ReadyRequest(1, bad));
            RequestRejected refusal = await first.WaitForAsync<RequestRejected>(_ => true);
            Assert.Equal(RejectionReason.InvalidOrders, refusal.Reason);
            Assert.False(string.IsNullOrWhiteSpace(refusal.Detail));
        }

        await first.SendAsync(new ReadyRequest(1, OrderSet.Empty with { RangedAttacks = [Attack(state, 0)] }));
        SeatViewUpdate ready = await first.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 1) == SeatPhase.Ready);
        Assert.Equal(SeatPhase.Ready, SessionTestHarness.PhaseOf(ready, 1));
    }

    /// <summary>A Ready without one of the arrays is accepted, and a null set is refused on the wire.</summary>
    /// <remarks>
    /// <para>Purpose: A client may leave out the kinds it does not use, and a missing set must not stop the match.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The first is committed, and the second does not decode.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AMissingArrayIsAcceptedAndANullSetIsRefused()
    {
        await using var harness = new SessionTestHarness(maps.Map, "HH");
        TestClient first = await harness.ConnectSeatedClientAsync(1);
        Assert.Throws<FormatException>(() => MessageCodec.Decode<ClientMessage>(Encoding.UTF8.GetBytes("""{"kind":"ready","turnNumber":1,"orders":null}""")));
        var withoutArrays = MessageCodec.Decode<ClientMessage>(Encoding.UTF8.GetBytes("""{"kind":"ready","turnNumber":1,"orders":{"moves":[]}}"""));
        await first.SendAsync(withoutArrays);
        SeatViewUpdate ready = await first.WaitForViewAsync(update => SessionTestHarness.PhaseOf(update, 1) == SeatPhase.Ready);

        Assert.Equal(SeatPhase.Ready, SessionTestHarness.PhaseOf(ready, 1));
    }

    /// <summary>The answer for a target under fog is the same with and without a hidden unit there.</summary>
    /// <remarks>
    /// <para>Purpose: A refusal never says more than the view does.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: The problem text for each unseen target is equal with and without an enemy unit there, and some unseen target is legal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheAnswerForAnUnseenTargetNeverDependsOnAHiddenUnit()
    {
        SeatList seats = SessionTestHarness.SeatsFor("HH");
        var random = new SeededRandomSources();
        MatchState opening = new HostedMatch(maps.Map, seats, 1, random).State;
        MatchSeat mine = opening.Seats[0];
        MatchUnit home = opening.Units.First(unit => unit.Owner == Owner.Of(mine.Id));
        var missile = new MatchUnit(new UnitId(mine.Code, UnitType.Missile, 90), home.Owner, home.Cell, home.Origin, 90);
        MatchState placed = opening with { Units = [.. opening.Units, missile] };
        HashSet<HexCell> visible = [.. AgentWars.Core.Fog.SeatPerspective.For(maps.Map, placed, mine.Id).Visible];
        HexCell[] targets = [.. HexGrid.Disk(home.Cell, maps.Map.Profile.Rules.MissileRangeHexes).Where(cell => maps.Map.Hexes.ContainsKey(cell) && !visible.Contains(cell)).Take(50)];
        MatchState baseline = placed.WithSeat(mine.Id, seat => seat with { Intel = new SeatIntel(targets.Aggregate(seat.Intel.Hexes, (hexes, cell) => hexes.SetItem(cell, new HexIntel(false, 0))), seat.Intel.Units) });
        var hostedWithout = new HostedMatch(maps.Map, baseline, random);
        int legal = 0;
        foreach (HexCell target in targets)
        {
            var enemy = new MatchUnit(new UnitId(opening.Seats[1].Code, UnitType.Infantry, 95), Owner.Of(opening.Seats[1].Id), target, home.Origin, 95);
            var hostedWith = new HostedMatch(maps.Map, baseline with { Units = [.. baseline.Units, enemy] }, random);
            OrderSet launch = OrderSet.Empty with { MissileLaunches = [new MissileLaunch(missile.Id, target)] };
            string? without = hostedWithout.FindOrderProblem(mine.Id, launch);
            Assert.Equal(without, hostedWith.FindOrderProblem(mine.Id, launch));
            legal += without is null ? 1 : 0;
        }

        Assert.True(legal > 0, "No unseen target was legal.");
    }

    /// <summary>An AI plan with one bad row of each kind loses only those rows.</summary>
    /// <remarks>
    /// <para>Purpose: A faulty commander cannot spoil its seat's good rows.</para>
    /// <para>When to use: Runs with the host tests.</para>
    /// <para>Expected outcome: Every bad row goes, a move to the unit's own hex goes too, and the legal move and ranged attack stay.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAiPlanLosesOnlyItsBadRows()
    {
        SeatList seats = SessionTestHarness.SeatsFor("HAH");
        MatchState opening = WithFight(new HostedMatch(maps.Map, seats, 1, new SeededRandomSources()).State);
        SeatId ai = opening.Seats[1].Id;
        MatchUnit own = opening.Units.First(unit => unit.Owner == Owner.Of(ai));
        var missing = new UnitId(opening.Seats[1].Code, UnitType.Naval, 99);
        HexCell cell = own.Cell;
        var armor = new MatchUnit(new UnitId(opening.Seats[1].Code, UnitType.Armor, 91), own.Owner, cell, own.Origin, 91);
        MatchUnit enemy = opening.Units.First(unit => unit.Owner == Owner.Of(opening.Seats[0].Id)) with { Cell = Neighbor(cell) };
        opening = opening with { Units = [.. opening.Units.Where(unit => unit.Id != enemy.Id), armor, enemy] };
        var hosted = new HostedMatch(maps.Map, opening, new SeededRandomSources());
        HexCell step = HexGrid.Disk(cell, 1).First(destination => destination != cell && MoveRules.Check(maps.Map, hosted.State, ai, new UnitMove(armor.Id, destination)) is null);
        var stay = new UnitMove(armor.Id, step);
        var inPlace = new UnitMove(armor.Id, cell);
        var attack = new RangedAttack(armor.Id, enemy.Cell);
        OrderSet plan = OrderSet.Empty with
        {
            Moves = [new UnitMove(missing, cell), inPlace, stay],
            RangedAttacks = [new RangedAttack(missing, cell), attack],
            AirStrikes = [new AirStrike(missing, cell, StrikeTarget.Units)],
            MissileLaunches = [new MissileLaunch(missing, cell)],
            AirDrops = [new AirDropOrder(missing, cell)],
            Ferries = [new FerryOrder(missing, cell)],
        };

        OrderSet kept = hosted.ApplyAiPlan(ai, [], plan);

        Assert.Equal([stay], kept.Moves);
        Assert.DoesNotContain(inPlace, kept.Moves);
        Assert.Equal([attack], kept.RangedAttacks);
        Assert.Equal((0, 0, 0, 0), (kept.AirStrikes.Length, kept.MissileLaunches.Length, kept.AirDrops.Length, kept.Ferries.Length));
    }
}
