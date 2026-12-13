using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Combat;
using AgentWars.Core.Commanders;
using AgentWars.Core.Edits;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Randomness;
using AgentWars.Core.Scenarios;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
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
        ledger.Flights.Add(new FlightRecord(striker.Id, striker.Owner, _dark[0], _near, true, [], 0));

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
        ledger.Flights.Add(new FlightRecord(hidden.Id, hidden.Owner, _dark[0], _near, true, [], 0));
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

    /// <summary>Plays a scripted three-sided match and checks every seat's playback against what it could see.</summary>
    /// <remarks>
    /// <para>Purpose: Any hex in a row of another owner must be visible to the seat before or after the turn, or a hex where it fought.</para>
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
                rows += CountUnseen(map, before, result, seatPlayback);
            }

            state = result.State;
        }

        Assert.True(rows > 0, "The match never showed one seat another owner's activity.");
    }

    /// <summary>Counts the rows of a playback and fails on any hex that the seat could not know.</summary>
    /// <remarks>
    /// <para>Purpose: The check of the match test, for one seat and one turn.</para>
    /// <para>When to use: By <see cref="ScriptedTurnsNeverNameAHexTheSeatCouldNotSee"/>.</para>
    /// <para>Expected outcome: The number of rows of other owners.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="before">The state before the turn.</param>
    /// <param name="result">The resolved turn.</param>
    /// <param name="seatPlayback">The playback to check.</param>
    private static int CountUnseen(GameMap map, MatchState before, TurnResult result, SeatPlayback seatPlayback)
    {
        SeatId seat = seatPlayback.Seat;
        Owner me = Owner.Of(seat);
        SeatPerspective seenBefore = SeatPerspective.For(map, before, seat);
        SeatPerspective seenAfter = SeatPerspective.For(map, result.State, seat);
        CombatReport report = result.Reports.First(row => row.Seat == seat).Combat;
        HashSet<HexCell> known = [.. seenBefore.Visible, .. seenAfter.Visible, .. report.OwnLosses.Select(loss => loss.Cell), .. before.Units.Where(unit => unit.Owner == me).Select(unit => unit.Cell), .. result.State.Units.Where(unit => unit.Owner == me).Select(unit => unit.Cell), .. report.MissileStrikes.Select(strike => strike.Target)];
        TurnPlayback playback = seatPlayback.Playback;
        int rows = 0;
        foreach (PlaybackMove move in playback.Moves.Where(row => row.Owner != me))
        {
            rows++;
            Assert.True((move.From is null || known.Contains(move.From.Value)) && (move.To is null || known.Contains(move.To.Value)), $"A move of {move.Unit} names a hex that {seat} could not know.");
        }

        foreach (PlaybackFlight flight in playback.Flights.Where(row => row.Owner != me))
        {
            rows++;
            Assert.True(known.Contains(flight.To) && (flight.From is null || known.Contains(flight.From.Value)), $"A flight names a hex that {seat} could not know.");
        }

        foreach (PlaybackShot shot in playback.Shots.Where(row => row.Owner != me))
        {
            rows++;
            Assert.True(known.Contains(shot.To) && (shot.From is null || known.Contains(shot.From.Value)), $"A shot names a hex that {seat} could not know.");
        }

        return rows;
    }
}
