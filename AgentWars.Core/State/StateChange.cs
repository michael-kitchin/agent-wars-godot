namespace AgentWars.Core.State;

/// <summary>The answer to an edit of the match: a new state or a refusal.</summary>
/// <remarks>
/// <para>Purpose: Lets every edit say no with a text instead of throwing, and lets a refusal change nothing.</para>
/// <para>When to use: As the return type of the edits that a seat or an AI may ask for.</para>
/// <para>Expected outcome: Exactly one of State and Refusal is set.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="State">The state after the edit, or null when it was refused.</param>
/// <param name="Refusal">The reason it was refused, or null when it applied.</param>
public sealed record StateChange(MatchState? State, string? Refusal)
{
    /// <summary>Makes the answer of an edit that applied.</summary>
    /// <remarks>
    /// <para>Purpose: Wraps the new state.</para>
    /// <para>When to use: When an edit succeeds.</para>
    /// <para>Expected outcome: An answer with a state and no refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The new state.</param>
    public static StateChange Applied(MatchState state) => new(state, null);

    /// <summary>Makes the answer of an edit that was refused.</summary>
    /// <remarks>
    /// <para>Purpose: Wraps the text that tells why.</para>
    /// <para>When to use: When an edit fails.</para>
    /// <para>Expected outcome: An answer with a refusal and no state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="refusal">The reason.</param>
    public static StateChange Refused(string refusal) => new(null, refusal);
}
