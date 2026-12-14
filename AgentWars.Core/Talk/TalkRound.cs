using System.Collections.Immutable;
using AgentWars.Core.Logging;

namespace AgentWars.Core.Talk;

/// <summary>Runs the talks of one round at the same time.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>openTalkRound</c> of the reference for the turn form: every seat talks together, and a seat that is not done at the limit counts as timed out.</para>
/// <para>When to use: Once for each round of talks, with the talks of the AI seats that talk.</para>
/// <para>Expected outcome: A result for every seat of the round. The round never throws, except when the caller stops it.</para>
/// <para>Exceptions: An operation canceled exception when the caller's token is cancelled.</para>
/// </remarks>
public static class TalkRound
{
    /// <summary>The time a round has.</summary>
    /// <remarks>
    /// <para>Purpose: The reference closes a round after this long.</para>
    /// <para>When to use: As the limit of <see cref="RunAsync"/>.</para>
    /// <para>Expected outcome: 75 seconds, which is more than the 60 seconds of one call.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static readonly TimeSpan Limit = TimeSpan.FromSeconds(75);

    /// <summary>Runs a round.</summary>
    /// <remarks>
    /// <para>Purpose: Starts each job with <c>Task.Run</c>, off the caller's thread, and waits until every talk has ended or the limit is reached. A seat that is not done then counts as timed out, its token is cancelled, and a late answer is ignored, also when its call does not react to the cancellation. A job that throws counts as failed.</para>
    /// <para>When to use: By the host, after the state of the round is fixed.</para>
    /// <para>Expected outcome: A result for each seat, by seat number. A round of no talks gives an empty result at once.</para>
    /// <para>Exceptions: An operation canceled exception when <paramref name="stop"/> is cancelled.</para>
    /// </remarks>
    /// <param name="talks">The talks, one for each seat.</param>
    /// <param name="limit">How long the round may take.</param>
    /// <param name="time">The clock that the limit runs on.</param>
    /// <param name="stop">Stops the round.</param>
    public static async Task<ImmutableSortedDictionary<int, TalkResult>> RunAsync(ImmutableArray<TalkJob> talks, TimeSpan limit, TimeProvider time, CancellationToken stop)
    {
        ArgumentNullException.ThrowIfNull(time);
        if (talks.IsDefaultOrEmpty)
        {
            return ImmutableSortedDictionary<int, TalkResult>.Empty;
        }

        stop.ThrowIfCancellationRequested();
        using CancellationTokenSource round = CancellationTokenSource.CreateLinkedTokenSource(stop);
        // Read before any talk starts: one that gets its thread only after the round has ended could not read it from the disposed source.
        CancellationToken token = round.Token;
        ImmutableArray<(int Seat, Task<TalkResult> Task)> started = [.. talks.Select(job => (job.Seat.Number, Task.Run(() => RunOneAsync(job, token, stop))))];
        return await CollectAsync(started, limit, time, round, stop).ConfigureAwait(false);
    }

    /// <summary>Waits for the talks of a round and collects their results.</summary>
    /// <remarks>
    /// <para>Purpose: The part of a round after its talks have started. It ends when every talk has ended, at the limit, or at a stop, whichever comes first, and cancels the round's source in each case, so a talk that is left behind always hears of it.</para>
    /// <para>When to use: By <see cref="RunAsync"/>, and by a test that must know which talks have ended before the limit.</para>
    /// <para>Expected outcome: The result of each talk that has ended, and a timed out one for each that has not.</para>
    /// <para>Exceptions: An operation canceled exception when <paramref name="stop"/> is cancelled.</para>
    /// </remarks>
    /// <param name="started">The running talks by seat number. None of them throws.</param>
    /// <param name="limit">How long the round may take.</param>
    /// <param name="time">The clock that the limit runs on.</param>
    /// <param name="round">The source of the token that the talks were given.</param>
    /// <param name="stop">Stops the round.</param>
    internal static async Task<ImmutableSortedDictionary<int, TalkResult>> CollectAsync(ImmutableArray<(int Seat, Task<TalkResult> Task)> started, TimeSpan limit, TimeProvider time, CancellationTokenSource round, CancellationToken stop)
    {
        // A stop also ends the wait, so a call that ignores its token cannot hold the shutdown until the limit.
        using CancellationTokenSource wait = CancellationTokenSource.CreateLinkedTokenSource(stop);
        Task everyone = Task.WhenAll(started.Select(entry => entry.Task));
        Task first = await Task.WhenAny(everyone, Task.Delay(limit, time, wait.Token)).ConfigureAwait(false);
        await wait.CancelAsync().ConfigureAwait(false);
        ImmutableSortedDictionary<int, TalkResult> results = started.ToImmutableSortedDictionary(entry => entry.Seat, entry => entry.Task.IsCompletedSuccessfully ? entry.Task.Result : TalkResult.Silent(TalkSilence.TimedOut));
        // Also at a stop: this can run before the stop has reached the round's own source, which the caller then disposes.
        await round.CancelAsync().ConfigureAwait(false);
        stop.ThrowIfCancellationRequested();
        if (!ReferenceEquals(first, everyone))
        {
            GameLog.Info("A round of {0} talks reached its limit, and the seats that were not done count as timed out", started.Length);
        }

        return results;
    }

    /// <summary>Runs one talk and turns every failure into a result.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps one seat's fault from reaching the others.</para>
    /// <para>When to use: By <see cref="RunAsync"/>, once for each job.</para>
    /// <para>Expected outcome: The job's result. An exception gives a failed result, and a cancel of the round gives a timed out one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="job">The talk.</param>
    /// <param name="token">The token of the round.</param>
    /// <param name="stop">The caller's token.</param>
    private static async Task<TalkResult> RunOneAsync(TalkJob job, CancellationToken token, CancellationToken stop)
    {
        try
        {
            return await job.Run(token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            return TalkResult.Silent(stop.IsCancellationRequested ? TalkSilence.Cancelled : TalkSilence.TimedOut);
        }
#pragma warning disable CA1031 // One seat's fault must not reach the others.
        catch (Exception exception)
#pragma warning restore CA1031
        {
            // The text of an exception from a call can hold a piece of the reply, so a stand-in names only its type.
            GameLog.Error(new InvalidOperationException(exception.GetType().Name), "The talk of {0} threw", job.Seat);
            return TalkResult.Silent(TalkSilence.Failed);
        }
    }
}
