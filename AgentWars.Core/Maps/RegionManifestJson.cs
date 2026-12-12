using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace AgentWars.Core.Maps;

/// <summary>The JSON shape of a regional manifest.</summary>
/// <remarks>
/// <para>Purpose: Mirrors the manifest file, so that the serializer can check which fields are present before <see cref="RegionManifestReader"/> checks their values.</para>
/// <para>When to use: Only by the reader and its tests.</para>
/// <para>Expected outcome: One record for each part of the file. A parameter with a default is an optional field.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="SchemaVersion">The manifest schema, such as <c>1.2.0</c>.</param>
/// <param name="RegionId">The region ID.</param>
/// <param name="DisplayName">The name to show.</param>
/// <param name="ResS">The strategic resolution.</param>
/// <param name="ResT">The tactical resolution.</param>
/// <param name="ScalerankPolicy">The scalerank limits.</param>
/// <param name="Hexes">The strategic hexes.</param>
/// <param name="SideGroups">The home regions.</param>
/// <param name="Economy">The economy block.</param>
/// <param name="NavalPassages">The named passages, which older manifests leave out.</param>
/// <param name="OriginUnits">The places that units are born in, which a manifest may leave out.</param>
internal sealed record RegionManifestJson(
    string SchemaVersion, string RegionId, string DisplayName, int ResS, int ResT,
    ScalerankPolicyJson ScalerankPolicy, ImmutableArray<HexJson> Hexes, ImmutableArray<SideGroupJson> SideGroups,
    EconomyJson Economy, ImmutableArray<PassageJson>? NavalPassages = null, ImmutableArray<OriginUnitJson>? OriginUnits = null);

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
/// <param name="InfantryCost">Infantry cost.</param>
/// <param name="ArmorCost">Armor cost.</param>
/// <param name="NavalCost">Naval cost.</param>
/// <param name="AirCost">Air cost.</param>
/// <param name="MissileCost">Missile cost.</param>
/// <param name="MissileRangeHexes">Missile range in hexes.</param>
/// <param name="ArmorMinUrbanCells">Urban cells needed for armor.</param>
/// <param name="AirMinUrbanCells">Urban cells needed for air units.</param>
/// <param name="NavalMinUrbanCells">Urban cells needed for naval units.</param>
/// <param name="AdvancedMinUrbanCells">Urban cells needed for advanced builds.</param>
/// <param name="StrategicStrikeUrbanCells">Urban cells that a strike removes.</param>
internal sealed record EconomyJson(
    double InfantryCost, double ArmorCost, double NavalCost, double AirCost, double MissileCost, double MissileRangeHexes,
    double ArmorMinUrbanCells, double AirMinUrbanCells, double NavalMinUrbanCells, double AdvancedMinUrbanCells,
    double StrategicStrikeUrbanCells);
