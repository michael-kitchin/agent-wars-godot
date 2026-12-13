using AgentWars.Core.Geometry;
using AgentWars.Core.Units;

namespace AgentWars.Core.Memories;

/// <summary>One automatic attack of the plan that a commander stored.</summary>
/// <remarks>
/// <para>Purpose: Units that spare a side still keep the targets that their plan picked, so a later consultation can tell them apart.</para>
/// <para>When to use: By the automatic attack rules and the match file.</para>
/// <para>Expected outcome: A unit and the hex it was to attack.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Unit">The attacking unit.</param>
/// <param name="Target">The hex it was to attack.</param>
public sealed record PlannedAttack(UnitId Unit, HexCell Target);
