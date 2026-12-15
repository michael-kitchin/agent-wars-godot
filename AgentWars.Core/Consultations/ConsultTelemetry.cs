using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.ModelCalls;

namespace AgentWars.Core.Consultations;

/// <summary>Counts what happened during one consultation.</summary>
/// <remarks>
/// <para>Purpose: Collects every attempt, every fallback and the tool rounds, as the reference's telemetry does. It holds no prompt, reply or key.</para>
/// <para>When to use: One for each consultation. Pass it as the observer of each request.</para>
/// <para>Expected outcome: Safe to call from the threads the client uses.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ConsultTelemetry(IConsultWatcher? watcher = null) : IModelCallObserver
{
    /// <summary>Guards the lists.</summary>
    /// <remarks>
    /// <para>Purpose: The client can report from another thread than the one that reads.</para>
    /// <para>When to use: Around each use of the lists.</para>
    /// <para>Expected outcome: Held only for a moment.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Lock _gate = new();

    /// <summary>The attempts of the model calls.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps what each HTTP attempt did.</para>
    /// <para>When to use: Added to by the client.</para>
    /// <para>Expected outcome: In the order they were made.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly List<ModelCallAttempt> _attempts = [];

    /// <summary>The fallbacks of the client.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps what the client had to leave out of a request.</para>
    /// <para>When to use: Added to by the client.</para>
    /// <para>Expected outcome: In the order they happened.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly List<ModelCallFallback> _clientFallbacks = [];

    /// <summary>The fallbacks of the consultation.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the retries, the repair and the final round.</para>
    /// <para>When to use: Added to by the rounds.</para>
    /// <para>Expected outcome: In the order they happened.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly List<ConsultFallback> _fallbacks = [];

    /// <summary>The rounds of the tool loop that were started.</summary>
    /// <remarks>
    /// <para>Purpose: Shows how long the model took to answer.</para>
    /// <para>When to use: Read after the consultation.</para>
    /// <para>Expected outcome: Zero before the first round.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int ToolRounds { get; private set; }

    /// <summary>Whether the wall-clock budget ran out.</summary>
    /// <remarks>
    /// <para>Purpose: Tells a slow consultation from a failed one.</para>
    /// <para>When to use: Read after the consultation.</para>
    /// <para>Expected outcome: False unless the budget ran out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool WallClockExceeded { get; private set; }

    /// <summary>Every attempt the client made.</summary>
    /// <remarks>
    /// <para>Purpose: Shows each retry and its cause.</para>
    /// <para>When to use: Read after the consultation.</para>
    /// <para>Expected outcome: A copy, in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<ModelCallAttempt> Attempts
    {
        get
        {
            lock (_gate)
            {
                return [.. _attempts];
            }
        }
    }

    /// <summary>Every fallback of the client.</summary>
    /// <remarks>
    /// <para>Purpose: Shows what the client dropped or retried.</para>
    /// <para>When to use: Read after the consultation.</para>
    /// <para>Expected outcome: A copy, in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<ModelCallFallback> ClientFallbacks
    {
        get
        {
            lock (_gate)
            {
                return [.. _clientFallbacks];
            }
        }
    }

    /// <summary>Every fallback of the consultation itself.</summary>
    /// <remarks>
    /// <para>Purpose: Shows each retry of an unusable reply, the repair and the final round.</para>
    /// <para>When to use: Read after the consultation.</para>
    /// <para>Expected outcome: A copy, in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<ConsultFallback> Fallbacks
    {
        get
        {
            lock (_gate)
            {
                return [.. _fallbacks];
            }
        }
    }

    /// <summary>Notes one attempt of the client.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the attempt.</para>
    /// <para>When to use: Called by the client.</para>
    /// <para>Expected outcome: The attempt is kept.</para>
    /// <para>Exceptions: An argument null exception when the attempt is missing.</para>
    /// </remarks>
    /// <param name="attempt">The attempt.</param>
    public void AttemptFinished(ModelCallAttempt attempt)
    {
        ArgumentNullException.ThrowIfNull(attempt);
        lock (_gate)
        {
            _attempts.Add(attempt);
        }
    }

    /// <summary>Notes one fallback of the client.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the fallback.</para>
    /// <para>When to use: Called by the client.</para>
    /// <para>Expected outcome: The fallback is kept.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fallback">The fallback.</param>
    public void FallbackUsed(ModelCallFallback fallback)
    {
        lock (_gate)
        {
            _clientFallbacks.Add(fallback);
        }
    }

    /// <summary>Notes a line of the client.</summary>
    /// <remarks>
    /// <para>Purpose: Logs the line without its text reaching a player's screen. The lines hold no prompt and no key.</para>
    /// <para>When to use: Called by the client.</para>
    /// <para>Expected outcome: One debug line.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="line">The line.</param>
    /// <param name="isError">Whether it reports a failure.</param>
    public void LineWritten(string line, bool isError)
    {
        GameLog.Debug("Model call line, error {0}: {1}", isError, line);
        watcher?.LineWritten(line, isError);
    }

    /// <summary>Counts one use of a tool.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the watcher, which counts the uses by group for the Commander tab.</para>
    /// <para>When to use: For each enabled tool call that ran.</para>
    /// <para>Expected outcome: The watcher hears the group.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="groupId">The group of the tool.</param>
    public void ToolUsed(string groupId) => watcher?.ToolUsed(groupId);

    /// <summary>Notes a fallback of the consultation.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the fallback.</para>
    /// <para>When to use: When the consultation repeats a round, asks for a repair or asks for the final round.</para>
    /// <para>Expected outcome: The fallback is kept.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fallback">The fallback.</param>
    public void Record(ConsultFallback fallback)
    {
        lock (_gate)
        {
            _fallbacks.Add(fallback);
        }
    }

    /// <summary>Notes the round the loop is on.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the count.</para>
    /// <para>When to use: At the start of each round.</para>
    /// <para>Expected outcome: The count is set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rounds">The round number.</param>
    public void SetToolRounds(int rounds) => ToolRounds = rounds;

    /// <summary>Notes that the wall-clock budget ran out.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the fact.</para>
    /// <para>When to use: When a round is refused for time.</para>
    /// <para>Expected outcome: <see cref="WallClockExceeded"/> is true.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void NoteWallClockExceeded() => WallClockExceeded = true;
}
