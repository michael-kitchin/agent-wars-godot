using System.Collections.Immutable;
using AgentWars.Core.State;

namespace AgentWars.Core.Battles;

/// <summary>One owner's strength on a hex where owners meet.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>AiOnlyBattleSide</c>. The choice of an AI-only battle compares sides by their number of sub-units.</para>
/// <para>When to use: In <see cref="AiOnlyBattleRow.Sides"/>.</para>
/// <para>Expected outcome: Plain data.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Owner">The seat or Neutral.</param>
/// <param name="SubUnits">The sub-units that the owner's units on the hex would become.</param>
public readonly record struct AiOnlyBattleSide(Owner Owner, int SubUnits);

/// <summary>A hex where owners meet, with the strength of each.</summary>
/// <remarks>
/// <para>Purpose: The reference's <c>AiOnlyBattleRow</c>.</para>
/// <para>When to use: As an input of <see cref="AiOnlyBattleChoice.Select"/>.</para>
/// <para>Expected outcome: Plain data.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Hex">The hex's text, which orders the rows when they tie.</param>
/// <param name="Sides">The owners on the hex.</param>
public sealed record AiOnlyBattleRow(string Hex, ImmutableArray<AiOnlyBattleSide> Sides);
