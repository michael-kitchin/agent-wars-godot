using AgentWars.Core.Timelines;

namespace AgentWars.Host.Protocol;

/// <summary>Asks for one step of the match's playback timeline.</summary>
/// <remarks>
/// <para>Purpose: Gives a playback one picture.</para>
/// <para>When to use: Sent by a seated client or an observer, for a step of the list that a <see cref="ReplayTimelineUpdate"/> gave.</para>
/// <para>Expected outcome: A <see cref="ReplayStepUpdate"/> with the same request number. A step that is not in the client's timeline is refused.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Request">The number that the client counts up, returned in the answer.</param>
/// <param name="Step">The turn or beat.</param>
public sealed record ReplayStepRequest(int Request, TimelineStep Step) : ClientMessage;
