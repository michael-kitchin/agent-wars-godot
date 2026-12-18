using System.Collections.Immutable;
using AgentWars.Core.Seats;

namespace AgentWars.Presentation.Chat;

/// <summary>One line of the history, ready to draw.</summary>
/// <remarks>
/// <para>Purpose: Holds names, shown text and the viewer's own mark, so the control only draws.</para>
/// <para>When to use: In <see cref="ChatTurnGroup.Rows"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record ChatRow
{
    /// <summary>The sender.</summary>
    /// <remarks>
    /// <para>Purpose: Its flag is drawn.</para>
    /// <para>When to use: By the control.</para>
    /// <para>Expected outcome: Set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required SeatId FromSeat { get; init; }

    /// <summary>The sender's name.</summary>
    /// <remarks>
    /// <para>Purpose: Shown beside the flag.</para>
    /// <para>When to use: By the control.</para>
    /// <para>Expected outcome: Set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string FromName { get; init; }

    /// <summary>The recipient, or null for Public.</summary>
    /// <remarks>
    /// <para>Purpose: Its flag is drawn, and Public has none.</para>
    /// <para>When to use: By the control.</para>
    /// <para>Expected outcome: Set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required SeatId? ToSeat { get; init; }

    /// <summary>The recipient's name, or "Public".</summary>
    /// <remarks>
    /// <para>Purpose: Shown after the arrow.</para>
    /// <para>When to use: By the control.</para>
    /// <para>Expected outcome: Set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string ToName { get; init; }

    /// <summary>The text to show, with side codes replaced by names.</summary>
    /// <remarks>
    /// <para>Purpose: Texts name sides by codes.</para>
    /// <para>When to use: By the control, as plain text.</para>
    /// <para>Expected outcome: Set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Text { get; init; }

    /// <summary>The text as sent, when it differs from <see cref="Text"/>.</summary>
    /// <remarks>
    /// <para>Purpose: Becomes the tip of a changed row.</para>
    /// <para>When to use: By the control.</para>
    /// <para>Expected outcome: Null when nothing was replaced.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string? OriginalText { get; init; }

    /// <summary>Whether the viewer wrote the line.</summary>
    /// <remarks>
    /// <para>Purpose: The viewer's own rows are semibold.</para>
    /// <para>When to use: By the control.</para>
    /// <para>Expected outcome: Set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool IsOwn { get; init; }

    /// <summary>Whether the line was written during a tactical battle.</summary>
    /// <remarks>
    /// <para>Purpose: The control marks it right after the recipient's name.</para>
    /// <para>When to use: By the control.</para>
    /// <para>Expected outcome: False for a line of a turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool InBattle { get; init; }
}

/// <summary>The rows of one turn.</summary>
/// <remarks>
/// <para>Purpose: The history is grouped by turn under a heading.</para>
/// <para>When to use: Returned by <see cref="ChatPanelState.History"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="TurnNumber">The turn.</param>
/// <param name="Heading">The heading, "Turn N".</param>
/// <param name="Rows">The rows of the turn, in the order the panel shows them.</param>
public sealed record ChatTurnGroup(int TurnNumber, string Heading, ImmutableArray<ChatRow> Rows);

/// <summary>One unsent draft, ready to draw.</summary>
/// <remarks>
/// <para>Purpose: The staged lines above the bar show every draft of the viewer.</para>
/// <para>When to use: Returned by <see cref="ChatPanelState.Staged"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record ChatStagedRow
{
    /// <summary>The tab that the draft is addressed to.</summary>
    /// <remarks>
    /// <para>Purpose: Edit and cancel name the draft by it.</para>
    /// <para>When to use: By the control's events.</para>
    /// <para>Expected outcome: Set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ChatTabKey Tab { get; init; }

    /// <summary>The viewer's seat.</summary>
    /// <remarks>
    /// <para>Purpose: Its flag is drawn.</para>
    /// <para>When to use: By the control.</para>
    /// <para>Expected outcome: Set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required SeatId FromSeat { get; init; }

    /// <summary>The viewer's name.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's chat names the viewer, not "You".</para>
    /// <para>When to use: By the control.</para>
    /// <para>Expected outcome: Set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string FromName { get; init; }

    /// <summary>The recipient's name, or "Public".</summary>
    /// <remarks>
    /// <para>Purpose: Shown after the arrow.</para>
    /// <para>When to use: By the control.</para>
    /// <para>Expected outcome: Set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string ToName { get; init; }

    /// <summary>The draft's text.</summary>
    /// <remarks>
    /// <para>Purpose: Cut with an ellipsis by the control.</para>
    /// <para>When to use: By the control.</para>
    /// <para>Expected outcome: Set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Text { get; init; }

    /// <summary>The whole line, for the tip.</summary>
    /// <remarks>
    /// <para>Purpose: A cut row still shows its full text.</para>
    /// <para>When to use: By the control.</para>
    /// <para>Expected outcome: "{from} → {to}: {text}".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string FullLine { get; init; }
}
