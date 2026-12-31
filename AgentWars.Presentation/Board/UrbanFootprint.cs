using AgentWars.Core.Geometry;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Board;

/// <summary>Makes a block's square footprint a rectangle.</summary>
/// <remarks>
/// <para>Purpose: Rectangles read as buildings and squares as crates. The one rule for the world map and battles.</para>
/// <para>When to use: On every block's spot.</para>
/// <para>Expected outcome: The long side stays the square's, so a rectangle never leaves its square and the overlap and water checks of the square still hold.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class UrbanFootprint
{
    /// <summary>The least share of the long side that the short side takes.</summary>
    public const double ShortLow = 0.6;

    /// <summary>The share of blocks whose long side runs along the city turn.</summary>
    public const double AlongShare = 0.5;

    /// <summary>Shapes a block's spot by its cell's hash.</summary>
    /// <remarks>
    /// <para>Purpose: <see cref="HintSpot.StretchX"/> runs along the yaw and <see cref="HintSpot.StretchZ"/> across it.</para>
    /// <para>When to use: After the spot has its yaw.</para>
    /// <para>Expected outcome: One stretch of 1 and one from <see cref="ShortLow"/> to 1.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null spot.</para>
    /// </remarks>
    /// <param name="spot">The block's spot.</param>
    /// <param name="cell">The block's cell.</param>
    /// <param name="index">The block's number in its cell.</param>
    public static HintSpot Apply(HintSpot spot, HexCell cell, int index = 0)
    {
        ArgumentNullException.ThrowIfNull(spot);
        string text = $"{cell}:footprint";
        double narrow = ShortLow + ((1.0 - ShortLow) * HintPlacement.Unit(text, index, 5));
        bool along = HintPlacement.Unit(text, index, 6) < AlongShare;
        return spot with { StretchX = along ? 1.0 : narrow, StretchZ = along ? narrow : 1.0 };
    }
}
