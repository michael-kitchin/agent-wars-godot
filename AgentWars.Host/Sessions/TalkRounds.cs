using System.Collections.Immutable;
using System.Runtime.CompilerServices;
using AgentWars.Core.Logging;
using AgentWars.Core.Talk;

namespace AgentWars.Host.Sessions;

/// <summary>Runs the round of talks of a turn off the loop and stores its results on it.</summary>
/// <remarks>
/// <para>Purpose: Keeps the round, its clock and its event in one place, beside <see cref="AiConsultations"/>.</para>
/// <para>When to use: One for a session. <see cref="OpenAsync"/> at the start of a turn, and <see cref="Store"/> when the event comes back.</para>
/// <para>Expected outcome: Exactly one <see cref="TalkRoundSettled"/> for each opened round, unless the host stops first.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="match">The match that stores the results.</param>
/// <param name="post">Brings an event to the session's loop.</param>
/// <param name="time">The clock of the round.</param>
internal sealed class TalkRounds(HostedMatch match, Func<SessionEvent, Task> post, TimeProvider time)
{
    /// <summary>The time stamp of the moment the last round opened.</summary>
    private long? _openedAt;

    /// <summary>True from the moment a round opens until its results are stored.</summary>
    private bool _open;

    /// <summary>The turn of the round that is open.</summary>
    private int _turn;

    /// <summary>How many talks of the last round are still going on. Each round has a count of its own, so a late talk of an old round changes nothing.</summary>
    private StrongBox<int> _talking = new(0);

    /// <summary>How many talks of the last round have not ended, for tests.</summary>
    /// <remarks>
    /// <para>Purpose: A stop keeps the talks that had ended and drops the others, and only this count tells them apart from outside.</para>
    /// <para>When to use: In tests only, from any thread.</para>
    /// <para>Expected outcome: Zero before the first round and once every talk has ended.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int StillTalking => Volatile.Read(ref Volatile.Read(ref _talking).Value);

    /// <summary>Whether the round of talks of the turn is still open.</summary>
    /// <remarks>
    /// <para>Purpose: A seat that starts planning again while it is open joins the wait for its results.</para>
    /// <para>When to use: On the session loop.</para>
    /// <para>Expected outcome: True from <see cref="OpenAsync"/> until the results are stored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsOpen => _open;

    /// <summary>The time since the last round opened, or zero when none did.</summary>
    /// <remarks>
    /// <para>Purpose: The orders deadline is what is left of the model deadline after the round.</para>
    /// <para>When to use: When the consultations open.</para>
    /// <para>Expected outcome: The time on the clock of the session.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public TimeSpan Elapsed => _openedAt is { } opened ? time.GetElapsedTime(opened) : TimeSpan.Zero;

    /// <summary>Forgets the round of an earlier turn.</summary>
    /// <remarks>
    /// <para>Purpose: A turn with no round must give its consultations the whole model deadline.</para>
    /// <para>When to use: At the start of a turn that opens no round.</para>
    /// <para>Expected outcome: No round is open and no time has passed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Clear()
    {
        _open = false;
        _openedAt = null;
    }

    /// <summary>Starts a round.</summary>
    /// <remarks>
    /// <para>Purpose: Runs the talks together, off the loop, and posts the event when they end.</para>
    /// <para>When to use: On the loop, at the start of a turn, with the talks of the seats that speak.</para>
    /// <para>Expected outcome: The task of the round, which never throws. A stop ends it without an event.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turn">The turn of the round.</param>
    /// <param name="talks">The talks.</param>
    /// <param name="stop">Ends the round when the host stops.</param>
    public Task OpenAsync(int turn, ImmutableArray<TalkJob> talks, CancellationToken stop)
    {
        _open = true;
        _turn = turn;
        _openedAt = time.GetTimestamp();
        GameLog.Debug("Opening the round of talks of turn {0} with {1} seats", turn, talks.Length);
        var talking = new StrongBox<int>(talks.Length);
        Volatile.Write(ref _talking, talking);
        return RunAsync(turn, [.. talks.Select(job => job with { Run = token => CountedAsync(job, talking, token) })], stop);
    }

    /// <summary>Runs one talk and counts it as ended afterwards.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps <see cref="StillTalking"/>.</para>
    /// <para>When to use: Around each talk of a round.</para>
    /// <para>Expected outcome: The result of the talk.</para>
    /// <para>Exceptions: Whatever the talk throws.</para>
    /// </remarks>
    /// <param name="job">The talk.</param>
    /// <param name="talking">The count of the talk's round.</param>
    /// <param name="token">Ends the talk.</param>
    private static async Task<TalkResult> CountedAsync(TalkJob job, StrongBox<int> talking, CancellationToken token)
    {
        try
        {
            return await job.Run(token).ConfigureAwait(false);
        }
        finally
        {
            Interlocked.Decrement(ref talking.Value);
        }
    }

    /// <summary>Stores the results of a round that ended.</summary>
    /// <remarks>
    /// <para>Purpose: The loop stores the results under the options that are in force now. A fault costs the round its results and nothing else.</para>
    /// <para>When to use: On the loop, when <see cref="TalkRoundSettled"/> comes.</para>
    /// <para>Expected outcome: True when the round was the open one, whether or not anything was stored. False for an event of an earlier turn, which is ignored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="settled">The event.</param>
    public bool Store(TalkRoundSettled settled)
    {
        ArgumentNullException.ThrowIfNull(settled);
        if (!_open || settled.TurnNumber != _turn || settled.TurnNumber != match.State.TurnNumber)
        {
            GameLog.Debug("Ignored the round of talks of turn {0}", settled.TurnNumber);
            return false;
        }

        _open = false;
        try
        {
            match.StoreTalkRound(settled.TurnNumber, settled.Results);
        }
#pragma warning disable CA1031 // A fault while the results are stored costs the round its results, and the turn goes on.
        catch (Exception exception)
#pragma warning restore CA1031
        {
            GameLog.Error(exception, "The round of talks of turn {0} could not be stored", settled.TurnNumber);
        }

        return true;
    }

    /// <summary>Runs the round and posts its event.</summary>
    /// <remarks>
    /// <para>Purpose: Whatever happens to the round, the loop hears of it once, or the host has stopped.</para>
    /// <para>When to use: By <see cref="OpenAsync"/>.</para>
    /// <para>Expected outcome: One event. A failed round holds no results, and a stop posts none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turn">The turn of the round.</param>
    /// <param name="talks">The talks.</param>
    /// <param name="stop">Ends the round when the host stops.</param>
    private async Task RunAsync(int turn, ImmutableArray<TalkJob> talks, CancellationToken stop)
    {
        ImmutableSortedDictionary<int, TalkResult> results = ImmutableSortedDictionary<int, TalkResult>.Empty;
        try
        {
            results = await TalkRound.RunAsync(talks, TalkRound.Limit, time, stop).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            GameLog.Debug("The round of talks of turn {0} was stopped", turn);
            return;
        }
#pragma warning disable CA1031 // A round that fails gives no results, and the turn goes on.
        catch (Exception exception)
#pragma warning restore CA1031
        {
            GameLog.Error(exception, "The round of talks of turn {0} failed", turn);
        }

        await post(new TalkRoundSettled(turn, results)).ConfigureAwait(false);
    }
}
