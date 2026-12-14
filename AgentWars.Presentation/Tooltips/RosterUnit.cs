using AgentWars.Core.State;
using AgentWars.Presentation.Reports;

namespace AgentWars.Presentation.Tooltips;

/// <summary>A defender that the list of opponents may name.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>RangedTargetRosterUnit</c>: the owner picks the line, and the type and name decide the order and the collapse.</para>
/// <para>When to use: One for each defender that the odds counted.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The unit with its type and display name.</param>
/// <param name="Owner">The owner of the unit.</param>
/// <param name="OriginCode">The code of the flag that the unit shows, or null when none is known.</param>
public sealed record RosterUnit(LossUnit Unit, Owner Owner, string? OriginCode);
