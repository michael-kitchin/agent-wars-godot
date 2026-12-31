using System.Collections.Frozen;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Combat;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Orders;
using AgentWars.Core.Outcomes;
using AgentWars.Core.Production;
using AgentWars.Core.Seats;
using AgentWars.Core.Service;
using AgentWars.Core.State;
using AgentWars.Core.Terrain;
using AgentWars.Core.Units;

namespace AgentWars.Core.Storage;

/// <summary>Writes each stored enum in JSON as its <see cref="StoredText"/>.</summary>
/// <remarks>
/// <para>Purpose: Without it, enums are written as numbers, and their order in the code would become part of the file.</para>
/// <para>When to use: Registered in <see cref="StoredJson.Options"/>.</para>
/// <para>Expected outcome: Values and dictionary keys of the registered enums are the stored texts. An enum with no stored text is refused.</para>
/// <para>Exceptions: <see cref="MatchStorageException"/> for an enum that has no stored text.</para>
/// </remarks>
internal sealed class StoredEnumConverter : JsonConverterFactory
{
    /// <summary>The two text functions of each enum that stored JSON may hold.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the frozen texts in <see cref="StoredText"/> as the one source.</para>
    /// <para>When to use: By <see cref="CreateConverter"/>. Add a line for a new enum.</para>
    /// <para>Expected outcome: An enum that is missing here cannot be written.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly FrozenDictionary<Type, object> Names = new Dictionary<Type, object>
    {
        [typeof(UnitType)] = new EnumNames<UnitType>(StoredText.Of, StoredText.ParseUnitType),
        [typeof(QueueItem)] = new EnumNames<QueueItem>(StoredText.Of, StoredText.ParseQueueItem),
        [typeof(StandingOrderType)] = new EnumNames<StandingOrderType>(StoredText.Of, StoredText.ParseOrderType),
        [typeof(StandingOrderStatus)] = new EnumNames<StandingOrderStatus>(StoredText.Of, StoredText.ParseOrderStatus),
        [typeof(SeatOutReason)] = new EnumNames<SeatOutReason>(StoredText.Of, StoredText.ParseOutReason),
        [typeof(GameEndReason)] = new EnumNames<GameEndReason>(StoredText.Of, StoredText.ParseEndReason),
        [typeof(VictoryRule)] = new EnumNames<VictoryRule>(StoredText.Of, StoredText.ParseVictoryRule),
        [typeof(GameSize)] = new EnumNames<GameSize>(StoredText.Of, StoredText.ParseSize),
        [typeof(SeatKind)] = new EnumNames<SeatKind>(StoredText.Of, StoredText.ParseSeatKind),
        [typeof(DoctrineChoice)] = new EnumNames<DoctrineChoice>(StoredText.Of, StoredText.ParseDoctrineChoice),
        [typeof(Doctrine)] = new EnumNames<Doctrine>(StoredText.Of, StoredText.ParseDoctrine),
        [typeof(HireOrigin)] = new EnumNames<HireOrigin>(StoredText.Of, StoredText.ParseHireOrigin),
        [typeof(HireKind)] = new EnumNames<HireKind>(StoredText.Of, StoredText.ParseHireKind),
        [typeof(QueuePauseReason)] = new EnumNames<QueuePauseReason>(StoredText.Of, StoredText.ParsePauseReason),
        [typeof(TerrainKind)] = new EnumNames<TerrainKind>(StoredText.Of, StoredText.ParseTerrain),
        [typeof(MatchPhase)] = new EnumNames<MatchPhase>(StoredText.Of, StoredText.ParsePhase),
        [typeof(BonusLevel)] = new EnumNames<BonusLevel>(StoredCombatText.Of, StoredCombatText.ParseBonusLevel),
        [typeof(LossCause)] = new EnumNames<LossCause>(StoredCombatText.Of, StoredCombatText.ParseLossCause),
        [typeof(WeatherState)] = new EnumNames<WeatherState>(state => state.ToString().ToLowerInvariant(), text => StoredText.Find<WeatherState>(text, state => state.ToString().ToLowerInvariant())),
        [typeof(StrikeTarget)] = new EnumNames<StrikeTarget>(StoredCombatText.Of, StoredCombatText.ParseStrikeTarget),
        [typeof(Stance)] = new EnumNames<Stance>(StanceNames.Of, text => StanceNames.TryParse(text) ?? throw Unknown(text)),
        [typeof(AgreementKind)] = new EnumNames<AgreementKind>(AgreementNames.Of, text => AgreementNames.TryParseKind(text) ?? throw Unknown(text)),
        [typeof(AgreementStatus)] = new EnumNames<AgreementStatus>(AgreementNames.Of, text => AgreementNames.TryParseStatus(text) ?? throw Unknown(text)),
        [typeof(AgreementIntent)] = new EnumNames<AgreementIntent>(AgreementNames.Of, text => AgreementNames.TryParseIntent(text) ?? throw Unknown(text)),
        [typeof(AgreementDecision)] = new EnumNames<AgreementDecision>(AgreementNames.Of, text => AgreementNames.TryParseDecision(text) ?? throw Unknown(text)),
        [typeof(Posture)] = new EnumNames<Posture>(Postures.Name, text => Postures.TryParse(text) ?? throw Unknown(text)),
    }.ToFrozenDictionary();

    /// <summary>Says whether this factory handles a type.</summary>
    /// <remarks>
    /// <para>Purpose: Takes every enum, so an enum with no text fails loudly instead of becoming a number.</para>
    /// <para>When to use: By the serializer.</para>
    /// <para>Expected outcome: True for an enum.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="typeToConvert">The type being converted.</param>
    public override bool CanConvert(Type typeToConvert)
    {
        ArgumentNullException.ThrowIfNull(typeToConvert);
        return typeToConvert.IsEnum;
    }

    /// <summary>Makes the converter of one enum.</summary>
    /// <remarks>
    /// <para>Purpose: Binds the converter to the enum's names.</para>
    /// <para>When to use: By the serializer.</para>
    /// <para>Expected outcome: A converter.</para>
    /// </remarks>
    /// <exception cref="MatchStorageException">The enum has no stored text.</exception>
    /// <param name="typeToConvert">The enum.</param>
    /// <param name="options">The serializer options.</param>
    public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(typeToConvert);
        if (!Names.TryGetValue(typeToConvert, out object? names))
        {
            throw new MatchStorageException($"The enum {typeToConvert.Name} has no stored text.");
        }

        return (JsonConverter)Activator.CreateInstance(typeof(Converter<>).MakeGenericType(typeToConvert), names)!;
    }

    /// <summary>Makes the exception for a stored text that names no value.</summary>
    /// <remarks>
    /// <para>Purpose: One reading of a bad text for the parsers that return null.</para>
    /// <para>When to use: In the registry above, after a parser returned null.</para>
    /// <para>Expected outcome: A storage exception that names the text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text.</param>
    private static MatchStorageException Unknown(string text) => new($"The match file holds an unknown value '{text}'.");

    /// <summary>The text and the parse of one enum.</summary>
    /// <remarks>
    /// <para>Purpose: Carries the two functions of <see cref="StoredText"/>.</para>
    /// <para>When to use: In the registry above.</para>
    /// <para>Expected outcome: A pair that reverses itself.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <typeparam name="T">The enum.</typeparam>
    /// <param name="Of">Gives the text.</param>
    /// <param name="Parse">Reads the text.</param>
    private sealed record EnumNames<T>(Func<T, string> Of, Func<string, T> Parse);

    /// <summary>Converts one enum.</summary>
    /// <remarks>
    /// <para>Purpose: Writes and reads the stored text, as a value and as a property name.</para>
    /// <para>When to use: Made by the factory.</para>
    /// <para>Expected outcome: The stored text in the JSON.</para>
    /// <para>Exceptions: <see cref="JsonException"/> for a value that is not text.</para>
    /// </remarks>
    /// <typeparam name="T">The enum.</typeparam>
    /// <param name="names">The text and parse.</param>
    private sealed class Converter<T>(EnumNames<T> names) : JsonConverter<T>
        where T : struct, Enum
    {
        /// <summary>Reads a value.</summary>
        /// <remarks>
        /// <para>Purpose: Parses the stored text.</para>
        /// <para>When to use: By the serializer.</para>
        /// <para>Expected outcome: The enum value.</para>
        /// </remarks>
        /// <exception cref="JsonException">The value is not text.</exception>
        /// <param name="reader">The reader.</param>
        /// <param name="typeToConvert">The type.</param>
        /// <param name="options">The options.</param>
        public override T Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            names.Parse(reader.TokenType == JsonTokenType.String ? reader.GetString()! : throw new JsonException("Expected stored text."));

        /// <summary>Writes a value.</summary>
        /// <remarks>
        /// <para>Purpose: Writes the stored text.</para>
        /// <para>When to use: By the serializer.</para>
        /// <para>Expected outcome: A JSON string.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="writer">The writer.</param>
        /// <param name="value">The value.</param>
        /// <param name="options">The options.</param>
        public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
        {
            ArgumentNullException.ThrowIfNull(writer);
            writer.WriteStringValue(names.Of(value));
        }

        /// <summary>Reads a dictionary key.</summary>
        /// <remarks>
        /// <para>Purpose: Parses the stored text of a key.</para>
        /// <para>When to use: By the serializer.</para>
        /// <para>Expected outcome: The enum value.</para>
        /// </remarks>
        /// <exception cref="MatchStorageException">The text is unknown.</exception>
        /// <param name="reader">The reader.</param>
        /// <param name="typeToConvert">The type.</param>
        /// <param name="options">The options.</param>
        public override T ReadAsPropertyName(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            names.Parse(reader.GetString() ?? string.Empty);

        /// <summary>Writes a dictionary key.</summary>
        /// <remarks>
        /// <para>Purpose: Writes the stored text as a key.</para>
        /// <para>When to use: By the serializer.</para>
        /// <para>Expected outcome: A property name.</para>
        /// <para>Exceptions: None.</para>
        /// </remarks>
        /// <param name="writer">The writer.</param>
        /// <param name="value">The value.</param>
        /// <param name="options">The options.</param>
        public override void WriteAsPropertyName(Utf8JsonWriter writer, T value, JsonSerializerOptions options)
        {
            ArgumentNullException.ThrowIfNull(writer);
            writer.WritePropertyName(names.Of(value));
        }
    }
}
