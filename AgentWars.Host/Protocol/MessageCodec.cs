using System.Text.Json;
using System.Text.Json.Serialization;
using AgentWars.Core.Logging;

namespace AgentWars.Host.Protocol;

/// <summary>Encodes and decodes protocol messages as UTF-8 JSON.</summary>
/// <remarks>
/// <para>Purpose: The one place that turns messages into bytes. Missing or null fields are rejected, and so are unknown kinds, numbers for enums and bad seat names.</para>
/// <para>When to use: Both transports that cross a process boundary, and tests. Always use the base message type as the type argument.</para>
/// <para>Expected outcome: Camel-case JSON with a <c>kind</c> field first.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MessageCodec
{
    /// <summary>The serializer options shared by every call.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the wire format in one place: camel-case names, text for enums and seat IDs, and no missing or null fields.</para>
    /// <para>When to use: In both <see cref="Encode"/> and <see cref="Decode"/>, so the two always agree.</para>
    /// <para>Expected outcome: Strict options. They still accept a null entry inside a list, which the order check rejects.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        Converters = { new SeatIdJsonConverter(), new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) },
    };

    /// <summary>Encodes a message as UTF-8 JSON with no trailing newline.</summary>
    /// <remarks>
    /// <para>Purpose: Produces the bytes a transport sends.</para>
    /// <para>When to use: Pass the base type (<see cref="ClientMessage"/> or <see cref="HostMessage"/>) as <typeparamref name="TMessage"/>, or the <c>kind</c> field is left out.</para>
    /// <para>Expected outcome: The JSON bytes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <typeparam name="TMessage">The base message type.</typeparam>
    /// <param name="message">The message to encode.</param>
    public static byte[] Encode<TMessage>(TMessage message)
        where TMessage : class
    {
        GameLog.Debug("Encoding a {0}", typeof(TMessage).Name);
        return JsonSerializer.SerializeToUtf8Bytes(message, Options);
    }

    /// <summary>Decodes UTF-8 JSON into a message.</summary>
    /// <remarks>
    /// <para>Purpose: Turns every kind of bad input into one exception type, and keeps the message text out of the log, because it is untrusted.</para>
    /// <para>When to use: For each line received from the other side.</para>
    /// <para>Expected outcome: The message.</para>
    /// </remarks>
    /// <typeparam name="TMessage">The base message type.</typeparam>
    /// <param name="utf8Json">The JSON bytes.</param>
    /// <exception cref="FormatException">The bytes are not a valid message of the expected type.</exception>
    public static TMessage Decode<TMessage>(ReadOnlySpan<byte> utf8Json)
        where TMessage : class
    {
        GameLog.Debug("Decoding {0} bytes as a {1}", utf8Json.Length, typeof(TMessage).Name);
        try
        {
            return JsonSerializer.Deserialize<TMessage>(utf8Json, Options) ?? throw new FormatException("The line holds no message.");
        }
        catch (Exception exception) when (exception is JsonException or NotSupportedException)
        {
            GameLog.Error(exception, "A received line is not a valid message");
            throw new FormatException("The line is not a valid message.", exception);
        }
    }
}
