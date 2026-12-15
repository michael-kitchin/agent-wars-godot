using AgentWars.Core.Seats;

namespace AgentWars.Host.Protocol;

/// <summary>What one AI commander said in one turn: its broadcast and its strategy note.</summary>
/// <remarks>
/// <para>Purpose: Carries the two texts that every human may read during a match, whether the player is still in, is out or only watches. The strategy note is the commander's own record of its plan, so it is never sent to another AI side.</para>
/// <para>When to use: In a <see cref="CommanderWordsUpdate"/>.</para>
/// <para>Expected outcome: An immutable value. A line replaces an earlier one of the same side and turn.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="From">The commander's seat.</param>
/// <param name="TurnNumber">The turn the words belong to.</param>
/// <param name="Broadcast">The commander's broadcast, or null when it wrote none.</param>
/// <param name="Strategy">The commander's strategy note, or null when it kept none.</param>
public sealed record CommanderWords(SeatId From, int TurnNumber, string? Broadcast, string? Strategy);
