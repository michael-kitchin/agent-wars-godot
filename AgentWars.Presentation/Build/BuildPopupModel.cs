using System.Collections.Immutable;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Production;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Text;
using AgentWars.Core.Units;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Tooltips;

namespace AgentWars.Presentation.Build;

/// <summary>What the build popup shows for one hex.</summary>
/// <remarks>
/// <para>Purpose: Ports the single-hex popup of <c>buildQueuePopup.ts</c>: the hex's code and name, its production, the queue's cost and length, why the queue is paused, the rows with their type lists, and Keep building. Costs and limits come from the core: <see cref="BuildRules"/>, <see cref="QueuePauseText"/> and <see cref="UnitCaps"/>.</para>
/// <para>When to use: Build one when the popup opens and again on each view that arrives.</para>
/// <para>Expected outcome: A model that the popup draws without deciding anything.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BuildPopupModel
{
    /// <summary>Makes a model from its parts.</summary>
    /// <remarks>
    /// <para>Purpose: <see cref="Create"/> reads the state.</para>
    /// <para>When to use: Only from <see cref="Create"/>.</para>
    /// <para>Expected outcome: A model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private BuildPopupModel()
    {
    }

    /// <summary>The hex.</summary>
    public HexCell Cell { get; private init; }

    /// <summary>The hex's code for commanders, or null.</summary>
    public string? Code { get; private init; }

    /// <summary>The line that names the place, or null.</summary>
    public string? Naming { get; private init; }

    /// <summary>The place's caption as runs, with the flag code of each country, as the hex tooltip names it.</summary>
    public ImmutableArray<TipRun> NamingRuns { get; private init; } = [];

    /// <summary>The atlas that picks the flag of each run of <see cref="NamingRuns"/>.</summary>
    public FlagAtlas? Flags { get; private init; }

    /// <summary>The tier of units the hex produces, "Basic" or "Advanced", or null when the tech bonus is off or the hex makes no units.</summary>
    public string? TechText { get; private init; }

    /// <summary>The icon of <see cref="TechText"/>.</summary>
    public TipIcon? TechIcon { get; private init; }

    /// <summary>The production line, such as the mark, the points and "/ turn", or "(none)".</summary>
    public string ProductionText { get; private init; } = string.Empty;

    /// <summary>The queue line: "(none)", or the cost, a slash and the turns.</summary>
    public string QueueText { get; private init; } = string.Empty;

    /// <summary>The paused note, or null when the queue is not paused or the hex is not the seat's.</summary>
    public string? PausedNote { get; private init; }

    /// <summary>Whether the seat controls the hex. Only then the queue can be edited.</summary>
    public bool Controlled { get; private init; }

    /// <summary>Why the hex cannot build, or null while it can. Shown in place of the queue.</summary>
    public string? NoBuildReason { get; private init; }

    /// <summary>The rows of the queue.</summary>
    public ImmutableArray<BuildRow> Rows { get; private init; } = [];

    /// <summary>The items a new row may start as, with the first one used for a row that is added.</summary>
    public ImmutableArray<QueueItem> Available { get; private init; } = [];

    /// <summary>Whether Keep building is ticked.</summary>
    public bool KeepBuilding { get; private init; }

    /// <summary>Whether Keep building can be ticked: a queue has a row, or the hex already keeps building.</summary>
    public bool KeepEnabled { get; private init; }

    /// <summary>Whether the queue section shows: the seat controls a hex that can build.</summary>
    public bool ShowsQueue => Controlled && NoBuildReason is null;

    /// <summary>Builds the model of a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the seat's planning state for the hex.</para>
    /// <para>When to use: When the popup opens and when a new view arrives.</para>
    /// <para>Expected outcome: The model, or null for an observer, a hex off the map, or a seat that is knocked out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The seat's planning state.</param>
    /// <param name="viewer">The viewing seat, or null for an observer.</param>
    /// <param name="cell">The hex.</param>
    /// <param name="code">The hex's code, or null.</param>
    /// <param name="naming">The line that names the place, or null.</param>
    public static BuildPopupModel? Create(GameMap map, MatchState state, SeatId? viewer, HexCell cell, string? code, string? naming)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        if (viewer is not { } seat || !map.Hexes.TryGetValue(cell, out StrategicHex? strategic) || state.Seats.FirstOrDefault(candidate => candidate.Id == seat)?.Knockout is not null)
        {
            return null;
        }

        HexInfrastructure infra = state.Infrastructure.GetValueOrDefault(cell);
        HexProduction production = state.Production.GetValueOrDefault(cell) ?? new HexProduction([], 0, null);
        ImmutableArray<QueueEntry> queue = production.Queue.IsDefault ? [] : production.Queue;
        bool controlled = state.Control.TryGetValue(cell, out Owner controller) && controller == Owner.Of(seat);
        ImmutableArray<QueueItem> available = BuildRules.AvailableItems(map, state, cell);
        MapRules rules = map.Profile.Rules;
        int capacity = infra.UrbanCells;
        string queueText = "(none)";
        if (!queue.IsEmpty)
        {
            int? turns = QueueMath.Turns(rules, state.Settings, queue, production.StoredPoints, capacity);
            string shown = turns is { } count ? count.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) : "?";
            queueText = $"{BuildPopupTexts.Production(QueueMath.TotalCost(rules, state.Settings, queue))} / {shown} {(turns == 1 ? "turn" : "turns")}";
        }

        bool? tech = state.Settings.Bonuses.Tech != BonusLevel.Off && strategic.Infrastructure.UrbanCells > 0 ? strategic.Infrastructure.UrbanCells >= rules.AdvancedMinUrbanCells : null;
        return new BuildPopupModel
        {
            Cell = cell,
            Code = code,
            Naming = naming,
            NamingRuns = SelectionPlace.Runs(map, cell),
            Flags = FlagAtlas.For(map),
            TechText = tech is null ? null : tech.Value ? "Advanced" : "Basic",
            TechIcon = tech is null ? null : tech.Value ? TipIcon.TechAdvanced : TipIcon.TechBasic,
            ProductionText = capacity > 0 ? $"{BuildPopupTexts.Production(capacity)} / turn" : "(none)",
            QueueText = queueText,
            PausedNote = controlled ? PausedNoteOf(map, state, seat, cell, strategic, production, queue) : null,
            Controlled = controlled,
            NoBuildReason = available.IsEmpty ? BuildQueueMessages.NoProduction : null,
            Available = available,
            Rows = [.. queue.Select((entry, index) => new BuildRow(index, entry.Item, entry.Count, available.Contains(entry.Item) ? available : [entry.Item, .. available]))],
            KeepBuilding = production.KeepBuilding is not null,
            KeepEnabled = !queue.IsEmpty || production.KeepBuilding is not null,
        };
    }

    /// <summary>Writes the note that says why a queue is paused.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>formatQueuePausedNote</c> with the reasons of <see cref="QueuePauseText"/>.</para>
    /// <para>When to use: By <see cref="Create"/> for a hex the seat controls.</para>
    /// <para>Expected outcome: "Queue paused: ..." or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The planning state.</param>
    /// <param name="seat">The seat.</param>
    /// <param name="cell">The hex.</param>
    /// <param name="strategic">The hex's map data.</param>
    /// <param name="production">The hex's production.</param>
    /// <param name="queue">The queue.</param>
    private static string? PausedNoteOf(GameMap map, MatchState state, SeatId seat, HexCell cell, StrategicHex strategic, HexProduction production, ImmutableArray<QueueEntry> queue)
    {
        if (state.Infrastructure.GetValueOrDefault(cell).UrbanCells <= 0)
        {
            return null;
        }

        UnitCaps caps = UnitCaps.ForSize(state.Settings.Size);
        HashSet<QueueItem> maxed = [];
        foreach (QueueItem item in Enum.GetValues<QueueItem>())
        {
            if (BuildRules.UnitTypeOf(item) is { } type && state.Units.Count(unit => unit.Owner.Seat == seat && !unit.IsMercenary && unit.Type == type) >= caps.For(type))
            {
                maxed.Add(item);
            }
        }

        QueueItem? next = queue.IsEmpty ? production.KeepBuilding : queue[0].Item;
        int fortifiable = strategic.Role == HexRole.NeutralBorder ? 0 : Fortifications.FortifiableCells(map, state, cell).Length;
        ImmutableArray<QueuePauseReason> reasons = QueuePauseText.Reasons(BuildRules.IsBuildable(state, seat, cell), next, fortifiable, maxed);
        if (reasons.IsEmpty)
        {
            return null;
        }

        QueuePauseReason[] order = [QueuePauseReason.Occupation, QueuePauseReason.AllCellsFortified, QueuePauseReason.UnitCap];
        return $"Queue paused: {ProseList.WithSerialComma(order.Where(reasons.Contains).Select(QueuePauseText.Of))}.";
    }
}
