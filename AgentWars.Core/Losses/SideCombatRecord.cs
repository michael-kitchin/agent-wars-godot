using AgentWars.Core.State;

namespace AgentWars.Core.Losses;

/// <summary>What one seat's record says about another side.</summary>
/// <remarks>
/// <para>Purpose: The reference's SideCombatRecord: the units each side destroyed of the other's and the latest turns on which the side hit the seat.</para>
/// <para>When to use: In the briefing of a commander.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Side">The other side.</param>
/// <param name="DestroyedOfYours">The seat's units that the side is credited with.</param>
/// <param name="DestroyedOfTheirs">The side's units that the seat is credited with.</param>
/// <param name="LatestTurnDestroyedYours">The latest turn the side destroyed a unit of the seat, or null.</param>
/// <param name="LatestTurnAttackedYou">The latest turn the side destroyed one with an attack or melee, or null.</param>
/// <param name="LatestTurnStruckYou">The latest turn the side destroyed one with a ranged attack, air strike or missile, or null.</param>
public sealed record SideCombatRecord(Owner Side, CombatLossCounts DestroyedOfYours, CombatLossCounts DestroyedOfTheirs, int? LatestTurnDestroyedYours, int? LatestTurnAttackedYou, int? LatestTurnStruckYou);
