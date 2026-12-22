using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Host.Sessions;
using AgentWars.Host.Sessions.Battles;
using AgentWars.Host.Tests.Support;

namespace AgentWars.Host.Tests.Sessions.Battles;

/// <summary>Checks how the host plays the beats of a battle and ends it.</summary>
/// <remarks>
/// <para>Purpose: Proves that a beat waits for every party, that a battle between scripted seats ends by itself, and that a human's exit ends a battle at once or after the beat in progress.</para>
/// <para>When to use: Run by the test runner.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="maps">The map the cases play on.</param>
public sealed class BattleBeatRunTests(MapFixture maps) : IClassFixture<MapFixture>
{
    private static readonly BattleSettings HumansVersusAi = new(AiOnlyBattles.None, null, HumanBattles.HumanAgainstAi);

    /// <summary>Resolves the turn and fights the one offered hex.</summary>
    /// <remarks>
    /// <para>Purpose: Gets a battle that is active in the next turn's planning.</para>
    /// <para>When to use: At the start of each case.</para>
    /// <para>Expected outcome: The match with its battle active.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seatCode">The seats.</param>
    /// <param name="settings">The battle options.</param>
    /// <param name="fighters">The seats that stand on the hex.</param>
    private HostedMatch Started(string seatCode, BattleSettings settings, params int[] fighters)
    {
        HostedMatch match = BattleScenes.Match(maps.Map, seatCode, settings, fighters);
        Assert.False(match.Resolve(match.State.Seats.ToDictionary(seat => seat.Id, _ => OrderSet.Empty)));
        if (match.Battles.AwaitsAiOnlyChoice)
        {
            Assert.Null(match.Battles.AnswerAiOnly(true));
        }
        else
        {
            Assert.Null(match.Battles.Answer(new SeatId(1), BattleScenes.Hex(maps.Map)));
        }

        Assert.NotNull(match.State.Battle);
        return match;
    }

    /// <summary>A battle between two scripted seats ends by itself.</summary>
    /// <remarks>
    /// <para>Purpose: The quiet-beat and beat-limit endings need no one to exit, and the turn goes on after them.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The battle ends within its limit and nothing is left in the way.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABattleBetweenTwoScriptedSeatsEndsByItself()
    {
        HostedMatch match = Started("AA", new BattleSettings(AiOnlyBattles.Balanced, 30, HumanBattles.Off), 1, 2);
        int beats = 0;
        BeatStep step = new(null, null, null);

        while (!step.Ended && beats++ < 40)
        {
            foreach (SeatId seat in match.Battles.Parties)
            {
                Assert.Null(match.Battles.CommitBeat(seat, BeatOrders.None));
            }

            Assert.True(match.Battles.BeatIsReady);
            step = match.Battles.ResolveBeat();
            Assert.Null(step.Refusal);
        }

        Assert.True(step.Ended);
        Assert.Null(match.State.Battle);
        Assert.False(match.Battles.Busy);
    }

    /// <summary>A beat waits until every party has committed.</summary>
    /// <remarks>
    /// <para>Purpose: A party that has not committed holds the beat, and a commit can be taken back.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The beat is ready only with both commits, and the battle moves to its next beat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABeatWaitsForEveryPartyAndMovesTheBattleOn()
    {
        HostedMatch match = Started("HA", HumansVersusAi, 1, 2);
        int before = match.State.Battle?.Beat ?? 0;

        Assert.Null(match.Battles.CommitBeat(new SeatId(1), BeatOrders.None));
        Assert.False(match.Battles.BeatIsReady);
        match.Battles.TakeBackBeat(new SeatId(1));
        Assert.Null(match.Battles.CommitBeat(new SeatId(1), BeatOrders.None));
        Assert.Null(match.Battles.CommitBeat(new SeatId(2), BeatOrders.None));
        Assert.True(match.Battles.BeatIsReady);
        BeatStep step = match.Battles.ResolveBeat();

        Assert.Null(step.Refusal);
        Assert.False(step.Ended);
        Assert.Equal(before + 1, match.State.Battle?.Beat);
        Assert.False(match.Battles.BeatIsReady);
    }

    /// <summary>A human who exits before any commit ends the battle at once.</summary>
    /// <remarks>
    /// <para>Purpose: With no beat in progress, an exit has nothing to wait for.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The battle is over and nothing is in the way.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnExitWithNoBeatCommittedEndsTheBattleAtOnce()
    {
        HostedMatch match = Started("HA", HumansVersusAi, 1, 2);

        BeatStep step = match.Battles.Exit(new SeatId(1));

        Assert.True(step.Ended);
        Assert.Null(match.State.Battle);
        Assert.False(match.Battles.Busy);
    }

    /// <summary>A human who exits after committing ends the battle when the beat resolves.</summary>
    /// <remarks>
    /// <para>Purpose: The beat in progress is played first.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The exit alone ends nothing, and the resolved beat ends the battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void AnExitAfterACommitEndsTheBattleWithTheBeat()
    {
        HostedMatch match = Started("HA", HumansVersusAi, 1, 2);
        match.Battles.CommitBeat(new SeatId(1), BeatOrders.None);

        BeatStep exit = match.Battles.Exit(new SeatId(1));
        match.Battles.CommitBeat(new SeatId(2), BeatOrders.None);
        BeatStep step = match.Battles.ResolveBeat();

        Assert.False(exit.Ended);
        Assert.True(step.Ended);
        Assert.Null(match.State.Battle);
    }

    /// <summary>One player of two humans who exits ends the battle for both with the beat.</summary>
    /// <remarks>
    /// <para>Purpose: The user's rule is that a battle between two humans ends when a player exits, so the other player's own plan must not have to leave too.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: The exit alone ends nothing while a beat is committed, and the resolved beat ends the battle although the other player asked to stay.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void OnePlayerExitingEndsABattleBetweenTwoHumans()
    {
        HostedMatch match = Started("HH", new BattleSettings(AiOnlyBattles.None, null, HumanBattles.Every), 1, 2);
        match.Battles.CommitBeat(new SeatId(1), BeatOrders.None);

        BeatStep exit = match.Battles.Exit(new SeatId(1));
        match.Battles.CommitBeat(new SeatId(2), BeatOrders.None);
        BeatStep step = match.Battles.ResolveBeat();

        Assert.False(exit.Ended);
        Assert.True(step.Ended);
        Assert.Equal(BattleEndReason.Exit, step.Result?.Battle.EndReason);
        Assert.Null(match.State.Battle);
        Assert.False(match.Battles.Busy);
    }

    /// <summary>A seat that is no party cannot commit or exit.</summary>
    /// <remarks>
    /// <para>Purpose: Only the parties of the battle plan it.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: Both are refused and the battle goes on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ASeatThatIsNoPartyIsRefused()
    {
        HostedMatch match = Started("HAA", HumansVersusAi, 1, 2);

        Assert.NotNull(match.Battles.CommitBeat(new SeatId(3), BeatOrders.None));
        Assert.NotNull(match.Battles.Exit(new SeatId(3)).Refusal);
        Assert.NotNull(match.State.Battle);
    }

    /// <summary>A battle against Neutral waits for the human alone.</summary>
    /// <remarks>
    /// <para>Purpose: Neutral never waits for a plan, so the human's commit makes the beat ready.</para>
    /// <para>When to use: Run by the test runner.</para>
    /// <para>Expected outcome: One commit makes the beat ready, and it resolves.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void ABattleAgainstNeutralWaitsForTheHumanAlone()
    {
        HostedMatch match = Started("HA", HumansVersusAi, 1, 0);

        Assert.Null(match.Battles.CommitBeat(new SeatId(1), BeatOrders.None));

        Assert.True(match.Battles.BeatIsReady);
        Assert.Null(match.Battles.ResolveBeat().Refusal);
    }
}
