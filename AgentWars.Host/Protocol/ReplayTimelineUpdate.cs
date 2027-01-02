using System.Collections.Immutable;
using AgentWars.Core.Timelines;

namespace AgentWars.Host.Protocol;

/// <summary>Answers a <see cref="ReplayTimelineRequest"/>.</summary>
/// <remarks>
/// <para>Purpose: Lists the steps of a playback as runs, which keep a long history within one line, or says why none can be shown.</para>
/// <para>When to use: Sent only to the client that asked.</para>
/// <para>Expected outcome: Carries the request number. With <see cref="Failed"/> or a <see cref="Refusal"/>, the list is empty. The list is whole or refused, and never cut.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Request">The number of the request that this answers.</param>
/// <param name="Runs">The steps in order, unpacked with <see cref="TimelineRuns.Unpack"/>.</param>
public sealed record ReplayTimelineUpdate(int Request, ImmutableArray<TimelineRun> Runs) : HostMessage
{
    /// <summary>Gets a value saying that the host could not read the steps.</summary>
    /// <remarks>
    /// <para>Purpose: A failed read still answers, so the client never waits.</para>
    /// <para>When to use: By the host.</para>
    /// <para>Expected outcome: False for an answer with steps.</para>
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
