using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Briefing;
using AgentWars.Core.Losses;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Battles;

/// <summary>Tests the preparation of a state that a load read.</summary>
/// <remarks>
/// <para>Purpose: Proves each step of <see cref="LoadedStates.Prepare"/>: a finished match stays, a seat named twice is refused, an open battle that does not fit is dropped, and an agreement that the stored options do not allow is ended.</para>
/// <para>When to use: Run it after a change to the preparation.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class LoadedStatesTests
{
    /// <summary>The first seat.</summary>
    private static readonly SeatId One = new(1);

    /// <summary>The second seat.</summary>
    private static readonly SeatId Two = new(2);

    /// <summary>A finished match is returned unchanged, and a seat named for it is refused.</summary>
    /// <remarks>
    /// <para>Purpose: A finished match keeps its seats.</para>
    /// <para>When to use: Run it after a change to the preparation.</para>
    /// <para>Expected outcome: The same object with no seat named, and an <see cref="ArgumentException"/> with one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AFinishedMatchIsUnchangedAndNamingASeatIsRefused()
    {
        (GameMap map, MatchState match) = HandoverWorld.Match(SeatKind.Human, SeatKind.Human);
        MatchState ended = match with { Phase = MatchPhase.Ended, Result = new MatchResult(GameEndReason.LastSideStanding, One) };

        Assert.Same(ended, LoadedStates.Prepare(map, ended, [], []));
        Assert.Throws<ArgumentException>(() => LoadedStates.Prepare(map, ended, [One], []));
    }

    /// <summary>A seat in both lists is refused, and the named seats change hands.</summary>
    /// <remarks>
    /// <para>Purpose: Proves the lists are applied in full and checked first.</para>
    /// <para>When to use: Run it after a change to the preparation.</para>
    /// <para>Expected outcome: An <see cref="ArgumentException"/> for a seat in both lists, and the right kinds otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASeatInBothListsIsRefusedAndTheNamedSeatsChangeHands()
    {
        (GameMap map, MatchState match) = HandoverWorld.Match(SeatKind.Human, SeatKind.Human);

        Assert.Throws<ArgumentException>(() => LoadedStates.Prepare(map, match, [One], [One]));
        MatchState prepared = LoadedStates.Prepare(map, match, [One], []);
        Assert.Equal([SeatKind.Ai, SeatKind.Human], prepared.Seats.Select(seat => seat.Kind));
        MatchState back = LoadedStates.Prepare(map, prepared, [], [One]);
        Assert.Equal([SeatKind.Human, SeatKind.Human], back.Seats.Select(seat => seat.Kind));
    }

    /// <summary>An open battle that does not fit the state is dropped, and notes with no battle are cleared.</summary>
    /// <remarks>
    /// <para>Purpose: A stored battle of another turn must not be played, and notes of no battle must not stay.</para>
    /// <para>When to use: Run it after a change to the preparation.</para>
    /// <para>Expected outcome: No battle and no notes after the preparation of a battle that belongs to another turn, and the battle kept when it fits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABattleThatDoesNotFitIsDroppedAndItsNotesAreCleared()
    {
        (GameMap map, MatchState match) = HandoverWorld.Match(SeatKind.Human, SeatKind.Ai);
        MatchState fighting = HandoverWorld.Fight(map, match);
        MatchState noted = fighting.WithSeat(One, seat => seat with { BattleNotes = [new BattleBeatNote(1, "note", PlayerLossSummary.Empty, PlayerLossSummary.Empty)] });
        MatchState stale = noted with { TurnNumber = noted.TurnNumber + 1 };

        Assert.NotNull(LoadedStates.Prepare(map, noted, [], []).Battle);
        MatchState dropped = LoadedStates.Prepare(map, stale, [], []);
        Assert.Null(dropped.Battle);
        Assert.All(dropped.Seats, seat => Assert.Empty(seat.BattleNotes));
    }

    /// <summary>An agreement kind that the stored options switch off is ended by the load.</summary>
    /// <remarks>
    /// <para>Purpose: A file that was written under other limits must not keep an agreement that the limits forbid.</para>
    /// <para>When to use: Run it after a change to the preparation.</para>
    /// <para>Expected outcome: The agreement is no longer in force after the preparation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAgreementThatTheOptionsSwitchOffIsEnded()
    {
        (GameMap map, MatchState match) = HandoverWorld.Match(SeatKind.Human, SeatKind.Human);
        MatchState agreed = match with
        {
            Diplomacy = match.Diplomacy with { Agreements = [new SideAgreement(1, One, Two, AgreementKind.NonAggression, 1, 99) { Status = AgreementStatus.Active }] },
            Settings = match.Settings with { Diplomacy = match.Settings.Diplomacy with { Agreements = AgreementOptions.Default with { NonAggression = AgreementAllowance.Off } } },
        };

        MatchState prepared = LoadedStates.Prepare(map, agreed, [], []);

        Assert.DoesNotContain(prepared.Diplomacy.Agreements, agreement => agreement.Status == AgreementStatus.Active);
    }

    /// <summary>A plan of another turn or of a seat that changes hands is dropped on a load.</summary>
    /// <remarks>
    /// <para>Purpose: Such a seat is asked again, so its plan must not be put back.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Only the plan of the unchanged AI seat of the open turn stays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void APlanOfAnotherTurnOrAHandedSeatIsDropped()
    {
        (GameMap map, MatchState match) = HandoverWorld.Match(SeatKind.Human, SeatKind.Ai);
        var plans = new TurnPlans(match.TurnNumber, [new SeatTurnPlan(One, false, false, null), new SeatTurnPlan(Two, false, false, null)]);
        MatchState stored = match with { TurnPlans = plans };

        Assert.Equal([Two], LoadedStates.Prepare(map, stored, [], []).TurnPlans!.Seats.Select(entry => entry.Seat));
        Assert.Equal([Two], LoadedStates.Prepare(map, stored, [One], []).TurnPlans!.Seats.Select(entry => entry.Seat));
        Assert.Null(LoadedStates.Prepare(map, stored with { TurnPlans = plans with { Turn = match.TurnNumber + 1 } }, [], []).TurnPlans);
    }

    /// <summary>The facts of another turn, and the entry of a seat that changes hands, are dropped on a load.</summary>
    /// <remarks>
    /// <para>Purpose: A seat that changes hands is asked, and facts of another turn say nothing about the open one.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Only the entry of the seat that stays remains, and nothing remains for another turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TheFactsOfAnotherTurnOrAHandedSeatAreDropped()
    {
        (GameMap map, MatchState match) = HandoverWorld.Match(SeatKind.Human, SeatKind.Ai);
        var basis = new ConsultBasis(match.TurnNumber, [new SeatConsultFacts(One, [], [], true, false), new SeatConsultFacts(Two, [], [], true, false)], [], [], null);
        MatchState stored = match with { ConsultBasis = basis };

        Assert.Equal([One, Two], LoadedStates.Prepare(map, stored, [], []).ConsultBasis!.Seats.Select(entry => entry.Seat));
        Assert.Equal([Two], LoadedStates.Prepare(map, stored, [One], []).ConsultBasis!.Seats.Select(entry => entry.Seat));
        Assert.Null(LoadedStates.Prepare(map, stored with { ConsultBasis = basis with { Turn = match.TurnNumber + 1 } }, [], []).ConsultBasis);
    }

    /// <summary>A file saved while the stand-in plays a seat keeps nothing that would skip the player who claims it.</summary>
    /// <remarks>
    /// <para>Purpose: A load gives a stand-in's seat back to a person, so the facts, the verdict on the open beat and the plan taken for the stand-in are dropped.</para>
    /// <para>When to use: Runs with the core tests.</para>
    /// <para>Expected outcome: Only the other seat's entries stay, on a strategic turn and on an open beat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AStandInSeatLosesItsFactsVerdictAndPlanOnALoad()
    {
        (GameMap map, MatchState match) = HandoverWorld.Match(SeatKind.Human, SeatKind.Ai);
        MatchState fighting = SeatHandover.ToStandIn(HandoverWorld.Fight(map, match), One, new SeatDoctrine(DoctrineChoice.Balanced, Doctrine.Balanced));
        Battle battle = fighting.Battle!;
        MatchState stored = fighting with
        {
            ConsultBasis = new ConsultBasis(fighting.TurnNumber, [new SeatConsultFacts(One, [], [], true, true), new SeatConsultFacts(Two, [], [], true, false)], [], [], new BattleSkips(battle.Id.Value, battle.Beat, [One, Two])),
            TurnPlans = new TurnPlans(fighting.TurnNumber, [new SeatTurnPlan(One, false, false, null), new SeatTurnPlan(Two, false, false, null)]),
        };

        MatchState loaded = LoadedStates.Prepare(map, stored, [], []);

        Assert.Equal((SeatKind.Human, false), (loaded.Seats[0].Kind, loaded.Seats[0].IsStandIn));
        Assert.Equal([Two], loaded.ConsultBasis!.Seats.Select(entry => entry.Seat));
        Assert.Equal([Two], loaded.ConsultBasis.Battle!.Skipped);
        Assert.Equal([Two], loaded.TurnPlans!.Seats.Select(entry => entry.Seat));
    }
}
