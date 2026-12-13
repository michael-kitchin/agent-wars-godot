namespace AgentWars.Core.Maps;

/// <summary>The movement traits of one strategic hex.</summary>
/// <remarks>
/// <para>Purpose: Tells whether the hex is mostly mountain, mostly arctic or a city, which are the three kinds of hex where armor must end its move.</para>
/// <para>When to use: In a loaded map, on each <see cref="StrategicHex"/>.</para>
/// <para>Expected outcome: Three flags that never change during a match.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="IsRugged">Whether at least half of the land cells pass the mountain test.</param>
/// <param name="IsArctic">Whether at least half of the land cells are arctic.</param>
/// <param name="IsCity">Whether the hex has enough urban cells to count as a city.</param>
public readonly record struct HexTraits(bool IsRugged, bool IsArctic, bool IsCity)
{
    /// <summary>Whether armor must end its move on entering the hex.</summary>
    /// <remarks>
    /// <para>Purpose: One answer for the one-turn walk, the route search and the split of a route into turns.</para>
    /// <para>When to use: For armor only. Infantry and ships ignore it.</para>
    /// <para>Expected outcome: True when any of the three flags is set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool EndsArmorMove => IsRugged || IsArctic || IsCity;
}
