using System.Text.Json;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Consultations;

/// <summary>Makes the exchange of one call for the full-detail log.</summary>
/// <remarks>
/// <para>Purpose: Turns a request and its result into JSON text that holds no key, no header and, for a failed call, no body.</para>
/// <para>When to use: By <see cref="LoggedModelCalls"/>, only when the log keeps exchanges.</para>
/// <para>Expected outcome: Every string of the request and reply passes <see cref="ApiKey.Redact"/>. Phase-wide checks of the finished payload happen where it is written.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class ExchangeBuilder
{
    /// <summary>Makes the exchange.</summary>
    /// <remarks>
    /// <para>Purpose: The one place where a request and reply become text for the file.</para>
    /// <para>When to use: After a call, in full-detail mode.</para>
    /// <para>Expected outcome: A <see cref="ModelExchange"/> with the status and elapsed time.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The seat.</param>
    /// <param name="request">The request.</param>
    /// <param name="result">The result.</param>
    /// <param name="elapsed">How long the call took.</param>
    public static ModelExchange Make(SeatId seat, ChatRequest request, ChatResult result, TimeSpan elapsed) =>
        new(seat, Json(request), result.Completion is { } completion ? Json(completion) : null, result.Completion is null ? result.HttpStatus : null, elapsed);

    private static string Json(object value) => JsonSerializer.Serialize(value, value.GetType(), AgentWars.Core.Views.ViewJson.Options);
}
