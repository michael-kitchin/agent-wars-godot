using System.Collections.Immutable;

namespace HexToy.Logic;

/// <summary>The set of hexes the toy's board is made of.</summary>
/// <remarks>
/// <para>Purpose: Answers which hexes exist and lists them in a fixed order.</para>
/// <para>When to use: Create one at startup and share it; it never changes.</para>
/// <para>Expected outcome: An immutable board with fast membership tests.</para>
/// </remarks>
public sealed class HexBoard
{
    /// <summary>The same hexes as <see cref="Hexes"/>, indexed for lookup.</summary>
    /// <remarks>
    /// <para>Purpose: Makes membership tests fast without walking the list.</para>
    /// <para>When to use: Only from <see cref="Contains"/>.</para>
    /// <para>Expected outcome: Never changes after construction.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly HashSet<HexCoordinate> _lookup;

    /// <summary>Wraps a list of hexes and indexes it for membership tests.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the list and the set in step, which is why construction is private.</para>
    /// <para>When to use: Only from <see cref="CreateHexagon"/>.</para>
    /// <para>Expected outcome: A board holding exactly the given hexes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private HexBoard(ImmutableArray<HexCoordinate> hexes)
    {
        Hexes = hexes;
        _lookup = [.. hexes];
    }

    /// <summary>Every hex of the board, ordered by Q and then R.</summary>
    /// <remarks>
    /// <para>Purpose: Gives a stable order for drawing and for the survey.</para>
    /// <para>When to use: To walk the whole board.</para>
    /// <para>Expected outcome: An immutable array with no duplicates.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<HexCoordinate> Hexes { get; }

    /// <summary>Builds a hexagon-shaped board around the origin.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the toy's board: every hex within the radius of the origin.</para>
    /// <para>When to use: Once at startup.</para>
    /// <para>Expected outcome: 3 * radius * (radius + 1) + 1 hexes; a radius of 3 gives 37.</para>
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">The radius is negative.</exception>
    public static HexBoard CreateHexagon(int radius)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(radius);
        var builder = ImmutableArray.CreateBuilder<HexCoordinate>();
        for (int q = -radius; q <= radius; q++)
        {
            int firstR = Math.Max(-radius, -q - radius);
            int lastR = Math.Min(radius, -q + radius);
            for (int r = firstR; r <= lastR; r++)
            {
                builder.Add(new HexCoordinate(q, r));
            }
        }

        return new HexBoard(builder.ToImmutable());
    }

    /// <summary>Tells whether a hex is on the board.</summary>
    /// <remarks>
    /// <para>Purpose: Rejects selections and moves that leave the board.</para>
    /// <para>When to use: Before trusting any hex that came from a click.</para>
    /// <para>Expected outcome: True when the hex is one of <see cref="Hexes"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Contains(HexCoordinate hex) => _lookup.Contains(hex);
}
