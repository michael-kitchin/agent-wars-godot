using AgentWars.Core.Seats;

namespace AgentWars.Host.Protocol;

/// <summary>What one AI commander said in one turn, or in one beat of a battle: its broadcast and its strategy note.</summary>
/// <remarks>
/// <para>Purpose: Carries the two texts that every human may read during a match, whether the player is still in, is out or only watches. The strategy note is the commander's own record of its plan, so it is never sent to another AI side.</para>
/// <para>When to use: In a <see cref="CommanderWordsUpdate"/>.</para>
/// <para>Expected outcome: An immutable value. A line replaces an earlier one of the same side, turn, battle and beat.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="From">The commander's seat.</param>
/// <param name="TurnNumber">The turn the words belong to.</param>
/// <param name="Broadcast">The commander's broadcast, or null when it wrote none.</param>
/// <param name="Strategy">The commander's strategy note, or null when it kept none.</param>
public sealed record CommanderWords(SeatId From, int TurnNumber, string? Broadcast, string? Strategy)
{
    /// <summary>The battle whose beat the words belong to, or null for a turn's words.</summary>
    /// <remarks>
    /// <para>Purpose: A commander speaks in each beat of a battle too, as the reference's commander pool shows.</para>
    /// <para>When to use: Read with <see cref="Beat"/>.</para>
    /// <para>Expected outcome: The battle's id, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Battle { get; init; }

    /// <summary>The beat of <see cref="Battle"/> that the words belong to, or null for a turn's words.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps each beat's words apart.</para>
    /// <para>When to use: Read with <see cref="Battle"/>.</para>
    /// <para>Expected outcome: The beat's number, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? Beat { get; init; }
}
