using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace AgentWars.Core.Maps;

/// <summary>The JSON shape of a terrain metadata pack.</summary>
/// <remarks>
/// <para>Purpose: Mirrors a <c>terrain_res_*_metadata</c> file, so that the serializer checks which fields exist before the loader checks their values.</para>
/// <para>When to use: Only by the loader and its tests.</para>
/// <para>Expected outcome: A schema, a resolution, a record count and the records.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="SchemaVersion">The schema, which must be <c>2.0.0</c>.</param>
/// <param name="Resolution">The resolution of every record.</param>
/// <param name="RecordCount">The number of records that the file says it holds.</param>
/// <param name="Records">The records.</param>
internal sealed record MetadataPackJson(string SchemaVersion, int Resolution, int RecordCount, ImmutableArray<MetadataRecordJson> Records);

/// <summary>One cell of a terrain metadata pack.</summary>
/// <remarks>
/// <para>Purpose: Mirrors a strategic or tactical record. Land cover and relief means may be null, and the urban rows exist only in tactical records. The <c>_total</c> fields are left out on purpose, because the rules use the scalerank rows.</para>
/// <para>When to use: Only by the loader and the classifier.</para>
/// <para>Expected outcome: The water, land cover, relief and feature rows of a cell.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed record MetadataRecordJson
{
    /// <summary>The cell as text.</summary>
    /// <remarks>
    /// <para>Purpose: Says which cell the record describes.</para>
    /// <para>When to use: By <see cref="GameMapLoader"/>.</para>
    /// <para>Expected outcome: A cell at the resolution of the pack.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    [JsonPropertyName("h3_index")]
    public required string H3Index { get; init; }

    /// <summary>Whether the cell is entirely water.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the cell water.</para>
    /// <para>When to use: By <see cref="TerrainClassifier"/>.</para>
    /// <para>Expected outcome: True for open water.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool AllWater { get; init; }

    /// <summary>Whether the cell touches water.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the cell wetlands or coastal.</para>
    /// <para>When to use: By <see cref="TerrainClassifier"/>.</para>
    /// <para>Expected outcome: True when any part of the cell is water.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool IntersectsWater { get; init; }

    /// <summary>How many edges of the cell touch water.</summary>
    /// <remarks>
    /// <para>Purpose: Separates wetlands from coastal.</para>
    /// <para>When to use: By <see cref="TerrainClassifier"/>.</para>
    /// <para>Expected outcome: 0 to 6.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int WaterEdges { get; init; }

    /// <summary>The mean arctic cover.</summary>
    /// <remarks>
    /// <para>Purpose: Decides arctic terrain.</para>
    /// <para>When to use: By <see cref="TerrainClassifier"/>.</para>
    /// <para>Expected outcome: A percentage, or null without land cover data.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double? ArcticMean { get; init; }

    /// <summary>The mean forest cover.</summary>
    /// <remarks>
    /// <para>Purpose: Decides forest terrain.</para>
    /// <para>When to use: By <see cref="TerrainClassifier"/>.</para>
    /// <para>Expected outcome: A percentage, or null without land cover data.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double? ForestMean { get; init; }

    /// <summary>The mean barren cover.</summary>
    /// <remarks>
    /// <para>Purpose: Decides desert terrain.</para>
    /// <para>When to use: By <see cref="TerrainClassifier"/>.</para>
    /// <para>Expected outcome: A percentage, or null without land cover data.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double? DesertMean { get; init; }

    /// <summary>The mean terrain ruggedness.</summary>
    /// <remarks>
    /// <para>Purpose: Decides mountain terrain on its own.</para>
    /// <para>When to use: By <see cref="TerrainClassifier"/>.</para>
    /// <para>Expected outcome: An index, or null without relief data.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double? TriMean { get; init; }

    /// <summary>The mean slope.</summary>
    /// <remarks>
    /// <para>Purpose: Decides mountain terrain together with the highest elevation.</para>
    /// <para>When to use: By <see cref="TerrainClassifier"/>.</para>
    /// <para>Expected outcome: Degrees, or null without relief data.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double? SlopeMean { get; init; }

    /// <summary>The highest elevation.</summary>
    /// <remarks>
    /// <para>Purpose: Decides mountain terrain together with the mean slope.</para>
    /// <para>When to use: By <see cref="TerrainClassifier"/>.</para>
    /// <para>Expected outcome: Meters, or null without relief data.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public double? ElevationMax { get; init; }

    /// <summary>The airports by scalerank.</summary>
    /// <remarks>
    /// <para>Purpose: Decides whether the cell has a major airport.</para>
    /// <para>When to use: By <see cref="TerrainClassifier"/>.</para>
    /// <para>Expected outcome: The rows, or null when there are none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<ScalerankCountJson>? AirportCountByScalerank { get; init; }

    /// <summary>The seaports by scalerank.</summary>
    /// <remarks>
    /// <para>Purpose: Decides whether the cell has a major seaport.</para>
    /// <para>When to use: By <see cref="TerrainClassifier"/>.</para>
    /// <para>Expected outcome: The rows, or null when there are none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<ScalerankCountJson>? SeaportCountByScalerank { get; init; }

    /// <summary>The urban overlay by scalerank.</summary>
    /// <remarks>
    /// <para>Purpose: Decides whether the cell is urban. The flags without a scalerank are not read, because they ignore the limit of the map.</para>
    /// <para>When to use: By <see cref="TerrainClassifier"/>.</para>
    /// <para>Expected outcome: The rows, or null in a strategic record.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<UrbanRowJson>? UrbanByScalerank { get; init; }
}

/// <summary>A count of point features at one scalerank.</summary>
/// <remarks>
/// <para>Purpose: Mirrors a row of an airport or seaport list.</para>
/// <para>When to use: Only by the classifier.</para>
/// <para>Expected outcome: A scalerank and a count.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Scalerank">The scalerank, from 0 up.</param>
/// <param name="Count">The number of features.</param>
internal sealed record ScalerankCountJson(int Scalerank, int Count);

/// <summary>The urban overlay at one scalerank.</summary>
/// <remarks>
/// <para>Purpose: Mirrors a row of <c>urban_by_scalerank</c>.</para>
/// <para>When to use: Only by the classifier.</para>
/// <para>Expected outcome: A scalerank and two flags.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Scalerank">The scalerank, from 0 up.</param>
/// <param name="AllUrban">Whether the cell is entirely urban at this scalerank.</param>
/// <param name="IntersectsUrban">Whether the cell touches an urban area at this scalerank.</param>
internal sealed record UrbanRowJson(int Scalerank, bool AllUrban, bool IntersectsUrban);

/// <summary>The JSON shape of a land mass pack.</summary>
/// <remarks>
/// <para>Purpose: Mirrors a <c>terrain_res_*_landmass</c> file.</para>
/// <para>When to use: Only by the loader.</para>
/// <para>Expected outcome: A schema, a resolution, a record count and the records.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="SchemaVersion">The schema, which must be <c>2.0.0</c>.</param>
/// <param name="Resolution">The strategic resolution.</param>
/// <param name="RecordCount">The number of records that the file says it holds.</param>
/// <param name="Records">The records.</param>
internal sealed record LandMassPackJson(string SchemaVersion, int Resolution, int RecordCount, ImmutableArray<LandMassRecordJson> Records);

/// <summary>One hex of a land mass pack.</summary>
/// <remarks>
/// <para>Purpose: Mirrors a record with the water share and the continent and island IDs.</para>
/// <para>When to use: Only by the loader.</para>
/// <para>Expected outcome: A cell and its land mass numbers.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="H3Index">The cell as text.</param>
/// <param name="WaterPct">The water share, from 0 to 100.</param>
/// <param name="ContinentIds">The continents the hex belongs to.</param>
/// <param name="IslandIds">The islands the hex belongs to.</param>
internal sealed record LandMassRecordJson(
    [property: JsonPropertyName("h3_index")] string H3Index, double WaterPct, ImmutableArray<int> ContinentIds, ImmutableArray<int> IslandIds);

/// <summary>The JSON shape of a naming pack.</summary>
/// <remarks>
/// <para>Purpose: Mirrors a <c>terrain_res_*_naming</c> file, whose schema is <c>1.2.0</c>.</para>
/// <para>When to use: Only by the loader.</para>
/// <para>Expected outcome: A schema, a resolution, a record count and the records.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="SchemaVersion">The schema, which must be <c>1.2.0</c>.</param>
/// <param name="Resolution">The resolution of every record.</param>
/// <param name="RecordCount">The number of records that the file says it holds.</param>
/// <param name="Records">The records.</param>
internal sealed record NamingPackJson(string SchemaVersion, int Resolution, int RecordCount, ImmutableArray<NamingRecordJson> Records);

/// <summary>One cell of a naming pack.</summary>
/// <remarks>
/// <para>Purpose: Mirrors a record with its cities, states and countries. Strategic records have no cities.</para>
/// <para>When to use: Only by the loader and the birth country rules.</para>
/// <para>Expected outcome: A cell and its place names.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="H3Index">The cell as text.</param>
/// <param name="Countries">The countries that the cell touches.</param>
/// <param name="States">The states that the cell touches.</param>
/// <param name="Cities">The cities in the cell, which strategic records leave out.</param>
internal sealed record NamingRecordJson(
    [property: JsonPropertyName("h3_index")] string H3Index,
    ImmutableArray<NamingCountryJson> Countries,
    ImmutableArray<NamingStateJson> States,
    ImmutableArray<NamingCityJson>? Cities = null,
    ImmutableArray<NamingWaterJson>? Water = null);

/// <summary>A country row of a naming record.</summary>
/// <remarks>
/// <para>Purpose: Mirrors a row of <c>countries</c>. Every field but the name may be missing.</para>
/// <para>When to use: Only by the loader and the birth country rules.</para>
/// <para>Expected outcome: A name and optional fields.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Name">The country name.</param>
/// <param name="Region">The home region name on the global map.</param>
/// <param name="Population">The population, which may have decimals.</param>
/// <param name="Scalerank">The scalerank, which may have decimals.</param>
/// <param name="CountryCode">The country code.</param>
internal sealed record NamingCountryJson(string Name, string? Region = null, double? Population = null, double? Scalerank = null, string? CountryCode = null, string? Continent = null);

/// <summary>A state row of a naming record.</summary>
/// <remarks>
/// <para>Purpose: Mirrors a row of <c>states</c>. Every field but the name may be missing.</para>
/// <para>When to use: Only by the birth country rules.</para>
/// <para>Expected outcome: A name and optional fields.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Name">The state name.</param>
/// <param name="Country">The country name.</param>
/// <param name="Scalerank">The scalerank, which may have decimals.</param>
/// <param name="CountryCode">The country code.</param>
internal sealed record NamingStateJson(string Name, string? Country = null, double? Scalerank = null, string? CountryCode = null);

/// <summary>A city row of a naming record.</summary>
/// <remarks>
/// <para>Purpose: Mirrors a row of <c>cities</c>. Every field but the name may be missing.</para>
/// <para>When to use: By the birth country rules and the tactical place names.</para>
/// <para>Expected outcome: A name and optional fields.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Name">The city name.</param>
/// <param name="Country">The country name.</param>
/// <param name="Population">The population, which may have decimals.</param>
/// <param name="Scalerank">The scalerank, which may have decimals.</param>
/// <param name="CountryCode">The country code.</param>
/// <param name="State">The state or province name, which the tactical caption puts in brackets.</param>
internal sealed record NamingCityJson(string Name, string? Country = null, double? Population = null, double? Scalerank = null, string? CountryCode = null, string? State = null);

/// <summary>A water body row of a naming record.</summary>
/// <remarks>
/// <para>Purpose: Mirrors a row of <c>water</c>, which names the oceans, seas and lakes that meet a hex.</para>
/// <para>When to use: By the place captions of hexes that have no state or country.</para>
/// <para>Expected outcome: A name, with a type and a scale rank when the pack has them.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed record NamingWaterJson(string Name, string? Type = null, double? Scalerank = null);
