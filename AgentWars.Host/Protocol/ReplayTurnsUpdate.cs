using System.Collections.Immutable;

namespace AgentWars.Host.Protocol;

/// <summary>Answers a <see cref="ReplayTurnsRequest"/>.</summary>
/// <remarks>
/// <para>Purpose: Lists the turns that a replay can show, or says why none can be shown.</para>
/// <para>When to use: Sent only to the client that asked.</para>
/// <para>Expected outcome: Carries the request number. With <see cref="Failed"/> or a <see cref="Refusal"/>, the list is empty.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Request">The number of the request that this answers.</param>
/// <param name="Turns">The strategic turns that have a frame, oldest first.</param>
public sealed record ReplayTurnsUpdate(int Request, ImmutableArray<int> Turns) : HostMessage
{
    /// <summary>Gets a value saying that the host could not read the turns.</summary>
    /// <remarks>
    /// <para>Purpose: A failed read still answers, so the client never waits.</para>
    /// <para>When to use: By the host.</para>
    /// <para>Expected outcome: False for an answer with turns.</para>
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
