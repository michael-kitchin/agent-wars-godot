using AgentWars.Core.Logging;
using AgentWars.Core.ModelCalls;

namespace AgentWars.Core.Consultations;

/// <summary>What to do about a reply that holds no tool call and no text.</summary>
/// <remarks>
/// <para>Purpose: Ports the reference's retry of an unusable reply: two retries, a pause with jitter before each, and a corrective message before the second.</para>
/// <para>When to use: After each round of the tool loop.</para>
/// <para>Expected outcome: Usable, retry or fail.</para>
/// <para>Exceptions: An operation canceled exception when the token is canceled during the pause.</para>
/// </remarks>
internal static class MalformedCompletion
{
    public const int RetryLimit = 2;

    public const string FailureText = "AI returned an unusable reply (no tool call and no content) after retries. Please try again.";

    private const int BaseDelayMs = 250;

    private const int JitterMs = 500;

    public static async Task<MalformedStep> ResolveAsync(ChatCompletion completion, int retryCount, ConsultSetup setup, string answerShape, CancellationToken cancellationToken)
    {
        if (!completion.ToolCalls.IsDefaultOrEmpty || !string.IsNullOrWhiteSpace(completion.Content))
        {
            return MalformedStep.Usable;
        }

        if (retryCount >= RetryLimit)
        {
            GameLog.Info("Consultation of {0} on turn {1}: an unusable reply came {2} times, giving up", setup.Seat, setup.Turn, retryCount + 1);
            return new MalformedStep(false, retryCount, null, FailureText);
        }

        int next = retryCount + 1;
        GameLog.Info("Consultation of {0} on turn {1}: an unusable reply, retry {2} of {3}", setup.Seat, setup.Turn, next, RetryLimit);
        setup.Telemetry.Record(ConsultFallback.MalformedCompletion);
        await Task.Delay(TimeSpan.FromMilliseconds(BaseDelayMs + setup.Jitter.Next(JitterMs)), setup.Time, cancellationToken).ConfigureAwait(false);
        return new MalformedStep(true, next, next == RetryLimit ? Corrective(answerShape) : null, null);
    }

    public static string Corrective(string answerShape)
    {
        const string orders = "your final orders as one JSON object matching the schema in the system prompt";
        string shape = answerShape switch
        {
            "toolCall" => "a single well-formed tool call",
            "orders" => orders,
            _ => $"exactly one of: a single well-formed tool call, or {orders}",
        };
        return $"Your previous reply contained neither a tool call nor any text content, so it could not be used. Do not repeat that reply. Respond now with {shape}. Never return an empty message.";
    }
}
