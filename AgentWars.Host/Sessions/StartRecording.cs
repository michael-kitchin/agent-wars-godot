using System.Collections.Immutable;
using AgentWars.Core.Seats;
using AgentWars.Core.Storage.Records;
using AgentWars.Host.Recording;
using AgentWars.Host.Saving;

namespace AgentWars.Host.Sessions;

/// <summary>Writes the first step of a match's file.</summary>
/// <remarks>
/// <para>Purpose: Says which build and map wrote the file. A new match gets its first frame. A load gets a frame only when the load handed seats over, because only then did it change the state.</para>
/// <para>When to use: Once, before the first consultation.</para>
/// <para>Expected outcome: One <c>match_started</c> or <c>match_loaded</c> event in the first step.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class StartRecording
{
    /// <summary>Writes the start of a new match, or the load of a saved one.</summary>
    /// <remarks>
    /// <para>Purpose: Records how the match began.</para>
    /// <para>When to use: By the session's run, before the loop.</para>
    /// <para>Expected outcome: The first step is kept, after the sight record of a loaded match is complete.</para>
    /// <para>Exceptions: <see cref="OperationCanceledException"/> when cancelled.</para>
    /// </remarks>
    /// <param name="keeper">Keeps the state and the records.</param>
    /// <param name="match">The match.</param>
    /// <param name="isLoaded">Whether the match came from a file.</param>
    /// <param name="fullDetail">Whether this run keeps full detail.</param>
    /// <param name="handed">The seats that the load handed over.</param>
    /// <param name="cancellationToken">Cancels the wait for a loaded match's sight record.</param>
    public static async Task WriteAsync(SessionKeeper keeper, HostedMatch match, bool isLoaded, bool fullDetail, ImmutableArray<SeatId> handed, CancellationToken cancellationToken)
    {
        if (isLoaded)
        {
            // Before the first record and the first client, so that no playback request ever waits for it.
            await keeper.CompleteSightsAsync(cancellationToken).ConfigureAwait(false);
        }

        var facts = new MatchStartedFacts(typeof(HostSession).Assembly.GetName().Version?.ToString() ?? "unknown", match.Map.Profile.Id, fullDetail, [.. handed.Select(seat => seat.Number)]);
        var step = StepKey.Of(match.State);
        keeper.Recorder.Add(step, isLoaded ? RecordTypes.MatchLoaded : RecordTypes.MatchStarted, null, facts);
        if (!isLoaded || !handed.IsEmpty)
        {
            keeper.KeepStep();
            return;
        }

        keeper.Keep();
    }
}
