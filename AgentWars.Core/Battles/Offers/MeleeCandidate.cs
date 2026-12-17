using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.State;

namespace AgentWars.Core.Battles.Offers;

/// <summary>One owner's units on a hex that melee would fight over.</summary>
/// <remarks>
/// <para>Purpose: The reference's party of a melee intercept row: the owner and the "N type" summary of its units on the hex.</para>
/// <para>When to use: In <see cref="MeleeCandidate.Parties"/>.</para>
/// <para>Expected outcome: Plain data.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Owner">The seat or Neutral.</param>
/// <param name="Summary">The owner's units on the hex by category, such as <c>2 infantry, 1 armor</c>, in the order air, armor, infantry, naval, missile.</param>
public sealed record MeleeParty(Owner Owner, string Summary);

/// <summary>A hex where two or more owners still have units that may fight, before melee.</summary>
/// <remarks>
/// <para>Purpose: The reference's melee candidate: a hex that melee would resolve, which a battle could take over.</para>
/// <para>When to use: In <see cref="Turns.PausedTurn.Candidates"/>.</para>
/// <para>Expected outcome: Plain data. The parties go in seat order, with Neutral last.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Cell">The hex.</param>
/// <param name="Parties">The owners on it, with their units.</param>
public sealed record MeleeCandidate(HexCell Cell, ImmutableArray<MeleeParty> Parties);
