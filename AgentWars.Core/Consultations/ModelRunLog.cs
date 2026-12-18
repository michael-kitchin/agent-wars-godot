using System.Collections.Immutable;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Consultations;

/// <summary>Reports one model run's summary when the run is over, however it ended.</summary>
/// <remarks>
/// <para>Purpose: Gives a run its counted calls, and makes sure that a run that failed, timed out or was cancelled still reports one summary.</para>
/// <para>When to use: In a <c>using</c> around one run of <see cref="Commanders.ModelCommander"/>. Call <see cref="Done"/> with the outcome before leaving the block normally.</para>
/// <para>Expected outcome: With no log, nothing is counted and nothing is reported. Disposing without <see cref="Done"/> reports the outcome <c>Faulted</c>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed class ModelRunLog : IDisposable
{
    private readonly IConsultLog? _log;

    private readonly LoggedModelCalls? _logged;

    private readonly SeatModel _model;

    private readonly SeatId _seat;

    private readonly ConsultKind _kind;

    private readonly ConsultPlace _place;

    private readonly TimeProvider _time;

    private readonly long _start;

    private string _outcome = "Faulted";

    private ConsultResult? _result;

    private ImmutableDictionary<string, int> _orders = ImmutableDictionary<string, int>.Empty;

    /// <summary>Starts counting a run.</summary>
    /// <remarks>
    /// <para>Purpose: Wraps the run's calls when a log is given.</para>
    /// <para>When to use: At the start of a run.</para>
    /// <para>Expected outcome: <see cref="Calls"/> counts when a log is given, and is the inner calls otherwise.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="log">The log, or null.</param>
    /// <param name="inner">The calls of the run.</param>
    /// <param name="model">The run's model.</param>
    /// <param name="run">Who and what the run is: the seat, the job and the place.</param>
    /// <param name="time">The clock.</param>
    public ModelRunLog(IConsultLog? log, IModelCalls inner, SeatModel model, (SeatId Seat, ConsultKind Kind, ConsultPlace Place) run, TimeProvider time)
    {
        _log = log;
        _model = model;
        (_seat, _kind, _place) = run;
        _time = time;
        _start = time.GetTimestamp();
        _logged = log is null ? null : new LoggedModelCalls(inner, log, (run.Seat, run.Place), time);
        Calls = (IModelCalls?)_logged ?? inner;
    }

    /// <summary>The calls that the run must use.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the run's calls be counted.</para>
    /// <para>When to use: Pass it to the consultation or the talk request.</para>
    /// <para>Expected outcome: Counts the calls when a log was given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public IModelCalls Calls { get; }

    /// <summary>Notes how the run ended.</summary>
    /// <remarks>
    /// <para>Purpose: Sets what the summary says.</para>
    /// <para>When to use: Before the run leaves its <c>using</c> block, normally or by an exception.</para>
    /// <para>Expected outcome: The summary says this outcome.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="outcome">The outcome's name.</param>
    /// <param name="result">The consultation's result, or null.</param>
    /// <param name="orders">The orders by kind.</param>
    public void Done(string outcome, ConsultResult? result, ImmutableDictionary<string, int> orders)
    {
        _outcome = outcome;
        _result = result;
        _orders = orders;
    }

    /// <summary>Reports the summary.</summary>
    /// <remarks>
    /// <para>Purpose: The run's report, in the place of a <c>finally</c>.</para>
    /// <para>When to use: By the <c>using</c> block.</para>
    /// <para>Expected outcome: One summary for the run, when a log was given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public void Dispose()
    {
        if (_log is null || _logged is null)
        {
            return;
        }

        var end = new ConsultEnd(_outcome, null, _time.GetElapsedTime(_start));
        _log.Finished(ConsultSummaries.Make(_seat, _kind, _place, _model, _logged, end, _result, _orders));
    }
}
