using System.Collections.Immutable;
using System.Text.Json;
using AgentWars.Core.Logging;

namespace AgentWars.Core.Randomness;

/// <summary>The random draws that the reference recorded for one piece of match work.</summary>
/// <remarks>
/// <para>Purpose: Holds the streams and the global order of draws, so a replay can check every draw of a recorded match.</para>
/// <para>When to use: Read one with <see cref="Parse"/>, then give it to <see cref="ReplayRandomSources"/>.</para>
/// <para>Expected outcome: Streams in the order they were opened, and draws in call order across all streams.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Streams">The generators, in the order they were opened.</param>
/// <param name="Draws">Every draw, in the order of the calls.</param>
public sealed record RandomDrawLog(ImmutableArray<RandomSequence> Streams, ImmutableArray<RandomDraw> Draws)
{
    /// <summary>Reads the <c>streams</c> and <c>draws</c> of a <c>random_draws</c> payload.</summary>
    /// <remarks>
    /// <para>Purpose: Turns the reference's JSON into a log, ignoring fields it does not use.</para>
    /// <para>When to use: When loading a recorded event.</para>
    /// <para>Expected outcome: The log. Purposes are camelCase, such as <c>headOnContact</c>, and a draw is a two-item array.</para>
    /// </remarks>
    /// <param name="json">The payload text.</param>
    /// <exception cref="FormatException">The JSON is not a payload, a purpose is unknown, or a draw names a stream that does not exist.</exception>
    public static RandomDrawLog Parse(string json)
    {
        GameLog.Debug("Parsing a random draw log of {0} characters", json?.Length);
        try
        {
            using JsonDocument document = JsonDocument.Parse(json ?? string.Empty);
            JsonElement root = document.RootElement;
            ImmutableArray<RandomSequence> streams = [.. root.GetProperty("streams").EnumerateArray().Select(ReadStream)];
            ImmutableArray<RandomDraw> draws =
            [
                .. root.GetProperty("draws").EnumerateArray().Select(item => new RandomDraw(item[0].GetInt32(), item[1].GetDouble())),
            ];
            foreach (RandomDraw draw in draws)
            {
                if (draw.StreamIndex < 0 || draw.StreamIndex >= streams.Length)
                {
                    throw new FormatException($"A draw names stream {draw.StreamIndex}, but there are {streams.Length} streams.");
                }
            }

            return new RandomDrawLog(streams, draws);
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException or KeyNotFoundException or ArgumentException or IndexOutOfRangeException)
        {
            GameLog.Error(exception, "The random draw log could not be read");
            throw new FormatException("The random draw log is not valid: " + exception.Message, exception);
        }
    }

    /// <summary>Reads one stream of the payload.</summary>
    /// <remarks>
    /// <para>Purpose: Maps the camelCase purpose name and the seed and skip count.</para>
    /// <para>When to use: By <see cref="Parse"/>.</para>
    /// <para>Expected outcome: The stream.</para>
    /// </remarks>
    /// <param name="element">The stream object.</param>
    /// <exception cref="FormatException">The purpose is not one of the eight known ones.</exception>
    private static RandomSequence ReadStream(JsonElement element)
    {
        string name = element.GetProperty("purpose").GetString() ?? string.Empty;
        RandomPurpose? purpose = Enum.GetValues<RandomPurpose>()
            .Select(value => (RandomPurpose?)value)
            .FirstOrDefault(value => string.Equals(CamelCase(value.ToString() ?? string.Empty), name, StringComparison.Ordinal));
        if (purpose is null)
        {
            throw new FormatException($"The purpose '{name}' is not known.");
        }

        JsonElement seed = element.GetProperty("seed");
        int skipped = element.TryGetProperty("skippedDraws", out JsonElement skippedElement) ? skippedElement.GetInt32() : 0;
        return new RandomSequence(purpose.Value, seed.ValueKind == JsonValueKind.Null ? null : seed.GetUInt32(), skipped);
    }

    /// <summary>Lower-cases the first letter of a name.</summary>
    /// <remarks>
    /// <para>Purpose: Turns <c>HeadOnContact</c> into the reference's <c>headOnContact</c>.</para>
    /// <para>When to use: By <see cref="ReadStream"/>.</para>
    /// <para>Expected outcome: The camelCase text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The enum member name.</param>
    private static string CamelCase(string name) => char.ToLowerInvariant(name[0]) + name[1..];
}
