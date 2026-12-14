namespace AgentWars.Core.Memories;

/// <summary>What a commander wrote on one strategic turn, and what the turn cost it.</summary>
/// <remarks>
/// <para>Purpose: The briefing shows the commander its own notes and the losses of recent turns.</para>
/// <para>When to use: By the turn capture and the briefing.</para>
/// <para>Expected outcome: The strategy text and the loss records as JSON text, kept exactly as the reference writes them.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="TurnNumber">The turn the note belongs to.</param>
/// <param name="StrategyText">What the commander wrote, or null when it wrote nothing.</param>
public sealed record TurnNote(int TurnNumber, string? StrategyText)
{
    /// <summary>The text of the messages that the commander sent on the turn.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps the column of the reference's turn note table in the match file. The port keeps the lines a commander sent in <c>MatchDiplomacy</c>, not here.</para>
    /// <para>When to use: When the turn note is stored or read.</para>
    /// <para>Expected outcome: Null, because nothing writes it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? MessageText { get; init; }

    /// <summary>The commander's own losses of the turn, as stored JSON.</summary>
    /// <remarks>
    /// <para>Purpose: The briefing tells the commander how it lost units.</para>
    /// <para>When to use: When the briefing reads the notes.</para>
    /// <para>Expected outcome: JSON text, or null when no loss was captured.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? OwnLossJson { get; init; }

    /// <summary>The losses of the other sides that the commander saw, as stored JSON.</summary>
    /// <remarks>
    /// <para>Purpose: The briefing tells the commander what it destroyed.</para>
    /// <para>When to use: When the briefing reads the notes.</para>
    /// <para>Expected outcome: JSON text, or null when no loss was captured.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? EnemyLossJson { get; init; }
}
