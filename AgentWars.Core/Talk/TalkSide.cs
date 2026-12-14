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
public sealed record TalkSide
{
    /// <summary>The side's code.</summary>
    /// <remarks>
    /// <para>Purpose: A reply names a side by it.</para>
    /// <para>When to use: In every text that names a side.</para>
    /// <para>Expected outcome: A code such as h1 or a2.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Code { get; init; }

    /// <summary>The side's name.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the commander who the code is.</para>
    /// <para>When to use: Beside the code.</para>
    /// <para>Expected outcome: The display name of the home region.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Label { get; init; }

    /// <summary>Whether it is the reader's own side.</summary>
    /// <remarks>
    /// <para>Purpose: The own side comes first in the table and has no stance.</para>
    /// <para>When to use: By the Sides table.</para>
    /// <para>Expected outcome: True for exactly one side.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool IsOwn { get; init; }

    /// <summary>The turn on which the side left the match.</summary>
    /// <remarks>
    /// <para>Purpose: Marks a side that nobody can write to any more.</para>
    /// <para>When to use: By the Sides table.</para>
    /// <para>Expected outcome: Null while the side plays.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? OutTurn { get; init; }

    /// <summary>The reader's stance toward the side.</summary>
    /// <remarks>
    /// <para>Purpose: Reminds the commander of its own view.</para>
    /// <para>When to use: By the Sides table and the stance lines.</para>
    /// <para>Expected outcome: Null when there is none, and for a side that the reader may not write to.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Stance? Stance { get; init; }

    /// <summary>The reason that the reader gave for the stance.</summary>
    /// <remarks>
    /// <para>Purpose: Reminds the commander why.</para>
    /// <para>When to use: Beside the stance.</para>
    /// <para>Expected outcome: Null without a stance.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? StanceReason { get; init; }

    /// <summary>The trust score.</summary>
    /// <remarks>
    /// <para>Purpose: Tells how far the reader believes the side.</para>
    /// <para>When to use: Beside the stance.</para>
    /// <para>Expected outcome: Null when none was reported.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? Trust { get; init; }

    /// <summary>The threat score.</summary>
    /// <remarks>
    /// <para>Purpose: Tells how dangerous the side is to the reader.</para>
    /// <para>When to use: Beside the stance.</para>
    /// <para>Expected outcome: Null when none was reported.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? Threat { get; init; }

    /// <summary>The text of the combat record with the side.</summary>
    /// <remarks>
    /// <para>Purpose: Shows what the side did, next to what it says.</para>
    /// <para>When to use: By the Sides table.</para>
    /// <para>Expected outcome: Null for the own side and when nothing is recorded.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? Record { get; init; }
}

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
