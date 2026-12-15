using AgentWars.Core.Seats;

namespace AgentWars.Presentation.Messages;

/// <summary>A commander's broadcast and strategy note for one turn.</summary>
/// <remarks>
/// <para>Purpose: The client's copy of what the host sends in a words update, without the host's type.</para>
/// <para>When to use: By <see cref="CommanderSpeech"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="From">The commander's side.</param>
/// <param name="Turn">The turn the words belong to.</param>
/// <param name="Broadcast">The broadcast, or null.</param>
/// <param name="Strategy">The strategy note, or null.</param>
public sealed record SpokenWords(SeatId From, int Turn, string? Broadcast, string? Strategy);
