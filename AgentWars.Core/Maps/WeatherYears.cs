using System.Collections.Frozen;
using System.Collections.Immutable;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;

namespace AgentWars.Core.Maps;

/// <summary>Turns a weather pack into the months of each hex.</summary>
/// <remarks>
/// <para>Purpose: Validates the pack and keeps it as the typed dictionary that a map holds.</para>
/// <para>When to use: When a map is built.</para>
/// <para>Expected outcome: One year of twelve months for each hex that the pack lists.</para>
/// <para>Exceptions: <see cref="InvalidDataException"/> for another version, a wrong month count or an unknown state.</para>
/// </remarks>
internal static class WeatherYears
{
    /// <summary>The only pack version this code reads.</summary>
    /// <remarks>
    /// <para>Purpose: A pack of another version may mean something else.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: 1.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private const int SupportedVersion = 1;

    /// <summary>Builds the dictionary of years.</summary>
    /// <remarks>
    /// <para>Purpose: Checks every record and converts its words to states.</para>
    /// <para>When to use: Once for each map.</para>
    /// <para>Expected outcome: The hexes in the pack, each with twelve months. A null pack gives an empty dictionary.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> when the pack is not valid.</para>
    /// </remarks>
    /// <param name="pack">The pack, or null for a map without weather.</param>
    /// <param name="label">The map's name for messages.</param>
    /// <param name="strategicResolution">The strategic resolution of the map.</param>
    public static FrozenDictionary<HexCell, ImmutableArray<WeatherMonth>> Build(WeatherPackJson? pack, string label, int strategicResolution)
    {
        if (pack is null)
        {
            return FrozenDictionary<HexCell, ImmutableArray<WeatherMonth>>.Empty;
        }

        if (pack.Version != SupportedVersion)
        {
            throw new InvalidDataException($"{label} weather: the pack has version {pack.Version}, not {SupportedVersion}.");
        }

        var years = new Dictionary<HexCell, ImmutableArray<WeatherMonth>>(pack.Records.Length);
        foreach (WeatherRecordJson record in pack.Records)
        {
            HexCell cell = PackChecks.Cell($"{label} weather", record.H3Index, strategicResolution);
            if (record.Months.Length != 12)
            {
                throw new InvalidDataException($"{label} weather: {record.H3Index} has {record.Months.Length} months, not 12.");
            }

            if (!years.TryAdd(cell, [.. record.Months.Select(month => new WeatherMonth(Parse(label, month.Display), month.CountsAsHeat))]))
            {
                throw new InvalidDataException($"{label} weather: {record.H3Index} appears twice.");
            }
        }

        return years.ToFrozenDictionary();
    }

    /// <summary>Reads one weather word.</summary>
    /// <remarks>
    /// <para>Purpose: Maps the four words of the pack to states.</para>
    /// <para>When to use: By <see cref="Build"/>.</para>
    /// <para>Expected outcome: The state of the word.</para>
    /// <para>Exceptions: <see cref="InvalidDataException"/> for any other word.</para>
    /// </remarks>
    /// <param name="label">The map's name for messages.</param>
    /// <param name="word">The word in the pack.</param>
    private static WeatherState Parse(string label, string word) => word switch
    {
        "mild" => WeatherState.Mild,
        "rain" => WeatherState.Rain,
        "snow" => WeatherState.Snow,
        "heat" => WeatherState.Heat,
        _ => throw new InvalidDataException($"{label} weather: '{word}' is not a weather state."),
    };
}
