using System.Collections.Immutable;

namespace AgentWars.Core.Losses;

/// <summary>What one turn's notes say about the losses.</summary>
/// <remarks>
/// <para>Purpose: The reference's CombatRecordTurn.</para>
/// <para>When to use: In the combat records of the sides.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="TurnNumber">The turn.</param>
/// <param name="OwnLosses">The seat's own losses.</param>
/// <param name="OtherLosses">The losses of the other sides.</param>
/// <param name="BattleLosses">Units lost in tactical battles that the notes do not list.</param>
public sealed record CombatRecordTurn(int TurnNumber, PlayerLossSummary OwnLosses, PlayerLossSummary OtherLosses, ImmutableArray<LostUnit> BattleLosses);
