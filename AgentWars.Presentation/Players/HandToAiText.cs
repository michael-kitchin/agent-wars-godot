namespace AgentWars.Presentation.Players;

/// <summary>The words of the question that Give to AI asks.</summary>
/// <remarks>
/// <para>Purpose: Words the confirmation before a vacant seat of a loaded match goes to a scripted commander, so the player knows that only a later load gives it back.</para>
/// <para>When to use: When the player presses Give to AI on a row of the Players tab.</para>
/// <para>Expected outcome: A <see cref="ConfirmText"/> that names the side by its home, or by its seat number when it has none.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class HandToAiText
{
    /// <summary>The label of the button that confirms, and of the row's button.</summary>
    public const string Label = "Give to AI";

    /// <summary>Words the question for a seat.</summary>
    /// <remarks>
    /// <para>Purpose: One place for the sentences.</para>
    /// <para>When to use: By <see cref="ForRow"/>, and by a test.</para>
    /// <para>Expected outcome: The heading, the sentence and the label.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="side">The side's name, such as its home or "seat 3".</param>
    public static ConfirmText Give(string side) => new(
        $"Give {side} to an AI commander?",
        "A scripted commander plays the seat from this turn, and the match stops waiting for it. Only a later load can give the seat back to a person.",
        Label);

    /// <summary>Words the question for a row.</summary>
    /// <remarks>
    /// <para>Purpose: Names the side by the row's home, or by its seat number when the row has no home.</para>
    /// <para>When to use: When the row's button is pressed.</para>
    /// <para>Expected outcome: The question of <see cref="Give"/>. A missing row reads as "this seat".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    public static ConfirmText ForRow(PlayersRowView? row) => Give(row is null ? "this seat" : string.IsNullOrWhiteSpace(row.HomeName) ? $"seat {row.Seat}" : row.HomeName);
}
