using System.Text.Json;
using System.Text.Json.Nodes;
using AgentWars.Core.ModelCalls;
using AgentWars.Core.Seats;

namespace AgentWars.Core.Consultations;

/// <summary>Makes the exchange of one call for the full-detail log, with the key taken out.</summary>
/// <remarks>
/// <para>Purpose: Turns a request and its result into JSON text that holds no key, no header and, for a failed call, no body.</para>
/// <para>When to use: By <see cref="LoggedModelCalls"/>, only when the log keeps exchanges.</para>
/// <para>Expected outcome: Every decoded string of the request and reply, and every string of JSON inside a string such as a tool call's arguments, passes <see cref="ApiKey.Redact"/>. The finished text is then searched for the key and for its JSON-escaped form. When either is still there, the exchange is withheld.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class ExchangeBuilder
{
    /// <summary>Makes the exchange.</summary>
    /// <remarks>
    /// <para>Purpose: The one place where a request and reply become text for the file.</para>
    /// <para>When to use: After a call, in full-detail mode.</para>
    /// <para>Expected outcome: A <see cref="ModelExchange"/> with the status and elapsed time, or a withheld one that holds no text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="call">The seat and its model, whose key is taken out.</param>
    /// <param name="request">The request.</param>
    /// <param name="result">The result.</param>
    /// <param name="elapsed">How long the call took.</param>
    public static ModelExchange Make((SeatId Seat, ApiKey Key) call, ChatRequest request, ChatResult result, TimeSpan elapsed)
    {
        (SeatId seat, ApiKey key) = call;
        int? status = result.Completion is null ? result.HttpStatus : null;
        try
        {
            string asked = Clean(RequestNode(request), key);
            string? answered = result.Completion is { } completion ? Clean(JsonSerializer.SerializeToNode(completion, completion.GetType(), AgentWars.Core.Views.ViewJson.Options), key) : null;
            if (Holds(asked, key) || (answered is not null && Holds(answered, key)))
            {
                return new ModelExchange(seat, string.Empty, null, status, elapsed) { Withheld = true };
            }

            return new ModelExchange(seat, asked, answered, status, elapsed);
        }
        catch (Exception exception) when (exception is JsonException or NotSupportedException or InvalidOperationException)
        {
            // The text is not logged: it can quote the payload.
            return new ModelExchange(seat, string.Empty, null, status, elapsed) { Withheld = true };
        }
    }

    /// <summary>Builds the request's JSON by hand, so that the observer and anything else that is not part of the request is left out.</summary>
    private static JsonObject RequestNode(ChatRequest request)
    {
        var node = new JsonObject
        {
            ["label"] = request.Label,
            ["messages"] = new JsonArray([.. request.Messages.Select(message => (JsonNode?)message.DeepClone())]),
        };
        if (request.Tools is not null)
        {
            node["tools"] = request.Tools.DeepClone();
        }

        if (request.ToolChoice is { } choice)
        {
            node["toolChoice"] = choice.ToString();
        }

        if (request.ResponseFormat is not null)
        {
            node["responseFormat"] = request.ResponseFormat.DeepClone();
        }

        return node;
    }

    private static string Clean(JsonNode? node, ApiKey key) => Walk(node, key)?.ToJsonString(AgentWars.Core.Views.ViewJson.Options) ?? "null";

    private static JsonNode? Walk(JsonNode? node, ApiKey key)
    {
        switch (node)
        {
            case JsonObject obj:
                foreach (string name in obj.Select(pair => pair.Key).ToArray())
                {
                    JsonNode? child = obj[name];
                    if (child is JsonValue)
                    {
                        obj[name] = Leaf(child, key);
                    }
                    else
                    {
                        Walk(child, key);
                    }
                }

                return obj;
            case JsonArray array:
                for (int index = 0; index < array.Count; index++)
                {
                    JsonNode? child = array[index];
                    if (child is JsonValue)
                    {
                        array[index] = Leaf(child, key);
                    }
                    else
                    {
                        Walk(child, key);
                    }
                }

                return array;
            default:
                return Leaf(node, key);
        }
    }

    private static JsonNode? Leaf(JsonNode? node, ApiKey key) =>
        node is JsonValue value && value.TryGetValue(out string? text) ? JsonValue.Create(Redacted(text, key)) : node?.DeepClone();

    private static string Redacted(string text, ApiKey key)
    {
        string trimmed = text.TrimStart();
        if (trimmed.Length > 1 && (trimmed[0] == '{' || trimmed[0] == '['))
        {
            try
            {
                // JSON inside a string, such as a tool call's arguments, is redacted on its decoded strings and written back.
                JsonNode? inner = Walk(JsonNode.Parse(text), key);
                return key.Redact(inner?.ToJsonString() ?? text);
            }
            catch (JsonException)
            {
                // Not JSON after all, so it is plain text.
            }
        }

        return key.Redact(text);
    }

    private static bool Holds(string json, ApiKey key) =>
        json.Contains(key.Value, StringComparison.Ordinal) || json.Contains(JsonEncodedText.Encode(key.Value).ToString(), StringComparison.Ordinal);
}
