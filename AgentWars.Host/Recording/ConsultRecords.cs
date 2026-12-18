using System.Collections.Immutable;
using AgentWars.Core.Consultations;

namespace AgentWars.Host.Recording;

/// <summary>The thread-safe consultation log of one session.</summary>
/// <remarks>
/// <para>Purpose: Collects the summaries, and in full-detail mode the exchanges, that model runs report from many threads, until the recorder empties them into a step.</para>
/// <para>When to use: One per session, given to the roster and so to every <see cref="AgentWars.Core.Commanders.ModelCommander"/>.</para>
/// <para>Expected outcome: Nothing is dropped, and nothing is kept after <see cref="Drain"/>. An answer that comes late waits for the next step.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="keepsExchanges">Whether every request and reply is kept too.</param>
internal sealed class ConsultRecords(bool keepsExchanges = false) : IConsultLog
{
    /// <summary>Guards both lists, because model runs end on any thread.</summary>
    private readonly Lock _gate = new();

    /// <summary>The summaries that wait to be recorded.</summary>
    private readonly List<ConsultSummary> _summaries = [];

    /// <summary>The exchanges that wait to be recorded.</summary>
    private readonly List<ModelExchange> _exchanges = [];

    /// <inheritdoc />
    public bool KeepsExchanges { get; } = keepsExchanges;

    /// <summary>Tells whether anything waits.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the keeper write a step when a summary came in.</para>
    /// <para>When to use: At each write.</para>
    /// <para>Expected outcome: True when a summary or an exchange waits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Pending
    {
        get
        {
            lock (_gate)
            {
                return _summaries.Count > 0 || _exchanges.Count > 0;
            }
        }
    }

    /// <inheritdoc />
    public void Finished(ConsultSummary summary)
    {
        ArgumentNullException.ThrowIfNull(summary);
        lock (_gate)
        {
            _summaries.Add(summary);
        }
    }

    /// <inheritdoc />
    public void Exchanged(ModelExchange exchange)
    {
        ArgumentNullException.ThrowIfNull(exchange);
        lock (_gate)
        {
            _exchanges.Add(exchange);
        }
    }

    /// <summary>Takes what waits.</summary>
    /// <remarks>
    /// <para>Purpose: Hands the summaries and exchanges to the next step.</para>
    /// <para>When to use: By the recorder, at a write.</para>
    /// <para>Expected outcome: The log is empty afterwards.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public (ImmutableArray<ConsultSummary> Summaries, ImmutableArray<ModelExchange> Exchanges) Drain()
    {
        lock (_gate)
        {
            (ImmutableArray<ConsultSummary>, ImmutableArray<ModelExchange>) taken = ([.. _summaries], [.. _exchanges]);
            _summaries.Clear();
            _exchanges.Clear();
            return taken;
        }
    }
}
