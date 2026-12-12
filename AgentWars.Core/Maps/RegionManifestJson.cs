using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace AgentWars.Core.Maps;

/// <summary>The JSON shape of a regional manifest.</summary>
/// <remarks>
/// <para>Purpose: Mirrors the manifest file, so that the serializer can check which fields are present before <see cref="RegionManifestReader"/> checks their values.</para>
/// <para>When to use: Only by the reader and its tests.</para>
/// <para>Expected outcome: One record for each part of the file. A property that is not <c>required</c>, or a parameter with a default, is an optional field.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed record RegionManifestJson
{
    /// <summary>The manifest schema.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the reader refuse a pack that is too old.</para>
    /// <para>When to use: By <see cref="RegionManifestReader"/>.</para>
    /// <para>Expected outcome: A version such as <c>1.2.0</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string SchemaVersion { get; init; }

    /// <summary>The region ID.</summary>
    /// <remarks>
    /// <para>Purpose: Says which map the file is for.</para>
    /// <para>When to use: By <see cref="RegionManifestReader"/>.</para>
    /// <para>Expected outcome: The name of the folder that holds the file.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string RegionId { get; init; }

    /// <summary>The name to show.</summary>
    /// <remarks>
    /// <para>Purpose: Becomes the name of the map.</para>
    /// <para>When to use: By <see cref="RegionManifestReader"/>.</para>
    /// <para>Expected outcome: A name such as <c>Western Europe</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string DisplayName { get; init; }

    /// <summary>The strategic resolution.</summary>
    /// <remarks>
    /// <para>Purpose: The loader compares it with the catalog.</para>
    /// <para>When to use: By <see cref="RegionManifestReader"/>.</para>
    /// <para>Expected outcome: 2 or 3.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int ResS { get; init; }

    /// <summary>The tactical resolution.</summary>
    /// <remarks>
    /// <para>Purpose: The loader compares it with the catalog.</para>
    /// <para>When to use: By <see cref="RegionManifestReader"/>.</para>
    /// <para>Expected outcome: Three more than the strategic resolution.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int ResT { get; init; }

    /// <summary>The scalerank limits.</summary>
    /// <remarks>
    /// <para>Purpose: Decides which cities, airports and seaports count.</para>
    /// <para>When to use: By <see cref="RegionManifestReader"/>.</para>
    /// <para>Expected outcome: The four limits.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ScalerankPolicyJson ScalerankPolicy { get; init; }

    /// <summary>The strategic hexes.</summary>
    /// <remarks>
    /// <para>Purpose: Lists the whole map with the role of each hex.</para>
    /// <para>When to use: By <see cref="RegionManifestReader"/>.</para>
    /// <para>Expected outcome: One row for each hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<HexJson> Hexes { get; init; }

    /// <summary>The home regions.</summary>
    /// <remarks>
    /// <para>Purpose: Names the homes that a seat can take.</para>
    /// <para>When to use: By <see cref="RegionManifestReader"/>.</para>
    /// <para>Expected outcome: Two or more rows, once the reader has checked them.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<SideGroupJson> SideGroups { get; init; }

    /// <summary>The economy block.</summary>
    /// <remarks>
    /// <para>Purpose: Holds the costs and build limits of the map.</para>
    /// <para>When to use: By <see cref="RegionManifestReader"/>.</para>
    /// <para>Expected outcome: Eleven numbers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required EconomyJson Economy { get; init; }

    /// <summary>The named passages.</summary>
    /// <remarks>
    /// <para>Purpose: Marks straits and canals that ships must be able to use.</para>
    /// <para>When to use: By <see cref="RegionManifestReader"/>.</para>
    /// <para>Expected outcome: The passages, or null when the manifest leaves them out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<PassageJson>? NavalPassages { get; init; }

    /// <summary>The places that units are born in.</summary>
    /// <remarks>
    /// <para>Purpose: Gives names and codes to the IDs of the origin units pack.</para>
    /// <para>When to use: By <see cref="RegionManifestReader"/>.</para>
    /// <para>Expected outcome: The places, or null when the manifest leaves them out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<OriginUnitJson>? OriginUnits { get; init; }
}

/// <summary>The scalerank limits of a manifest.</summary>
/// <remarks>
/// <para>Purpose: Mirrors the <c>scalerank_policy</c> block.</para>
/// <para>When to use: Only by the reader.</para>
/// <para>Expected outcome: Four integers.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="UrbanOverlayMax">The highest scalerank of an urban overlay.</param>
/// <param name="MajorAirportMax">The highest scalerank of a major airport.</param>
/// <param name="MajorSeaportMax">The highest scalerank of a major seaport.</param>
/// <param name="CityLabelMax">The highest scalerank of a labeled city.</param>
internal sealed record ScalerankPolicyJson(int UrbanOverlayMax, int MajorAirportMax, int MajorSeaportMax, int CityLabelMax);

/// <summary>One hex of a manifest.</summary>
/// <remarks>
/// <para>Purpose: Mirrors a row of <c>hexes</c>.</para>
/// <para>When to use: Only by the reader.</para>
/// <para>Expected outcome: A cell, a role, and a side group for member land.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="H3Index">The strategic cell as text.</param>
/// <param name="Role">The role as text.</param>
/// <param name="SideGroupId">The home region, or null.</param>
internal sealed record HexJson([property: JsonPropertyName("h3_index")] string H3Index, string Role, string? SideGroupId = null);

/// <summary>One home region of a manifest.</summary>
/// <remarks>
/// <para>Purpose: Mirrors a row of <c>side_groups</c>.</para>
/// <para>When to use: Only by the reader.</para>
/// <para>Expected outcome: An ID and a name.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The home region ID.</param>
/// <param name="DisplayName">The name to show.</param>
internal sealed record SideGroupJson(string Id, string DisplayName);

/// <summary>One naval passage of a manifest.</summary>
/// <remarks>
/// <para>Purpose: Mirrors a row of <c>naval_passages</c>.</para>
/// <para>When to use: Only by the reader.</para>
/// <para>Expected outcome: An ID, a name and cells as text.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The passage ID.</param>
/// <param name="DisplayName">The name to show.</param>
/// <param name="Hexes">The cells as text.</param>
internal sealed record PassageJson(string Id, string DisplayName, ImmutableArray<string> Hexes);

/// <summary>One origin area of a manifest.</summary>
/// <remarks>
/// <para>Purpose: Mirrors a row of <c>origin_units</c>.</para>
/// <para>When to use: Only by the reader.</para>
/// <para>Expected outcome: An ID, a name and optional codes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The area ID.</param>
/// <param name="Name">The area name.</param>
/// <param name="CountryCode">The country code, or null.</param>
/// <param name="Iso31662">The subdivision code, or null.</param>
internal sealed record OriginUnitJson(string Id, string Name, string? CountryCode = null, [property: JsonPropertyName("iso_3166_2")] string? Iso31662 = null);

/// <summary>The economy block of a manifest.</summary>
/// <remarks>
/// <para>Purpose: Mirrors the <c>economy</c> block, which holds more fields than the game rules read.</para>
/// <para>When to use: Only by the reader.</para>
/// <para>Expected outcome: Eleven integers.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed record EconomyJson
{
    /// <summary>The cost of infantry.</summary>
    /// <remarks>
    /// <para>Purpose: Mirrors the economy field behind <see cref="MapRules.InfantryCost"/>.</para>
    /// <para>When to use: By <see cref="RegionManifestReader"/>.</para>
    /// <para>Expected outcome: A positive whole number, once the reader has checked it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double InfantryCost { get; init; }

    /// <summary>The cost of armor.</summary>
    /// <remarks>
    /// <para>Purpose: Mirrors the economy field behind <see cref="MapRules.ArmorCost"/>.</para>
    /// <para>When to use: By <see cref="RegionManifestReader"/>.</para>
    /// <para>Expected outcome: Twice the infantry cost, once the reader has checked it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double ArmorCost { get; init; }

    /// <summary>The cost of a naval unit.</summary>
    /// <remarks>
    /// <para>Purpose: Mirrors the economy field behind <see cref="MapRules.NavalCost"/>.</para>
    /// <para>When to use: By <see cref="RegionManifestReader"/>.</para>
    /// <para>Expected outcome: Five times the infantry cost, once the reader has checked it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double NavalCost { get; init; }

    /// <summary>The cost of an air unit.</summary>
    /// <remarks>
    /// <para>Purpose: Mirrors the economy field behind <see cref="MapRules.AirCost"/>.</para>
    /// <para>When to use: By <see cref="RegionManifestReader"/>.</para>
    /// <para>Expected outcome: Three times the infantry cost, once the reader has checked it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double AirCost { get; init; }

    /// <summary>The cost of a missile.</summary>
    /// <remarks>
    /// <para>Purpose: Mirrors the economy field behind <see cref="MapRules.MissileCost"/>.</para>
    /// <para>When to use: By <see cref="RegionManifestReader"/>.</para>
    /// <para>Expected outcome: Ten times the infantry cost, once the reader has checked it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double MissileCost { get; init; }

    /// <summary>The range of a missile in hexes.</summary>
    /// <remarks>
    /// <para>Purpose: Mirrors the economy field behind <see cref="MapRules.MissileRangeHexes"/>.</para>
    /// <para>When to use: By <see cref="RegionManifestReader"/>.</para>
    /// <para>Expected outcome: A positive whole number, once the reader has checked it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double MissileRangeHexes { get; init; }

    /// <summary>The urban cells that a hex needs to build armor.</summary>
    /// <remarks>
    /// <para>Purpose: Mirrors the economy field behind <see cref="MapRules.ArmorMinUrbanCells"/>.</para>
    /// <para>When to use: By <see cref="RegionManifestReader"/>.</para>
    /// <para>Expected outcome: A positive whole number, once the reader has checked it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double ArmorMinUrbanCells { get; init; }

    /// <summary>The urban cells that a hex needs to build air units.</summary>
    /// <remarks>
    /// <para>Purpose: Mirrors the economy field behind <see cref="MapRules.AirMinUrbanCells"/>.</para>
    /// <para>When to use: By <see cref="RegionManifestReader"/>.</para>
    /// <para>Expected outcome: A positive whole number, once the reader has checked it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double AirMinUrbanCells { get; init; }

    /// <summary>The urban cells that a hex needs to build naval units.</summary>
    /// <remarks>
    /// <para>Purpose: Mirrors the economy field behind <see cref="MapRules.NavalMinUrbanCells"/>.</para>
    /// <para>When to use: By <see cref="RegionManifestReader"/>.</para>
    /// <para>Expected outcome: A positive whole number, once the reader has checked it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double NavalMinUrbanCells { get; init; }

    /// <summary>The urban cells that a hex needs for advanced builds.</summary>
    /// <remarks>
    /// <para>Purpose: Mirrors the economy field behind <see cref="MapRules.AdvancedMinUrbanCells"/>.</para>
    /// <para>When to use: By <see cref="RegionManifestReader"/>.</para>
    /// <para>Expected outcome: A positive whole number, once the reader has checked it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double AdvancedMinUrbanCells { get; init; }

    /// <summary>The urban cells that one strategic strike removes.</summary>
    /// <remarks>
    /// <para>Purpose: Mirrors the economy field behind <see cref="MapRules.StrategicStrikeUrbanCells"/>.</para>
    /// <para>When to use: By <see cref="RegionManifestReader"/>.</para>
    /// <para>Expected outcome: A positive whole number, once the reader has checked it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required double StrategicStrikeUrbanCells { get; init; }
}
