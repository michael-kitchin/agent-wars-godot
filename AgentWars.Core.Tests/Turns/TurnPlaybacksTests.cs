using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Combat;
using AgentWars.Core.Commanders;
using AgentWars.Core.Edits;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Movement;
using AgentWars.Core.Orders;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Randomness;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Tests.Fog;
using AgentWars.Core.Tests.Support;
using AgentWars.Core.Turns;
using AgentWars.Core.Units;
using AgentWars.Core.Views;

namespace AgentWars.Core.Tests.Turns;

/// <summary>Tests what a seat may watch of a resolved turn.</summary>
/// <remarks>
/// <para>Purpose: Checks that a playback holds nothing the seat could not see, and everything it could. Each case builds a ledger by hand, as the combat report tests do, and one test plays a scripted three-sided match.</para>
/// <para>When to use: Runs with the core tests.</para>
/// <para>Expected outcome: All tests pass.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TurnPlaybacksTests
{
    /// <summary>The start of every case: seat A at the middle, seat C near it, and seat C sees one more hex.</summary>
    /// <remarks>
    /// <para>Purpose: The same scene as the combat report tests.</para>
    /// <para>When to use: By the cases.</para>
    /// <para>Expected outcome: A state with two units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly MatchState _state;

    /// <summary>The hex where seat A's unit stands.</summary>
    /// <remarks>
    /// <para>Purpose: A hex that seat C does not see.</para>
    /// <para>When to use: By the cases.</para>
    /// <para>Expected outcome: A hex of the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly HexCell _middle;

    /// <summary>The hex where seat C's unit stands.</summary>
    /// <remarks>
    /// <para>Purpose: A hex that seat C sees.</para>
    /// <para>When to use: By the cases.</para>
    /// <para>Expected outcome: A hex of the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly HexCell _near;

    /// <summary>A hex that seat C sees through its intel.</summary>
    /// <remarks>
    /// <para>Purpose: A second visible hex.</para>
    /// <para>When to use: By the cases.</para>
    /// <para>Expected outcome: A neighbor of the near hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly HexCell _seen;

    /// <summary>Hexes that seat C does not see.</summary>
    /// <remarks>
    /// <para>Purpose: Places for hidden units, shooters and moves.</para>
    /// <para>When to use: By the cases.</para>
    /// <para>Expected outcome: Three distinct hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly HexCell[] _dark;

    /// <summary>Creates the scene.</summary>
    /// <remarks>
    /// <para>Purpose: Builds the state and picks the hexes.</para>
    /// <para>When to use: By xunit, for each case.</para>
    /// <para>Expected outcome: Hexes that seat C sees and does not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public TurnPlaybacksTests()
    {
        MatchState start = FogFixture.Start([SeatKind.Ai, SeatKind.Ai, SeatKind.Ai]);
        _middle = FogFixture.Center(start);
        HexCell[] ring = FogFixture.Ring(_middle, 3);
        _near = ring[0];
        _seen = HexGrid.Disk(_near, 1).First(cell => cell != _near && cell != _middle && FogFixture.Map.Hexes.ContainsKey(cell));
        _state = start with
        {
            Units = [FogFixture.Unit(start.Seats[0], UnitType.Infantry, 1, _middle), FogFixture.Unit(start.Seats[2], UnitType.Infantry, 1, _near)],
            Control = ImmutableSortedDictionary<HexCell, Owner>.Empty,
        };
        _state = _state.WithSeat(C, seat => seat with { Intel = new SeatIntel(seat.Intel.Hexes.SetItem(_seen, new HexIntel(true, 1)), seat.Intel.Units) });
        HashSet<HexCell> visible = [.. SeatPerspective.For(FogFixture.Map, _state, C).Visible];
        _dark = [.. FogFixture.Ring(_middle, 3).Concat(FogFixture.Ring(_middle, 4)).Where(cell => !visible.Contains(cell) && cell != _near).Take(3)];
    }

    /// <summary>Seat A.</summary>
    /// <remarks>
    /// <para>Purpose: The seat that fires and moves.</para>
    /// <para>When to use: By the cases.</para>
    /// <para>Expected outcome: The first seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private SeatId A => _state.Seats[0].Id;

    /// <summary>Seat C.</summary>
    /// <remarks>
    /// <para>Purpose: The seat whose playback is checked.</para>
    /// <para>When to use: By the cases.</para>
    /// <para>Expected outcome: The third seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private SeatId C => _state.Seats[2].Id;

    /// <summary>Builds the playback of seat C for a ledger, with an empty report unless one is given.</summary>
    /// <remarks>
    /// <para>Purpose: Calls the builder as the strategic turn does.</para>
    /// <para>When to use: By the cases.</para>
    /// <para>Expected outcome: The playback.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ledger">The ledger.</param>
    /// <param name="after">The state after the turn, or null for the same state.</param>
    /// <param name="report">The combat report, or null for an empty one.</param>
    /// <param name="seat">The seat, or null for seat C.</param>
    private TurnPlayback ForC(CombatLedger ledger, MatchState? after = null, CombatReport? report = null, SeatId? seat = null) =>
        TurnPlaybacks.For(FogFixture.Map, ledger, _state, after ?? _state, seat ?? C, report ?? new CombatReport());

    /// <summary>Makes an empty ledger.</summary>
    /// <remarks>
    /// <para>Purpose: The builder reads a ledger that the cases fill by hand.</para>
    /// <para>When to use: By the cases.</para>
    /// <para>Expected outcome: A ledger on the scene's state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private CombatLedger Ledger() => new(FogFixture.Map, _state, new ScriptedRandomSource());

    /// <summary>Makes a die.</summary>
    /// <remarks>
    /// <para>Purpose: A die with a kind, an owner and a hex.</para>
    /// <para>When to use: By the cases.</para>
    /// <para>Expected outcome: A die.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="kind">The kind.</param>
    /// <param name="owner">The owner, or null.</param>
    /// <param name="cell">The hex of the die.</param>
    private static DieRoll Die(DieRollKind kind, Owner? owner, HexCell cell) =>
        new() { Kind = kind, Owner = owner, Unit = UnitType.Infantry, Defense = null, Threshold = 3, Face = 2, Cell = cell };

    /// <summary>Makes a unit of seat A that has an ID the tests can search for.</summary>
    /// <remarks>
    /// <para>Purpose: A unit that is in no state, so its ID appearing in a message is a leak.</para>
    /// <para>When to use: By the cases.</para>
    /// <para>Expected outcome: A unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="ordinal">The unit's number.</param>
    private MatchUnit AUnit(int ordinal) => FogFixture.Unit(_state.Seats[0], UnitType.Infantry, ordinal, _middle);

    /// <summary>The four ways a move can be seen.</summary>
    /// <remarks>
    /// <para>Purpose: Each end of a move is judged by what the seat saw at that time.</para>
    /// <para>When to use: By <see cref="AnEnemyMoveShowsOnlyTheEndsTheSeatSaw"/>.</para>
    /// <para>Expected outcome: Whether each end is seen, and whether the move is sent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static TheoryData<bool, bool, bool> MoveCases => new() { { true, true, true }, { true, false, true }, { false, true, true }, { false, false, false } };

    /// <summary>An enemy march shows the ends that were in sight and hides the others.</summary>
    /// <remarks>
    /// <para>Purpose: The start is judged before the turn and the end after it. An unknown end is null, and a move with no known end is not sent.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The ends match the case.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="startSeen">Whether the start hex is in sight.</param>
    /// <param name="endSeen">Whether the end hex is in sight.</param>
    /// <param name="sent">Whether the move is sent.</param>
    [Theory]
    [MemberData(nameof(MoveCases))]
    public void AnEnemyMoveShowsOnlyTheEndsTheSeatSaw(bool startSeen, bool endSeen, bool sent)
    {
        MatchUnit mover = AUnit(5);
        HexCell start = startSeen ? _seen : _dark[0];
        HexCell end = endSeen ? _near : _dark[1];
        MatchState before = _state with { Units = [.. _state.Units, mover with { Cell = start }] };
        MatchState after = _state with { Units = [.. _state.Units, mover with { Cell = end }] };
        CombatLedger ledger = new(FogFixture.Map, before, new ScriptedRandomSource());
        ledger.UnitMoves.Add(new UnitMoveRecord(mover.Id, mover.Owner, start, end, []));

        TurnPlayback playback = TurnPlaybacks.For(FogFixture.Map, ledger, before, after, C, new CombatReport());

        if (!sent)
        {
            Assert.Empty(playback.Moves);
            return;
        }

        PlaybackMove move = Assert.Single(playback.Moves);
        Assert.Equal(startSeen ? start : null, move.From);
        Assert.Equal(endSeen ? end : null, move.To);
    }

    /// <summary>An enemy ferry whose path crosses a hidden hex has no path.</summary>
    /// <remarks>
    /// <para>Purpose: A path would show the hidden hex.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Both ends known and no path.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnEnemyFerryThroughAHiddenHexHasNoPath()
    {
        MatchUnit flyer = FogFixture.Unit(_state.Seats[0], UnitType.Air, 3, _seen);
        MatchState before = _state with { Units = [.. _state.Units, flyer] };
        MatchState after = _state with { Units = [.. _state.Units, flyer with { Cell = _near }] };
        CombatLedger ledger = new(FogFixture.Map, before, new ScriptedRandomSource());
        ledger.UnitMoves.Add(new UnitMoveRecord(flyer.Id, flyer.Owner, _seen, _near, [_seen, _dark[0], _near]));

        PlaybackMove move = Assert.Single(TurnPlaybacks.For(FogFixture.Map, ledger, before, after, C, new CombatReport()).Moves);

        Assert.Equal((_seen, _near), (move.From, move.To));
        Assert.Empty(move.Path);
    }

    /// <summary>A hidden shooter that hits this seat has no origin, no owner and no die in the playback.</summary>
    /// <remarks>
    /// <para>Purpose: The combat report already names the loss. The playback must not add who fired.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: One shot with no origin, none of the shooter's dice, and the loss.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHiddenShooterIsHiddenAndSeveralAreOneRow()
    {
        CombatLedger ledger = Ledger();
        ledger.Shots.Add(new ShotRecord(Owner.Of(A), _dark[0], _near, false, false));
        ledger.Shots.Add(new ShotRecord(Owner.Of(A), _dark[1], _near, true, false));
        ledger.RangedDice.Add(Die(DieRollKind.Ranged, Owner.Of(A), _dark[0]));
        UnitId lost = new(_state.Seats[2].Code, UnitType.Infantry, 1);
        var loss = new UnitLoss(lost, Owner.Of(C), _near, LossCause.RangedAttack, Owner.Of(A));
        ledger.Losses.Add(loss);
        var report = new CombatReport { OwnLosses = [loss] };

        TurnPlayback playback = ForC(ledger, report: report);

        PlaybackShot shot = Assert.Single(playback.Shots);
        Assert.Equal((null, null, _near, false), (shot.Owner, shot.From, shot.To, shot.FromAir));
        Assert.Empty(playback.RangedDice);
        Assert.Equal(lost, Assert.Single(playback.Losses).Unit);
    }

    /// <summary>A shooter in sight before the turn is shown with its die.</summary>
    /// <remarks>
    /// <para>Purpose: The positive case beside the hidden one.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The shot keeps its origin and owner, and the die is sent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AShooterInSightKeepsItsOriginAndDie()
    {
        CombatLedger ledger = Ledger();
        ledger.Shots.Add(new ShotRecord(Owner.Of(A), _seen, _near, true, false));
        ledger.RangedDice.Add(Die(DieRollKind.Ranged, Owner.Of(A), _seen));

        TurnPlayback playback = ForC(ledger);

        Assert.Equal(new PlaybackShot(Owner.Of(A), _seen, _near, true), Assert.Single(playback.Shots));
        Assert.Single(playback.RangedDice);
    }

    /// <summary>A shooter whose hex comes into sight only after the turn stays hidden, and so does its die.</summary>
    /// <remarks>
    /// <para>Purpose: Fire starts before anybody moves, so its origin depends on the perspective before the turn.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No origin and no die.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AShooterSeenOnlyAfterTheTurnStaysHidden()
    {
        MatchState after = _state.WithSeat(C, seat => seat with { Intel = new SeatIntel(seat.Intel.Hexes.SetItem(_dark[0], new HexIntel(true, 2)), seat.Intel.Units) });
        CombatLedger ledger = Ledger();
        ledger.Shots.Add(new ShotRecord(Owner.Of(A), _dark[0], _near, false, false));
        ledger.RangedDice.Add(Die(DieRollKind.Ranged, Owner.Of(A), _dark[0]));

        TurnPlayback playback = ForC(ledger, after);

        Assert.Null(Assert.Single(playback.Shots).From);
        Assert.Empty(playback.RangedDice);
    }

    /// <summary>This seat's return fire at a hidden attacker is not sent.</summary>
    /// <remarks>
    /// <para>Purpose: The line's target is the attacker's hex, which this seat may not know.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No shot.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OwnReturnFireAtAHiddenAttackerIsNotSent()
    {
        CombatLedger ledger = Ledger();
        ledger.Shots.Add(new ShotRecord(Owner.Of(C), _near, _dark[0], false, true));

        Assert.Empty(ForC(ledger).Shots);
    }

    /// <summary>An enemy launch has no origin, and this seat's own launch has one.</summary>
    /// <remarks>
    /// <para>Purpose: The origin of a foreign missile is never told.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Only the owner's playback holds the launch hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyTheLauncherLearnsWhereAMissileCameFrom()
    {
        var missile = new UnitId(_state.Seats[0].Code, UnitType.Missile, 1);
        CombatLedger ledger = Ledger();
        ledger.Launches.Add(new MissileLaunchRecord { Unit = missile, Owner = Owner.Of(A), From = _dark[0], Target = _near, TargetController = null });
        var own = new CombatReport { MissileStrikes = [new MissileStrikeReport(Owner.Of(A), _near, 1, 0, 0, 0, missile, _dark[0])] };
        var seen = new CombatReport { MissileStrikes = [new MissileStrikeReport(Owner.Of(A), _near, 1, 0, 0, 0)] };

        Assert.Equal(_dark[0], Assert.Single(ForC(ledger, report: own, seat: A).Launches).From);
        Assert.Null(Assert.Single(ForC(ledger, report: seen).Launches).From);
    }

    /// <summary>A hidden air strike that gets home has no origin, unit, owner or attack die.</summary>
    /// <remarks>
    /// <para>Purpose: The attack die names the striker's owner, so a hidden striker's die is not sent, while this seat's own anti-air die is.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A flight with only its target, and one die.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHiddenAirStrikeShowsOnlyItsTarget()
    {
        MatchUnit striker = FogFixture.Unit(_state.Seats[0], UnitType.Air, 2, _dark[0]);
        CombatLedger ledger = Ledger();
        ledger.AirDice.Add(Die(DieRollKind.AirStrike, Owner.Of(A), _near));
        ledger.AirDice.Add(Die(DieRollKind.AntiAir, Owner.Of(C), _near));
        ledger.Flights.Add(new FlightRecord { Unit = striker.Id, Owner = striker.Owner, From = _dark[0], To = _near, Returns = true, Landed = [], AttackDie = 0 });

        TurnPlayback playback = ForC(ledger);

        PlaybackFlight flight = Assert.Single(playback.Flights);
        Assert.Equal((null, null, null, _near, true), (flight.Unit, flight.Owner, flight.From, flight.To, flight.Returns));
        Assert.Equal(DieRollKind.AntiAir, Assert.Single(playback.AirDice).Kind);
        Assert.Contains(ForC(ledger, seat: A).AirDice, die => die.Kind == DieRollKind.AirStrike);
    }

    /// <summary>Losses land in the stage that ended with them, and one past the last count is melee.</summary>
    /// <remarks>
    /// <para>Purpose: An air unit that lost its base after combat belongs to melee.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Missiles, air and melee for three losses.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void LossesLandInTheRightStage()
    {
        CombatLedger ledger = Ledger();
        UnitLoss First() => new(new UnitId(_state.Seats[2].Code, UnitType.Infantry, 11), Owner.Of(C), _near, LossCause.Missile, Owner.Of(A));
        UnitLoss Second() => new(new UnitId(_state.Seats[2].Code, UnitType.Infantry, 12), Owner.Of(C), _near, LossCause.AirStrike, Owner.Of(A));
        UnitLoss Third() => new(new UnitId(_state.Seats[2].Code, UnitType.Air, 13), Owner.Of(C), _near, LossCause.AirBaseLost, null);
        ledger.Losses.Add(First());
        ledger.EndStage(PlaybackStage.Missiles);
        ledger.Losses.Add(Second());
        ledger.EndStage(PlaybackStage.Air);
        ledger.EndStage(PlaybackStage.Ranged);
        ledger.EndStage(PlaybackStage.Movement);
        ledger.EndStage(PlaybackStage.Melee);
        ledger.Losses.Add(Third());
        var report = new CombatReport { OwnLosses = [First(), Second(), Third()] };

        PlaybackStage[] stages = [.. ForC(ledger, report: report).Losses.Select(loss => loss.Stage)];

        Assert.Equal([PlaybackStage.Missiles, PlaybackStage.Air, PlaybackStage.Melee], stages);
    }

    /// <summary>The text of a playback that hides something holds neither the hidden hex nor the hidden unit.</summary>
    /// <remarks>
    /// <para>Purpose: The leak test. It searches the serialized message, which is what a client could read.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The hidden hexes and the hidden unit's ID are not in the text, and the full playback holds them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHidingPlaybackDoesNotContainWhatItHides()
    {
        MatchUnit hidden = AUnit(77);
        MatchUnit mover = AUnit(78);
        MatchState before = _state with { Units = [.. _state.Units, hidden with { Cell = _dark[0] }, mover with { Cell = _dark[1] }] };
        CombatLedger ledger = new(FogFixture.Map, before, new ScriptedRandomSource());
        ledger.Shots.Add(new ShotRecord(Owner.Of(A), _dark[0], _near, false, false));
        ledger.Flights.Add(new FlightRecord { Unit = hidden.Id, Owner = hidden.Owner, From = _dark[0], To = _near, Returns = true, Landed = [], AttackDie = 0 });
        ledger.AirDice.Add(Die(DieRollKind.AirStrike, Owner.Of(A), _near));
        ledger.RangedDice.Add(Die(DieRollKind.Ranged, Owner.Of(A), _dark[0]));
        ledger.UnitMoves.Add(new UnitMoveRecord(mover.Id, mover.Owner, _dark[1], _dark[2], []));

        string text = JsonSerializer.Serialize(TurnPlaybacks.For(FogFixture.Map, ledger, before, before, C, new CombatReport()), ViewJson.Options);
        string everything = JsonSerializer.Serialize(TurnPlaybacks.Full(ledger, before), ViewJson.Options);

        foreach (string secret in new[] { _dark[0].ToString(), _dark[1].ToString(), _dark[2].ToString(), hidden.Id.ToString(), mover.Id.ToString() })
        {
            Assert.DoesNotContain(secret, text, StringComparison.Ordinal);
            Assert.Contains(secret, everything, StringComparison.Ordinal);
        }
    }

    /// <summary>Another side's cargo moves with its ship, but the seat is not told that it is cargo.</summary>
    /// <remarks>
    /// <para>Purpose: No view tells a seat who is aboard another side's carrier, so a playback must not either. The owner and an observer of every side are told, also of a unit that boarded this turn.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The carrier is in the owner's and the full playback only, and the same holds for the passengers of a flight.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnlyTheOwnerIsToldWhoIsAboard()
    {
        MatchUnit ship = FogFixture.Unit(_state.Seats[0], UnitType.Naval, 4, _seen);
        MatchUnit plane = FogFixture.Unit(_state.Seats[0], UnitType.Air, 6, _seen);
        MatchUnit cargo = AUnit(5) with { Cell = _seen };
        MatchUnit flyer = AUnit(7) with { Cell = _seen };
        MatchState before = _state with { Units = [.. _state.Units, ship, plane, cargo, flyer] };
        MatchState after = _state with { Units = [.. _state.Units, ship with { Cell = _near }, plane, cargo with { Cell = _near, Carrier = ship.Id }, flyer with { Carrier = plane.Id }] };
        CombatLedger ledger = new(FogFixture.Map, before, new ScriptedRandomSource());
        ledger.UnitMoves.Add(new UnitMoveRecord(ship.Id, ship.Owner, _seen, _near, []));
        ledger.UnitMoves.Add(new UnitMoveRecord(cargo.Id, cargo.Owner, _seen, _near, []) { Carrier = ship.Id });
        ledger.Flights.Add(new FlightRecord { Unit = plane.Id, Owner = plane.Owner, From = _seen, To = _near, Returns = true, Landed = [], AttackDie = null, Aboard = [flyer.Id] });

        TurnPlayback seen = TurnPlaybacks.For(FogFixture.Map, ledger, before, after, C, new CombatReport());

        Assert.Equal(2, seen.Moves.Length);
        Assert.All(seen.Moves, move => Assert.Null(move.Carrier));
        Assert.Empty(Assert.Single(seen.Flights).Aboard);
        Assert.DoesNotContain(flyer.Id.ToString(), JsonSerializer.Serialize(seen, ViewJson.Options), StringComparison.Ordinal);
        foreach (TurnPlayback told in new[] { TurnPlaybacks.For(FogFixture.Map, ledger, before, after, A, new CombatReport()), TurnPlaybacks.Full(ledger, before) })
        {
            Assert.Equal(ship.Id, told.Moves.Single(move => move.Unit == cargo.Id).Carrier);
            Assert.Equal([flyer.Id], Assert.Single(told.Flights).Aboard);
        }
    }

    /// <summary>A unit that goes ashore into sight does not tell where its ship is.</summary>
    /// <remarks>
    /// <para>Purpose: The start of the move is the ship's hidden hex.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A move with only its end, and neither the ship nor its hex in the text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALandingDoesNotTellWhereTheShipIs()
    {
        MatchUnit ship = FogFixture.Unit(_state.Seats[0], UnitType.Naval, 4, _dark[0]);
        MatchUnit lander = AUnit(5) with { Cell = _dark[0], Carrier = ship.Id };
        MatchState before = _state with { Units = [.. _state.Units, ship, lander] };
        MatchState after = _state with { Units = [.. _state.Units, ship, lander with { Cell = _seen, Carrier = null }] };
        CombatLedger ledger = new(FogFixture.Map, before, new ScriptedRandomSource());
        ledger.UnitMoves.Add(new UnitMoveRecord(lander.Id, lander.Owner, _dark[0], _seen, []));

        TurnPlayback seen = TurnPlaybacks.For(FogFixture.Map, ledger, before, after, C, new CombatReport());

        PlaybackMove move = Assert.Single(seen.Moves);
        Assert.Equal((null, _seen), (move.From, move.To));
        string text = JsonSerializer.Serialize(seen, ViewJson.Options);
        Assert.DoesNotContain(_dark[0].ToString(), text, StringComparison.Ordinal);
        Assert.DoesNotContain(ship.Id.ToString(), text, StringComparison.Ordinal);
    }

    /// <summary>Infantry that was dropped out of sight and then marched into sight does not tell where it landed.</summary>
    /// <remarks>
    /// <para>Purpose: The seat knew the unit before the turn, but at its airport and not at the hidden hex where its move starts. A unit can board, be dropped and follow its march in one turn.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: A move with no start, no flight, and no hidden hex in the text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADropOutOfSightIsNotToldByTheMoveThatFollows()
    {
        MatchUnit plane = FogFixture.Unit(_state.Seats[0], UnitType.Air, 6, _seen);
        MatchUnit rider = AUnit(5) with { Cell = _seen };
        MatchState before = _state with { Units = [.. _state.Units, plane, rider] };
        MatchState after = _state with { Units = [.. _state.Units, plane, rider with { Cell = _near }] };
        CombatLedger ledger = new(FogFixture.Map, before, new ScriptedRandomSource());
        ledger.Flights.Add(new FlightRecord { Unit = plane.Id, Owner = plane.Owner, From = _seen, To = _dark[0], Returns = true, Landed = [rider.Id], AttackDie = null, Aboard = [rider.Id] });
        ledger.UnitMoves.Add(new UnitMoveRecord(rider.Id, rider.Owner, _dark[0], _near, []));

        TurnPlayback seen = TurnPlaybacks.For(FogFixture.Map, ledger, before, after, C, new CombatReport());

        PlaybackMove move = Assert.Single(seen.Moves);
        Assert.Equal((null, _near), (move.From, move.To));
        Assert.Empty(seen.Flights);
        Assert.DoesNotContain(_dark[0].ToString(), JsonSerializer.Serialize(seen, ViewJson.Options), StringComparison.Ordinal);
    }

    /// <summary>A resolved turn writes down who sailed aboard, who went ashore and who flew along.</summary>
    /// <remarks>
    /// <para>Purpose: Boarding happens before the first stage and a landing in the movement stage, so the two records are checked on a turn that the engine resolves.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: The unit that boarded moves with its ship, and the unit that left its ship by a move has no carrier.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ATurnRecordsBoardingsAndLandings()
    {
        GameMap map = FogFixture.Map;
        bool IsWater(HexCell cell) => map.Hexes.TryGetValue(cell, out StrategicHex? hex) && hex.Terrain == TerrainKind.Water;
        bool IsLand(HexCell cell) => map.Hexes.TryGetValue(cell, out StrategicHex? hex) && hex.Terrain != TerrainKind.Water;
        HexCell harbor = map.Hexes.Values.Where(hex => hex.Terrain == TerrainKind.Coastal).Select(hex => hex.Cell).Order()
            .First(cell => HexGrid.Disk(cell, 1).Any(IsWater) && HexGrid.Disk(cell, 1).Any(other => other != cell && IsLand(other)));
        HexCell sea = HexGrid.Disk(harbor, 1).First(IsWater);
        HexCell shore = HexGrid.Disk(harbor, 1).First(other => other != harbor && IsLand(other));
        MatchSeat seat = _state.Seats[0];
        MatchUnit leaving = FogFixture.Unit(seat, UnitType.Naval, 4, harbor);
        MatchUnit staying = FogFixture.Unit(seat, UnitType.Naval, 5, harbor);
        MatchUnit boarder = FogFixture.Unit(seat, UnitType.Infantry, 6, harbor);
        MatchUnit lander = FogFixture.Unit(seat, UnitType.Infantry, 7, harbor) with { Carrier = staying.Id };
        MatchState before = _state with { Units = [leaving, staying, boarder, lander] };
        var orders = new OrderSet
        {
            Boardings = [new BoardingOrder(boarder.Id, leaving.Id)],
            Moves = [new UnitMove(leaving.Id, sea), new UnitMove(lander.Id, shore)],
        };

        CombatLedger ledger = TurnCombat.Resolve(map, before, [(Owner.Of(seat.Id), orders)], new SeededRandomSources());

        (UnitId, HexCell, UnitId?)[] moved = [.. ledger.UnitMoves.Select(move => (move.Unit, move.To, move.Carrier))];
        Assert.Equal([(leaving.Id, sea, null), (boarder.Id, sea, leaving.Id), (lander.Id, shore, null)], moved);
    }

    /// <summary>Plays a scripted three-sided match and checks every seat's playback against what it could see.</summary>
    /// <remarks>
    /// <para>Purpose: No text of a playback may hold a hex or a unit that the seat had no way to know.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: No row names a hex that the seat had no way to know, and some playback has rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ScriptedTurnsNeverNameAHexTheSeatCouldNotSee()
    {
        GameMap map = RecordedStates.MapOf("western_europe");
        var settings = new MatchSettings(GameSize.Small, new VictorySettings(VictoryRule.LastSideStanding, null), true);
        var random = new SeededRandomSources();
        MatchState state = MatchSetup.Create(map, new NewMatchRequest(settings, [new SeatRequest(SeatKind.Ai), new SeatRequest(SeatKind.Ai), new SeatRequest(SeatKind.Ai)], 424242), random);
        int rows = 0;
        for (int turn = 0; turn < 12 && state.Result is null; turn++)
        {
            Dictionary<SeatId, OrderSet> orders = [];
            foreach (MatchSeat seat in state.Seats.Where(candidate => candidate.IsActive))
            {
                CommanderPlan plan = ScriptedPlay.Plan(MatchViewProjection.For(map, state, seat.Id), map);
                state = plan.Edits.Aggregate(state, (edited, edit) => SeatEdits.Apply(map, edited, seat.Id, edit).State);
                orders[seat.Id] = plan.Orders;
            }

            MatchState before = state;
            TurnResult result = StrategicTurn.Resolve(state, map, orders, random);
            Assert.NotNull(result.FullPlayback);
            foreach (SeatPlayback seatPlayback in result.Playbacks)
            {
                rows += PlaybackKnowledge.Check(map, before, result, seatPlayback);
            }

            state = result.State;
        }

        Assert.True(rows > 0, "The match never showed one seat another owner's activity.");
    }
}
