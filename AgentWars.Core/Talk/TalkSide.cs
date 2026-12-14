using System.Collections.Immutable;
using AgentWars.Core.Diplomacy;

namespace AgentWars.Core.Talk;

/// <summary>One side as the diplomacy parts of a prompt show it.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>TalkPromptSide</c> of the reference.</para>
/// <para>When to use: By the Messages section and the talk prompt.</para>
/// <para>Expected outcome: The side's code and name, whether it is the reader's own, the turn it went out, the reader's stance toward it with its scores, and the record of the war with it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Code">The side's code.</param>
/// <param name="Label">The side's name.</param>
/// <param name="IsOwn">Whether it is the reader's own side.</param>
/// <param name="OutTurn">The turn on which it left the match, or null.</param>
/// <param name="Stance">The reader's stance toward it, or null.</param>
/// <param name="StanceReason">The reason that the reader gave for the stance.</param>
/// <param name="Trust">The trust score, or null when none was reported.</param>
/// <param name="Threat">The threat score, or null when none was reported.</param>
/// <param name="Record">The text of the combat record with that side, or null.</param>
public sealed record TalkSide(string Code, string Label, bool IsOwn, int? OutTurn, Stance? Stance, string? StanceReason, int? Trust, int? Threat, string? Record);

/// <summary>One message line of a thread.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>TalkPromptLine</c> of the reference.</para>
/// <para>When to use: By the thread text.</para>
/// <para>Expected outcome: The turn, who wrote it, its text, whether the reader has not seen it, and its number.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="TurnNumber">The turn on which the message was sent.</param>
/// <param name="FromOwnSide">Whether the reader wrote it.</param>
/// <param name="Text">The text.</param>
/// <param name="IsNew">Whether it was sent to the reader and the reader has not seen it.</param>
/// <param name="MessageId">The message's number.</param>
public sealed record TalkLine(int TurnNumber, bool FromOwnSide, string Text, bool IsNew, int MessageId);

/// <summary>The messages between the reader and one other side.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>TalkPromptThread</c> of the reference.</para>
/// <para>When to use: By the thread text.</para>
/// <para>Expected outcome: The other side's code and the last lines, oldest first.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="SideCode">The other side's code.</param>
/// <param name="Lines">The lines.</param>
public sealed record TalkThread(string SideCode, ImmutableArray<TalkLine> Lines);
