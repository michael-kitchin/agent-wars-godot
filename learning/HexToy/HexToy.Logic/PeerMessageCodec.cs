using System.Text.Json;
using System.Text.Json.Serialization;

namespace HexToy.Logic;

/// <summary>Turns peer messages into single lines of JSON and back.</summary>
/// <remarks>
/// <para>Purpose: Defines the wire format once, so the link only moves lines.</para>
/// <para>When to use: Encode before sending, decode after receiving.</para>
/// <para>Expected outcome: Encoded text never contains a line break, and decoding rejects anything that is not a valid message.</para>
/// </remarks>
public static class PeerMessageCodec
{
    /// <summary>Settings shared by every call: camelCase names, enums as names, and no integers for enums.</summary>
    /// <remarks>
    /// <para>Purpose: Makes both directions use the same format.</para>
    /// <para>When to use: In every serializer call of this class.</para>
    /// <para>Expected outcome: Is built once, because the serializer caches its work per options object.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false) },
    };

    /// <summary>Writes a message as one line of JSON.</summary>
    /// <remarks>
    /// <para>Purpose: Produces the text the link sends, with no indentation and so no line break.</para>
    /// <para>When to use: Before <see cref="PeerLink.SendAsync"/>.</para>
    /// <para>Expected outcome: Text such as <c>{"kind":"Ready","sender":"Host"}</c>.</para>
    /// </remarks>
    /// <exception cref="ArgumentNullException">The message is null.</exception>
    public static string Encode(PeerMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);
        return JsonSerializer.Serialize(message, Options);
    }

    /// <summary>Reads a message from one line of JSON.</summary>
    /// <remarks>
    /// <para>Purpose: Accepts only well-formed lines with both fields and known names, because a peer is not trusted.</para>
    /// <para>When to use: On every received line.</para>
    /// <para>Expected outcome: The message.</para>
    /// </remarks>
    /// <exception cref="ArgumentNullException">The line is null.</exception>
    /// <exception cref="FormatException">The line is not valid JSON, is <c>null</c>, lacks a field, or names an unknown or numeric value.</exception>
    public static PeerMessage Decode(string line)
    {
        ArgumentNullException.ThrowIfNull(line);
        try
        {
            return JsonSerializer.Deserialize<PeerMessage>(line, Options)
                ?? throw new FormatException("The line holds no message.");
        }
        catch (JsonException exception)
        {
            throw new FormatException($"The line is not a valid peer message: {exception.Message}", exception);
        }
    }
}
