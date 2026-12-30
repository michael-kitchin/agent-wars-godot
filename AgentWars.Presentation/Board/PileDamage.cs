using System.Collections.Immutable;
using AgentWars.Core.Randomness;
using AgentWars.Core.Units;
using AgentWars.Presentation.Surface;

namespace AgentWars.Presentation.Board;

/// <summary>The cracked layers of a piece, as one value.</summary>
/// <remarks>
/// <para>Purpose: A piece look is compared to skip work, so the layers compare by value.</para>
/// <para>When to use: Inside a <see cref="PieceLook"/>.</para>
/// <para>Expected outcome: Equal for the same layers.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class PileDamage : IEquatable<PileDamage>
{
    /// <summary>Holds the layers.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the value whole.</para>
    /// <para>When to use: By <see cref="Of"/>.</para>
    /// <para>Expected outcome: The value.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="layers">The damaged layers.</param>
    private PileDamage(ImmutableArray<LayerDamage> layers) => Layers = layers;

    /// <summary>Gets the damaged layers, top first.</summary>
    public ImmutableArray<LayerDamage> Layers { get; }

    /// <summary>Gets whether any disk sits askew.</summary>
    public bool IsAskew => Layers.Any(layer => layer.SlipX != 0.0 || layer.SlipZ != 0.0);

    /// <summary>The damage of a pile.</summary>
    /// <remarks>
    /// <para>Purpose: The pile's top unit is the top disk and the rest follow the callout's order downward, as far as the piece draws.</para>
    /// <para>When to use: When a piece look is made.</para>
    /// <para>Expected outcome: Null when no drawn disk is cracked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="units">The pile's units.</param>
    public static PileDamage? Of(ImmutableArray<BoardUnit> units)
    {
        if (units.IsDefaultOrEmpty || units.All(unit => unit.Crack == CrackLevel.None))
        {
            return null;
        }

        ImmutableArray<BoardUnit> rows = CalloutOrder.Of(units);
        int layers = PieceGeometry.LayersOf(rows.Length);
        ImmutableArray<LayerDamage>.Builder damaged = ImmutableArray.CreateBuilder<LayerDamage>();
        for (int row = 0; row < layers && row < rows.Length; row++)
        {
            if (rows[row].Crack != CrackLevel.None)
            {
                damaged.Add(Layer(rows[row], layers - 1 - row, row == 0));
            }
        }

        return damaged.Count == 0 ? null : new PileDamage(damaged.ToImmutable());
    }

    /// <summary>The cracks of one unit.</summary>
    /// <remarks>
    /// <para>Purpose: A stable hash of the unit's id gives its pattern, turn and slip, so a unit always looks the same. No game random draw is used.</para>
    /// <para>When to use: By <see cref="Of"/>.</para>
    /// <para>Expected outcome: Only a heavily cracked disk below the top slips.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="unit">The unit.</param>
    /// <param name="layer">Its layer.</param>
    /// <param name="isTop">Whether it is the top disk.</param>
    private static LayerDamage Layer(BoardUnit unit, int layer, bool isTop)
    {
        uint hash = StableHash.Of(unit.Id.ToString());
        double slip = unit.Crack == CrackLevel.Heavy && !isTop ? PieceGeometry.Slip : 0.0;
        double angle = CrackPatterns.Fraction(hash, 2) * Math.Tau;
        return new LayerDamage(
            layer,
            unit.Crack,
            (int)(CrackPatterns.Fraction(hash, 0) * CrackPatterns.Variants),
            CrackPatterns.Fraction(hash, 1) * 360.0,
            slip * Math.Cos(angle),
            slip * Math.Sin(angle));
    }

    /// <summary>Compares the layers.</summary>
    /// <remarks>
    /// <para>Purpose: Value equality.</para>
    /// <para>When to use: By a piece look.</para>
    /// <para>Expected outcome: True for the same layers.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="other">The other damage.</param>
    public bool Equals(PileDamage? other) => other is not null && Layers.SequenceEqual(other.Layers);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => Equals(obj as PileDamage);

    /// <inheritdoc/>
    public override int GetHashCode() => Layers.Aggregate(Layers.Length, HashCode.Combine);
}
