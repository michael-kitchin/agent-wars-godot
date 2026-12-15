using System.Collections.Immutable;

namespace AgentWars.Core.Maps;

/// <summary>What a screen needs to know about a map before the map is loaded.</summary>
/// <remarks>
/// <para>Purpose: The new-game screen lists maps, their seat limits and their homes, which is far less than a loaded map and much quicker to read.</para>
/// <para>When to use: Read with <see cref="GameMapLoader.ReadSummary"/>.</para>
/// <para>Expected outcome: The homes are in the order of the loaded map's homes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The map ID.</param>
/// <param name="DisplayName">The name to show.</param>
/// <param name="MaxSides">The most seats a match on the map may have.</param>
/// <param name="Homes">The homes that a seat may ask for.</param>
public sealed record MapSummary(string Id, string DisplayName, int MaxSides, ImmutableArray<HomeSummary> Homes)
{
    /// <summary>The map's economy rules, or null when they were not read.</summary>
    /// <remarks>
    /// <para>Purpose: The new-game screen's Forces section shows each unit type's price and the Advanced threshold of the map that is chosen.</para>
    /// <para>When to use: Read by the screen. <see cref="GameMapLoader.ReadSummary"/> fills it.</para>
    /// <para>Expected outcome: The same rules the loaded map has.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public MapRules? Rules { get; init; }
}

/// <summary>One home that a seat may ask for.</summary>
/// <remarks>
/// <para>Purpose: A choice in the new-game screen.</para>
/// <para>When to use: In <see cref="MapSummary.Homes"/>.</para>
/// <para>Expected outcome: The ID is what a seat request names.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The home's ID.</param>
/// <param name="DisplayName">The name to show.</param>
public sealed record HomeSummary(string Id, string DisplayName);
