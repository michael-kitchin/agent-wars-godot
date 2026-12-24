using System.Collections.Immutable;
using AgentWars.Core.Edits;
using AgentWars.Core.Geometry;
using AgentWars.Core.Production;

namespace AgentWars.Presentation.Build;

/// <summary>The template changes and edits of the multi-hex popup.</summary>
/// <remarks>
/// <para>Purpose: A control changes the template, and the template is then written to every selected hex, as one <see cref="SetQueueEdit"/> for each. The host skips the types that a hex cannot build and keeps the naval rows that a port without sea access already has.</para>
/// <para>When to use: When a control of the multi-hex popup changes, and when a hex joins the selection.</para>
/// <para>Expected outcome: A new template, and the edits that write it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class MultiBuildChange
{
    /// <summary>Takes the template from a hex's queue.</summary>
    /// <remarks>
    /// <para>Purpose: The template starts as the queue of the hex whose popup was open.</para>
    /// <para>When to use: When a second hex joins the selection.</para>
    /// <para>Expected outcome: The queue's entries.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The model of the seed hex's popup.</param>
    public static ImmutableArray<QueueEntry> Seed(BuildPopupModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return [.. model.Rows.Select(row => new QueueEntry(row.Item, row.Count))];
    }

    /// <summary>Adds a row that starts as the first item any hex can build, with a count of 1.</summary>
    /// <remarks>
    /// <para>Purpose: The reference's add control.</para>
    /// <para>When to use: When it is pressed.</para>
    /// <para>Expected outcome: The template with a new last row, or null when no hex can build anything.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The popup's model.</param>
    public static ImmutableArray<QueueEntry>? Add(MultiBuildModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return model.Union.IsEmpty ? null : [.. model.Template, new QueueEntry(model.Union[0], BuildRules.MinEntryCount)];
    }

    /// <summary>Changes the item of a row.</summary>
    /// <remarks>
    /// <para>Purpose: The row's type list.</para>
    /// <para>When to use: When it changes.</para>
    /// <para>Expected outcome: The template with the item replaced.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The popup's model.</param>
    /// <param name="row">The row's index.</param>
    /// <param name="item">The chosen item.</param>
    public static ImmutableArray<QueueEntry> SetItem(MultiBuildModel model, int row, QueueItem item)
    {
        ArgumentNullException.ThrowIfNull(model);
        return [.. model.Template.Select((entry, index) => index == row ? entry with { Item = item } : entry)];
    }

    /// <summary>Changes the count of a row.</summary>
    /// <remarks>
    /// <para>Purpose: The row's count field, corrected to 1 to 99.</para>
    /// <para>When to use: When it is entered.</para>
    /// <para>Expected outcome: The template with the count replaced.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The popup's model.</param>
    /// <param name="row">The row's index.</param>
    /// <param name="text">What the field holds.</param>
    public static ImmutableArray<QueueEntry> SetCount(MultiBuildModel model, int row, string? text)
    {
        ArgumentNullException.ThrowIfNull(model);
        return SetCount(model.Template, row, text);
    }

    /// <summary>Changes the count of a row of a template.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a count apply to a newer template than the popup's (<see cref="StaleCount"/>).</para>
    /// <para>When to use: By <see cref="SetCount(MultiBuildModel, int, string?)"/> and <see cref="StaleCount"/>.</para>
    /// <para>Expected outcome: The template with the count replaced.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="template">The template.</param>
    /// <param name="row">The row's index.</param>
    /// <param name="text">What the field holds.</param>
    public static ImmutableArray<QueueEntry> SetCount(ImmutableArray<QueueEntry> template, int row, string? text)
    {
        int count = int.Parse(BuildPopupTexts.SanitizeCount(text), System.Globalization.CultureInfo.InvariantCulture);
        return [.. template.Select((entry, index) => index == row ? entry with { Count = count } : entry)];
    }

    /// <summary>Removes a row.</summary>
    /// <remarks>
    /// <para>Purpose: The row's remove control.</para>
    /// <para>When to use: When it is pressed.</para>
    /// <para>Expected outcome: The template without the row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The popup's model.</param>
    /// <param name="row">The row's index.</param>
    public static ImmutableArray<QueueEntry> Remove(MultiBuildModel model, int row)
    {
        ArgumentNullException.ThrowIfNull(model);
        return [.. model.Template.Where((_, index) => index != row)];
    }

    /// <summary>Makes the edits that write a template onto hexes.</summary>
    /// <remarks>
    /// <para>Purpose: One edit for each hex, so that the host answers each separately and one refusal leaves the others.</para>
    /// <para>When to use: After every change, and with one hex when it joins the selection.</para>
    /// <para>Expected outcome: One edit for each hex, in order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hexes">The hexes.</param>
    /// <param name="template">The template.</param>
    public static ImmutableArray<SeatEdit> Apply(IEnumerable<HexCell> hexes, ImmutableArray<QueueEntry> template)
    {
        ArgumentNullException.ThrowIfNull(hexes);
        return [.. hexes.Select(hex => (SeatEdit)new SetQueueEdit(hex, template))];
    }

    /// <summary>Makes the edits that set Keep building on every selected hex.</summary>
    /// <remarks>
    /// <para>Purpose: The multi-hex box.</para>
    /// <para>When to use: When it changes.</para>
    /// <para>Expected outcome: One edit for each hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="model">The popup's model.</param>
    /// <param name="keepBuilding">Whether it is ticked.</param>
    public static ImmutableArray<SeatEdit> Keep(MultiBuildModel model, bool keepBuilding)
    {
        ArgumentNullException.ThrowIfNull(model);
        return [.. model.Hexes.Select(hex => (SeatEdit)new KeepBuildingEdit(hex, keepBuilding))];
    }
}
