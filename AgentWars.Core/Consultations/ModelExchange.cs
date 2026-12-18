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
public sealed record ModelExchange(SeatId Seat, string Request, string? Reply, int? HttpStatus, TimeSpan Elapsed);
