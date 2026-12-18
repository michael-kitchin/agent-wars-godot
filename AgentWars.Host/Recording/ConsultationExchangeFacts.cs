using AgentWars.Core.Consultations;

namespace AgentWars.Host.Recording;

/// <summary>One request and reply, kept only in full-detail mode.</summary>
/// <remarks>
/// <para>Purpose: The payload of a <c>consultation_exchange</c> event.</para>
/// <para>When to use: Made by the recorder from a <see cref="ModelExchange"/>.</para>
/// <para>Expected outcome: The text has the key taken out. A failed call has its status and no body.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Place">The turn, battle and beat of the run.</param>
/// <param name="Request">The request as JSON, with no headers.</param>
/// <param name="Reply">The reply as JSON, or null.</param>
/// <param name="HttpStatus">The status of a failed call, or null.</param>
/// <param name="ElapsedSeconds">How long the call took.</param>
public sealed record ConsultationExchangeFacts(ConsultPlace Place, string Request, string? Reply, int? HttpStatus, double ElapsedSeconds);
