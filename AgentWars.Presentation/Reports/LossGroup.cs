using AgentWars.Core.Units;

namespace AgentWars.Presentation.Reports;

/// <summary>One type that a line collapsed into a count.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>LossEntryGroup</c>: <c>4x Infantry</c> stands for more units of one type than a line names.</para>
/// <para>When to use: Built by <see cref="LossEntries.Split"/>.</para>
/// <para>Expected outcome: A count above <see cref="LossEntries.NameListMax"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Type">The collapsed type.</param>
/// <param name="Count">How many units collapsed.</param>
/// <param name="Text">The token, such as <c>4x Infantry</c>.</param>
public sealed record LossGroup(UnitType Type, int Count, string Text);
