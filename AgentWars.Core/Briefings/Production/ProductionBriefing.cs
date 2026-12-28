using System.Text.Json.Nodes;
using AgentWars.Core.Campaigns;
using AgentWars.Core.CommanderTools;
using AgentWars.Core.Consultations;
using AgentWars.Core.Geometry;
using AgentWars.Core.Logging;
using AgentWars.Core.Production;
using AgentWars.Core.Prompts;
using AgentWars.Core.State;
using AgentWars.Core.Text;
using AgentWars.Core.Units;

namespace AgentWars.Core.Briefings.Production;

/// <summary>The Production Status section and what it found.</summary>
/// <remarks>
/// <para>Purpose: Ports the result of <c>buildProductionBriefing</c>: the section text, the idle hexes for the attention flags and the paused hexes.</para>
/// <para>When to use: Built once for each briefing when the production group is on.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Text">The section text, which starts with a first level heading.</param>
/// <param name="IdleHexes">The hexes that can build but are not building.</param>
/// <param name="PausedHexes">The hexes with a paused queue.</param>
public sealed record ProductionBriefing(string Text, IReadOnlyList<IdleProductionHex> IdleHexes, IReadOnlyList<PausedProductionHex> PausedHexes)
{
    /// <summary>The sentence for a seat with no queue to edit.</summary>
    public const string EmptyQueuesSentence = "No currently controlled hexes with editable production queues.";

    /// <summary>The rows kept after the first ten, when they hold a queued item.</summary>
    private const int TopRows = 10;

    /// <summary>The note for a list of types that are all at their caps.</summary>
    private const string AllAtCapNote = "all unit types at cap";

    /// <summary>The column headers of the production table.</summary>
    /// <remarks>
    /// <para>Purpose: Names the nine columns of the table of controlled hexes, from the hex to what is building.</para>
    /// <para>When to use: By <see cref="For"/> when it writes the table lines.</para>
    /// <para>Expected outcome: Nine header texts in column order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly string[] Headers = ["Hex", "Urban Hexes", "Fortified", "Exposed", "Airports", "Seaports", "Available Unit Types", "Current Queue", "Building"];

    /// <summary>Writes the section for a seat with no production tool answers to read.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>buildEmptyProductionQueuesSection</c>.</para>
    /// <para>When to use: When production is on but the briefing text is empty.</para>
    /// <para>Expected outcome: The heading and the sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static string EmptySection() => $"{HeadingText.TopLevel(SectionHeadings.ProductionStatus)}\n\n{EmptyQueuesSentence}";

    /// <summary>Builds the section.</summary>
    /// <remarks>
    /// <para>Purpose: Reads every controlled hex from query_production, then writes the unit counts, the caps, the paused queues, the priorities and the table of the ten biggest cities and any other hex with a queue.</para>
    /// <para>When to use: By the briefing.</para>
    /// <para>Expected outcome: The section and its findings.</para>
    /// <para>Exceptions: An argument null exception when the workspace is missing.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    public static ProductionBriefing For(ConsultWorkspace workspace)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        GameLog.Debug("Writing the production status of {0}", workspace.Seat);
        CommanderView view = workspace.View;
        MatchState state = workspace.State;
        JsonObject answer = ProductionTools.QueryProduction(new JsonObject { ["all"] = true }, workspace);
        IReadOnlyList<JsonObject> queues = JsonFields.Objects(answer["production"] as JsonObject, "controlledHexQueues");
        Owner own = Owner.Of(workspace.Seat);
        UnitCaps caps = UnitCaps.ForSize(state.Settings.Size);
        UnitType[] types = [UnitType.Infantry, UnitType.Armor, UnitType.Naval, UnitType.Air, UnitType.Missile];
        int Count(UnitType type) => state.Units.Count(unit => unit.Owner == own && !unit.IsMercenary && unit.Type == type);
        string[] maxed = [.. types.Where(type => Count(type) >= caps.For(type)).Select(Storage.StoredText.Of)];
        HashSet<string> maxedSet = [.. maxed];
        HashSet<HexCell> exposed = ExposedCities.For(view);
        bool IsExposed(JsonObject row) => view.Codes.TryCell(JsonFields.Text(row, "hexCode")) is { } cell && exposed.Contains(cell);
        List<string> lines =
        [
            HeadingText.TopLevel(SectionHeadings.ProductionStatus),
            string.Empty,
            $"Your current unit counts: {string.Join(", ", types.Select(type => $"{Storage.StoredText.Of(type)} {Count(type)}/{caps.For(type)}"))}.",
        ];
        if (maxed.Length > 0)
        {
            lines.AddRange([string.Empty, $"You are currently at maximum for: {string.Join(", ", maxed)}."]);
        }

        IReadOnlyList<IdleProductionHex> idle = ProductionAttention.FindIdle(queues, maxedSet, IsExposed);
        IReadOnlyList<PausedProductionHex> paused = PausedProduction.Find(queues);
        if (PausedProduction.Section(paused) is { } pausedText)
        {
            lines.AddRange([string.Empty, HeadingText.Sub(SectionHeadings.PausedQueues), string.Empty, pausedText]);
        }

        IReadOnlyList<string> priorities = ProductionPriorities.Lines(view, queues, workspace.State.Seats.First(seat => seat.Id == workspace.Seat).Credits, PostureSettings.ForSeat(state.Seats.First(seat => seat.Id == workspace.Seat)));
        if (priorities.Count > 0)
        {
            lines.AddRange([string.Empty, HeadingText.Sub(SectionHeadings.ProductionPriorities), string.Empty, .. priorities]);
        }

        if (queues.Count == 0)
        {
            lines.Add(EmptyQueuesSentence);
            return new ProductionBriefing(string.Join('\n', lines), idle, paused);
        }

        lines.AddRange([string.Empty, HeadingText.Sub(SectionHeadings.ControlledHexQueues), string.Empty]);
        lines.AddRange(MarkdownTables.Lines(Headers, [.. Rows(queues, maxedSet, IsExposed, idle.Select(hex => hex.HexText).ToHashSet(StringComparer.Ordinal))], ["—", "—", "—", "—", "—", "—", "—", "—", "—"]));
        return new ProductionBriefing(string.Join('\n', lines), idle, paused);
    }

    /// <summary>Picks and writes the rows of the table.</summary>
    /// <remarks>
    /// <para>Purpose: Sorts by city cells, then by hex text with the reference's locale order, keeps the first ten, and adds any later hex that holds a queued item.</para>
    /// <para>When to use: By <see cref="For"/>.</para>
    /// <para>Expected outcome: The rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="queues">The controlled hex rows.</param>
    /// <param name="maxed">The unit types at their caps.</param>
    /// <param name="isExposed">Tells whether a row's hex is exposed.</param>
    /// <param name="idle">The codes of the idle hexes.</param>
    private static IEnumerable<IReadOnlyList<object?>> Rows(IReadOnlyList<JsonObject> queues, IReadOnlySet<string> maxed, Func<JsonObject, bool> isExposed, IReadOnlySet<string> idle)
    {
        List<(string Hex, int Urban, bool Queued, IReadOnlyList<object?> Cells)> rows = [.. queues.Select(row => Normalize(row, maxed, isExposed, idle))];
        List<(string Hex, int Urban, bool Queued, IReadOnlyList<object?> Cells)> sorted = [.. rows.OrderByDescending(row => row.Urban).ThenBy(row => row.Hex, ReferenceOrder.Comparer)];
        List<(string Hex, int Urban, bool Queued, IReadOnlyList<object?> Cells)> picked = [.. sorted.Take(TopRows)];
        HashSet<string> seen = [.. picked.Select(row => row.Hex)];
        foreach ((string hex, int urban, bool queued, IReadOnlyList<object?> cells) in sorted.Skip(TopRows))
        {
            if (queued && seen.Add(hex))
            {
                picked.Add((hex, urban, queued, cells));
            }
        }

        return picked.Select(row => row.Cells);
    }

    /// <summary>Writes one row of the table.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>normalizeControlledHexQueueRow</c>.</para>
    /// <para>When to use: By <see cref="Rows"/>.</para>
    /// <para>Expected outcome: The hex text, its city cells, whether it holds a queued item, and the cells.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The controlled hex row.</param>
    /// <param name="maxed">The unit types at their caps.</param>
    /// <param name="isExposed">Tells whether the row's hex is exposed.</param>
    /// <param name="idle">The codes of the hexes that the attention line counts as able to build but not building.</param>
    private static (string Hex, int Urban, bool Queued, IReadOnlyList<object?> Cells) Normalize(JsonObject row, IReadOnlySet<string> maxed, Func<JsonObject, bool> isExposed, IReadOnlySet<string> idle)
    {
        string hex = JsonFields.Text(row, "hexCode") ?? "[unknown]";
        int urban = (int)JsonFields.Number(row, "urbanHexCount");
        IReadOnlyList<JsonObject> entries = JsonFields.Objects(row, "entries");
        JsonObject? next = ProductionAttention.NextEntry(entries);
        string? queuedType = next is null ? null : JsonFields.Text(next, "unitType") ?? string.Empty;
        string label = next is null ? "—" : $"{(next["count"] is JsonValue ? JsonFields.Number(next, "count").ToString(System.Globalization.CultureInfo.InvariantCulture) : "?")} {queuedType}";
        string queue = queuedType is { } type && maxed.Contains(type) && label != "—" ? $"{label} (blocked: at cap)" : label;
        int fortified = (int)JsonFields.Number(row, "fortifiedCount");
        int fortifiable = (int)JsonFields.Number(row, "fortifiableCount");
        bool paused = JsonFields.Flag(row, "buildPaused") || JsonFields.Texts(row, "pausedReasons").Count > 0;
        return (hex, urban, entries.Count > 0, [hex, urban, $"{fortified}/{fortified + fortifiable}", isExposed(row) ? "yes" : "no", (int)JsonFields.Number(row, "airportCount"), (int)JsonFields.Number(row, "seaportCount"), Available(row, maxed), queue, Building(paused, idle.Contains(hex), next is not null)]);
    }

    /// <summary>Writes the Building cell.</summary>
    /// <remarks>
    /// <para>Purpose: Says whether a hex builds this turn. The reference wrote "yes" for every hex that was not paused, even one with an empty queue, which contradicted the attention line that counted that hex as idle. The port writes "idle" for the hexes that line counts, and "no" for a hex with nothing queued that can build nothing useful.</para>
    /// <para>When to use: By <see cref="Normalize"/>.</para>
    /// <para>Expected outcome: "paused", "idle", "yes" or "no".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="paused">Whether the queue is paused.</param>
    /// <param name="idle">Whether the hex can build but is not building.</param>
    /// <param name="queued">Whether the queue holds an item.</param>
    private static string Building(bool paused, bool idle, bool queued) => paused ? "paused" : idle ? "idle" : queued ? "yes" : "no";

    /// <summary>Writes the Available Unit Types cell.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>formatBriefingAvailableUnitTypes</c>: unit types that are not at a cap, or all of them with a note when every one is, then the fortification and credits items.</para>
    /// <para>When to use: By <see cref="Normalize"/>.</para>
    /// <para>Expected outcome: The cell text, or a dash.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The controlled hex row.</param>
    /// <param name="maxed">The unit types at their caps.</param>
    private static string Available(JsonObject row, IReadOnlySet<string> maxed)
    {
        IReadOnlyList<string> available = [.. JsonFields.Texts(row, "availableUnitTypes").Where(ProductionAttention.IsQueueItem)];
        string[] units = [.. available.Where(ProductionAttention.IsUnitType)];
        string[] extras = [.. available.Where(item => !ProductionAttention.IsUnitType(item))];
        string[] unmaxed = [.. units.Where(item => !maxed.Contains(item))];
        string[] kept = unmaxed.Length > 0 ? unmaxed : units;
        if (kept.Length == 0 && extras.Length == 0)
        {
            return "—";
        }

        string label = kept.Length == 0 ? string.Empty : kept.All(maxed.Contains) ? $"{string.Join(", ", kept)} ({AllAtCapNote})" : string.Join(", ", kept);
        return string.Join(", ", new[] { label, string.Join(", ", extras) }.Where(part => part.Length > 0));
    }
}
