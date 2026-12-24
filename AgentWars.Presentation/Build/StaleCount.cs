using System.Collections.Immutable;
using AgentWars.Core.Edits;
using AgentWars.Core.Production;

namespace AgentWars.Presentation.Build;

/// <summary>Applies a count from a build popup to the newest queue, which may differ from the queue the popup was drawn from.</summary>
/// <remarks>
/// <para>Purpose: A count field sends its count when it loses focus, and it loses focus when its popup is drawn again, after another change in the popup or a new view. The popup's own queue is then out of date, and a count applied to it would undo the change that drew the popup again.</para>
/// <para>When to use: For the count of a build popup or a multi-hex build popup.</para>
/// <para>Expected outcome: The newest queue with the count in the row, or nothing when that row may now be another: when it builds something else, holds another count, or a row was removed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class StaleCount
{
    /// <summary>Applies a count from a single hex's popup.</summary>
    /// <remarks>
    /// <para>Purpose: The edit replaces the whole queue, so it is built from the newest queue.</para>
    /// <para>When to use: When a build popup's count field sends.</para>
    /// <para>Expected outcome: The edit, or null when the row may be another now (<see cref="SameRow"/>), the hex no longer builds, or the count is unchanged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="drawn">The model the popup was drawn from.</param>
    /// <param name="newest">The model of the newest state, or null when the hex no longer builds.</param>
    /// <param name="row">The row's index.</param>
    /// <param name="text">The count as typed.</param>
    public static SetQueueEdit? ForQueue(BuildPopupModel drawn, BuildPopupModel? newest, int row, string? text)
    {
        ArgumentNullException.ThrowIfNull(drawn);
        return newest is not null && SameRow([.. drawn.Rows.Select(entry => new QueueEntry(entry.Item, entry.Count))], [.. newest.Rows.Select(entry => new QueueEntry(entry.Item, entry.Count))], row)
            ? BuildQueueChange.SetCount(newest, row, text)
            : null;
    }

    /// <summary>Applies a count from the multi-hex popup to the newest template.</summary>
    /// <remarks>
    /// <para>Purpose: The template is written to every selected hex, so it is built from the newest template.</para>
    /// <para>When to use: When a multi-hex popup's count field sends.</para>
    /// <para>Expected outcome: The new template, or null when the row may be another now (<see cref="SameRow"/>) or the count is unchanged.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="drawn">The model the popup was drawn from.</param>
    /// <param name="newest">The newest template.</param>
    /// <param name="row">The row's index.</param>
    /// <param name="text">The count as typed.</param>
    public static ImmutableArray<QueueEntry>? ForTemplate(MultiBuildModel drawn, ImmutableArray<QueueEntry> newest, int row, string? text)
    {
        ArgumentNullException.ThrowIfNull(drawn);
        if (!SameRow(drawn.Template, newest, row))
        {
            return null;
        }

        ImmutableArray<QueueEntry> changed = MultiBuildChange.SetCount(newest, row, text);
        return changed.SequenceEqual(newest) ? null : changed;
    }

    /// <summary>Tells whether a row is surely the same row in both queues.</summary>
    /// <remarks>
    /// <para>Purpose: Rows have no identity of their own, so a row is taken as the same only when nothing was removed and it holds the same item and count. A removed row moves the later ones up, and the row at an index may then be another row of the same item.</para>
    /// <para>When to use: By <see cref="ForQueue"/> and <see cref="ForTemplate"/>.</para>
    /// <para>Expected outcome: True when the newest queue is no shorter and the row holds the same entry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="drawn">The queue the popup was drawn from.</param>
    /// <param name="newest">The newest queue.</param>
    /// <param name="row">The row's index.</param>
    private static bool SameRow(ImmutableArray<QueueEntry> drawn, ImmutableArray<QueueEntry> newest, int row) =>
        row >= 0 && row < drawn.Length && newest.Length >= drawn.Length && drawn[row] == newest[row];
}
