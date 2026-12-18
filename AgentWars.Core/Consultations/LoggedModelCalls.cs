using System.Collections.Immutable;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Consultations;

/// <summary>Counts the calls of one model run, and reports them when a log asks for the full text.</summary>
/// <remarks>
/// <para>Purpose: Adds up the usage of a run's calls so the run can report one summary, and hands each exchange to the log in full-detail mode.</para>
/// <para>When to use: Made by <see cref="Commanders.ModelCommander"/> around the calls of one run. It is not shared between runs.</para>
/// <para>Expected outcome: The totals are the sum of the calls that finished. A call that fails adds its HTTP status and no body.</para>
/// <para>Exceptions: Whatever the inner calls throw.</para>
/// </remarks>
/// <param name="inner">The calls to count.</param>
/// <param name="log">The log, or null when nothing is kept.</param>
/// <param name="run">The seat that is consulted and where the run happens.</param>
/// <param name="time">The clock for the elapsed time of each call.</param>
internal sealed class LoggedModelCalls(IModelCalls inner, IConsultLog? log, (SeatId Seat, ConsultPlace Place) run, TimeProvider time) : IModelCalls
{
    /// <summary>Guards the counts, because calls can end on any thread.</summary>
    private readonly Lock _gate = new();

    /// <summary>How many calls were made.</summary>
    private int _calls;

    /// <summary>The HTTP status of the newest failed call, or null.</summary>
    private int? _status;

    /// <summary>What the calls used so far.</summary>
    /// <remarks>
    /// <para>Purpose: The run's token and cost totals.</para>
    /// <para>When to use: When the run's summary is made.</para>
    /// <para>Expected outcome: Totals of the finished calls.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ConsultUsage Usage { get; } = new();

    /// <summary>How many calls were sent.</summary>
    /// <remarks>
    /// <para>Purpose: The run's call count.</para>
    /// <para>When to use: When the run's summary is made.</para>
    /// <para>Expected outcome: The calls that were sent, finished or not.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int Calls
    {
        get
        {
            lock (_gate)
            {
                return _calls;
            }
        }
    }

    /// <summary>The status of the last call that failed.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a failed run say why without quoting the provider.</para>
    /// <para>When to use: When the run's summary is made.</para>
    /// <para>Expected outcome: An HTTP status, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? LastFailureStatus
    {
        get
        {
            lock (_gate)
            {
                return _status;
            }
        }
    }

    /// <inheritdoc />
    public async Task<ChatResult> SendAsync(SeatModel model, ChatRequest request, CancellationToken cancellationToken)
    {
        long start = time.GetTimestamp();
        lock (_gate)
        {
            _calls++;
        }

        ChatResult result = await inner.SendAsync(model, request, cancellationToken).ConfigureAwait(false);
        lock (_gate)
        {
            Usage.Add(result.Completion?.Usage);
            if (result.Completion is null)
            {
                _status = result.HttpStatus;
            }
        }

        if (log is { KeepsExchanges: true })
        {
            log.Exchanged(ExchangeBuilder.Make((run.Seat, model.Key), request, result, time.GetElapsedTime(start)) with { Place = run.Place });
        }

        return result;
    }

    /// <inheritdoc />
    public ModelFacts FactsOf(SeatModel model) => inner.FactsOf(model);

    /// <summary>Counts the orders of a plan by kind.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the summary say how many orders of each kind the run ended with, with no order text.</para>
    /// <para>When to use: When a run finished with orders.</para>
    /// <para>Expected outcome: Only kinds with at least one order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="orders">The strategic orders, or null.</param>
    public static ImmutableDictionary<string, int> CountsOf(AgentWars.Core.Orders.OrderSet? orders)
    {
        if (orders is null)
        {
            return ImmutableDictionary<string, int>.Empty;
        }

        return new Dictionary<string, int>
        {
            ["boardings"] = orders.Boardings.Length,
            ["moves"] = orders.Moves.Length,
            ["rangedAttacks"] = orders.RangedAttacks.Length,
            ["airStrikes"] = orders.AirStrikes.Length,
            ["ferries"] = orders.Ferries.Length,
            ["airDrops"] = orders.AirDrops.Length,
            ["missileLaunches"] = orders.MissileLaunches.Length,
        }.Where(pair => pair.Value > 0).ToImmutableDictionary(StringComparer.Ordinal);
    }

    /// <summary>Counts the orders of a beat by kind.</summary>
    /// <remarks>
    /// <para>Purpose: As <see cref="CountsOf(AgentWars.Core.Orders.OrderSet?)"/>, for a beat.</para>
    /// <para>When to use: When a beat run finished with orders.</para>
    /// <para>Expected outcome: Only kinds with at least one order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="orders">The beat orders, or null.</param>
    public static ImmutableDictionary<string, int> CountsOf(AgentWars.Core.Battles.Beats.BeatOrders? orders)
    {
        if (orders is null)
        {
            return ImmutableDictionary<string, int>.Empty;
        }

        return new Dictionary<string, int>
        {
            ["moves"] = orders.Moves.Length,
            ["ranged"] = orders.Ranged.Length,
            ["strikes"] = orders.Strikes.Length,
            ["drops"] = orders.Drops.Length,
            ["ferries"] = orders.Ferries.Length,
            ["embarks"] = orders.Embarks.Length,
            ["exit"] = orders.ExitBattle ? 1 : 0,
        }.Where(pair => pair.Value > 0).ToImmutableDictionary(StringComparer.Ordinal);
    }
}
