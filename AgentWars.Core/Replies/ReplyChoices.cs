using System.Collections.Immutable;

namespace AgentWars.Core.Replies;

/// <summary>What applying the choices of a reply gave back.</summary>
/// <remarks>
/// <para>Purpose: The consultation lists every reason a part of the reply was refused, and counts the subscriptions it stored.</para>
/// <para>When to use: Returned by <see cref="ReplyApplication.ApplyChoices"/>.</para>
/// <para>Expected outcome: A value that never changes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="DropReasons">Every reason so far, in the reference's order: the reasons of reading, then the sides to spare, the operations and the posture.</param>
/// <param name="StoredSubscriptions">The number of event subscriptions stored.</param>
public sealed record ReplyChoices(ImmutableArray<string> DropReasons, int StoredSubscriptions);
