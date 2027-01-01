using AgentWars.Core.Geometry;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Board;

/// <summary>One clearance light on the roof of a tall block.</summary>
/// <remarks>
/// <para>Purpose: Where the light stands and how it pulses.</para>
/// <para>When to use: Made by <see cref="UrbanSpots.Lights"/> and <see cref="Battles.BattleCityCluster.Lights"/>.</para>
/// <para>Expected outcome: A value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Cell">The block's cell.</param>
/// <param name="X">The world X.</param>
/// <param name="Top">The height of the block's roof above the ground, in world units, as the block is drawn.</param>
/// <param name="Z">The world Z.</param>
/// <param name="Period">The length of one pulse, in seconds.</param>
/// <param name="Phase">Where in the pulse the light starts, from 0 up to 1.</param>
public sealed record CityLight(HexCell Cell, double X, double Top, double Z, double Period, double Phase)
{
    /// <summary>The merged block that carries the light, or null for a single block, whose roof is its height over the ground under its middle.</summary>
    public HintSpot? Block { get; init; }
}
