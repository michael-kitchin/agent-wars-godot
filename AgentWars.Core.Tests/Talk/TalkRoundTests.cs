using System.Collections.Immutable;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Talk;
using AgentWars.Core.Tests.Diplomacy;
using AgentWars.Core.Tests.Support;

namespace AgentWars.Core.Tests.Talk;

/// <summary>Tests the round of talks and the storing of its results.</summary>
/// <remarks>
/// <para>Purpose: Ports the cases of the reference's round, round persistence and after-resolution talk tests that do not need a battle, the database or the window, and adds the cases for a seat that throws, a seat that is out and a round that is stopped.</para>
/// <para>When to use: Run with the Talk tests.</para>
/// <para>Expected outcome: Every case passes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class TalkRoundTests
{
    /// <summary>Makes a job that answers at once.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the cases short.</para>
    /// <para>When to use: In the cases that need a seat that answers.</para>
    /// <para>Expected outcome: A job whose result is the given one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="number">The seat number.</param>
    /// <param name="result">What the seat gives.</param>
    private static TalkJob Job(int number, TalkResult result) => new(new SeatId(number), _ => Task.FromResult(result));

    /// <summary>A round with no talks is empty and a round of answers keeps each seat's result.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the cases of a round with no seats and a round that closes when every seat has answered.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: An empty result, then each seat's own result by number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ARoundWithNoTalksIsEmptyAndARoundOfAnswersKeepsEachResult()
    {
        ImmutableSortedDictionary<int, TalkResult> none = await TalkRound.RunAsync([], TalkRound.Limit, TimeProvider.System, TestContext.Current.CancellationToken);
        TalkResult abstained = TalkResult.Silent(TalkSilence.Abstained);
        TalkResult spoke = TalkResult.Spoke(new ParsedTalkReply([], [], [], 0), 0.5);

        ImmutableSortedDictionary<int, TalkResult> both = await TalkRound.RunAsync([Job(3, abstained), Job(2, spoke)], TalkRound.Limit, TimeProvider.System, TestContext.Current.CancellationToken);

        Assert.Empty(none);
        Assert.Equal([2, 3], both.Keys);
        Assert.Same(spoke, both[2]);
        Assert.Same(abstained, both[3]);
    }

    /// <summary>A seat that is not done at the limit counts as timed out, and its late answer is ignored.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of the round closing at its limit with a seat that is pending, under a clock moved by hand.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The slow seat is timed out, its token is cancelled, and the round does not wait for a call that ignores the cancel. The next case has a seat that answered in time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ASeatNotDoneAtTheLimitCountsAsTimedOut()
    {
        var clock = new ManualTimeProvider();
        var release = new TaskCompletionSource<TalkResult>();
        var slowStarted = new TaskCompletionSource();
        CancellationToken seen = default;
        var slow = new TalkJob(new SeatId(3), token =>
        {
            seen = token;
            slowStarted.SetResult();
            return release.Task;
        });
        Task<ImmutableSortedDictionary<int, TalkResult>> round = TalkRound.RunAsync([slow], TimeSpan.FromSeconds(75), clock, TestContext.Current.CancellationToken);
        await slowStarted.Task;

        clock.Advance(TimeSpan.FromSeconds(74));
        Assert.False(round.IsCompleted);
        clock.Advance(TimeSpan.FromSeconds(1));
        ImmutableSortedDictionary<int, TalkResult> results = await round;
        release.SetResult(TalkResult.Spoke(new ParsedTalkReply([], [], [], 0), 1));

        Assert.Equal(TalkSilence.TimedOut, results[3].Silence);
        Assert.True(seen.IsCancellationRequested);
    }

    /// <summary>A seat that answered before the limit keeps its result when another seat times out.</summary>
    /// <remarks>
    /// <para>Purpose: One slow seat must not cost the others what they said.</para>
    /// <para>When to use: Part of the suite. It hands over talks that have already ended or never end, so no thread has to finish before the clock moves.</para>
    /// <para>Expected outcome: The seat that answered keeps its own result, the pending one is timed out, and the token of the round is cancelled.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ASeatThatAnsweredKeepsItsResultWhenAnotherTimesOut()
    {
        var clock = new ManualTimeProvider();
        TalkResult spoke = TalkResult.Spoke(new ParsedTalkReply([], [], [], 0), 0.5);
        var never = new TaskCompletionSource<TalkResult>();
        using var source = new CancellationTokenSource();
        Task<ImmutableSortedDictionary<int, TalkResult>> round = TalkRound.CollectAsync([(2, Task.FromResult(spoke)), (3, never.Task)], TalkRound.Limit, clock, source, TestContext.Current.CancellationToken);
        Assert.False(round.IsCompleted);

        clock.Advance(TalkRound.Limit);
        ImmutableSortedDictionary<int, TalkResult> results = await round;

        Assert.Same(spoke, results[2]);
        Assert.Equal(TalkSilence.TimedOut, results[3].Silence);
        Assert.True(source.IsCancellationRequested);
    }

    /// <summary>A stop ends the round at once even when a call ignores its token.</summary>
    /// <remarks>
    /// <para>Purpose: A shutdown must not wait for the limit of the round because one call does not look at its token.</para>
    /// <para>When to use: Part of the suite. The clock never moves, so only the stop can end the round.</para>
    /// <para>Expected outcome: The round throws a cancellation, its token is cancelled, and the call that ignored it is still pending.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AStopEndsTheRoundEvenWhenACallIgnoresItsToken()
    {
        var clock = new ManualTimeProvider();
        var never = new TaskCompletionSource<TalkResult>();
        var started = new TaskCompletionSource();
        CancellationToken seen = default;
        var stubborn = new TalkJob(new SeatId(2), token =>
        {
            seen = token;
            started.SetResult();
            return never.Task;
        });
        using var stop = new CancellationTokenSource();
        Task<ImmutableSortedDictionary<int, TalkResult>> round = TalkRound.RunAsync([stubborn], TalkRound.Limit, clock, stop.Token);
        await started.Task;

        await stop.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => round.WaitAsync(TimeSpan.FromMinutes(2), TestContext.Current.CancellationToken));
        Assert.True(seen.IsCancellationRequested);
        Assert.False(never.Task.IsCompleted);
    }

    /// <summary>A seat that throws is failed and does not stop the others.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of a runner that throws.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The seat that threw is failed, and the other keeps its result.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task ASeatThatThrowsFailsAndTheOthersKeepTheirResults()
    {
        TalkResult fine = TalkResult.Silent(TalkSilence.Abstained);
        var throwing = new TalkJob(new SeatId(2), _ => throw new InvalidOperationException("broken"));

        ImmutableSortedDictionary<int, TalkResult> results = await TalkRound.RunAsync([throwing, Job(3, fine)], TalkRound.Limit, TimeProvider.System, TestContext.Current.CancellationToken);

        Assert.Equal(TalkSilence.Failed, results[2].Silence);
        Assert.Same(fine, results[3]);
    }

    /// <summary>A round that is stopped throws and a seat that is cancelled by the stop is cancelled.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the case of a round that the caller stops.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: A token cancelled before the round throws and starts no talk, and one cancelled during the round throws too.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public async Task AStoppedRoundThrows()
    {
        using var before = new CancellationTokenSource();
        await before.CancelAsync();
        int started = 0;
        var counting = new TalkJob(new SeatId(2), _ =>
        {
            Interlocked.Increment(ref started);
            return Task.FromResult(TalkResult.Silent(TalkSilence.Abstained));
        });
        using var during = new CancellationTokenSource();
        var waiting = new TalkJob(new SeatId(2), async token =>
        {
            await during.CancelAsync();
            await Task.Delay(Timeout.Infinite, token);
            return TalkResult.Silent(TalkSilence.Abstained);
        });

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => TalkRound.RunAsync([counting], TalkRound.Limit, TimeProvider.System, before.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => TalkRound.RunAsync([waiting], TalkRound.Limit, TimeProvider.System, during.Token));

        Assert.Equal(0, started);
    }

    /// <summary>Storing writes messages, stances and agreements in seat order, and skips a recipient who is out.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the persistence cases about a message to a seat that is out, the order of the seats, and the stance and message of a seat.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: Message ids follow the seat order, a message to a knocked-out seat is dropped, the stance is stored with its scores, and the sent list holds only what was stored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void StoringWritesInSeatOrderAndSkipsARecipientWhoIsOut()
    {
        GameMap map = StoredStates.Map("western_europe");
        MatchState state = DiplomacyMatches.KnockOut(DiplomacyMatches.Match(SeatKind.Ai, SeatKind.Ai, SeatKind.Ai, SeatKind.Ai), new SeatId(4));
        SeatId one = new(1), two = new(2), three = new(3), four = new(4);
        ImmutableSortedDictionary<int, TalkResult> results = ImmutableSortedDictionary<int, TalkResult>.Empty
            .Add(3, TalkResult.Spoke(new ParsedTalkReply([new TalkMessage(one, "From three.")], [], [], 0), 0))
            .Add(2, TalkResult.Spoke(new ParsedTalkReply([new TalkMessage(four, "To the fallen."), new TalkMessage(three, "From two.")], [new TalkStance(three, Stance.Friendly, "Neighbours.", 3, 1)], [], 0), 0))
            .Add(4, TalkResult.Silent(TalkSilence.Failed));

        TalkStored stored = TalkResults.Store(map, state, 1, results, new ListedSources([]));

        Assert.Equal(["From two."], stored.Sent[2].Select(message => message.Text));
        Assert.Equal(1, stored.Sent[2][0].Id);
        Assert.Equal(2, stored.Sent[3][0].Id);
        Assert.False(stored.Sent.ContainsKey(4));
        SideStance row = Assert.Single(stored.State.Diplomacy.Stances);
        Assert.Equal((two, three, Stance.Friendly, 3, 1), (row.Seat, row.Toward, row.Stance, row.Trust, row.Threat));
    }

    /// <summary>Storing changes nothing when the mode is off, and a seat's stored talk is its own.</summary>
    /// <remarks>
    /// <para>Purpose: Ports the persistence case about a match with side messages off.</para>
    /// <para>When to use: Part of the suite.</para>
    /// <para>Expected outcome: The state is the same object, and nothing was stored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [Fact]
    public void StoringChangesNothingWhenMessagesAreOff()
    {
        GameMap map = StoredStates.Map("western_europe");
        MatchState state = DiplomacyMatches.With(DiplomacyMatches.Match(SeatKind.Ai, SeatKind.Ai, SeatKind.Ai), new DiplomacySettings { AiMessages = false });
        ImmutableSortedDictionary<int, TalkResult> results = ImmutableSortedDictionary<int, TalkResult>.Empty.Add(1, TalkResult.Spoke(new ParsedTalkReply([new TalkMessage(new SeatId(2), "Hello.")], [], [], 0), 0));

        TalkStored stored = TalkResults.Store(map, state, 1, results, new ListedSources([]));

        Assert.Same(state, stored.State);
        Assert.Empty(stored.Sent);
    }
}
