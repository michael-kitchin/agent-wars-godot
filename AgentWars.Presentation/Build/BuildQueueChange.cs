using System.Collections.Immutable;
using AgentWars.Core.Edits;
using AgentWars.Core.Production;

namespace AgentWars.Presentation.Build;

/// <summary>The edits that a build popup's controls make.</summary>
/// <remarks>
/// <para>Purpose: Each control of the single-hex popup is a whole new queue for the host: <see cref="SetQueueEdit"/> for rows and <see cref="KeepBuildingEdit"/> for the box. The host checks every one with <see cref="BuildQueueEdits"/>.</para>
/// <para>When to use: When a row is added, changed or removed, or Keep building is ticked.</para>
/// <para>Expected outcome: The edit for the host, or null when the control changes nothing.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class BuildQueueChange
{
    /// <summary>Adds a row that starts as the first item the hex can build, with a count of 1.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's add button.</para>
    /// <para>When to use: When the add control is pressed.</para>
    /// <para>Expected outcome: The queue with a new last row, or null when the hex can build nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The popup's model.</param>
    public static SetQueueEdit? Add(BuildPopupModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return model.Available.IsEmpty ? null : Replace(model, [.. Entries(model), new QueueEntry(model.Available[0], BuildRules.MinEntryCount)]);
    }

    /// <summary>Changes what a row builds.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's type list.</para>
    /// <para>When to use: When a row's list changes.</para>
    /// <para>Expected outcome: The queue with the row's item replaced, or null when the item is the same.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The popup's model.</param>
    /// <param name="row">The row's index.</param>
    /// <param name="item">The chosen item.</param>
    public static SetQueueEdit? SetItem(BuildPopupModel model, int row, QueueItem item)
    {
        ArgumentNullException.ThrowIfNull(model);
        return model.Rows[row].Item == item ? null : Change(model, row, entry => entry with { Item = item });
    }

    /// <summary>Changes how many a row builds.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's count field, which is corrected to 1 to 99 first.</para>
    /// <para>When to use: When a count field changes.</para>
    /// <para>Expected outcome: The queue with the row's count replaced, or null when the count is the same.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The popup's model.</param>
    /// <param name="row">The row's index.</param>
    /// <param name="text">What the field holds.</param>
    public static SetQueueEdit? SetCount(BuildPopupModel model, int row, string? text)
    {
        ArgumentNullException.ThrowIfNull(model);
        int count = int.Parse(BuildPopupTexts.SanitizeCount(text), System.Globalization.CultureInfo.InvariantCulture);
        return model.Rows[row].Count == count ? null : Change(model, row, entry => entry with { Count = count });
    }

    /// <summary>Removes a row.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's remove button.</para>
    /// <para>When to use: When a row's remove control is pressed.</para>
    /// <para>Expected outcome: The queue without the row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The popup's model.</param>
    /// <param name="row">The row's index.</param>
    public static SetQueueEdit Remove(BuildPopupModel model, int row)
    {
        ArgumentNullException.ThrowIfNull(model);
        return Replace(model, [.. Entries(model).Where((_, index) => index != row)]);
    }

    /// <summary>Ticks or clears Keep building.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's box.</para>
    /// <para>When to use: When the box changes.</para>
    /// <para>Expected outcome: The edit for the hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The popup's model.</param>
    /// <param name="keepBuilding">Whether it is ticked.</param>
    public static KeepBuildingEdit Keep(BuildPopupModel model, bool keepBuilding)
    {
        ArgumentNullException.ThrowIfNull(model);
        return new KeepBuildingEdit(model.Cell, keepBuilding);
    }

    /// <summary>Lists the queue's entries.</summary>
    /// <remarks>
    /// <para>Purpose: The edits start from the queue on screen.</para>
    /// <para>When to use: By the edits above.</para>
    /// <para>Expected outcome: One entry for each row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The popup's model.</param>
    private static ImmutableArray<QueueEntry> Entries(BuildPopupModel model) => [.. model.Rows.Select(row => new QueueEntry(row.Item, row.Count))];

    /// <summary>Changes one entry.</summary>
    /// <remarks>
    /// <para>Purpose: Shared by the type and count edits.</para>
    /// <para>When to use: By <see cref="SetItem"/> and <see cref="SetCount"/>.</para>
    /// <para>Expected outcome: The queue with the entry changed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The popup's model.</param>
    /// <param name="row">The row's index.</param>
    /// <param name="change">The change.</param>
    private static SetQueueEdit Change(BuildPopupModel model, int row, Func<QueueEntry, QueueEntry> change) =>
        Replace(model, [.. Entries(model).Select((entry, index) => index == row ? change(entry) : entry)]);

    /// <summary>Makes the edit that replaces the queue.</summary>
    /// <remarks>
    /// <para>Purpose: One place builds the edit.</para>
    /// <para>When to use: By the edits above.</para>
    /// <para>Expected outcome: The edit.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The popup's model.</param>
    /// <param name="entries">The new queue.</param>
    private static SetQueueEdit Replace(BuildPopupModel model, ImmutableArray<QueueEntry> entries) => new(model.Cell, entries);
}
