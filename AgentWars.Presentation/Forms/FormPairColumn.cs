using System.Collections.Immutable;

namespace AgentWars.Presentation.Forms;

/// <summary>The solved x positions and widths of one pair column.</summary>
/// <remarks>
/// <para>Purpose: Tells the container where the lead, label, tag and control of a pair column start, and how wide each is.</para>
/// <para>When to use: Read from <see cref="FormLayout.Pairs"/>.</para>
/// <para>Expected outcome: Every x is relative to the form's left edge.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="LeadX">Where the lead column starts.</param>
/// <param name="LabelX">Where the label column starts.</param>
/// <param name="LabelWidth">The label column's width.</param>
/// <param name="TagX">Where the tag column starts.</param>
/// <param name="ControlX">Where the control column starts.</param>
/// <param name="KindWidths">The width of each kind of control in this column.</param>
public sealed record FormPairColumn(float LeadX, float LabelX, float LabelWidth, float TagX, float ControlX, ImmutableDictionary<FieldKind, float> KindWidths)
{
    /// <summary>The widest kind width, which is the width of the control column.</summary>
    public float ControlColumnWidth { get; init; }

    /// <summary>Where the control column ends.</summary>
    public float Right => ControlX + ControlColumnWidth;
}
