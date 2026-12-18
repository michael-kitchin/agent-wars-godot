using System.Collections.Immutable;

namespace AgentWars.Host.Protocol;

/// <summary>Messages that a client may read, sent apart from its view.</summary>
/// <remarks>
/// <para>Purpose: The view is sent again after every edit and must stay small, so the messages come in their own parts. A line has no message number and no seen mark, because both would tell a player something that is hidden.</para>
/// <para>When to use: Sent by the host after a view, to a client that has a role, when it has lines it has not had.</para>
/// <para>Expected outcome: A restart holds the first part of the whole history that the client may read, so the client replaces what it had. The parts after it, and every update without a restart, hold lines to add after the lines it already has. A part holds at most 200 lines.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="IsRestart">True on the first part of a history, which replaces what the client had.</param>
/// <param name="Messages">The lines, oldest first.</param>
public sealed record MessagesUpdate(bool IsRestart, ImmutableArray<MessageLine> Messages) : HostMessage
{
    /// <summary>The most lines in one part.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps one message under the size limit of the wire, and tells a client that a shorter part ends the history.</para>
    /// <para>When to use: When a history or new lines are cut into parts, and when a client reads them.</para>
    /// <para>Expected outcome: 200.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const int PartSize = 200;
}
