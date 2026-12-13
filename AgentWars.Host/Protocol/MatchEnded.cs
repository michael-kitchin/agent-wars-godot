using AgentWars.Core.Views;

namespace AgentWars.Host.Protocol;

/// <summary>Ends the match for one client and carries its final view.</summary>
/// <remarks>
/// <para>Purpose: Sent after the last turn instead of another planning view.</para>
/// <para>When to use: Once to each seated client when the match ends.</para>
/// <para>Expected outcome: The client's turn number is one past the last turn played.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="FinalView">The seat's own final view.</param>
public sealed record MatchEnded(MatchView FinalView) : HostMessage;
