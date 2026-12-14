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
    /// <summary>How often an unusable reply is asked for again.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a broken model from using every round.</para>
    /// <para>When to use: By <see cref="ResolveAsync"/>.</para>
    /// <para>Expected outcome: Two for each consultation.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int RetryLimit = 2;

    /// <summary>The error of a model that gave no usable reply.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's text.</para>
    /// <para>When to use: When the retries are used up.</para>
    /// <para>Expected outcome: Fixed text with nothing from the model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string FailureText = "AI returned an unusable reply (no tool call and no content) after retries. Please try again.";

    /// <summary>The wait before a retry, in milliseconds.</summary>
    /// <remarks>
    /// <para>Purpose: Gives a provider a moment to recover.</para>
    /// <para>When to use: By <see cref="ResolveAsync"/>.</para>
    /// <para>Expected outcome: 250.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int BaseDelayMs = 250;

    /// <summary>The size of the random wait that is added, in milliseconds.</summary>
    /// <remarks>
    /// <para>Purpose: Spreads the retries of several seats.</para>
    /// <para>When to use: By <see cref="ResolveAsync"/>.</para>
    /// <para>Expected outcome: 500.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int JitterMs = 500;

    /// <summary>Decides what to do with a reply.</summary>
    /// <remarks>
    /// <para>Purpose: A reply with neither text nor a tool call is asked for again after a short wait, and from the second retry on with a corrective message.</para>
    /// <para>When to use: For each reply of the rounds.</para>
    /// <para>Expected outcome: The usable step, a retry or the failure.</para>
    /// <para>Exceptions: An operation canceled exception when the token is canceled during the wait.</para>
    /// </remarks>
    /// <param name="completion">The reply.</param>
    /// <param name="retryCount">How many retries were used.</param>
    /// <param name="setup">The consultation, whose clock and random numbers time the wait.</param>
    /// <param name="answerShape">What the model may answer with: <c>toolCall</c>, <c>orders</c> or <c>toolCallOrOrders</c>.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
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

    /// <summary>Writes the message that asks for a usable reply.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's text for each shape of answer.</para>
    /// <para>When to use: From the second retry on.</para>
    /// <para>Expected outcome: A message that names what the model may answer with.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="answerShape">What the model may answer with.</param>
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
