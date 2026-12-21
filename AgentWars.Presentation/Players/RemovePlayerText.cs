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

    /// <summary>The question about removing the player of a Players tab row.</summary>
    /// <remarks>
    /// <para>Purpose: One reading of the row for the question: its name, and whether the player is connected. An away player is not, so the question does not say that they are disconnected.</para>
    /// <para>When to use: When Remove player is pressed on a row.</para>
    /// <para>Expected outcome: <see cref="Remove"/> with the row's name, or "this player" when the row is missing or an open seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row, or null when it is gone.</param>
    public static ConfirmText RemoveRow(PlayersRowView? row) => Remove(NameOf(row), row?.Right is not AwayText);

    /// <summary>The question about releasing the seat of a Players tab row.</summary>
    /// <remarks>
    /// <para>Purpose: The same reading of the row's name as <see cref="RemoveRow"/>.</para>
    /// <para>When to use: When Release seat is pressed on a row.</para>
    /// <para>Expected outcome: <see cref="Release"/> with the row's name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row, or null when it is gone.</param>
    public static ConfirmText ReleaseRow(PlayersRowView? row) => Release(NameOf(row));

    /// <summary>What the right-hand cell of an away player's row says.</summary>
    private const string AwayText = "Away";

    /// <summary>Names the player of a row for a question.</summary>
    /// <param name="row">The row, or null.</param>
    private static string NameOf(PlayersRowView? row) => row is null || row.Name is "Open seat" ? "this player" : row.Name;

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
