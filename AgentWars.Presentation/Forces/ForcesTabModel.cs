using System.Collections.Frozen;
using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Presentation.Board;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Text;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Panels;

namespace AgentWars.Presentation.Forces;

/// <summary>What the Forces tab shows: the seat's units grouped by type, with their statuses.</summary>
/// <remarks>
/// <para>Purpose: The order of battle. Counts leave mercenaries out, as the top bar's Forces readout does, but every unit is listed.</para>
/// <para>When to use: Each time a view arrives or the drafts change.</para>
/// <para>Expected outcome: Groups in the order Infantry, Armor, Naval, Air and Missile, filtered, searched and sorted by the state. Groups with no rows are left out.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ForcesTabModel
{
    /// <summary>The groups' unit types, in order.</summary>
    /// <remarks>
    /// <para>Purpose: Fixes the order of the groups and of the default rows.</para>
    /// <para>When to use: When rows are ordered and groups listed.</para>
    /// <para>Expected outcome: Infantry, Armor, Naval, Air and Missile.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly UnitType[] Types = [UnitType.Infantry, UnitType.Armor, UnitType.Naval, UnitType.Air, UnitType.Missile];

    /// <summary>The titles of the groups.</summary>
    /// <remarks>
    /// <para>Purpose: Names each group's header.</para>
    /// <para>When to use: When a group is listed.</para>
    /// <para>Expected outcome: The type's name as the header shows it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly Dictionary<UnitType, string> Titles = new()
    {
        [UnitType.Infantry] = "Infantry",
        [UnitType.Armor] = "Armor",
        [UnitType.Naval] = "Naval",
        [UnitType.Air] = "Air",
        [UnitType.Missile] = "Missile",
    };

    /// <summary>Every row, in the default order: type, then unit ID.</summary>
    /// <remarks>
    /// <para>Purpose: The rows that every filter, search, count and the idle ring read.</para>
    /// <para>When to use: Set when the model is made.</para>
    /// <para>Expected outcome: Every own unit, in type and then ID order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ImmutableArray<ForcesTabRow> _rows;

    /// <summary>The fielded count and cap of each type.</summary>
    /// <remarks>
    /// <para>Purpose: Each group's "{fielded} of {cap}", with mercenaries left out.</para>
    /// <para>When to use: Read when a group is listed.</para>
    /// <para>Expected outcome: One pair for each unit type.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly ImmutableDictionary<UnitType, (int Fielded, int Cap)> _counts;

    /// <summary>Makes the model.</summary>
    /// <remarks>
    /// <para>Purpose: Fixes the rows and counts.</para>
    /// <para>When to use: By <see cref="Create"/>.</para>
    /// <para>Expected outcome: An immutable model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rows">The rows.</param>
    /// <param name="counts">The counts.</param>
    private ForcesTabModel(ImmutableArray<ForcesTabRow> rows, ImmutableDictionary<UnitType, (int Fielded, int Cap)> counts)
    {
        _rows = rows;
        _counts = counts;
    }

    /// <summary>The unit count under the title.</summary>
    /// <remarks>
    /// <para>Purpose: The header's subtitle.</para>
    /// <para>When to use: In the console header while Forces is open.</para>
    /// <para>Expected outcome: "{n} units" or "1 unit", and "{n} + {m} mercenaries" or "1 mercenary" when the seat has hired units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Subtitle
    {
        get
        {
            int mercenaries = _rows.Count(row => row.IsMercenary);
            int fielded = _rows.Length - mercenaries;
            return mercenaries > 0
                ? string.Create(CultureInfo.InvariantCulture, $"{fielded} + {mercenaries} {Counted.Word(mercenaries, "mercenary", "mercenaries")}")
                : string.Create(CultureInfo.InvariantCulture, $"{fielded} {Counted.Word(fielded, "unit", "units")}");
        }
    }

    /// <summary>Whether the seat has no units.</summary>
    /// <remarks>
    /// <para>Purpose: Shows the empty text.</para>
    /// <para>When to use: When the tab is drawn.</para>
    /// <para>Expected outcome: True when there are no rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsEmpty => _rows.IsEmpty;

    /// <summary>What the tab says when it is empty.</summary>
    /// <remarks>
    /// <para>Purpose: A knocked-out seat has no units.</para>
    /// <para>When to use: When <see cref="IsEmpty"/> holds.</para>
    /// <para>Expected outcome: A fixed sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string EmptyText = "You have no units.";

    /// <summary>What the tab says when the filter and the search leave no row.</summary>
    /// <remarks>
    /// <para>Purpose: A list emptied by a choice says so, rather than showing nothing.</para>
    /// <para>When to use: Through <see cref="Note"/>.</para>
    /// <para>Expected outcome: A fixed sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NoMatchText = "No units match.";

    /// <summary>Gives the muted line that stands in for an empty list.</summary>
    /// <remarks>
    /// <para>Purpose: One rule for both empty cases: a seat with no units, and a filter or search that matches none.</para>
    /// <para>When to use: When the tab is drawn.</para>
    /// <para>Expected outcome: <see cref="EmptyText"/> with no units, <see cref="NoMatchText"/> when no group is left, and null when there are rows to show.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The tab's choices.</param>
    public string? Note(ForcesTabState state) => IsEmpty ? EmptyText : Groups(state).IsEmpty ? NoMatchText : null;

    /// <summary>The idle units in the default order.</summary>
    /// <remarks>
    /// <para>Purpose: The ring that Next idle unit walks. It ignores the filter and the search.</para>
    /// <para>When to use: By Next idle unit and its button.</para>
    /// <para>Expected outcome: Units whose status kind is Idle, by type and then ID.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<UnitId> Idle => [.. _rows.Where(row => row.Status.Kind == UnitStatusKind.Idle).Select(row => row.Unit)];

    /// <summary>The note beside the Next idle unit button.</summary>
    /// <remarks>
    /// <para>Purpose: Counts the idle units and names the key.</para>
    /// <para>When to use: When the footer is drawn.</para>
    /// <para>Expected outcome: "{n} idle · key N".</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string IdleNote => string.Create(CultureInfo.InvariantCulture, $"{Idle.Length} idle · key N");

    /// <summary>Builds the model for a seat's view.</summary>
    /// <remarks>
    /// <para>Purpose: Reads each own unit's label, hex and status.</para>
    /// <para>When to use: Each time a view arrives or the drafts change.</para>
    /// <para>Expected outcome: The model, empty for a seat with no units.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="view">The seat's view.</param>
    /// <param name="drafts">The orders drafted this turn.</param>
    public static ForcesTabModel Create(GameMap map, MatchView view, OrderDrafts drafts)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(drafts);
        FrozenDictionary<HexCell, string> codes = HexCodes.For(map);
        ImmutableDictionary<UnitId, UnitStatus> statuses = UnitStatuses.Of(map, view, drafts);
        ImmutableArray<ForcesTabRow> rows =
        [
            .. view.Own.Units
                .OrderBy(unit => Array.IndexOf(Types, unit.Id.Type))
                .ThenBy(unit => unit.Id)
                .Select(unit => new ForcesTabRow { Unit = unit.Id, Name = StrengthText.After(UnitLabels.Of(unit.Id), view.Settings, unit.Id.Type, unit.StepsLost), OriginCode = unit.OriginCode, IsMercenary = unit.IsMercenary, Cell = unit.Cell, Code = codes.GetValueOrDefault(unit.Cell) ?? "?", Status = statuses[unit.Id], IsSelectable = unit.Carrier is null }),
        ];
        UnitCaps caps = UnitCaps.ForSize(view.Settings.Size);
        ImmutableDictionary<UnitType, (int Fielded, int Cap)> counts = Types.ToImmutableDictionary(type => type, type => (SideTotals.Fielded(view, type), caps.For(type)));
        return new ForcesTabModel(rows, counts);
    }

    /// <summary>Counts the units a filter shows.</summary>
    /// <remarks>
    /// <para>Purpose: The number on each filter button. It ignores the search.</para>
    /// <para>When to use: When the filter row is drawn.</para>
    /// <para>Expected outcome: The number of units that pass the filter.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="filter">The filter.</param>
    public int Count(ForcesFilter filter) => _rows.Count(row => Passes(row, filter));

    /// <summary>Lists the groups to draw.</summary>
    /// <remarks>
    /// <para>Purpose: Applies the filter, the search and the sort. A search keeps a row whose name or hex code holds the trimmed text, ignoring case.</para>
    /// <para>When to use: When the tab is drawn.</para>
    /// <para>Expected outcome: The groups that still have rows, in type order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The tab's choices.</param>
    public ImmutableArray<ForcesGroup> Groups(ForcesTabState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        string search = state.Search.Trim();
        ImmutableArray<ForcesGroup>.Builder groups = ImmutableArray.CreateBuilder<ForcesGroup>();
        foreach (UnitType type in Types)
        {
            IEnumerable<ForcesTabRow> rows = _rows
                .Where(row => row.Unit.Type == type && Passes(row, state.Filter))
                .Where(row => search.Length == 0 || row.Name.Contains(search, StringComparison.OrdinalIgnoreCase) || row.Code.Contains(search, StringComparison.OrdinalIgnoreCase));
            ImmutableArray<ForcesTabRow> sorted = [.. Order(rows, state.Sort)];
            if (!sorted.IsEmpty)
            {
                (int fielded, int cap) = _counts[type];
                groups.Add(new ForcesGroup(type, Titles[type], string.Create(CultureInfo.InvariantCulture, $"{fielded} of {cap}"), sorted));
            }
        }

        return groups.ToImmutable();
    }

    /// <summary>Tells whether a row passes a filter.</summary>
    /// <remarks>
    /// <para>Purpose: One rule for the counts and the groups.</para>
    /// <para>When to use: By <see cref="Count"/> and <see cref="Groups"/>.</para>
    /// <para>Expected outcome: True when the row belongs under the filter.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    /// <param name="filter">The filter.</param>
    private static bool Passes(ForcesTabRow row, ForcesFilter filter) => filter switch
    {
        ForcesFilter.All => true,
        ForcesFilter.Idle => row.Status.Kind == UnitStatusKind.Idle,
        ForcesFilter.Moving => row.Status.Kind == UnitStatusKind.Moving,
        ForcesFilter.Embarked => row.Status.Kind == UnitStatusKind.Embarked,
        ForcesFilter.Mercenary => row.IsMercenary,
        _ => false,
    };

    /// <summary>Orders the rows of a group.</summary>
    /// <remarks>
    /// <para>Purpose: Type keeps the unit ID order, Hex orders by code and then ID, and Status by kind and then ID.</para>
    /// <para>When to use: By <see cref="Groups"/>.</para>
    /// <para>Expected outcome: The rows in the chosen order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rows">The rows, already in unit ID order.</param>
    /// <param name="sort">The sort.</param>
    private static IEnumerable<ForcesTabRow> Order(IEnumerable<ForcesTabRow> rows, ForcesSort sort) => sort switch
    {
        ForcesSort.Hex => rows.OrderBy(row => row.Code, StringComparer.Ordinal).ThenBy(row => row.Unit),
        ForcesSort.Status => rows.OrderBy(row => row.Status.Kind).ThenBy(row => row.Unit),
        _ => rows.OrderBy(row => row.Unit),
    };
}
