using System.Text.Json;
using System.Text.Json.Serialization;
using AgentWars.Core.Seats;

namespace AgentWars.Host.Protocol;

/// <summary>Reads and writes a seat ID as its <c>seat1</c> text.</summary>
/// <remarks>
/// <para>Purpose: Keeps the wire form of an ID the same as its text form, and refuses anything else.</para>
/// <para>When to use: Registered in the codec's options.</para>
/// <para>Expected outcome: A valid ID, or a <see cref="JsonException"/> that the codec turns into a format error.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SeatIdJsonConverter : JsonConverter<SeatId>
{
    /// <summary>Reads a string such as <c>seat2</c>.</summary>
    /// <remarks>
    /// <para>Purpose: Rejects numbers, nulls, other case and unknown seats.</para>
    /// <para>When to use: Only the serializer calls it.</para>
    /// <para>Expected outcome: The seat ID.</para>
    /// </remarks>
    /// <param name="reader">The JSON reader.</param>
    /// <param name="typeToConvert">The target type, ignored.</param>
    /// <param name="options">The options, ignored.</param>
    /// <exception cref="JsonException">The value is not one of the four seat names.</exception>
    public override SeatId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        (reader.TokenType == JsonTokenType.String ? SeatId.TryParse(reader.GetString()) : null) ?? throw new JsonException("Not a seat ID.");

    /// <summary>Writes the ID as a string.</summary>
    /// <param name="writer">The JSON writer.</param>
    /// <param name="value">The ID to write.</param>
    /// <param name="options">The options, ignored.</param>
    public override void Write(Utf8JsonWriter writer, SeatId value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.ToString());
}
