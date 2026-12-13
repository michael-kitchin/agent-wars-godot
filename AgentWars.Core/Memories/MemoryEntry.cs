using System.Collections.Immutable;

namespace AgentWars.Core.Memories;

/// <summary>One note that a commander keeps for itself.</summary>
/// <remarks>
/// <para>Purpose: Lets a commander carry facts between turns, with an optional expiry or a recurring reminder.</para>
/// <para>When to use: By the memory tools, the briefing injection and the match file.</para>
/// <para>Expected outcome: A note with its key, text and tier, and the turns that govern its expiry and its reminders.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Key">The key of the note, unique for the seat.</param>
/// <param name="Content">The text of the note.</param>
/// <param name="Tier">How long the note is kept.</param>
/// <param name="CreatedTurn">The turn on which the note was stored.</param>
public sealed record MemoryEntry(string Key, string Content, MemoryTier Tier, int CreatedTurn)
{
    /// <summary>The turn on which the note is deleted.</summary>
    /// <remarks>
    /// <para>Purpose: Expiry removes the note when this turn arrives.</para>
    /// <para>When to use: When notes expire at the start of a consultation.</para>
    /// <para>Expected outcome: A turn number, or null for a note that does not expire.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? ExpiresTurn { get; init; }

    /// <summary>How many turns pass between reminders of a recurring note.</summary>
    /// <remarks>
    /// <para>Purpose: Computes the next trigger.</para>
    /// <para>When to use: When a recurring note triggers.</para>
    /// <para>Expected outcome: A positive count, or null for a note that does not recur.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? RecurringInterval { get; init; }

    /// <summary>The next turn on which a recurring note triggers.</summary>
    /// <remarks>
    /// <para>Purpose: Compared with the current turn at the start of a consultation.</para>
    /// <para>When to use: When a recurring note is checked.</para>
    /// <para>Expected outcome: A turn number, or null for a note that does not recur.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? NextTriggerTurn { get; init; }

    /// <summary>The last turn on which a recurring note triggered.</summary>
    /// <remarks>
    /// <para>Purpose: The briefing shows a note once for each turn.</para>
    /// <para>When to use: When the triggered notes are listed.</para>
    /// <para>Expected outcome: A turn number, or null if it never triggered.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public int? LastTriggeredTurn { get; init; }

    /// <summary>The tags that the commander gave the note.</summary>
    /// <remarks>
    /// <para>Purpose: The memory tools filter by tag.</para>
    /// <para>When to use: When notes are listed or searched.</para>
    /// <para>Expected outcome: Text tags in the order they were given, or none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<string> Tags { get; init; } = [];
}
