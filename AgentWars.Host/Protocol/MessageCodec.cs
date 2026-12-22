using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using AgentWars.Core.Edits;
using AgentWars.Core.Logging;
using AgentWars.Core.Views;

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
    /// <para>Purpose: Sets the wire format in one place: camel-case names, text for enums and for cells, units, seats and owners, and no missing or null fields.</para>
    /// <para>When to use: In both <see cref="Encode"/> and <see cref="Decode"/>, so the two always agree.</para>
    /// <para>Expected outcome: Strict options. They still accept a null entry inside a list, which the order check rejects.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly JsonSerializerOptions Options = BuildOptions();

    /// <summary>The deepest nesting of objects and arrays that a message may have.</summary>
    /// <remarks>
    /// <para>Purpose: A hostile line of thousands of opening brackets costs the parser time and stack before it is refused, so the codec stops at the depth that the deepest legal message needs, with a little room.</para>
    /// <para>When to use: Set in <see cref="BuildOptions"/>, and read by the tests that prove it is deep enough.</para>
    /// <para>Expected outcome: Deeper input is refused as an invalid message, and so is the encoding of a message that deep.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MaxDepth = 32;

    /// <summary>The edit types and the names they carry in the <c>kind</c> field.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the codec tell the edit types apart without any attribute on a core type. A name not in the list is an invalid message.</para>
    /// <para>When to use: By <see cref="AddEditKinds"/> only.</para>
    /// <para>Expected outcome: One entry for each kind of <see cref="SeatEdit"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly (Type Type, string Kind)[] EditKinds =
    [
        (typeof(AssignOrderEdit), "assignOrder"),
        (typeof(CancelOrderEdit), "cancelOrder"),
        (typeof(SetQueueEdit), "setQueue"),
        (typeof(KeepBuildingEdit), "keepBuilding"),
        (typeof(PlaceHireEdit), "placeHire"),
        (typeof(RemoveHireEdit), "removeHire"),
        (typeof(DismissMercenaryEdit), "dismissMercenary"),
        (typeof(SetCargoSlotEdit), "setCargoSlot"),
    ];

    /// <summary>Builds the serializer options.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the initializer of <see cref="Options"/> short and adds the text converters of the core types and the edit kinds.</para>
    /// <para>When to use: Once, for <see cref="Options"/>.</para>
    /// <para>Expected outcome: Strict camel-case options.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static JsonSerializerOptions BuildOptions()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            RespectNullableAnnotations = true,
            RespectRequiredConstructorParameters = true,
            MaxDepth = MaxDepth,
            TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { AddEditKinds } },
        };
        options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false));
        ViewJson.AddTextConverters(options);
        return options;
    }

    /// <summary>Gives the edit base type its kinds.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the <c>kind</c> field of each edit type, as a modifier of the type resolver.</para>
    /// <para>When to use: By the resolver, for every type it describes.</para>
    /// <para>Expected outcome: Only the type of <see cref="SeatEdit"/> changes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="info">The description of one type.</param>
    private static void AddEditKinds(JsonTypeInfo info)
    {
        if (info.Type != typeof(SeatEdit))
        {
            return;
        }

        info.PolymorphismOptions = new JsonPolymorphismOptions { TypeDiscriminatorPropertyName = "kind" };
        foreach ((Type type, string kind) in EditKinds)
        {
            info.PolymorphismOptions.DerivedTypes.Add(new JsonDerivedType(type, kind));
        }
    }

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
        catch (Exception exception) when (exception is JsonException or NotSupportedException or InvalidOperationException or ArgumentException)
        {
            // Only the kind is logged, because the text of a JSON error can quote the input.
            GameLog.Info("A received line is not a valid message ({0})", exception.GetType().Name);
            throw new FormatException("The line is not a valid message.");
        }
    }
}
