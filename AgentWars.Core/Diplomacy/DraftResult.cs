using AgentWars.Core.State;

namespace AgentWars.Core.Diplomacy;

/// <summary>The outcome of writing a draft.</summary>
/// <remarks>
/// <para>Purpose: Carries the refusal text that a player reads when a draft cannot be kept, beside the state that results.</para>
/// <para>When to use: Returned by <see cref="HumanDrafts.Stage"/>.</para>
/// <para>Expected outcome: A refusal of null means the draft is kept and the state holds it. A refusal with text leaves the state as it was.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="State">The state after the attempt.</param>
/// <param name="Refusal">The text for the player, or null when the draft was kept.</param>
public sealed record DraftResult(MatchState State, string? Refusal)
{
    /// <summary>Tells whether the draft was kept.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a caller test the outcome without reading the text.</para>
    /// <para>When to use: After <see cref="HumanDrafts.Stage"/>.</para>
    /// <para>Expected outcome: True when there is no refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsKept => Refusal is null;
}
