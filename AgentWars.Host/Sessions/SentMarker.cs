using AgentWars.Host.Protocol;

namespace AgentWars.Host.Sessions;

/// <summary>A mark in a connection's outgoing queue that is never sent.</summary>
/// <remarks>
/// <para>Purpose: Lets <see cref="ClientConnection.WaitSentAsync"/> know when the messages before it were written.</para>
/// <para>When to use: Only through <see cref="ClientConnection.WaitSentAsync"/>. It derives from the message base so that it can wait in the same queue, and it is not a registered message kind, so it can never be serialized.</para>
/// <para>Expected outcome: The writer completes <see cref="Written"/> instead of sending it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal sealed record SentMarker : HostMessage
{
    /// <summary>Completed when the writer reached the marker.</summary>
    public TaskCompletionSource Written { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
}
