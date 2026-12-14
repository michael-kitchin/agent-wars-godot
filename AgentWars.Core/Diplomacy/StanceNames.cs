namespace AgentWars.Core.Diplomacy;

/// <summary>The frozen text of the stances.</summary>
/// <remarks>
/// <para>Purpose: Holds the words that prompts, tables and replies use.</para>
/// <para>When to use: Wherever a stance is written or read as text.</para>
/// <para>Expected outcome: <c>Of</c> and <c>TryParse</c> round-trip every stance. An unknown text parses to null.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class StanceNames
{
    /// <summary>The stances from worst to best.</summary>
    /// <remarks>
    /// <para>Purpose: Gives loops over the stances the order of the reference.</para>
    /// <para>When to use: Wherever every stance is listed.</para>
    /// <para>Expected outcome: Hostile, wary, neutral, cordial, friendly.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static IReadOnlyList<Stance> All { get; } = [Stance.Hostile, Stance.Wary, Stance.Neutral, Stance.Cordial, Stance.Friendly];

    /// <summary>Returns the text of a stance.</summary>
    /// <remarks>
    /// <para>Purpose: Names a stance in a table, a prompt or a reply.</para>
    /// <para>When to use: When a stance is written.</para>
    /// <para>Expected outcome: <c>hostile</c> and its siblings.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="stance">The stance.</param>
    /// <exception cref="ArgumentOutOfRangeException">The value is not a stance.</exception>
    public static string Of(Stance stance) => stance switch
    {
        Stance.Hostile => "hostile",
        Stance.Wary => "wary",
        Stance.Neutral => "neutral",
        Stance.Cordial => "cordial",
        Stance.Friendly => "friendly",
        _ => throw new ArgumentOutOfRangeException(nameof(stance), stance, "Not a stance."),
    };

    /// <summary>Reads the text of a stance.</summary>
    /// <remarks>
    /// <para>Purpose: Turns a stored or replied stance back into a value.</para>
    /// <para>When to use: When a stance is read.</para>
    /// <para>Expected outcome: The stance, or null when no stance has the text.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="text">The text, or null.</param>
    public static Stance? TryParse(string? text) => All.Cast<Stance?>().FirstOrDefault(stance => string.Equals(Of(stance!.Value), text, StringComparison.Ordinal));
}
