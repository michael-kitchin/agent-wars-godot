using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using AgentWars.Core.Logging;

namespace AgentWars.Core.ModelCalls;

/// <summary>Reads OpenRouter error bodies and words them for a player.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>formatOpenRouterChatApiError</c> and its helpers. Every parse is defensive, so a body that is not JSON, or holds other types than expected, never throws.</para>
/// <para>When to use: When a chat call gets a status that is not 2xx.</para>
/// <para>Expected outcome: One sentence, and a note on the key's limits for an empty account.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static partial class OpenRouterErrorText
{
    /// <summary>The text for an account with no credits. Same as the reference.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the player what to do.</para>
    /// <para>When to use: After such a 402, and for a call that is not sent because of one.</para>
    /// <para>Expected outcome: A fixed text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string InsufficientCredits =
        "OpenRouter account has insufficient credits. Add credits at https://openrouter.ai/settings/credits and try again.";

    /// <summary>The text for a 402 that has no message. Same as the reference.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the player what to do when the service says nothing more.</para>
    /// <para>When to use: By <see cref="Format"/>.</para>
    /// <para>Expected outcome: A fixed text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const string CreditLimitReached =
        "OpenRouter credit limit reached. Add credits at https://openrouter.ai or reduce max completion tokens.";

    /// <summary>How many characters of a provider's detail are kept. Same as the reference.</summary>
    /// <remarks>
    /// <para>Purpose: A provider may answer with a whole page.</para>
    /// <para>When to use: By <see cref="Format"/>, after the key was redacted.</para>
    /// <para>Expected outcome: 300, followed by an ellipsis.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int ProviderDetailLimit = 300;

    /// <summary>Matches the size that a 402 names. Same pattern as the reference.</summary>
    /// <remarks>
    /// <para>Purpose: The size is only in the message and has no field of its own.</para>
    /// <para>When to use: By <see cref="AffordableTokens"/>.</para>
    /// <para>Expected outcome: The digits are in group 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [GeneratedRegex(@"can only afford\s+(\d+)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex AffordablePattern();

    /// <summary>Builds the text a player sees for a failed chat call.</summary>
    /// <remarks>
    /// <para>Purpose: Surfaces credit and key problems as actions instead of status codes. The cases are tested in the reference's order, ignoring case.</para>
    /// <para>When to use: When a chat reply has a status that is not 2xx.</para>
    /// <para>Expected outcome: The sentence, with the key redacted. Only an insufficient-credits 402 calls <see cref="KeyLimits.NoteOutOfCredits"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="status">The HTTP status.</param>
    /// <param name="body">The reply body.</param>
    /// <param name="key">The key of the call, in case the server repeated it.</param>
    /// <param name="limits">The limits of that key.</param>
    public static string Format(int status, string body, ApiKey key, KeyLimits limits)
    {
        GameLog.Debug("Formatting error text for status {0}", status);
        if (status == 401)
        {
            return "Invalid API key";
        }

        string? message = Message(body) is { } raw ? key.Redact(raw) : null;
        if (status == 402)
        {
            if (message is not null && Contains(message, "insufficient credits"))
            {
                limits.NoteOutOfCredits();
                return InsufficientCredits;
            }

            if (message is not null && Contains(message, "prompt tokens limit exceeded"))
            {
                return $"OpenRouter prompt limit exceeded: {message}";
            }

            return message is not null ? $"OpenRouter credit limit: {message}" : CreditLimitReached;
        }

        if (message is null)
        {
            return string.Create(CultureInfo.InvariantCulture, $"API error: {status}");
        }

        string? detail = ProviderDetail(body) is { } rawDetail ? key.Redact(rawDetail) : null;
        if (detail is not null && !string.Equals(detail, message, StringComparison.Ordinal))
        {
            string clipped = detail.Length > ProviderDetailLimit ? detail[..ProviderDetailLimit] + "…" : detail;
            return $"API error: {message}: {clipped}";
        }

        return $"API error: {message}";
    }

    /// <summary>Reads the size that a 402 says the account can afford.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the transport resend with a smaller reply size.</para>
    /// <para>When to use: On a 402 reply.</para>
    /// <para>Expected outcome: The positive size, or null when the message has none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="body">The reply body.</param>
    public static int? AffordableTokens(string body)
    {
        GameLog.Trace("Reading affordable tokens from a body of {0} characters", body.Length);
        string? message = Message(body);
        if (message is null)
        {
            return null;
        }

        Match match = AffordablePattern().Match(message);
        return match.Success && int.TryParse(match.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out int tokens) && tokens > 0
            ? tokens
            : null;
    }

    /// <summary>Reads the name of the provider from a reply.</summary>
    /// <remarks>
    /// <para>Purpose: Reports who answered or refused, in the attempt record.</para>
    /// <para>When to use: On any reply body.</para>
    /// <para>Expected outcome: <c>provider</c> for a success, or <c>error.metadata.provider_name</c> for a failure, when it is text. Otherwise null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="body">The reply body.</param>
    /// <param name="isSuccess">Whether the status was 2xx.</param>
    public static string? ProviderOf(string body, bool isSuccess)
    {
        GameLog.Trace("Reading the provider from a body of {0} characters", body.Length);
        return Read(body, root => isSuccess
            ? Name(Child(root, "provider"))
            : Name(Child(Child(Child(root, "error"), "metadata"), "provider_name")));
    }

    /// <summary>Gives a string value as it is, or null for any other kind of value.</summary>
    /// <remarks>
    /// <para>Purpose: A provider's name is shown as it is, without trimming, as in the reference.</para>
    /// <para>When to use: By <see cref="ProviderOf"/>.</para>
    /// <para>Expected outcome: The text or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static string? Name(JsonElement element) => element.ValueKind == JsonValueKind.String ? element.GetString() : null;

    /// <summary>Reads <c>error.message</c>, trimmed.</summary>
    /// <remarks>
    /// <para>Purpose: Shared by the classification and the formatting.</para>
    /// <para>When to use: On any error body.</para>
    /// <para>Expected outcome: The message, or null when the body is not JSON or the field is not a non-blank string.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="body">The reply body.</param>
    internal static string? Message(string body) =>
        Read(body, root => Text(Child(Child(root, "error"), "message")));

    /// <summary>Reads the provider's own text from <c>error.metadata.raw</c>.</summary>
    /// <remarks>
    /// <para>Purpose: OpenRouter often says only "Provider returned error", and the useful text is in <c>raw</c>, often as JSON inside text.</para>
    /// <para>When to use: When formatting a failure that has a message.</para>
    /// <para>Expected outcome: The inner <c>error.message</c> or <c>message</c> when <c>raw</c> is JSON with one, otherwise the trimmed raw text, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="body">The reply body.</param>
    internal static string? ProviderDetail(string body)
    {
        string? raw = Read(body, root => Text(Child(Child(Child(root, "error"), "metadata"), "raw")));
        if (raw is null)
        {
            return null;
        }

        if (!raw.StartsWith('{'))
        {
            // Plain text from the provider, which is as common as JSON inside text.
            return raw;
        }

        try
        {
            using JsonDocument inner = ReplyJson.Parse(raw);
            JsonElement nested = Child(Child(inner.RootElement, "error"), "message");
            if (nested.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null)
            {
                nested = Child(inner.RootElement, "message");
            }

            return Text(nested) ?? raw;
        }
        catch (JsonException exception)
        {
            GameLog.Error(exception, "The provider's error detail was not valid JSON");
            return raw;
        }
    }

    /// <summary>Tests for a phrase, ignoring case.</summary>
    /// <remarks>
    /// <para>Purpose: OpenRouter may change the case of its messages.</para>
    /// <para>When to use: By <see cref="Format"/>.</para>
    /// <para>Expected outcome: True when the phrase is in the text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static bool Contains(string text, string phrase) => text.Contains(phrase, StringComparison.OrdinalIgnoreCase);

    /// <summary>Parses a body and reads one value from its root object.</summary>
    /// <remarks>
    /// <para>Purpose: The one place that parses an error body, so no caller can throw for a bad one.</para>
    /// <para>When to use: By every reader of this class.</para>
    /// <para>Expected outcome: The value, or null when the body is not a JSON object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static string? Read(string body, Func<JsonElement, string?> pick)
    {
        try
        {
            using JsonDocument document = ReplyJson.Parse(body);
            return document.RootElement.ValueKind == JsonValueKind.Object ? pick(document.RootElement) : null;
        }
        catch (JsonException exception)
        {
            GameLog.Error(exception, "A reply body of {0} characters was not valid JSON", body.Length);
            return null;
        }
    }

    /// <summary>Gives a member of an object, or a default element when there is none.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a read go several levels deep without a check at each level.</para>
    /// <para>When to use: For every object member.</para>
    /// <para>Expected outcome: The value, or an element of kind <see cref="JsonValueKind.Undefined"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static JsonElement Child(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out JsonElement child) ? child : default;

    /// <summary>Gives a non-blank string trimmed, or null for any other kind of value.</summary>
    /// <remarks>
    /// <para>Purpose: A blank message says as little as a missing one.</para>
    /// <para>When to use: For messages and details.</para>
    /// <para>Expected outcome: Text with at least one visible character, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static string? Text(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        string trimmed = (element.GetString() ?? string.Empty).Trim();
        return trimmed.Length == 0 ? null : trimmed;
    }
}
