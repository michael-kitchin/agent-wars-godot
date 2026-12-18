using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Battles.Briefing;
using AgentWars.Core.Losses;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Maps;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Memories;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Tests.Battles;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Seats;

/// <summary>Tests that a seat changes hands by the table, and that a battle goes on after it.</summary>
/// <remarks>
/// <para>Purpose: Proves what a handover keeps and what it changes, which seats may be named, and that the beat that follows a handover is a pure function of the state.</para>
/// <para>When to use: Run it after a change to the handover.</para>
/// <para>Expected outcome: Each test passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SeatHandoverTests
{
    /// <summary>The first seat.</summary>
    private static readonly SeatId One = new(1);

    /// <summary>The second seat.</summary>
    private static readonly SeatId Two = new(2);

    /// <summary>Gives the seats the nicknames that the tests look for.</summary>
    private static MatchState Named(MatchState state) =>
        state.WithSeat(One, seat => seat with { Nickname = "Ada", Credits = 77, Doctrine = null })
            .WithSeat(One, seat => seat with { Tally = new CommanderTally(1.5, 3, TimeSpan.FromSeconds(4)), Commander = new SeatCommander("a/model", null, AgentWars.Core.ModelCalls.ProviderSort.Price) });

    /// <summary>Handing a seat to the AI keeps its side and shows no nickname.</summary>
    /// <remarks>
    /// <para>Purpose: First column of the table.</para>
    /// <para>When to use: Run it after a change to the handover.</para>
    /// <para>Expected outcome: The code, units, credits and tally stay, the nickname is gone and is kept in the former player, the doctrine is balanced, the commander is scripted, and the seat's drafts are cleared.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void HandingASeatToTheAiKeepsItsSideAndStoresTheFormerNickname()
    {
        (_, MatchState match) = HandoverWorld.Match(SeatKind.Human, SeatKind.Human);
        MatchState named = Named(match);
        named = named with { Diplomacy = named.Diplomacy with { Drafts = [new MessageDraft(One, Two, "hello"), new MessageDraft(Two, One, "keep")] } };

        MatchState after = SeatHandover.ToAi(named, One);

        MatchSeat seat = after.Seats[0];
        Assert.Equal(SeatKind.Ai, seat.Kind);
        Assert.Equal(named.Seats[0].Code, seat.Code);
        Assert.Equal(77, seat.Credits);
        Assert.Equal(named.Seats[0].Tally, seat.Tally);
        Assert.Null(seat.Nickname);
        Assert.Equal(new FormerPlayer("Ada"), seat.FormerPlayer);
        Assert.Equal(new SeatDoctrine(DoctrineChoice.Balanced, Doctrine.Balanced), seat.Doctrine);
        Assert.Null(seat.Commander);
        Assert.Equal(named.Units, after.Units);
        Assert.Equal("keep", Assert.Single(after.Diplomacy.Drafts).Text);
    }

    /// <summary>Handing the seat back restores the nickname and clears what an AI held.</summary>
    /// <remarks>
    /// <para>Purpose: Second column of the table.</para>
    /// <para>When to use: Run it after a change to the handover.</para>
    /// <para>Expected outcome: The kind and nickname are back, the doctrine, commander, former player, callbacks, spared sides, planned attacks and battle notes are cleared, and the code, units and credits stay.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void HandingASeatBackRestoresItAndClearsThePromises()
    {
        (_, MatchState match) = HandoverWorld.Match(SeatKind.Human, SeatKind.Human);
        MatchState ai = SeatHandover.ToAi(Named(match), One).WithSeat(One, seat => seat with
        {
            Commander = new SeatCommander("a/model", null, AgentWars.Core.ModelCalls.ProviderSort.Price),
            BattleNotes = [new BattleBeatNote(1, "note", PlayerLossSummary.Empty, PlayerLossSummary.Empty)],
            Memory = seat.Memory with { SparedSides = [new SparedSide(Two, 3)], PlannedAttacks = [new PlannedAttack(match.Units[0].Id, match.Units[0].Cell)] },
        });

        MatchState after = SeatHandover.ToHuman(ai, One);

        MatchSeat seat = after.Seats[0];
        Assert.Equal(SeatKind.Human, seat.Kind);
        Assert.Equal("Ada", seat.Nickname);
        Assert.Null(seat.FormerPlayer);
        Assert.Null(seat.Doctrine);
        Assert.Null(seat.Commander);
        Assert.Empty(seat.BattleNotes);
        Assert.Empty(seat.Memory.Callbacks);
        Assert.Empty(seat.Memory.SparedSides);
        Assert.Empty(seat.Memory.PlannedAttacks);
        Assert.Equal(77, seat.Credits);
        Assert.Equal(ai.Units, after.Units);
    }

    /// <summary>A seat that may not be named is refused.</summary>
    /// <remarks>
    /// <para>Purpose: Proves each refusal of the table: a seat that is not in the match, an AI seat that was never human, a knocked-out seat, and a human seat given back.</para>
    /// <para>When to use: Run it after a change to the handover.</para>
    /// <para>Expected outcome: An <see cref="ArgumentException"/> in each case.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASeatThatMayNotBeNamedIsRefused()
    {
        (_, MatchState match) = HandoverWorld.Match(SeatKind.Human, SeatKind.Ai);
        MatchState out1 = match.WithSeat(One, seat => seat with { Knockout = new SeatKnockout(1, null, []) });

        Assert.Throws<ArgumentException>(() => SeatHandover.ToAi(match, new SeatId(5)));
        Assert.Throws<ArgumentException>(() => SeatHandover.ToAi(match, Two));
        Assert.Throws<ArgumentException>(() => SeatHandover.ToAi(out1, One));
        Assert.Throws<ArgumentException>(() => SeatHandover.ToHuman(match, Two));
        Assert.Throws<ArgumentException>(() => SeatHandover.ToHuman(match, One));
        Assert.Throws<ArgumentException>(() => SeatHandover.ToHuman(SeatHandover.ToAi(out1.WithSeat(One, seat => seat with { Knockout = null }), One).WithSeat(One, seat => seat with { Knockout = new SeatKnockout(1, null, []) }), One));
    }

    /// <summary>A beat after a handover is a pure function of the state.</summary>
    /// <remarks>
    /// <para>Purpose: Proves a handover draws no number itself and that a beat of an AI side against Neutral, and of two AI sides, gives the same result when it is resolved twice from the same state.</para>
    /// <para>When to use: Run it after a change to the handover or the beat.</para>
    /// <para>Expected outcome: Both beats resolve with no failure, and the two results of each case do not differ.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABeatAfterAHandoverResolvesTheSameTwice()
    {
        (GameMap map, MatchState match) = HandoverWorld.Match(SeatKind.Human, SeatKind.Ai);
        MatchState fighting = HandoverWorld.Fight(map, match);
        MatchState neutral = SeatHandover.ToAi(HandoverWorld.Against(fighting, new BattleParties(Owner.Of(One), Owner.Neutral, BattleShape.WithHuman)), One);
        MatchState twoAi = SeatHandover.ToAi(fighting, One);

        foreach (MatchState state in new[] { neutral, twoAi })
        {
            BeatAttempt first = BattleBeat.Resolve(map, state, [], new SeededRandomSources());
            BeatAttempt second = BattleBeat.Resolve(map, state, [], new SeededRandomSources());

            Assert.Null(first.Failure);
            Assert.NotNull(first.Result);
            Assert.Null(StateWalker.FirstDifference(first.Result.State, second.Result!.State));
        }
    }
}
