using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Production;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Text;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Tooltips;

namespace AgentWars.Presentation.Build;

/// <summary>What the Build tab shows: a summary and one card for each build hex and hire-only hex.</summary>
/// <remarks>
/// <para>Purpose: Lists every queue the seat owns in one place. The numbers and texts come from the build popup's own model and from <see cref="SideTotals"/>, so the tab and the popup never disagree.</para>
/// <para>When to use: Each time a view arrives, for the Build tab.</para>
/// <para>Expected outcome: Build hexes sorted by production, highest first, then by hex code, and hire-only hexes after them by hex code. A seat that is knocked out or has no viewer gets an empty model.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class BuildTabModel
{
    /// <summary>The unit types of the meters, with their short names, in order.</summary>
    /// <remarks>
    /// <para>Purpose: Fixes the meters' order and labels in one place.</para>
    /// <para>When to use: When the summary is made.</para>
    /// <para>Expected outcome: Inf, Arm, Nav, Air and Msl, in that order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly (string Label, UnitType Type)[] MeterTypes =
    [
        ("Inf", UnitType.Infantry),
        ("Arm", UnitType.Armor),
        ("Nav", UnitType.Naval),
        ("Air", UnitType.Air),
        ("Msl", UnitType.Missile),
    ];

    /// <summary>Makes the model.</summary>
    /// <remarks>
    /// <para>Purpose: Fixes the summary and the rows.</para>
    /// <para>When to use: By <see cref="Create"/>.</para>
    /// <para>Expected outcome: An immutable model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="summary">The summary.</param>
    /// <param name="rows">The rows, in order.</param>
    private BuildTabModel(BuildTabSummary summary, ImmutableArray<BuildTabRow> rows)
    {
        Summary = summary;
        Rows = rows;
    }

    /// <summary>The summary block.</summary>
    /// <remarks>
    /// <para>Purpose: The readouts and meters.</para>
    /// <para>When to use: When the tab is drawn.</para>
    /// <para>Expected outcome: Text and meters for this seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BuildTabSummary Summary { get; }

    /// <summary>Every row: build hexes first, then hire-only hexes.</summary>
    /// <remarks>
    /// <para>Purpose: The tab's cards before any filter.</para>
    /// <para>When to use: By the tab's state and tests.</para>
    /// <para>Expected outcome: The rows in display order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<BuildTabRow> Rows { get; }

    /// <summary>The header's subtitle.</summary>
    /// <remarks>
    /// <para>Purpose: Counts the build hexes.</para>
    /// <para>When to use: In the console header while Build is open.</para>
    /// <para>Expected outcome: "{n} build hexes", or "1 build hex".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Subtitle
    {
        get
        {
            int count = Rows.Count(row => row.IsBuildHex);
            return string.Create(CultureInfo.InvariantCulture, $"{count} build {Counted.Word(count, "hex", "hexes")}");
        }
    }

    /// <summary>Whether the seat has no build hex and no hire hex.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the empty text.</para>
    /// <para>When to use: When the tab is drawn.</para>
    /// <para>Expected outcome: True when there are no rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsEmpty => Rows.IsEmpty;

    /// <summary>What the tab says when it is empty.</summary>
    /// <remarks>
    /// <para>Purpose: A knocked-out seat has no hexes.</para>
    /// <para>When to use: When <see cref="IsEmpty"/> holds.</para>
    /// <para>Expected outcome: A fixed sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string EmptyText = "You hold no build hexes.";

    /// <summary>What the tab says when the filter leaves no card.</summary>
    /// <remarks>
    /// <para>Purpose: A list emptied by a filter says so, rather than showing nothing.</para>
    /// <para>When to use: Through <see cref="Note"/>.</para>
    /// <para>Expected outcome: A fixed sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NoMatchText = "No hexes match.";

    /// <summary>Gives the muted line that stands in for an empty list.</summary>
    /// <remarks>
    /// <para>Purpose: One rule for both empty cases: a seat with no hexes, and a filter that matches none.</para>
    /// <para>When to use: When the tab is drawn.</para>
    /// <para>Expected outcome: <see cref="EmptyText"/> with no rows, <see cref="NoMatchText"/> when the filter shows none, and null when there are cards to show.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="filter">The chosen filter.</param>
    public string? Note(BuildTabFilter filter) => IsEmpty ? EmptyText : Shown(filter).IsEmpty ? NoMatchText : null;

    /// <summary>Builds the model for a seat's view.</summary>
    /// <remarks>
    /// <para>Purpose: Reads each build hex through <see cref="BuildPopupModel"/> and adds the hire-only hexes.</para>
    /// <para>When to use: Each time a view arrives.</para>
    /// <para>Expected outcome: The model, empty for a knocked-out seat or no viewer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The seat's planned state, with its codes.</param>
    /// <param name="view">The seat's view.</param>
    /// <param name="hireHexes">The hexes where the seat can hire.</param>
    public static BuildTabModel Create(HexTooltipContext context, MatchView view, IReadOnlySet<HexCell> hireHexes)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(hireHexes);
        BuildTabSummary summary = SummaryOf(context, view);
        if (context.Viewer is not { } seat || context.State.Seats.FirstOrDefault(candidate => candidate.Id == seat)?.Knockout is not null)
        {
            return new BuildTabModel(summary, []);
        }

        List<(BuildTabRow Row, int Capacity)> builds = [];
        foreach (HexCell cell in context.State.Control.Where(pair => pair.Value == Owner.Of(seat)).Select(pair => pair.Key))
        {
            if (BuildMarkers.IsBuildHex(context, cell) && RowOf(context, cell, hireHexes.Contains(cell)) is { } row)
            {
                builds.Add((row, context.State.Infrastructure.GetValueOrDefault(cell).UrbanCells));
            }
        }

        IEnumerable<BuildTabRow> sorted = builds.OrderByDescending(pair => pair.Capacity).ThenBy(pair => pair.Row.Code, StringComparer.Ordinal).Select(pair => pair.Row);
        IEnumerable<BuildTabRow> hireOnly = hireHexes
            .Where(cell => !BuildMarkers.IsBuildHex(context, cell))
            .Select(cell => HireOnlyRow(context, cell))
            .OrderBy(row => row.Code, StringComparer.Ordinal);
        return new BuildTabModel(summary, [.. sorted, .. hireOnly]);
    }

    /// <summary>Makes a model from a summary and rows that are already worked out.</summary>
    /// <remarks>
    /// <para>Purpose: Lets a test or a caller build a model with chosen rows.</para>
    /// <para>When to use: Rarely. <see cref="Create"/> is the way to read a view.</para>
    /// <para>Expected outcome: A model that holds the rows as given.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="summary">The summary.</param>
    /// <param name="rows">The rows, in display order.</param>
    public static BuildTabModel FromRows(BuildTabSummary summary, ImmutableArray<BuildTabRow> rows) => new(summary, rows);

    /// <summary>Counts the rows a filter shows.</summary>
    /// <remarks>
    /// <para>Purpose: The number on each filter button.</para>
    /// <para>When to use: When the filter row is drawn.</para>
    /// <para>Expected outcome: The length of <see cref="Shown"/>.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="filter">The filter.</param>
    public int Count(BuildTabFilter filter) => Shown(filter).Length;

    /// <summary>Lists the rows a filter shows.</summary>
    /// <remarks>
    /// <para>Purpose: All, Building, Paused and Idle show build hexes by kind, and Hire shows every row where the seat can hire. A hire-only hex shows only under Hire.</para>
    /// <para>When to use: When the cards are drawn.</para>
    /// <para>Expected outcome: The rows in display order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="filter">The filter.</param>
    public ImmutableArray<BuildTabRow> Shown(BuildTabFilter filter) => [.. Rows.Where(row => filter switch
    {
        BuildTabFilter.All => row.IsBuildHex,
        BuildTabFilter.Building => row.Kind == BuildRowKind.Building,
        BuildTabFilter.Paused => row.Kind == BuildRowKind.Paused,
        BuildTabFilter.Idle => row.Kind == BuildRowKind.Idle,
        BuildTabFilter.Hire => row.CanHire,
        _ => false,
    })];

    /// <summary>Builds the summary.</summary>
    /// <remarks>
    /// <para>Purpose: Production, credits, upkeep, reserved credits and five meters.</para>
    /// <para>When to use: By <see cref="Create"/>.</para>
    /// <para>Expected outcome: The summary, with zeros for a seat with no viewer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The context.</param>
    /// <param name="view">The view.</param>
    private static BuildTabSummary SummaryOf(HexTooltipContext context, MatchView view)
    {
        UnitCaps caps = UnitCaps.ForSize(view.Settings.Size);
        HashSet<SeatId> sides = [view.Seat];
        return new BuildTabSummary(
            string.Create(CultureInfo.InvariantCulture, $"{BuildPopupTexts.ProductionSign}{SideTotals.Production(context.Map, view, sides):N0} /turn"),
            BuildPopupTexts.CreditsSign + view.Own.Credits.ToString("N0", CultureInfo.InvariantCulture),
            string.Create(CultureInfo.InvariantCulture, $"{BuildPopupTexts.CreditsSign}{SideTotals.Upkeep(context.Map, view):N0} /turn"),
            BuildPopupTexts.CreditsSign + SideTotals.Reserved(view).ToString("N0", CultureInfo.InvariantCulture),
            [.. MeterTypes.Select(meter => new CapMeter(meter.Label, SideTotals.Fielded(view, meter.Type), caps.For(meter.Type)))]);
    }

    /// <summary>Builds the row of a build hex.</summary>
    /// <remarks>
    /// <para>Purpose: Chips, progress, status and the Keep building pill, all from the popup's model and the stored production.</para>
    /// <para>When to use: By <see cref="Create"/>.</para>
    /// <para>Expected outcome: The row, or null when the popup would not open for the hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The context.</param>
    /// <param name="cell">The hex.</param>
    /// <param name="canHire">Whether the seat can hire there.</param>
    private static BuildTabRow? RowOf(HexTooltipContext context, HexCell cell, bool canHire)
    {
        string? name = SelectionPlace.Name(context, cell);
        string code = context.Codes.GetValueOrDefault(cell) ?? "?";
        if (BuildPopupModel.Create(context.Map, context.State, context.Viewer, cell, code, name) is not { } popup)
        {
            return null;
        }

        MapRules rules = context.Map.Profile.Rules;
        HexProduction production = context.State.Production.GetValueOrDefault(cell) ?? new HexProduction([], 0, null);
        ImmutableArray<QueueEntry> queue = production.Queue.IsDefault ? [] : production.Queue;
        int capacity = context.State.Infrastructure.GetValueOrDefault(cell).UrbanCells;
        QueueItem? next = queue.IsEmpty ? production.KeepBuilding : queue[0].Item;
        ImmutableArray<string> chips = queue.IsEmpty
            ? production.KeepBuilding is { } kept ? [BuildPopupTexts.ItemLabel(kept)] : []
            : [.. queue.Select(entry => entry.Count > 1 ? string.Create(CultureInfo.InvariantCulture, $"{BuildPopupTexts.ItemLabel(entry.Item)} ×{entry.Count}") : BuildPopupTexts.ItemLabel(entry.Item))];
        double progress = 0;
        if (next is { } item && BuildRules.ItemCost(rules, context.State.Settings, item) is > 0 and int cost)
        {
            progress = Math.Clamp((double)production.StoredPoints / cost, 0, 1);
        }

        (BuildRowKind kind, string status) = popup.PausedNote is { } note
            ? (BuildRowKind.Paused, note)
            : next is { } upcoming ? (BuildRowKind.Building, NextIn(rules, context.State.Settings, upcoming, production.StoredPoints, capacity)) : (BuildRowKind.Idle, "Nothing queued");
        return new BuildTabRow { Cell = cell, Code = code, Name = name, ProductionText = popup.ProductionText, Chips = chips, KeepBuilding = popup.KeepBuilding, KeepEnabled = popup.KeepEnabled, Progress = progress, StatusText = status, IsWarning = kind == BuildRowKind.Paused, Kind = kind, CanHire = canHire, IsBuildHex = true };
    }

    /// <summary>Builds the row of a hex that only hires.</summary>
    /// <remarks>
    /// <para>Purpose: A hire hex that is not a build hex shows no production, chips or pill, because it may not be this seat's hex.</para>
    /// <para>When to use: By <see cref="Create"/>.</para>
    /// <para>Expected outcome: A row of kind HireOnly with "Mercenaries for hire".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="context">The context.</param>
    /// <param name="cell">The hex.</param>
    private static BuildTabRow HireOnlyRow(HexTooltipContext context, HexCell cell) =>
        new() { Cell = cell, Code = context.Codes.GetValueOrDefault(cell) ?? "?", Name = SelectionPlace.Name(context, cell), ProductionText = string.Empty, Chips = [], KeepBuilding = false, KeepEnabled = false, Progress = 0, StatusText = "Mercenaries for hire", IsWarning = false, Kind = BuildRowKind.HireOnly, CanHire = true, IsBuildHex = false };

    /// <summary>Writes the "next in" status.</summary>
    /// <remarks>
    /// <para>Purpose: Uses the popup's own arithmetic for one of the next item.</para>
    /// <para>When to use: For a building hex.</para>
    /// <para>Expected outcome: "next in {n} turns", "next in 1 turn", or "next in ? turns" when the count cannot be worked out.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rules">The map's rules.</param>
    /// <param name="settings">The options of the match.</param>
    /// <param name="item">The next item.</param>
    /// <param name="stored">The points stored.</param>
    /// <param name="capacity">The hex's production.</param>
    private static string NextIn(MapRules rules, MatchSettings settings, QueueItem item, int stored, int capacity)
    {
        int? turns = QueueMath.Turns(rules, settings, [new QueueEntry(item, 1)], stored, capacity);
        string shown = turns is { } count ? count.ToString("N0", CultureInfo.InvariantCulture) : "?";
        return $"next in {shown} {(turns == 1 ? "turn" : "turns")}";
    }
}
