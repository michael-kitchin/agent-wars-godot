using AgentWars.Core.Seats;

namespace AgentWars.Core.State;

/// <summary>The doctrine of an AI seat.</summary>
/// <remarks>
/// <para>Purpose: Holds what the player chose and the doctrine that applies. A random choice stays hidden until the match ends.</para>
/// <para>When to use: On an AI seat.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Choice">What the player picked, which may be Random.</param>
/// <param name="Doctrine">The doctrine in force, drawn when the choice is Random.</param>
public sealed record SeatDoctrine(DoctrineChoice Choice, Doctrine Doctrine);
