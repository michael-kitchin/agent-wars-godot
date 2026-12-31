using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Fire;
using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using AgentWars.Core.Memories;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Battles.Beats;
using AgentWars.Core.Units;

namespace AgentWars.Core.Tests.Consultations;

/// <summary>Tests of when a commander is consulted after a beat of a battle.</summary>
/// <remarks>
/// <para>Purpose: Ports the gating cases of the reference's <c>afterResolutionTacticalBeat.test.ts</c> and <c>consultationPolicyTacticalRangedAirActivity.test.ts</c>, and covers the skips, the seat list and the subscriptions of a beat.</para>
/// <para>When to use: Runs with the Core tests.</para>
/// <para>Expected outcome: Passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleConsultsTests
{
    /// <summary>The world of the cases. Seat 1 is the human and seat 2 leads by a commander.</summary>
    /// <remarks>
    /// <para>Purpose: Gives the cells, the seats and the map.</para>
    /// <para>When to use: By every case.</para>
    /// <para>Expected outcome: A world that never changes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly BattleWorld World = BattleWorld.Start();

    /// <summary>The seat that a commander leads.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>opponent</c>.</para>
    /// <para>When to use: By every case.</para>
    /// <para>Expected outcome: Seat 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId Ai = new(2);

    /// <summary>The seat of the human, who a commander leads in the battles between two sides.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's <c>opponent2</c> stands for the second commander of such a battle.</para>
    /// <para>When to use: By the battles between two sides.</para>
    /// <para>Expected outcome: Seat 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly SeatId Other = new(1);

    /// <summary>Makes a sub-unit of an owner.</summary>
    /// <remarks>
    /// <para>Purpose: The ID carries the number, so every sub-unit of a case is distinct.</para>
    /// <para>When to use: By the battles of the cases.</para>
    /// <para>Expected outcome: An infantry sub-unit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="owner">The owner.</param>
    /// <param name="number">The number.</param>
    /// <param name="cell">The cell.</param>
    private static SubUnit Sub(Owner owner, int number, HexCell cell) => BattleWorld.Sub(owner, UnitType.Infantry, number, cell);

    /// <summary>Makes a march.</summary>
    /// <remarks>
    /// <para>Purpose: A march of a sub-unit from one cell to another.</para>
    /// <para>When to use: By the playbacks of the cases.</para>
    /// <para>Expected outcome: The march with no path.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="number">The sub-unit's number.</param>
    /// <param name="from">Where it started.</param>
    /// <param name="to">Where it stopped.</param>
    private static PlaybackMarch March(int number, HexCell from, HexCell to) => new(BattleWorld.Id(UnitType.Infantry, number), from, to, null);

    /// <summary>Makes the battle of a case.</summary>
    /// <remarks>
    /// <para>Purpose: A human leads against seat 2, or two commanders fight.</para>
    /// <para>When to use: By the cases.</para>
    /// <para>Expected outcome: The battle with the sub-units given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="shape">The shape of the battle.</param>
    /// <param name="units">The sub-units.</param>
    private static Battle Battle(BattleShape shape, params SubUnit[] units) =>
        Template().Battle with { Parties = new BattleParties(World.Human, World.Ai, shape), SubUnits = [.. units] };

    /// <summary>Gets a battle to copy from.</summary>
    /// <remarks>
    /// <para>Purpose: The world's own battle holds the hex and the ID.</para>
    /// <para>When to use: By <see cref="Battle"/>.</para>
    /// <para>Expected outcome: A battle context.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static BattleContext Template() => World.With();

    /// <summary>Gives the state two commanders instead of a human and a commander.</summary>
    /// <remarks>
    /// <para>Purpose: A battle between two sides needs two led seats.</para>
    /// <para>When to use: By the battles between two sides.</para>
    /// <para>Expected outcome: Seat 1 is led by a commander.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static MatchState TwoCommanders() => World.State with { Seats = [.. World.State.Seats.Select(seat => seat with { Kind = SeatKind.Ai })] };

    /// <summary>A beat where nothing happened is a reason to consult the idle opposing party.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the first case of the reference file.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The decision consults on the policy alone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnIdleOpposingPartyIsConsulted()
    {
        Battle battle = Battle(BattleShape.WithHuman, Sub(World.Human, 1, World.Core[0]), Sub(World.Ai, 2, World.Core[0]));
        BattleConsultDecision decision = BattleConsults.Evaluate(World.State, battle, new BeatPlayback(), Ai, true);
        Assert.True(decision.Consult);
        Assert.True(decision.PolicyOnly);
        Assert.Equal(Ai, decision.Seat);
    }

    /// <summary>An opposing party that marched, with nothing else to see, is left alone.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the second case.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: No consultation and the reference's absence reason.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnOpposingPartyThatMarchedIsNotConsulted()
    {
        Battle battle = Battle(BattleShape.WithHuman, Sub(World.Human, 1, World.Core[1]), Sub(World.Ai, 2, World.Core[1]));
        var playback = new BeatPlayback { OpposingMoves = [March(2, World.Core[0], World.Core[1])] };
        BattleConsultDecision decision = BattleConsults.Evaluate(World.State, battle, playback, Ai, true);
        Assert.False(decision.Consult);
        Assert.Equal("no_new_consult", decision.AbsenceReason);
    }

    /// <summary>A march of the human is a reason to consult, even when the opposing party marched too.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the third case.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The decision consults on the policy alone.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHumanMarchIsReasonToConsult()
    {
        Battle battle = Battle(BattleShape.WithHuman, Sub(World.Human, 1, World.Core[1]), Sub(World.Ai, 2, World.Core[3]));
        var playback = new BeatPlayback { LeadMoves = [March(1, World.Core[0], World.Core[1])], OpposingMoves = [March(2, World.Core[2], World.Core[3])] };
        BattleConsultDecision decision = BattleConsults.Evaluate(World.State, battle, playback, Ai, true);
        Assert.True(decision.Consult);
        Assert.True(decision.PolicyOnly);
    }

    /// <summary>The loss of a sub-unit of the seat is a mandatory reason, even after a march.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fourth case, and the rule that the reason names the sub-unit.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: One <c>unit_destroyed</c> override for the lost sub-unit, and the decision is not policy only.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ALostSubUnitIsAMandatoryReason()
    {
        Battle battle = Battle(BattleShape.WithHuman, Sub(World.Human, 1, World.Core[0]), Sub(World.Ai, 3, World.Core[0]));
        var playback = new BeatPlayback { OpposingMoves = [March(3, World.Core[1], World.Core[0])], RangedRemoved = [Sub(World.Ai, 2, World.Core[0])] };
        BattleConsultDecision decision = BattleConsults.Evaluate(World.State, battle, playback, Ai, true);
        Assert.True(decision.Consult);
        Assert.False(decision.PolicyOnly);
        ConsultOverride reason = Assert.Single(decision.Overrides);
        Assert.Equal("unit_destroyed", reason.Type);
        Assert.Equal(BattleWorld.Id(UnitType.Infantry, 2), reason.SubUnit);
    }

    /// <summary>A beat whose only change is a damaged sub-unit of the seat consults the seat.</summary>
    [Fact]
    public void ADamagedSubUnitOfTheSeatCountsAsTheEnemyActing()
    {
        Battle battle = Battle(BattleShape.WithHuman, Sub(World.Human, 1, World.Core[0]), Sub(World.Ai, 2, World.Core[1]));
        var own = new BeatPlayback { Damaged = [new(BattleWorld.Id(UnitType.Infantry, 2), World.Ai, World.Core[1])] };
        var theirs = new BeatPlayback { Damaged = [new(BattleWorld.Id(UnitType.Infantry, 1), World.Human, World.Core[0])] };

        Assert.True(BeatActivityPolicy.EnemyActed(World.State, battle, own, Ai));
        Assert.False(BeatActivityPolicy.EnemyActed(World.State, battle, theirs, Ai));
    }

    /// <summary>A roster with one side left skips the consultation.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fifth case, and the mutual wipe-out of two sides.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The reference's <c>no_units_in_battle</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ADecidedRosterSkipsTheConsultation()
    {
        BattleConsultDecision human = BattleConsults.Evaluate(World.State, Battle(BattleShape.WithHuman, Sub(World.Human, 1, World.Core[1])), new BeatPlayback(), Ai, true);
        Assert.False(human.Consult);
        Assert.Equal("no_units_in_battle", human.AbsenceReason);
        BattleConsultDecision wiped = BattleConsults.Evaluate(TwoCommanders(), Battle(BattleShape.TwoParty), new BeatPlayback(), Ai, true);
        Assert.Equal(BattleConsultStatus.NoUnits, wiped.Status);
    }

    /// <summary>A seat with no model or key is never asked.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the second skip, and its order before the roster check.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The reference's <c>consult_failed</c>, even for a decided roster.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASeatWithoutAModelIsNotAsked()
    {
        BattleConsultDecision decision = BattleConsults.Evaluate(World.State, Battle(BattleShape.WithHuman), new BeatPlayback(), Ai, false);
        Assert.Equal(BattleConsultStatus.NoModel, decision.Status);
        Assert.Equal("consult_failed", decision.AbsenceReason);
    }

    /// <summary>A battle against the neutral garrison and a battle that ended give no consultation and no reason.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the first and fourth skips.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The statuses, with no absence reason, and no seats to ask.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ANeutralPartyAndAnEndedBattleAreSkipped()
    {
        Battle neutral = Battle(BattleShape.WithHuman, Sub(World.Human, 1, World.Core[0]), Sub(Owner.Neutral, 2, World.Core[0]));
        neutral = neutral with { Parties = new BattleParties(World.Human, Owner.Neutral, BattleShape.WithHuman) };
        BattleConsultDecision decision = BattleConsults.Evaluate(World.State, neutral, new BeatPlayback(), Ai, true);
        Assert.Equal(BattleConsultStatus.NeutralParty, decision.Status);
        Assert.Null(decision.AbsenceReason);
        Assert.True(BattleConsults.Seats(World.State, neutral).IsEmpty);
        Battle ended = Battle(BattleShape.TwoParty, Sub(World.Human, 1, World.Core[0]), Sub(World.Ai, 2, World.Core[0])) with { EndReason = BattleEndReason.Quiet };
        Assert.Equal(BattleConsultStatus.BattleEnded, BattleConsults.Evaluate(TwoCommanders(), ended, new BeatPlayback(), Ai, true).Status);
        Assert.True(BattleConsults.Seats(TwoCommanders(), ended).IsEmpty);
    }

    /// <summary>A seat that is no party of a battle between two sides is skipped.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the fifth skip.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The status names the seat that was asked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASeatOutsideTheBattleIsSkipped()
    {
        Battle battle = Battle(BattleShape.TwoParty, Sub(World.Human, 1, World.Core[0]), Sub(World.Ai, 2, World.Core[0]));
        BattleConsultDecision decision = BattleConsults.Evaluate(TwoCommanders(), battle, new BeatPlayback(), new SeatId(3), true);
        Assert.Equal(BattleConsultStatus.NotInBattle, decision.Status);
        Assert.Equal(new SeatId(3), decision.Seat);
    }

    /// <summary>The seat asked is the one named, in a battle between two sides.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>an AI-only post-beat consult asks the requested seat</c>.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: Each seat is asked in turn, and the lead comes first in the seat list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheRequestedSeatIsAskedInABattleBetweenTwoSides()
    {
        MatchState state = TwoCommanders();
        Battle battle = TwoSides();
        Assert.Equal(Other, BattleConsults.Evaluate(state, battle, new BeatPlayback(), Other, true).Seat);
        Assert.Equal(Ai, BattleConsults.Evaluate(state, battle, new BeatPlayback(), Ai, true).Seat);
        Assert.Equal([Other, Ai], BattleConsults.Seats(state, battle));
        Assert.Equal([Ai], BattleConsults.Seats(World.State, Battle(BattleShape.WithHuman, Sub(World.Human, 1, World.Core[0]), Sub(World.Ai, 2, World.Core[0]))));
    }

    /// <summary>The seat that marched alone is left alone and the idle seat is consulted.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the second AI-only case. The march of the lead is seen by its owner on the roster.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The lead is not consulted, the other seat is, and its reason is the policy.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheSeatThatMarchedAloneIsNotConsultedAndTheIdleSeatIs()
    {
        MatchState state = TwoCommanders();
        var playback = new BeatPlayback { LeadMoves = [March(1, World.Core[0], World.Core[1])] };
        Assert.False(BattleConsults.Evaluate(state, TwoSides(), playback, Other, true).Consult);
        BattleConsultDecision idle = BattleConsults.Evaluate(state, TwoSides(), playback, Ai, true);
        Assert.True(idle.Consult);
        Assert.Equal(Ai, idle.Seat);
    }

    /// <summary>Both seats are consulted when both marched.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the third AI-only case. A march of the other seat is something to see only when it moved to a new cell.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: Both decisions consult, because each seat sees the march of the other.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void BothSeatsAreConsultedWhenBothMarched()
    {
        MatchState state = TwoCommanders();
        var playback = new BeatPlayback { LeadMoves = [March(1, World.Core[0], World.Core[1])], OpposingMoves = [March(2, World.Core[0], World.Core[1])] };
        Assert.True(BattleConsults.Evaluate(state, TwoSides(), playback, Other, true).Consult);
        Assert.True(BattleConsults.Evaluate(state, TwoSides(), playback, Ai, true).Consult);
    }

    /// <summary>A ranged order of the human counts as something the opposing party can see.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the first case of the ranged and air activity file.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The enemy acted.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARangedOrderOfTheHumanIsActivity()
    {
        Battle battle = Battle(BattleShape.WithHuman, Sub(World.Human, 1, World.Core[0]), Sub(World.Ai, 2, World.Core[1]));
        Assert.True(BeatActivityPolicy.EnemyActed(World.State, battle, new BeatPlayback { LeadFired = true }, Ai));
    }

    /// <summary>A ranged order of the opposing party counts as its own activity.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the second case of the ranged and air activity file, and the third, where nothing happened.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The seat acted with the order, and did not without it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ARangedOrderOfTheSeatIsActivityAndNothingIsNot()
    {
        Battle battle = Battle(BattleShape.WithHuman, Sub(World.Human, 1, World.Core[0]), Sub(World.Ai, 2, World.Core[1]));
        Assert.True(BeatActivityPolicy.SeatActed(World.State, battle, new BeatPlayback { OpposingFired = true }, Ai));
        Assert.False(BeatActivityPolicy.SeatActed(World.State, battle, new BeatPlayback(), Ai));
    }

    /// <summary>A kill by an enemy sub-unit is something the seat can see.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the kill buckets of the enemy-observable rule, and a kill of the seat's own.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: A killer of the other side is the enemy's activity, and a killer of the seat is its own.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void KillsCountForTheSideOfTheKiller()
    {
        Battle battle = Battle(BattleShape.WithHuman, Sub(World.Human, 1, World.Core[0]), Sub(World.Ai, 2, World.Core[1]));
        var byHuman = new BeatPlayback { KillsByMelee = [new BattleKill(BattleWorld.Id(UnitType.Infantry, 9), [BattleWorld.Id(UnitType.Infantry, 1)])] };
        var byAi = new BeatPlayback { KillsByAirStrike = [new BattleKill(BattleWorld.Id(UnitType.Infantry, 9), [BattleWorld.Id(UnitType.Infantry, 2)])] };
        Assert.True(BeatActivityPolicy.EnemyActed(World.State, battle, byHuman, Ai));
        Assert.False(BeatActivityPolicy.SeatActed(World.State, battle, byHuman, Ai));
        Assert.True(BeatActivityPolicy.SeatActed(World.State, battle, byAi, Ai));
    }

    /// <summary>A subscription to a lost sub-unit fires on the beat that lost it.</summary>
    /// <remarks>
    /// <para>Purpose: Covers the subscriptions of a beat: a unit named by its sub-unit ID, the side, and a unit that fought.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The subscriptions fire in the order they were made, with the sub-unit set where one is named.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void SubscriptionsFireOnTheBeat()
    {
        MatchState state = World.State.WithSeat(Ai, seat => seat with
        {
            Memory = seat.Memory with
            {
                Callbacks =
                [
                    new CallbackSubscription("unit_engaged", "{\"unitId\":\"h1-i3-s1\"}", 1),
                    new CallbackSubscription("unit_destroyed", "{\"side\":\"h1-i1-s1\"}", 1),
                    new CallbackSubscription("unit_destroyed", "{\"side\":\"enemy\"}", 1),
                ],
            },
        });
        Battle battle = Battle(BattleShape.WithHuman, Sub(World.Human, 3, World.Core[0]), Sub(World.Ai, 2, World.Core[0]));
        var playback = new BeatPlayback { OpposingMoves = [March(3, World.Core[1], World.Core[0])], RangedRemoved = [Sub(World.Human, 1, World.Core[0])] };
        BattleConsultDecision decision = BattleConsults.Evaluate(state, battle, playback, Ai, true);
        Assert.Equal(["unit_destroyed", "unit_destroyed"], decision.Subscriptions.Select(row => row.Event));
        Assert.Equal(BattleWorld.Id(UnitType.Infantry, 1), decision.Subscriptions[0].SubUnit);
        Assert.Null(decision.Subscriptions[1].SubUnit);
        Assert.False(decision.PolicyOnly);
    }

    /// <summary>A seat that the policy left alone is consulted for an unread message.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the reference's override after the talk round.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The decision to consult only when the seat has an unread message and may read messages.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnUnreadMessageConsultsASeatThatThePolicyLeftAlone()
    {
        MatchState quiet = Diplomacy.DiplomacyMatches.Match(SeatKind.Ai, SeatKind.Ai, SeatKind.Ai);
        MatchState told = quiet with { Diplomacy = AgentWars.Core.Diplomacy.MessageRules.AddSent(quiet.Diplomacy, new SeatId(2), new SeatId(1), "Hello.", 1).Diplomacy };
        var left = new BattleConsultDecision(BattleConsultStatus.NoNewConsult, new SeatId(1), [], [], false);

        Assert.Equal(BattleConsultStatus.Consult, BattleConsults.WithUnreadMessages(told, left, true).Status);
        Assert.Equal(BattleConsultStatus.NoNewConsult, BattleConsults.WithUnreadMessages(quiet, left, true).Status);
        Assert.Equal(BattleConsultStatus.NoNewConsult, BattleConsults.WithUnreadMessages(told, left, false).Status);
        var skipped = new BattleConsultDecision(BattleConsultStatus.NoUnits, new SeatId(1), [], [], false);
        Assert.Equal(BattleConsultStatus.NoUnits, BattleConsults.WithUnreadMessages(told, skipped, true).Status);
    }

    /// <summary>Makes the battle between two sides that several cases share.</summary>
    /// <remarks>
    /// <para>Purpose: Two sub-units for each side.</para>
    /// <para>When to use: By the battles between two sides.</para>
    /// <para>Expected outcome: Seat 1 leads against seat 2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static Battle TwoSides() => Battle(
        BattleShape.TwoParty,
        Sub(World.Human, 1, World.Core[0]),
        Sub(World.Human, 11, World.Core[1]),
        Sub(World.Ai, 2, World.Core[0]),
        Sub(World.Ai, 12, World.Core[1]));
}
