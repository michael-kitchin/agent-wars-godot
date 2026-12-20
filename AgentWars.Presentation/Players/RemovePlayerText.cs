namespace AgentWars.Presentation.Players;

/// <summary>Words the questions about releasing a seat and removing a player.</summary>
/// <remarks>
/// <para>Purpose: A confirmation for each, that promises no more than the host does: a removed player may join again as a new player when a seat is open.</para>
/// <para>When to use: When the player in control presses Release seat or Remove player.</para>
/// <para>Expected outcome: A <see cref="ConfirmText"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class RemovePlayerText
{
    /// <summary>The question about removing a player.</summary>
    /// <remarks>
    /// <para>Purpose: Says what removal does.</para>
    /// <para>When to use: Before a player is removed.</para>
    /// <para>Expected outcome: The seat opens to anyone and the name's way back ends.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The player's name.</param>
    /// <param name="connected">Whether the player is connected, in which case they are disconnected too.</param>
    public static ConfirmText Remove(string name, bool connected) => new(
        $"Remove {name}?",
        (connected ? $"{name} is disconnected. " : string.Empty) + $"Their seat opens to anyone, and they cannot come back to it. They may join again as a new player if a seat is open.",
        "Remove player");

    /// <summary>The question about releasing a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Says what release does.</para>
    /// <para>When to use: Before the seat of an away player is released.</para>
    /// <para>Expected outcome: The seat opens to anyone and follows its standing orders until somebody takes it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="name">The away player's name.</param>
    public static ConfirmText Release(string name) => new(
        $"Release {name}'s seat?",
        $"Anyone can take the seat, and {name} can no longer come back to it. Until somebody takes it, it plays its standing orders and nobody waits for it.",
        "Release seat");
}
