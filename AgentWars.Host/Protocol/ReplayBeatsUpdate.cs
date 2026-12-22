using System.Collections.Immutable;

namespace AgentWars.Host.Protocol;

/// <summary>Answers a <see cref="ReplayBeatsRequest"/>.</summary>
/// <remarks>
/// <para>Purpose: Lists the beats of the open battle that a replay can show, or says why none can be shown.</para>
/// <para>When to use: Sent only to the client that asked.</para>
/// <para>Expected outcome: Carries the request number. With <see cref="Failed"/> or a <see cref="Refusal"/>, the list is empty. An empty list with neither means the battle has no recorded beat yet.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Request">The number of the request that this answers.</param>
/// <param name="Battle">The id of the battle that was asked for.</param>
/// <param name="Beats">The beats that have a frame, lowest first. The list can have gaps.</param>
public sealed record ReplayBeatsUpdate(int Request, string Battle, ImmutableArray<int> Beats) : HostMessage
{
    /// <summary>Gets a value saying that the host could not read the beats.</summary>
    /// <remarks>
    /// <para>Purpose: A failed read still answers, so the client never waits.</para>
    /// <para>When to use: By the host.</para>
    /// <para>Expected outcome: False for an answer with beats.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool Failed { get; init; }

    /// <summary>Gets the sentence for the player when the host refused the request.</summary>
    /// <remarks>
    /// <para>Purpose: Says why, with the request's number.</para>
    /// <para>When to use: By the host.</para>
    /// <para>Expected outcome: Null when the request was served.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Refusal { get; init; }
}
