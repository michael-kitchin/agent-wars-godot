using AgentWars.Core.Seats;

namespace AgentWars.Core.Consultations;

/// <summary>One request to a model and its reply, kept only in full-detail mode.</summary>
/// <remarks>
/// <para>Purpose: Lets a match file that was asked for full detail hold every prompt and reply.</para>
/// <para>When to use: Reported by <see cref="IConsultLog.Exchanged"/> only when <see cref="IConsultLog.KeepsExchanges"/> is true.</para>
/// <para>Expected outcome: The request and reply as JSON text with the key already redacted. A failed call keeps its status and elapsed time and no body.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat that was consulted.</param>
/// <param name="Request">The request as JSON, with no headers.</param>
/// <param name="Reply">The reply as JSON, or null for a failed call.</param>
/// <param name="HttpStatus">The status of a failed call, or null.</param>
/// <param name="Elapsed">How long the call took.</param>
public sealed record ModelExchange(SeatId Seat, string Request, string? Reply, int? HttpStatus, TimeSpan Elapsed)
{
    /// <summary>Whether the text was left out because it still held the key after redaction.</summary>
    /// <remarks>
    /// <para>Purpose: A payload that holds a key must not be written, so the writer records a failed event in its place.</para>
    /// <para>When to use: Read by the recorder.</para>
    /// <para>Expected outcome: False for an exchange that is kept. A withheld exchange holds no text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Withheld { get; init; }

    /// <summary>Where in the match the run happened.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the exchange be filed under the step of its own run.</para>
    /// <para>When to use: Read by the recorder.</para>
    /// <para>Expected outcome: Set by <see cref="LoggedModelCalls"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ConsultPlace? Place { get; init; }
}
