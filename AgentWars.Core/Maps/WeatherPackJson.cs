using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace AgentWars.Core.Maps;

/// <summary>The weather pack of a map.</summary>
/// <remarks>
/// <para>Purpose: Holds the twelve months of each strategic hex as the pipeline wrote them. Its keys are camelCase, unlike the other packs.</para>
/// <para>When to use: Read once when a map loads.</para>
/// <para>Expected outcome: Version 1, with one record per hex.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Version">The pack's format version.</param>
/// <param name="Records">The hexes.</param>
internal sealed record WeatherPackJson(int Version, ImmutableArray<WeatherRecordJson> Records);

/// <summary>The twelve months of one hex.</summary>
/// <remarks>
/// <para>Purpose: One row of the weather pack.</para>
/// <para>When to use: Read by <see cref="WeatherPackJson"/>.</para>
/// <para>Expected outcome: A cell and twelve months.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="H3Index">The strategic cell.</param>
/// <param name="Months">The months from January.</param>
internal sealed record WeatherRecordJson([property: JsonPropertyName("h3Index")] string H3Index, ImmutableArray<WeatherMonthJson> Months);

/// <summary>One month in the weather pack.</summary>
/// <remarks>
/// <para>Purpose: The weather word and the heat flag of one month.</para>
/// <para>When to use: Read by <see cref="WeatherRecordJson"/>.</para>
/// <para>Expected outcome: A word of <c>mild</c>, <c>rain</c>, <c>snow</c> or <c>heat</c>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Display">The weather word.</param>
/// <param name="CountsAsHeat">Whether the month counts toward heat.</param>
internal sealed record WeatherMonthJson(string Display, [property: JsonPropertyName("countsAsHeat")] bool CountsAsHeat);
