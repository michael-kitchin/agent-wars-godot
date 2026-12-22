using AgentWars.Core.State;
using AgentWars.Core.Storage.Records;

namespace AgentWars.Core.Storage;

/// <summary>Where a session puts the state of a match.</summary>
/// <remarks>
/// <para>Contract: <see cref="Store"/> never waits for the disk and never throws for a storage problem. The state is immutable, so the store needs no copy.</para>
/// <para>Contract: The caller gives every state in turn order, the opening first and the ended state last. A store may keep only the newest.</para>
/// <para>Contract: Implementations are safe to call from any thread.</para>
/// <para>When to use: A session gets one. A program passes <see cref="MatchDatabase"/>, and a test may keep the states in memory.</para>
/// <para>Expected outcome: The newest state is kept.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public interface IMatchStore
{
    /// <summary>Gives the store the state of a turn.</summary>
    /// <remarks>
    /// <para>Contract: Returns at once. A problem is logged by the store, and not thrown.</para>
    /// <para>When to use: With the opening state, and after each resolved turn.</para>
    /// <para>Expected outcome: The state is written soon after, unless a newer one replaces it first.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state to keep.</param>
    void Store(MatchState state);

    /// <summary>Keeps a whole step, which no later state may replace.</summary>
    /// <remarks>
    /// <para>Purpose: A resolved turn or a beat must reach the file with its events and frame, even when the writer is slow.</para>
    /// <para>When to use: For each step of the match, where <see cref="Store"/> serves a change inside a turn.</para>
    /// <para>Expected outcome: The step is written in order, in one transaction, and a loose state stored before it is dropped.</para>
    /// <para>Exceptions: None. A store that records nothing may ignore the events and keep the state.</para>
    /// </remarks>
    /// <param name="recorded">The step.</param>
    void Append(MatchStep recorded);

    /// <summary>Waits until few steps are still to be written.</summary>
    /// <remarks>
    /// <para>Contract: A match that plays turns faster than the disk takes them waits here, so a program that stops loses only its last few turns. A store whose writes fail lets the caller go on at once, because a full disk must not stop a match.</para>
    /// <para>When to use: After each step, on the session's loop.</para>
    /// <para>Expected outcome: Completes at once in a match at a person's pace.</para>
    /// </remarks>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    /// <param name="cancellationToken">Cancels the wait.</param>
    Task WaitForRoomAsync(CancellationToken cancellationToken);

    /// <summary>Reads the recorded steps while the match file is open.</summary>
    /// <remarks>
    /// <para>Purpose: A replay reads through the writer's own connection, because the open file is locked.</para>
    /// <para>When to use: For each replay read, from any thread.</para>
    /// <para>Expected outcome: Runs the read after the waiting steps are written. An exception from the read faults only the returned task.</para>
    /// <para>Exceptions: <see cref="MatchStorageException"/> when the file is closed or the store has none.</para>
    /// </remarks>
    /// <typeparam name="T">The type of what the read returns.</typeparam>
    /// <param name="read">The read.</param>
    /// <param name="cancellationToken">Stops the wait.</param>
    Task<T> ReadRecordsAsync<T>(Func<AgentWars.Core.Storage.Records.MatchRecordReader, T> read, CancellationToken cancellationToken);
}
