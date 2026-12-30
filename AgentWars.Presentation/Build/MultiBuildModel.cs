using System.Collections.Immutable;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Production;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Text;
using AgentWars.Presentation.Tooltips;

namespace AgentWars.Presentation.Build;

/// <summary>What the multi-hex build popup shows.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>buildQueueMultiPopup.ts</c>. The popup holds one template queue. The seat edits the template, and each change is written to every selected hex. The popup shows the selected hexes' codes, their tech tiers, their total production, the template's cost and the range of turns across the hexes, the rows with how many hexes can build each type, and Keep building for all of them.</para>
/// <para>When to use: Build one when the popup opens, and again after every change and every new view.</para>
/// <para>Expected outcome: A model that the popup draws.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class MultiBuildModel
{
    /// <summary>Makes a model from its parts.</summary>
    /// <remarks>
    /// <para>Purpose: <see cref="Create"/> reads the state.</para>
    /// <para>When to use: Only from <see cref="Create"/>.</para>
    /// <para>Expected outcome: A model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private MultiBuildModel()
    {
    }

    /// <summary>The selected hexes.</summary>
    public ImmutableArray<HexCell> Hexes { get; private init; } = [];

    /// <summary>The template queue.</summary>
    public ImmutableArray<QueueEntry> Template { get; private init; } = [];

    /// <summary>The line that names the hexes, such as "(A) and (B) (2 hexes)", as plain text with the codes in bold marks.</summary>
    public string CodesText { get; private init; } = string.Empty;

    /// <summary>The tiers of the hexes, "Basic", "Advanced" or both, or null when the bonus is off or no hex makes units.</summary>
    public string? TechText { get; private init; }

    /// <summary>The icons of the tiers in <see cref="TechText"/>.</summary>
    public ImmutableArray<TipIcon> TechIcons { get; private init; } = [];

    /// <summary>The production line's value: the total points with "/ turn".</summary>
    public string ProductionText { get; private init; } = string.Empty;

    /// <summary>The queue line's value: "(none)", or the cost with the turns or the range of turns.</summary>
    public string QueueText { get; private init; } = string.Empty;

    /// <summary>The rows of the template.</summary>
    public ImmutableArray<MultiBuildRow> Rows { get; private init; } = [];

    /// <summary>The items that at least one hex can build, in item order.</summary>
    public ImmutableArray<QueueItem> Union { get; private init; } = [];

    /// <summary>Whether Keep building is ticked: every hex is set to keep building.</summary>
    public bool KeepBuilding { get; private init; }

    /// <summary>Whether Keep building can change: every hex has a row or already keeps building.</summary>
    public bool KeepEnabled { get; private init; }

    /// <summary>The selected hexes that Keep building can be turned on for: those that get a row of the template (<see cref="MultiBuildChange.ForHex"/>) or already keep building.</summary>
    public ImmutableArray<HexCell> KeepableHexes { get; private init; } = [];

    /// <summary>Builds the model.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the seat's planning state for each selected hex.</para>
    /// <para>When to use: When the popup opens, after a change and when a view arrives.</para>
    /// <para>Expected outcome: The model, or null for an observer, a seat that is knocked out, or no hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The seat's planning state.</param>
    /// <param name="viewer">The viewing seat, or null for an observer.</param>
    /// <param name="hexes">The selected hexes.</param>
    /// <param name="template">The template queue.</param>
    /// <param name="codes">The hexes' codes.</param>
    public static MultiBuildModel? Create(GameMap map, MatchState state, SeatId? viewer, ImmutableArray<HexCell> hexes, ImmutableArray<QueueEntry> template, IReadOnlyDictionary<HexCell, string> codes)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(codes);
        if (viewer is not { } seat || hexes.IsDefaultOrEmpty || state.Seats.FirstOrDefault(candidate => candidate.Id == seat)?.Knockout is not null)
        {
            return null;
        }

        MapRules rules = map.Profile.Rules;
        ImmutableArray<QueueItem>[] available = [.. hexes.Select(hex => BuildRules.AvailableItems(map, state, hex))];
        QueueItem[] all = [.. Enum.GetValues<QueueItem>()];
        ImmutableArray<QueueItem> union = [.. all.Where(item => available.Any(list => list.Contains(item)))];
        int total = hexes.Sum(hex => state.Infrastructure.GetValueOrDefault(hex).UrbanCells);
        HexProduction[] production = [.. hexes.Select(hex => state.Production.GetValueOrDefault(hex) ?? new HexProduction([], 0, null))];
        string queue = "(none)";
        if (!template.IsEmpty)
        {
            int?[] turns = [.. hexes.Select((hex, index) => QueueMath.Turns(rules, state.Settings, [.. template.Where(entry => available[index].Contains(entry.Item))], production[index].StoredPoints, state.Infrastructure.GetValueOrDefault(hex).UrbanCells))];
            string cost = BuildPopupTexts.Production(QueueMath.TotalCost(rules, state.Settings, template));
            if (turns.Any(turn => turn is null))
            {
                queue = $"{cost} / ? turns";
            }
            else
            {
                int low = turns.Min()!.Value;
                int high = turns.Max()!.Value;
                queue = $"{cost} / {(low == high ? low.ToString(System.Globalization.CultureInfo.InvariantCulture) : $"{low}–{high}")} {(low == 1 && high == 1 ? "turn" : "turns")}";
            }
        }

        bool[] tiers = [.. hexes.Select(hex => map.Hexes.TryGetValue(hex, out StrategicHex? strategic) ? strategic.Infrastructure.UrbanCells : 0)
            .Where(count => count > 0).Select(count => count >= rules.AdvancedMinUrbanCells).Distinct().Order()];
        bool techOn = state.Settings.Bonuses.Tech != BonusLevel.Off && tiers.Length > 0;
        return new MultiBuildModel
        {
            Hexes = hexes,
            Template = template,
            CodesText = CodesLine(hexes, codes),
            TechText = techOn ? string.Join(", ", tiers.Select(advanced => advanced ? "Advanced" : "Basic")) : null,
            TechIcons = techOn ? [.. tiers.Select(advanced => advanced ? TipIcon.TechAdvanced : TipIcon.TechBasic)] : [],
            ProductionText = $"{BuildPopupTexts.Production(total)} / turn",
            QueueText = queue,
            Union = union,
            Rows = [.. template.Select((entry, index) => new MultiBuildRow(index, entry.Item, entry.Count, [.. all.Where(item => union.Contains(item) || item == entry.Item).Select(item => new MultiBuildOption(item, OptionLabel(item, available.Count(list => list.Contains(item)), hexes.Length)))]))],
            KeepBuilding = production.All(entry => entry.KeepBuilding is not null),
            KeepEnabled = production.All(entry => !entry.Queue.IsDefaultOrEmpty || entry.KeepBuilding is not null),
            KeepableHexes = [.. hexes.Where((hex, index) => production[index].KeepBuilding is not null || !MultiBuildChange.ForHex(map, state, hex, template).IsEmpty)],
        };
    }

    /// <summary>Writes the label of a type choice.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>formatBuildUnitTypeOptionLabel</c>: "(all hexes)", "(1 hex)" or "(n hexes)".</para>
    /// <para>When to use: For each choice of a row.</para>
    /// <para>Expected outcome: The label.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="item">The item.</param>
    /// <param name="eligible">How many selected hexes can build it.</param>
    /// <param name="selected">How many hexes are selected.</param>
    public static string OptionLabel(QueueItem item, int eligible, int selected)
    {
        string label = BuildPopupTexts.ItemLabel(item);
        if (selected > 0 && eligible >= selected)
        {
            return $"{label} (all hexes)";
        }

        return eligible == 1 ? $"{label} (1 hex)" : $"{label} ({Math.Max(0, eligible)} hexes)";
    }

    /// <summary>Writes the line that names the selected hexes.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>formatSelectedBuildHexCodesHtml</c> without markup, so "(A), (B), and (C) (3 hexes)".</para>
    /// <para>When to use: By <see cref="Create"/>.</para>
    /// <para>Expected outcome: The codes joined as the reference joins them, then the count.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="hexes">The hexes.</param>
    /// <param name="codes">Their codes.</param>
    private static string CodesLine(ImmutableArray<HexCell> hexes, IReadOnlyDictionary<HexCell, string> codes)
    {
        string[] labels = [.. hexes.Select(hex => $"({(codes.TryGetValue(hex, out string? code) ? code : hex.ToString())})")];
        string suffix = $" ({hexes.Length} {Counted.Word(hexes.Length, "hex", "hexes")})";
        return (labels.Length <= 1 ? string.Concat(labels) : labels.Length == 2 ? $"{labels[0]} and {labels[1]}" : $"{string.Join(", ", labels[..^1])}, and {labels[^1]}") + suffix;
    }
}
