using AgentWars.Core.Seats;

namespace AgentWars.Presentation.Messages;

/// <summary>A commander's broadcast and strategy note for one turn, or for one beat of a battle.</summary>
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
public sealed record SpokenWords(SeatId From, int Turn, string? Broadcast, string? Strategy)
{
    /// <summary>The battle whose beat the words belong to, or null for a turn's words.</summary>
    /// <remarks>
    /// <para>Purpose: Files a beat's words with that beat's messages.</para>
    /// <para>When to use: Read with <see cref="Beat"/>.</para>
    /// <para>Expected outcome: The battle's id, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Battle { get; init; }

    /// <summary>The beat of <see cref="Battle"/>, or null for a turn's words.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps each beat's words apart.</para>
    /// <para>When to use: Read with <see cref="Battle"/>.</para>
    /// <para>Expected outcome: The beat's number, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? Beat { get; init; }
}
