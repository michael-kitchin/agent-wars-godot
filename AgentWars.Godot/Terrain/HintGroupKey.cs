using AgentWars.Presentation.Surface;

namespace AgentWars.Godot.Terrain;

/// <summary>Which group of terrain models a model is drawn in.</summary>
/// <remarks>
/// <para>Purpose: A group is one terrain chunk, kind, heap shape and merge step, drawn as one multimesh under its column.</para>
/// <para>When to use: As the key of the hint layer's groups.</para>
/// <para>Expected outcome: Keys sort by column, row, kind, variant and step.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Column">The terrain column.</param>
/// <param name="Row">The chunk row.</param>
/// <param name="Kind">The kind of model.</param>
/// <param name="Variant">The heap shape, or a block's stepped top.</param>
/// <param name="Step">The merge step of blocks and rubble, and 1 for every other model.</param>
internal readonly record struct HintGroupKey(int Column, int Row, HintKind Kind, int Variant, int Step) : IComparable<HintGroupKey>
{
    /// <inheritdoc/>
    public int CompareTo(HintGroupKey other) => (Column, Row, Kind, Variant, Step).CompareTo((other.Column, other.Row, other.Kind, other.Variant, other.Step));
}
