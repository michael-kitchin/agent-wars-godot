namespace AgentWars.Core.Maps;

/// <summary>A place that units are born in, such as a country or one of its subdivisions.</summary>
/// <remarks>
/// <para>Purpose: Carries one row of a regional manifest.</para>
/// <para>When to use: Read it from a <see cref="RegionManifest"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The area ID.</param>
/// <param name="Name">The area name.</param>
/// <param name="CountryCode">The country code, or null.</param>
/// <param name="SubdivisionCode">The ISO 3166-2 code, or null.</param>
public sealed record OriginArea(string Id, string Name, string? CountryCode, string? SubdivisionCode);
