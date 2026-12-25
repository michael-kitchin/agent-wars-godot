using System.Collections.Immutable;
using AgentWars.Core.Edits;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Production;
using AgentWars.Core.State;

namespace AgentWars.Presentation.Build;

/// <summary>The template changes and edits of the multi-hex popup.</summary>
/// <remarks>
/// <para>Purpose: A control changes the template, and the template is then written to every selected hex, as one <see cref="SetQueueEdit"/> for each. Each hex gets only the entries that it can build (<see cref="ForHex"/>), and the host still checks every one.</para>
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

    /// <summary>Cuts a template down to the entries that one hex can build.</summary>
    /// <remarks>
    /// <para>Purpose: A selection mixes hexes that can build a type with hexes that cannot, and sending a type to one that cannot would only bring a refusal. This is the reference's <c>filterTemplateForBuildHex</c>.</para>
    /// <para>When to use: By <see cref="Apply"/>, for each hex.</para>
    /// <para>Expected outcome: The entries that the hex can build, in order and with their counts, and empty when it can build none. At a seaport without sea access whose queue holds ships, the naval entries stay, because the host needs them to keep the queued ships. A batch does not report the refusal of those rows.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when the map or the state is null.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The seat's planning state.</param>
    /// <param name="hex">The hex.</param>
    /// <param name="template">The template.</param>
    public static ImmutableArray<QueueEntry> ForHex(GameMap map, MatchState state, HexCell hex, ImmutableArray<QueueEntry> template)
    {
        ImmutableArray<QueueItem> available = BuildRules.AvailableItems(map, state, hex);
        bool keepsShips = BuildRules.NavalBlockedBySeaAccess(map, state, hex)
            && state.Production.GetValueOrDefault(hex) is { } production
            && production.Queue.Any(entry => entry.Item == QueueItem.Naval);
        return [.. template.Where(entry => available.Contains(entry.Item) || (keepsShips && entry.Item == QueueItem.Naval))];
    }

    /// <summary>Makes the edits that write a template onto hexes.</summary>
    /// <remarks>
    /// <para>Purpose: One edit for each hex, so that the host applies each on its own and one refusal leaves the others.</para>
    /// <para>When to use: After every change, and with one hex when it joins the selection.</para>
    /// <para>Expected outcome: One edit for each hex, in order, with the entries that the hex can build.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when an argument is null.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="state">The seat's planning state.</param>
    /// <param name="hexes">The hexes.</param>
    /// <param name="template">The template.</param>
    public static ImmutableArray<SeatEdit> Apply(GameMap map, MatchState state, IEnumerable<HexCell> hexes, ImmutableArray<QueueEntry> template)
    {
        ArgumentNullException.ThrowIfNull(hexes);
        return [.. hexes.Select(hex => (SeatEdit)new SetQueueEdit(hex, ForHex(map, state, hex, template)))];
    }

    /// <summary>Makes the edits that set Keep building on the selected hexes.</summary>
    /// <remarks>
    /// <para>Purpose: The multi-hex box. The popup already implies that not every hex builds every type, so when the box is ticked a hex whose queue the template leaves empty is passed over, and the host never answers "Keep building requires at least one queued unit." for it. The single-hex popup still sends its edit and shows that refusal, and the host still checks every edit.</para>
    /// <para>When to use: When it changes.</para>
    /// <para>Expected outcome: Ticked, one edit for each hex of <see cref="MultiBuildModel.KeepableHexes"/>, in order, and none when there is none. Cleared, one edit for each selected hex.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> when the model is null.</para>
    /// </remarks>
    /// <param name="model">The popup's model.</param>
    /// <param name="keepBuilding">Whether it is ticked.</param>
    public static ImmutableArray<SeatEdit> Keep(MultiBuildModel model, bool keepBuilding)
    {
        ArgumentNullException.ThrowIfNull(model);
        return [.. (keepBuilding ? model.KeepableHexes : model.Hexes).Select(hex => (SeatEdit)new KeepBuildingEdit(hex, keepBuilding))];
    }
}
