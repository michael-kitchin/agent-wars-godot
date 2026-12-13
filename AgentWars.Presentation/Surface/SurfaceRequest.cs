using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Presentation.Elevation;

namespace AgentWars.Presentation.Surface;

/// <summary>What <see cref="SurfaceBuilder"/> needs to lay a map out on a frame.</summary>
/// <remarks>
/// <para>Purpose: Keeps the builder's inputs together: where to draw, where heights come from, and which cells exist.</para>
/// <para>When to use: Once for each map or battle that is loaded.</para>
/// <para>Expected outcome: An immutable record.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record SurfaceRequest
{
    /// <summary>The frame to draw on.</summary>
    /// <remarks>
    /// <para>Purpose: Fixes the texel grid.</para>
    /// <para>When to use: By every stage.</para>
    /// <para>Expected outcome: A frame.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required SurfaceFrame Frame { get; init; }

    /// <summary>The sampler that gives heights and water.</summary>
    /// <remarks>
    /// <para>Purpose: The strategic sampler for a map, the battle sampler for a battle.</para>
    /// <para>When to use: By the height stage.</para>
    /// <para>Expected outcome: A sampler over an open pack.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ElevationSampler Sampler { get; init; }

    /// <summary>Whether heights use Catmull-Rom sampling.</summary>
    /// <remarks>
    /// <para>Purpose: A battle is drawn finer than its tiles, so it needs smooth heights.</para>
    /// <para>When to use: By the height stage.</para>
    /// <para>Expected outcome: False for a strategic map, true for a battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool Smooth { get; init; }

    /// <summary>The cells of the map, in the order that cell numbers follow.</summary>
    /// <remarks>
    /// <para>Purpose: Cell number n is the cell at index n - 1.</para>
    /// <para>When to use: By the cell stage and the border stage.</para>
    /// <para>Expected outcome: Cells that all have <see cref="Resolution"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<HexCell> Cells { get; init; }

    /// <summary>The H3 resolution of <see cref="Cells"/>.</summary>
    /// <remarks>
    /// <para>Purpose: Each texel asks the grid for the cell of that resolution.</para>
    /// <para>When to use: By the cell stage.</para>
    /// <para>Expected outcome: The strategic resolution of a map, or the tactical one of a battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required int Resolution { get; init; }
}
