using AgentWars.Core.State;

namespace AgentWars.Core.Battles;

/// <summary>The two sides of a battle.</summary>
/// <remarks>
/// <para>Purpose: Keeps the owners of the two parties and the shape that tells how they play. In the reference's human battle the snapshot has an opposing party only, and the human is understood. Here the human seat is named, in <see cref="Lead"/>.</para>
/// <para>When to use: In <see cref="Battle.Parties"/>, and wherever the beat runner needs to tell the two sides.</para>
/// <para>Expected outcome: Two different owners.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Lead">The human seat of a battle with a human, or the lead party of a two-party battle.</param>
/// <param name="Opposing">The other owner.</param>
/// <param name="Shape">How the parties are arranged.</param>
public sealed record BattleParties(Owner Lead, Owner Opposing, BattleShape Shape);
