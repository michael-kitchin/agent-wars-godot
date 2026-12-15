using AgentWars.Core.Units;

namespace AgentWars.Presentation.Reports;

/// <summary>One unit on a line that names units, such as a loss line or a list of opponents.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>LostUnit</c> of <c>lossSummary.ts</c>: the type decides the collapse and the name is what a short list shows.</para>
/// <para>When to use: One for each unit that a line names.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The unit's ID, as text.</param>
/// <param name="Type">The unit's type.</param>
/// <param name="Name">The unit's display name, such as <c>IV Fleet</c>.</param>
public sealed record LossUnit(string Id, UnitType Type, string Name);
