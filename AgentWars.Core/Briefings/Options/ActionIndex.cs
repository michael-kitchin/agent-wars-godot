using System.Collections.Immutable;
using AgentWars.Core.Combat;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Storage;
using AgentWars.Core.Units;

namespace AgentWars.Core.Briefings.Options;

/// <summary>The infrastructure of one hex as a seat knows it.</summary>
/// <remarks>
/// <para>Purpose: Holds the counts that the options table names.</para>
/// <para>When to use: Through <see cref="ActionIndex.Infra"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Urban">The urban cells.</param>
/// <param name="Seaports">The seaports.</param>
/// <param name="Airports">The airports.</param>
/// <param name="Fortified">The fortified cells, counted only where the seat has explored.</param>
public readonly record struct InfraCounts(int Urban, int Seaports, int Airports, int Fortified);

/// <summary>A unit as the options table lists it.</summary>
/// <remarks>
/// <para>Purpose: Keeps the ID and the type of a unit that stands on a hex.</para>
/// <para>When to use: In <see cref="ActionIndex"/>.</para>
/// <para>Expected outcome: An immutable value.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Id">The unit ID.</param>
/// <param name="Type">The unit type.</param>
public readonly record struct IndexedUnit(UnitId Id, UnitType Type);

/// <summary>The hexes of the map indexed by what a seat knows of them.</summary>
/// <remarks>
/// <para>Purpose: Counterpart of the reference's <c>PossibleActionsIndexedState</c>. The options table reads the same few facts of each hex many times, so they are looked up once.</para>
/// <para>When to use: By the options table and the sweeps that build its rows.</para>
/// <para>Expected outcome: Infrastructure, controllers and the units of the seat and of the others, as the seat knows them.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class ActionIndex
{
    /// <summary>The infrastructure counts of the hexes that have any.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps only hexes with urban cells, seaports, airports or fortified cells, so a lookup that misses means all counts are zero.</para>
    /// <para>When to use: Read by <see cref="Infra"/> only.</para>
    /// <para>Expected outcome: Filled once by <see cref="For"/> and never changed afterward.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private readonly Dictionary<HexCell, InfraCounts> _infra;

    /// <summary>Stores the lookups that <see cref="For"/> has built.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps construction in one place, <see cref="For"/>, so the index is always filled from a view and never half built.</para>
    /// <para>When to use: Only by <see cref="For"/>.</para>
    /// <para>Expected outcome: An index that holds the view, the lookups and the set of every hex of the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The view that the lookups were built from.</param>
    /// <param name="infra">The infrastructure counts of the hexes that have any.</param>
    /// <param name="control">The controller of each hex as the seat knows it.</param>
    /// <param name="enemies">The units of other owners that the seat sees, by hex.</param>
    /// <param name="friends">The seat's own units, by hex.</param>
    private ActionIndex(CommanderView view, Dictionary<HexCell, InfraCounts> infra, Dictionary<HexCell, Owner?> control, Dictionary<HexCell, List<IndexedUnit>> enemies, Dictionary<HexCell, List<IndexedUnit>> friends)
    {
        View = view;
        _infra = infra;
        Control = control;
        EnemyUnitsByHex = enemies;
        FriendlyUnitsByHex = friends;
        Hexes = new HashSet<HexCell>(view.Map.Hexes.Keys);
    }

    /// <summary>The view that the index was built from.</summary>
    public CommanderView View { get; }

    /// <summary>The seat that the table is for.</summary>
    public SeatId Seat => View.Seat;

    /// <summary>The controller of each hex that the seat knows it for, or null for none.</summary>
    public IReadOnlyDictionary<HexCell, Owner?> Control { get; }

    /// <summary>The units of other owners that the seat sees, by hex, in state order.</summary>
    public IReadOnlyDictionary<HexCell, List<IndexedUnit>> EnemyUnitsByHex { get; }

    /// <summary>The seat's own units, by hex, in state order.</summary>
    public IReadOnlyDictionary<HexCell, List<IndexedUnit>> FriendlyUnitsByHex { get; }

    /// <summary>Every hex of the map.</summary>
    public IReadOnlySet<HexCell> Hexes { get; }

    /// <summary>Indexes a commander's view.</summary>
    /// <remarks>
    /// <para>Purpose: Reads infrastructure as known, the fortified counts only where explored, the controllers the seat knows, and splits the visible units into the seat's and the others'.</para>
    /// <para>When to use: Once for each options table.</para>
    /// <para>Expected outcome: The index.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The view.</param>
    public static ActionIndex For(CommanderView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        Dictionary<HexCell, InfraCounts> infra = [];
        Dictionary<HexCell, Owner?> control = [];
        foreach (HexCell cell in view.Map.Hexes.Keys)
        {
            HexInfrastructure known = view.KnownInfrastructure(cell);
            int fortified = view.Perspective.Explored.Contains(cell) ? FortificationCombat.FortifiedCount(view.State, cell) : 0;
            if (known.UrbanCells > 0 || known.Seaports > 0 || known.Airports > 0 || fortified > 0)
            {
                infra[cell] = new InfraCounts(known.UrbanCells, known.Seaports, known.Airports, fortified);
            }

            control[cell] = view.Perspective.KnowsController(cell) && view.State.Control.TryGetValue(cell, out Owner controller) ? controller : null;
        }

        Dictionary<HexCell, List<IndexedUnit>> enemies = [];
        Dictionary<HexCell, List<IndexedUnit>> friends = [];
        foreach (MatchUnit unit in view.Units)
        {
            Dictionary<HexCell, List<IndexedUnit>> bucket = unit.Owner.Seat == view.Seat ? friends : enemies;
            if (!bucket.TryGetValue(unit.Cell, out List<IndexedUnit>? list))
            {
                list = [];
                bucket[unit.Cell] = list;
            }

            list.Add(new IndexedUnit(unit.Id, unit.Type));
        }

        return new ActionIndex(view, infra, control, enemies, friends);
    }

    /// <summary>Gives the infrastructure of a hex.</summary>
    /// <remarks>
    /// <para>Purpose: A hex with none has all counts at zero.</para>
    /// <para>When to use: By the filters and the text of the options.</para>
    /// <para>Expected outcome: The counts.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex.</param>
    public InfraCounts Infra(HexCell cell) => _infra.GetValueOrDefault(cell);

    /// <summary>Tells whether the seat sees an enemy unit on a hex.</summary>
    /// <param name="cell">The hex.</param>
    public bool EnemyOn(HexCell cell) => EnemyUnitsByHex.TryGetValue(cell, out List<IndexedUnit>? list) && list.Count > 0;

    /// <summary>Tells whether the seat has a unit on a hex.</summary>
    /// <param name="cell">The hex.</param>
    public bool FriendOn(HexCell cell) => FriendlyUnitsByHex.TryGetValue(cell, out List<IndexedUnit>? list) && list.Count > 0;

    /// <summary>Tells whether an air unit's base has an intact airport.</summary>
    /// <param name="cell">The base.</param>
    public bool AirBaseIntact(HexCell cell) => Infra(cell).Airports > 0;

    /// <summary>Writes the enemy units on a hex as a count for each type.</summary>
    /// <remarks>
    /// <para>Purpose: The Target Units column of a hex that holds enemies.</para>
    /// <para>When to use: By the rows of the options table.</para>
    /// <para>Expected outcome: Types in alphabetical order, such as <c>1 armor, 2 infantry</c>, or the dash for no enemy.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The hex.</param>
    public string EnemyText(HexCell cell)
    {
        if (!EnemyUnitsByHex.TryGetValue(cell, out List<IndexedUnit>? atHex) || atHex.Count == 0)
        {
            return Dash;
        }

        return string.Join(", ", atHex.GroupBy(unit => StoredText.Of(unit.Type)).OrderBy(group => group.Key, StringComparer.Ordinal).Select(group => $"{group.Count()} {group.Key}"));
    }

    /// <summary>Writes the infrastructure of a hex.</summary>
    /// <remarks>
    /// <para>Purpose: The Target Infrastructure column.</para>
    /// <para>When to use: By the rows of the options table.</para>
    /// <para>Expected outcome: Urban cells, fortified cells, seaports and airports in that order, or null for none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="counts">The counts.</param>
    public static string? Describe(InfraCounts counts)
    {
        List<string> parts = [];
        if (counts.Urban > 0)
        {
            parts.Add($"{counts.Urban} urban hex{(counts.Urban == 1 ? string.Empty : "es")}");
        }

        if (counts.Fortified > 0)
        {
            parts.Add($"{counts.Fortified} fortified");
        }

        if (counts.Seaports > 0)
        {
            parts.Add($"{counts.Seaports} seaport{(counts.Seaports == 1 ? string.Empty : "s")}");
        }

        if (counts.Airports > 0)
        {
            parts.Add($"{counts.Airports} airport{(counts.Airports == 1 ? string.Empty : "s")}");
        }

        return parts.Count == 0 ? null : string.Join(", ", parts);
    }

    /// <summary>Lists what an air strike on a hex could hit.</summary>
    /// <param name="cell">The hex.</param>
    public ImmutableArray<string> StrikeKinds(HexCell cell)
    {
        List<string> kinds = [];
        if (EnemyOn(cell))
        {
            kinds.Add("enemy units");
        }

        InfraCounts counts = Infra(cell);
        if (counts.Urban > 0)
        {
            kinds.Add("urban");
        }

        if (counts.Airports > 0)
        {
            kinds.Add("airport");
        }

        if (counts.Seaports > 0)
        {
            kinds.Add("seaport");
        }

        return [.. kinds];
    }

    /// <summary>Writes the features of a strike target.</summary>
    /// <param name="cell">The hex.</param>
    public string StrikeFeatures(HexCell cell)
    {
        string? infra = Describe(Infra(cell));
        ImmutableArray<string> kinds = StrikeKinds(cell);
        string strike = kinds.Length > 0 ? $"strike: {string.Join(", ", kinds)}" : string.Empty;
        if (infra is not null && strike.Length > 0)
        {
            return $"{infra}; {strike}";
        }

        return strike.Length > 0 ? strike : infra ?? Dash;
    }

    /// <summary>Writes the features of a hex that is not a strike target.</summary>
    /// <param name="cell">The hex.</param>
    public string Features(HexCell cell) => Describe(Infra(cell)) ?? Dash;

    /// <summary>The text for no value.</summary>
    public const string Dash = "—";
}
