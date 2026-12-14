using System.Collections.Immutable;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Memories;

/// <summary>One unit that a seat lost since its last consultation.</summary>
/// <remarks>
/// <para>Purpose: Event-driven consultation and the briefing both ask what was lost and how.</para>
/// <para>When to use: By the turn capture, the callbacks and the briefing.</para>
/// <para>Expected outcome: The victim, its owner, how it died and who killed it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="TurnNumber">The turn on which the unit was lost.</param>
/// <param name="Victim">The unit that was lost.</param>
/// <param name="VictimOwner">The owner of the unit when it was lost.</param>
/// <param name="Cause">How the unit was killed.</param>
/// <param name="Killers">The units that killed it, as the reference listed them.</param>
public sealed record LossEvent(int TurnNumber, UnitId Victim, Owner VictimOwner, LossEventCause Cause, ImmutableArray<UnitId> Killers);
