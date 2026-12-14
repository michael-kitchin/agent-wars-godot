using System.Collections.Immutable;

namespace AgentWars.Core.Losses;

/// <summary>The records of every side over a span of turns.</summary>
/// <remarks>
/// <para>Purpose: The reference's SideCombatRecordSet.</para>
/// <para>When to use: In the briefing of a commander.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="FirstTurn">The first turn counted.</param>
/// <param name="LastTurn">The last turn counted.</param>
/// <param name="Records">One record for each side.</param>
public sealed record SideCombatRecordSet(int FirstTurn, int LastTurn, ImmutableArray<SideCombatRecord> Records);
