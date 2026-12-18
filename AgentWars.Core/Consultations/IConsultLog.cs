namespace AgentWars.Core.Consultations;

/// <summary>Takes the summaries, and when asked the exchanges, of a session's model runs.</summary>
/// <remarks>
/// <para>Purpose: Lets the host keep what each consultation cost and how it ended, without the model commander knowing about match files.</para>
/// <para>When to use: One per session, given to every <see cref="Commanders.ModelCommander"/>. It is called from several threads.</para>
/// <para>Expected outcome: Implementations are thread-safe and never throw.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public interface IConsultLog
{
    /// <summary>Whether every request and reply is reported too.</summary>
    /// <remarks>
    /// <para>Purpose: With it off no exchange object is made.</para>
    /// <para>When to use: Read for each model run.</para>
    /// <para>Expected outcome: False unless full detail was asked for.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    bool KeepsExchanges { get; }

    /// <summary>Reports a finished run.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the run's summary.</para>
    /// <para>When to use: In the <c>finally</c> of each run.</para>
    /// <para>Expected outcome: The summary waits for the next step.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="summary">The summary.</param>
    void Finished(ConsultSummary summary);

    /// <summary>Reports a call's request and reply.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the full text, in full-detail mode only.</para>
    /// <para>When to use: After a call, only when <see cref="KeepsExchanges"/> is true.</para>
    /// <para>Expected outcome: The exchange waits for the next step.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="exchange">The exchange.</param>
    void Exchanged(ModelExchange exchange);
}
