using System.Collections.Immutable;

namespace AgentWars.Presentation.Chat;

/// <summary>Everything the chat panel's control draws.</summary>
/// <remarks>
/// <para>Purpose: Lets the control take one argument and hold no rules.</para>
/// <para>When to use: Returned by <see cref="ChatPanelState.Content"/> and passed to the control.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record ChatPanelContent
{
    /// <summary>The tabs, in order.</summary>
    /// <remarks>
    /// <para>Purpose: The tab row.</para>
    /// <para>When to use: By the control.</para>
    /// <para>Expected outcome: Set, and empty when there are no tabs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<ChatTab> Tabs { get; init; }

    /// <summary>The chosen tab, or null when there are no tabs.</summary>
    /// <remarks>
    /// <para>Purpose: Marks the tab and says where an edit or a send goes.</para>
    /// <para>When to use: By the control.</para>
    /// <para>Expected outcome: Set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ChatTabKey? Chosen { get; init; }

    /// <summary>The chosen tab's history.</summary>
    /// <remarks>
    /// <para>Purpose: Drawn above the staged lines when the panel is unfolded.</para>
    /// <para>When to use: By the control.</para>
    /// <para>Expected outcome: Set, and empty for an empty tab.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<ChatTurnGroup> History { get; init; }

    /// <summary>The staged lines.</summary>
    /// <remarks>
    /// <para>Purpose: Every draft of the viewer, whatever the tab.</para>
    /// <para>When to use: By the control.</para>
    /// <para>Expected outcome: Set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required ImmutableArray<ChatStagedRow> Staged { get; init; }

    /// <summary>Whether the viewer can send anything.</summary>
    /// <remarks>
    /// <para>Purpose: Otherwise the bar shows only the chevron and the title.</para>
    /// <para>When to use: By the control.</para>
    /// <para>Expected outcome: Set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool CanSend { get; init; }

    /// <summary>Whether the chosen tab can be written to.</summary>
    /// <remarks>
    /// <para>Purpose: Disables the field and the send button.</para>
    /// <para>When to use: By the control.</para>
    /// <para>Expected outcome: Set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool ChosenWritable { get; init; }

    /// <summary>Whether the seat is Ready.</summary>
    /// <remarks>
    /// <para>Purpose: The host refuses edits then, so staging, Edit and cancel are disabled.</para>
    /// <para>When to use: By the control.</para>
    /// <para>Expected outcome: Set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required bool IsReady { get; init; }

    /// <summary>Whether a message written now goes out with the next beat of a battle that the seat fights.</summary>
    /// <remarks>
    /// <para>Purpose: Words the caption and the tips with the delivery time.</para>
    /// <para>When to use: By the control.</para>
    /// <para>Expected outcome: False unless the seat is a party of the open battle.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool WithBeat { get; init; }

    /// <summary>The field's placeholder.</summary>
    /// <remarks>
    /// <para>Purpose: Names the chosen tab, or says that it is gone.</para>
    /// <para>When to use: By the control.</para>
    /// <para>Expected outcome: Set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public required string Placeholder { get; init; }
}
