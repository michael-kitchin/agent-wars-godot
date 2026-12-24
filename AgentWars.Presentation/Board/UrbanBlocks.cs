using System.Collections.Immutable;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Board;

/// <summary>What stands on the urban cells of one hex: the blocks of the cities that are left, and the rubble of the ones that were lost.</summary>
/// <remarks>
/// <para>Purpose: A hex's blocks and its rubble change together, so they travel together to the layer that draws them.</para>
/// <para>When to use: Given by <see cref="UrbanBlockChanges"/> for the world map, and made for each cell of a battle.</para>
/// <para>Expected outcome: Two lists that never share a spot.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Standing">The spots of the blocks that stand.</param>
/// <param name="Fallen">The spots of the pieces of rubble.</param>
public sealed record UrbanBlocks(ImmutableArray<HintSpot> Standing, ImmutableArray<HintSpot> Fallen)
{
    /// <summary>Nothing stands and nothing lies: the hex shows no blocks and no rubble.</summary>
    public static UrbanBlocks None { get; } = new([], []);

    /// <summary>Tells whether the hex shows nothing.</summary>
    public bool IsEmpty => Standing.IsEmpty && Fallen.IsEmpty;

    /// <inheritdoc />
    public bool Equals(UrbanBlocks? other) => other is not null && Standing.SequenceEqual(other.Standing) && Fallen.SequenceEqual(other.Fallen);

    /// <inheritdoc />
    public override int GetHashCode() => HashCode.Combine(Standing.Length, Fallen.Length);
}
