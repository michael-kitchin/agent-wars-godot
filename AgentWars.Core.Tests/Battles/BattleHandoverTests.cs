using AgentWars.Core.Battles;
using AgentWars.Core.Maps;
using AgentWars.Core.Memories;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Battles;

/// <summary>Tests that an open battle takes the parties its seats' new kinds give.</summary>
/// <remarks>
/// <para>Purpose: Proves each row of the table of handovers in a battle: the lead, the shape, the quiet streak and the callback stash.</para>
/// <para>When to use: Run it after a change to the handover.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BattleHandoverTests
{
    /// <summary>The first seat.</summary>
    private static readonly SeatId One = new(1);

    /// <summary>The second seat.</summary>
    private static readonly SeatId Two = new(2);

    /// <summary>Lists the seats whose callbacks the battle put aside.</summary>
    private static SeatId[] Stashed(MatchState state) => [.. state.CallbackStash!.Seats.Select(entry => entry.Seat).Order()];

    /// <summary>A human against an AI side becomes two AI sides when the human is handed over.</summary>
    /// <remarks>
    /// <para>Purpose: First row of the table.</para>
    /// <para>When to use: Run it after a change to the handover.</para>
    /// <para>Expected outcome: A two-party battle led by the lower seat, a quiet streak of 0, no beat activity, and both seats in the stash with no callbacks in memory.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHumanAgainstAnAiSideBecomesTwoAiSides()
    {
        (GameMap map, MatchState match) = HandoverWorld.Match(SeatKind.Human, SeatKind.Ai);
        MatchState fighting = HandoverWorld.Fight(map, match);

        MatchState after = SeatHandover.ToAi(fighting, One);

        Assert.Equal(new BattleParties(Owner.Of(One), Owner.Of(Two), BattleShape.TwoParty), after.Battle!.Parties);
        Assert.Equal(0, after.Battle.QuietBeatStreak);
        Assert.Null(after.Battle.LastBeatActivity);
        Assert.Equal([One, Two], Stashed(after));
        Assert.All(after.Seats, seat => Assert.Empty(seat.Memory.Callbacks));
        Assert.Equal(fighting.Battle!.Beat, after.Battle.Beat);
        Assert.Equal(fighting.Battle.SubUnits, after.Battle.SubUnits);
    }

    /// <summary>A human against Neutral becomes an AI side against Neutral, led by the seat.</summary>
    /// <remarks>
    /// <para>Purpose: Second row of the table.</para>
    /// <para>When to use: Run it after a change to the handover.</para>
    /// <para>Expected outcome: A two-party battle with the seat as lead, and only that seat in the stash.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AHumanAgainstNeutralBecomesAnAiSideAgainstNeutral()
    {
        (GameMap map, MatchState match) = HandoverWorld.Match(SeatKind.Human, SeatKind.Ai);
        MatchState fighting = HandoverWorld.Against(HandoverWorld.Fight(map, match), new BattleParties(Owner.Of(One), Owner.Neutral, BattleShape.WithHuman));

        MatchState after = SeatHandover.ToAi(fighting, One);

        Assert.Equal(new BattleParties(Owner.Of(One), Owner.Neutral, BattleShape.TwoParty), after.Battle!.Parties);
        Assert.Equal(0, after.Battle.QuietBeatStreak);
        Assert.Equal([One], Stashed(after));
    }

    /// <summary>Two humans with one handed over make a battle with a person, led by the other human.</summary>
    /// <remarks>
    /// <para>Purpose: Third row of the table.</para>
    /// <para>When to use: Run it after a change to the handover.</para>
    /// <para>Expected outcome: A battle with a person led by the human, no quiet streak, and the AI seat in the stash.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TwoHumansWithOneHandedOverMakeABattleWithAPerson()
    {
        (GameMap map, MatchState match) = HandoverWorld.Match(SeatKind.Human, SeatKind.Human);
        MatchState fighting = HandoverWorld.Fight(map, match);

        MatchState after = SeatHandover.ToAi(fighting, One);

        Assert.Equal(new BattleParties(Owner.Of(Two), Owner.Of(One), BattleShape.WithHuman), after.Battle!.Parties);
        Assert.Null(after.Battle.QuietBeatStreak);
        Assert.Equal([One], Stashed(after));
    }

    /// <summary>Two humans, both handed over, make a two-party battle led by the lower seat.</summary>
    /// <remarks>
    /// <para>Purpose: Fourth row of the table.</para>
    /// <para>When to use: Run it after a change to the handover.</para>
    /// <para>Expected outcome: Two parties, the lower seat leads, both seats in the stash.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void TwoHumansBothHandedOverMakeTwoParties()
    {
        (GameMap map, MatchState match) = HandoverWorld.Match(SeatKind.Human, SeatKind.Human);
        MatchState fighting = HandoverWorld.Fight(map, match);

        MatchState after = SeatHandover.ToAi(SeatHandover.ToAi(fighting, Two), One);

        Assert.Equal(new BattleParties(Owner.Of(One), Owner.Of(Two), BattleShape.TwoParty), after.Battle!.Parties);
        Assert.Equal(0, after.Battle.QuietBeatStreak);
        Assert.Equal([One, Two], Stashed(after));
    }

    /// <summary>Of two AI sides one goes back to a person, and the battle is led by that person.</summary>
    /// <remarks>
    /// <para>Purpose: Fifth row of the table.</para>
    /// <para>When to use: Run it after a change to the handover.</para>
    /// <para>Expected outcome: A battle with a person led by the person, no quiet streak, and the person's seat gone from the stash.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OneOfTwoAiSidesGoingBackToAPersonMakesABattleWithAPerson()
    {
        (GameMap map, MatchState match) = HandoverWorld.Match(SeatKind.Human, SeatKind.Human);
        MatchState ai = SeatHandover.ToAi(SeatHandover.ToAi(match, One), Two);
        MatchState fighting = HandoverWorld.Fight(map, ai);

        MatchState after = SeatHandover.ToHuman(fighting, Two);

        Assert.Equal(new BattleParties(Owner.Of(Two), Owner.Of(One), BattleShape.WithHuman), after.Battle!.Parties);
        Assert.Null(after.Battle.QuietBeatStreak);
        Assert.Equal([One], Stashed(after));
    }

    /// <summary>A human against an AI side whose AI goes back to a person makes two humans.</summary>
    /// <remarks>
    /// <para>Purpose: Sixth row of the table.</para>
    /// <para>When to use: Run it after a change to the handover.</para>
    /// <para>Expected outcome: A two-party battle of two humans, and an empty stash.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAiSideGoingBackToAPersonMakesTwoHumans()
    {
        (GameMap map, MatchState match) = HandoverWorld.Match(SeatKind.Human, SeatKind.Human);
        MatchState fighting = HandoverWorld.Fight(map, SeatHandover.ToAi(match, Two));

        MatchState after = SeatHandover.ToHuman(fighting, Two);

        Assert.Equal(new BattleParties(Owner.Of(One), Owner.Of(Two), BattleShape.TwoParty), after.Battle!.Parties);
        Assert.Empty(Stashed(after));
    }

    /// <summary>An AI side against Neutral that goes back to a person makes a battle with a person.</summary>
    /// <remarks>
    /// <para>Purpose: Seventh row of the table.</para>
    /// <para>When to use: Run it after a change to the handover.</para>
    /// <para>Expected outcome: A battle with a person against Neutral, no quiet streak, and an empty stash.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnAiSideAgainstNeutralGoingBackToAPersonMakesABattleWithAPerson()
    {
        (GameMap map, MatchState match) = HandoverWorld.Match(SeatKind.Human, SeatKind.Ai);
        MatchState former = SeatHandover.ToAi(match, One);
        MatchState fighting = HandoverWorld.Against(HandoverWorld.Fight(map, former), new BattleParties(Owner.Of(One), Owner.Neutral, BattleShape.TwoParty));

        MatchState after = SeatHandover.ToHuman(fighting, One);

        Assert.Equal(new BattleParties(Owner.Of(One), Owner.Neutral, BattleShape.WithHuman), after.Battle!.Parties);
        Assert.Null(after.Battle.QuietBeatStreak);
        Assert.Empty(Stashed(after));
    }

    /// <summary>The state is the same object when no battle is open or the parties stay.</summary>
    /// <remarks>
    /// <para>Purpose: A handover that does not touch a battle must not copy the state.</para>
    /// <para>When to use: Run it after a change to the handover.</para>
    /// <para>Expected outcome: The same object in both cases.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ANoChangeReturnsTheSameObject()
    {
        (GameMap map, MatchState match) = HandoverWorld.Match(SeatKind.Human, SeatKind.Ai);
        MatchState fighting = HandoverWorld.Fight(map, match);

        Assert.Same(match, BattleHandover.Apply(match));
        Assert.Same(fighting, BattleHandover.Apply(fighting));
    }

    /// <summary>Each changed battle passes the file round trip and the consistency check.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a battle after a handover can be stored, read, and kept by a load.</para>
    /// <para>When to use: Run it after a change to the handover or the stored battle.</para>
    /// <para>Expected outcome: The state read back equals the one written, and <see cref="BattleSession.RestoreIfConsistent"/> keeps its battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ChangedBattlesRoundTripAndStayConsistent()
    {
        (GameMap map, MatchState match) = HandoverWorld.Match(SeatKind.Human, SeatKind.Human);
        MatchState fighting = HandoverWorld.Fight(map, match);

        foreach (MatchState changed in new[] { SeatHandover.ToAi(fighting, One), SeatHandover.ToAi(SeatHandover.ToAi(fighting, Two), One) })
        {
            MatchState read = StoredStates.RoundTrip(map, changed);

            Assert.Null(StateWalker.FirstDifference(changed, read));
            Assert.Same(read, BattleSession.RestoreIfConsistent(read));
        }
    }
}
