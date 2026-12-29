namespace AgentWars.Presentation.Surface;

/// <summary>How tall the urban blocks of each level are, on the world map and in a battle.</summary>
/// <remarks>
/// <para>Purpose: One table of height bands, each a share of the map's top height, so that both maps keep the same proportions between their levels, every high block stands above every medium one and every medium block above every low one.</para>
/// <para>When to use: When a block is placed, with <see cref="WorldTop"/> or <see cref="BattleTop"/>.</para>
/// <para>Expected outcome: Heights in world units.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class UrbanHeights
{
    /// <summary>The tallest block of the world map, in world units.</summary>
    public const double WorldTop = 1.20;

    /// <summary>The tallest block of a battle, in world units: the tallest block that a battle drew before the bands, about three quarters of a unit under a hovering piece.</summary>
    public const double BattleTop = 0.5 * 1.15 * HintKinds.BattleBlockScale;

    /// <summary>The low band's lower end, 0.20 units on the world map.</summary>
    private const double LowFrom = 0.20 / WorldTop;

    /// <summary>The low band's upper end, 0.34 units on the world map.</summary>
    private const double LowTo = 0.34 / WorldTop;

    /// <summary>The medium band's lower end, 0.40 units on the world map.</summary>
    private const double MediumFrom = 0.40 / WorldTop;

    /// <summary>The medium band's upper end, 0.70 units on the world map.</summary>
    private const double MediumTo = 0.70 / WorldTop;

    /// <summary>The high band's lower end, 0.80 units on the world map.</summary>
    private const double HighFrom = 0.80 / WorldTop;

    /// <summary>The high band's upper end, the top itself.</summary>
    private const double HighTo = 1.0;

    /// <summary>Gives the height of a block of a level.</summary>
    /// <remarks>
    /// <para>Purpose: Spreads the blocks of a level over its band.</para>
    /// <para>When to use: Once for each block, with the block's hash value.</para>
    /// <para>Expected outcome: The height in world units, from the band's lower end up to its upper end.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="level">The level of the block's cell.</param>
    /// <param name="unit">The hash value, from 0 up to 1.</param>
    /// <param name="top">The map's top height.</param>
    public static double Block(HintLevel level, double unit, double top)
    {
        (double from, double to) = level switch
        {
            HintLevel.Low => (LowFrom, LowTo),
            HintLevel.Medium => (MediumFrom, MediumTo),
            _ => (HighFrom, HighTo),
        };
        return top * (from + (unit * (to - from)));
    }
}
