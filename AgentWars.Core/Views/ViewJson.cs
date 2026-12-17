using System.Text.Json;
using System.Text.Json.Serialization;
using AgentWars.Core.Geometry;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Views;

/// <summary>The JSON settings that write and read a <see cref="MatchView"/>.</summary>
/// <remarks>
/// <para>Purpose: Writes hexes, unit IDs, seat IDs, side codes and owners as their short text, and enums by name, so a view is small and stable. The same settings serve the protocol and the tests that compare two views.</para>
/// <para>When to use: Whenever a view is turned into text or back.</para>
/// <para>Expected outcome: Invariant text with no culture-dependent parts.</para>
/// <para>Exceptions: <see cref="JsonException"/> when text is not a valid ID.</para>
/// </remarks>
public static class ViewJson
{
    /// <summary>The settings.</summary>
    /// <remarks>
    /// <para>Purpose: Built once, because a serializer caches its metadata.</para>
    /// <para>When to use: Pass to <see cref="JsonSerializer"/>.</para>
    /// <para>Expected outcome: Settings with the converters below and string enums.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static JsonSerializerOptions Options { get; } = Build();

    /// <summary>Builds the settings.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the initializer short.</para>
    /// <para>When to use: Once, for <see cref="Options"/>.</para>
    /// <para>Expected outcome: The settings.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static JsonSerializerOptions Build()
    {
        var options = new JsonSerializerOptions { WriteIndented = false };
        options.Converters.Add(new JsonStringEnumConverter());
        AddTextConverters(options);
        return options;
    }

    /// <summary>Adds the converters that write a cell, a unit, a seat, a side code and an owner as text.</summary>
    /// <remarks>
    /// <para>Purpose: Lets another serializer, such as the host protocol, share the same text forms without any attribute on a core type.</para>
    /// <para>When to use: When setting up serializer options that also handle views or edits.</para>
    /// <para>Expected outcome: The options hold five more converters. Enum handling is left to the caller.</para>
    /// </remarks>
    /// <param name="options">The options to add to.</param>
    /// <exception cref="ArgumentNullException">The options are null.</exception>
    public static void AddTextConverters(JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.Converters.Add(new TextConverter<HexCell>(text => HexCell.TryParse(text), value => value.ToString()));
        options.Converters.Add(new TextConverter<UnitId>(text => UnitId.TryParse(text), value => value.ToString()));
        options.Converters.Add(new TextConverter<Battles.SubUnitId>(text => Battles.SubUnitId.TryParse(text), value => value.ToString()));
        options.Converters.Add(new TextConverter<SeatId>(text => SeatId.TryParse(text), value => value.ToString()));
        options.Converters.Add(new TextConverter<SideCode>(ParseSide, value => value.ToString()));
        options.Converters.Add(new TextConverter<Owner>(text => text == "neutral" ? Owner.Neutral : SeatId.TryParse(text) is { } seat ? Owner.Of(seat) : null, value => value.Seat?.ToString() ?? "neutral"));
    }

    /// <summary>Reads a side code such as <c>h1</c> or <c>a3</c>.</summary>
    /// <remarks>
    /// <para>Purpose: The side code type has no parser of its own.</para>
    /// <para>When to use: By the side code converter.</para>
    /// <para>Expected outcome: The code, or null for text that is not one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    private static SideCode? ParseSide(string? text)
    {
        if (text is not { Length: >= 2 } || (text[0] != 'h' && text[0] != 'a') || !int.TryParse(text.AsSpan(1), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int number) || number is < 1 or > SeatList.MaxSeats)
        {
            return null;
        }

        return new SideCode(text[0] == 'h' ? SeatKind.Human : SeatKind.Ai, number);
    }

    /// <summary>Writes a value as one string.</summary>
    /// <remarks>
    /// <para>Purpose: One converter class for every ID type.</para>
    /// <para>When to use: Registered in <see cref="Options"/>.</para>
    /// <para>Expected outcome: A JSON string both ways.</para>
    /// <para>Exceptions: <see cref="JsonException"/> for text that does not parse.</para>
    /// </remarks>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="parse">Reads the text, or returns null.</param>
    /// <param name="write">Writes the text.</param>
    private sealed class TextConverter<T>(Func<string?, T?> parse, Func<T, string> write) : JsonConverter<T>
        where T : struct
    {
        /// <summary>Reads the value.</summary>
        /// <remarks>
        /// <para>Purpose: Parses a JSON string.</para>
        /// <para>When to use: By the serializer.</para>
        /// <para>Expected outcome: The value.</para>
        /// <para>Exceptions: <see cref="JsonException"/>.</para>
        /// </remarks>
        /// <param name="reader">The reader.</param>
        /// <param name="typeToConvert">The type.</param>
        /// <param name="options">The settings.</param>
        public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            (reader.TokenType == JsonTokenType.String ? parse(reader.GetString()) : null) ?? throw new JsonException($"Not a valid {typeof(T).Name}.");

        /// <summary>Writes the value.</summary>
        /// <remarks>
        /// <para>Purpose: Writes the short text.</para>
        /// <para>When to use: By the serializer.</para>
        /// <para>Expected outcome: A JSON string.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="writer">The writer.</param>
        /// <param name="value">The value.</param>
        /// <param name="options">The settings.</param>
        public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) => writer.WriteStringValue(write(value));
    }
}
