namespace AgentWars.Core.Campaigns;

/// <summary>Names, defaults and limits of the postures.</summary>
/// <remarks>
/// <para>Purpose: Parsing, storing and the briefing share one list and one hold.</para>
/// <para>When to use: When a reply is checked or a posture is stored or read.</para>
/// <para>Expected outcome: The default posture, the hold in turns, and conversion between a posture and its text.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class Postures
{
    /// <summary>The posture of a seat that has never declared one.</summary>
    /// <remarks>
    /// <para>Purpose: A missing row and a failed read both mean this posture.</para>
    /// <para>When to use: When no posture is stored.</para>
    /// <para>Expected outcome: <c>Overland</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static Posture Default => Posture.Overland;

    /// <summary>How many turns a declared posture stays in force.</summary>
    /// <remarks>
    /// <para>Purpose: The briefing and the reply check share one hold.</para>
    /// <para>When to use: When deciding whether a new name replaces the stored one.</para>
    /// <para>Expected outcome: 6, counted from the turn the posture was stored.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int MinHoldTurns = 6;

    /// <summary>Writes the stored name of a posture.</summary>
    /// <remarks>
    /// <para>Purpose: The match file and the prompts use the lower case name.</para>
    /// <para>When to use: When a posture is stored or shown.</para>
    /// <para>Expected outcome: <c>overland</c>, <c>maritime</c>, <c>strangle</c> or <c>blitz</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static string Name(Posture posture) => posture.ToString().ToLowerInvariant();

    /// <summary>Reads a posture from its stored name.</summary>
    /// <remarks>
    /// <para>Purpose: The parser and the stored-row reader share one check, and it does not change case.</para>
    /// <para>When to use: After trimming and lower casing a reply, and when reading a stored entry.</para>
    /// <para>Expected outcome: The posture, or null for anything else, including <c>Maritime</c>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text to read.</param>
    public static Posture? TryParse(string? text) => Enum.GetValues<Posture>().Cast<Posture?>().FirstOrDefault(posture => posture is { } known && string.Equals(Name(known), text, StringComparison.Ordinal));
}
