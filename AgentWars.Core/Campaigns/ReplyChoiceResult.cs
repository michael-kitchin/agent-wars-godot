using System.Collections.Immutable;
using AgentWars.Core.State;

namespace AgentWars.Core.Campaigns;

/// <summary>What applying one choice from a reply did.</summary>
/// <remarks>
/// <para>Purpose: Carries the new state and the reasons a choice was dropped, as the reference returns <c>applied</c> and <c>dropReasons</c>.</para>
/// <para>When to use: By the campaign target override and the posture choice.</para>
/// <para>Expected outcome: An immutable value. A dropped choice leaves the state as it was.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="State">The match after the choice.</param>
/// <param name="Applied">Whether the choice was stored or already held.</param>
/// <param name="DropReasons">The reasons shown to the commander when the choice was dropped.</param>
public sealed record ReplyChoiceResult(MatchState State, bool Applied, ImmutableArray<string> DropReasons)
{
    /// <summary>Makes the result of a choice that was kept.</summary>
    /// <remarks>
    /// <para>Purpose: One place for the applied case.</para>
    /// <para>When to use: When a choice was stored or was already in force.</para>
    /// <para>Expected outcome: Applied, with no drop reason.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match after the choice.</param>
    public static ReplyChoiceResult Kept(MatchState state) => new(state, true, []);

    /// <summary>Makes the result of a choice that was dropped.</summary>
    /// <remarks>
    /// <para>Purpose: One place for the dropped case.</para>
    /// <para>When to use: When a choice is refused.</para>
    /// <para>Expected outcome: Not applied, with one drop reason and the state unchanged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match, unchanged.</param>
    /// <param name="reason">The reason.</param>
    public static ReplyChoiceResult Dropped(MatchState state, string reason) => new(state, false, [reason]);
}
