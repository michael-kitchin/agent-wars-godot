using System.Collections.Immutable;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Seats;

namespace AgentWars.Presentation.Commanders;

/// <summary>The tool groups of the Commanders tab.</summary>
/// <remarks>
/// <para>Purpose: Holds which groups are on, whether Events is on, and the uses that each commander reported in its present consult. The cells are the groups of the registry and, last, Events.</para>
/// <para>When to use: One for each match, changed when a cell is pressed or a commander reports.</para>
/// <para>Expected outcome: An immutable value. All groups and Events start on, and none is locked.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record ToolGroupsModel
{
    /// <summary>The id of the last cell, which decides when commanders are consulted.</summary>
    public const string EventsId = "events";

    /// <summary>The model at the start of a match.</summary>
    public static ToolGroupsModel Start { get; } = new();

    /// <summary>The ids of the groups that are off.</summary>
    public ImmutableHashSet<string> Off { get; init; } = ImmutableHashSet<string>.Empty.WithComparer(StringComparer.Ordinal);

    /// <summary>The uses of each commander in its present consult, by group.</summary>
    public ImmutableDictionary<SeatId, ImmutableDictionary<string, int>> Seen { get; init; } = ImmutableDictionary<SeatId, ImmutableDictionary<string, int>>.Empty;

    /// <summary>Whether a consultation follows events, instead of every turn.</summary>
    public bool EventsOn => !Off.Contains(EventsId);

    /// <summary>The ids of the groups that are on, without Events.</summary>
    public ImmutableArray<string> Groups => [.. ToolGroups.Registry.Select(group => group.Id).Where(id => !Off.Contains(id))];

    /// <summary>The cells in the order that they are drawn.</summary>
    public ImmutableArray<ToolCell> Cells => [.. ToolGroups.Registry.Select(group => new ToolCell(group.Id, group.Label, Sum(group.Id), !Off.Contains(group.Id))), new ToolCell(EventsId, "Events", Sum(EventsId), EventsOn)];

    /// <summary>Switches a group, or Events.</summary>
    /// <remarks>
    /// <para>Purpose: Pressing a count turns that group on or off.</para>
    /// <para>When to use: When a cell is pressed.</para>
    /// <para>Expected outcome: The group is on if it was off and off if it was on. An unknown id changes nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="id">The group's id, or <see cref="EventsId"/>.</param>
    /// <returns>The new model.</returns>
    public ToolGroupsModel Toggle(string id)
    {
        ArgumentNullException.ThrowIfNull(id);
        if (!string.Equals(id, EventsId, StringComparison.Ordinal) && ToolGroups.Registry.All(group => !string.Equals(group.Id, id, StringComparison.Ordinal)))
        {
            return this;
        }

        ImmutableHashSet<string> removed = Off.Remove(id);
        return this with { Off = ReferenceEquals(removed, Off) ? Off.Add(id) : removed };
    }

    /// <summary>Takes the uses that a commander reported.</summary>
    /// <remarks>
    /// <para>Purpose: The cell's count is the sum of the latest report of every commander, which the host resets when a consult starts.</para>
    /// <para>When to use: When a report of a commander arrives.</para>
    /// <para>Expected outcome: The same model when the counts did not change.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The commander's seat.</param>
    /// <param name="counts">Its uses by group.</param>
    /// <returns>The new model.</returns>
    public ToolGroupsModel Counted(SeatId seat, ImmutableDictionary<string, int> counts)
    {
        ArgumentNullException.ThrowIfNull(counts);
        if (Seen.TryGetValue(seat, out ImmutableDictionary<string, int>? known) && known.Count == counts.Count && counts.All(pair => known.TryGetValue(pair.Key, out int value) && value == pair.Value))
        {
            return this;
        }

        return this with { Seen = Seen.SetItem(seat, counts) };
    }

    /// <summary>Sums the uses of one group over the commanders.</summary>
    /// <remarks>
    /// <para>Purpose: A group that nobody used counts 0.</para>
    /// <para>When to use: When the cells are made.</para>
    /// <para>Expected outcome: The sum.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="id">The group's id.</param>
    private int Sum(string id) => Seen.Values.Sum(counts => counts.GetValueOrDefault(id));
}
