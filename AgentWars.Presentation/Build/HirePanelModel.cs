using System.Collections.Immutable;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Fog;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Production;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Presentation.Panels;
using AgentWars.Presentation.Style;
using AgentWars.Presentation.Tooltips;

namespace AgentWars.Presentation.Build;

/// <summary>What the hire panel of one hex shows.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>hirePanel.ts</c> and the hex hire view that feeds it. The panel says what this hex can raise this turn and for how much, lists the Neutral units that can be rehired, lists the seat's pending orders here, and says why nothing can be hired when that is so. The credits are those left after the orders already placed, because the host takes an order's fee when it is placed. The evaluation uses the viewer's own perspective, so nothing that the seat cannot see changes an answer.</para>
/// <para>When to use: Build one when a hire panel opens, and again after every new view.</para>
/// <para>Expected outcome: A model that the panel draws.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class HirePanelModel
{
    /// <summary>Makes a model from its parts.</summary>
    /// <remarks>
    /// <para>Purpose: <see cref="Create"/> reads the state.</para>
    /// <para>When to use: Only from <see cref="Create"/>.</para>
    /// <para>Expected outcome: A model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private HirePanelModel()
    {
    }

    /// <summary>The hex.</summary>
    public HexCell Cell { get; private init; }

    /// <summary>The hex's code, or null.</summary>
    public string? Code { get; private init; }

    /// <summary>The line that names the place, or null.</summary>
    public string? Naming { get; private init; }

    /// <summary>The place's caption as runs, with the flag code of each country, as the hex tooltip names it.</summary>
    public ImmutableArray<TipRun> NamingRuns { get; private init; } = [];

    /// <summary>The atlas that picks the flag of each run of <see cref="NamingRuns"/>.</summary>
    public FlagAtlas? Flags { get; private init; }

    /// <summary>The tech tier of the hex, or null when the match awards no tech.</summary>
    public string? TechText { get; private init; }

    /// <summary>The icon of the tier.</summary>
    public TipIcon? TechIcon { get; private init; }

    /// <summary>The seat's credits after the orders it has placed.</summary>
    public int Credits { get; private init; }

    /// <summary>The production capacity not yet ordered, or null when nothing can be raised here.</summary>
    public int? CapacityLeft { get; private init; }

    /// <summary>The text of the capacity line, such as "⚒40", or null.</summary>
    public string? CapacityText { get; private init; }

    /// <summary>The sentence that says credits or capacity ran out, or null.</summary>
    public string? Shortage { get; private init; }

    /// <summary>The note that says why hiring is unavailable, or null.</summary>
    public string? Unavailable { get; private init; }

    /// <summary>The note that says why nothing can be raised, or null.</summary>
    public string? RaiseBlocked { get; private init; }

    /// <summary>The types that can be raised now, empty when none can.</summary>
    public ImmutableArray<HireRaiseOption> Options { get; private init; } = [];

    /// <summary>The Neutral units that can be rehired.</summary>
    public ImmutableArray<HireRehireRow> Rehires { get; private init; } = [];

    /// <summary>The seat's orders on this hex.</summary>
    public ImmutableArray<HireOrderRow> Orders { get; private init; } = [];

    /// <summary>Whether there is anything to show: something to hire, a shortage to explain, or an order.</summary>
    public bool Available { get; private init; }

    /// <summary>Builds the model.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the seat's planning state for the hex through its own perspective.</para>
    /// <para>When to use: When a hire panel opens and when a view arrives.</para>
    /// <para>Expected outcome: The model, or null for a seat that is not in the state or is knocked out, or a hex off the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The seat's planning state.</param>
    /// <param name="perspective">What the seat knows.</param>
    /// <param name="cell">The hex.</param>
    /// <param name="code">The hex's code, or null.</param>
    /// <param name="naming">The line that names the place, or null.</param>
    public static HirePanelModel? Create(GameMap map, MatchState state, SeatPerspective perspective, HexCell cell, string? code, string? naming)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(perspective);
        MatchSeat? own = state.Seats.FirstOrDefault(candidate => candidate.Id == perspective.Seat);
        if (own is null || own.Knockout is not null || !map.Hexes.TryGetValue(cell, out StrategicHex? strategic))
        {
            return null;
        }

        HexHire? hire = HireRules.Evaluate(map, state, own.Id, cell, perspective);
        if (hire is null)
        {
            return null;
        }

        MapRules rules = map.Profile.Rules;
        IReadOnlyDictionary<UnitId, string> names = UnitDisplayNames.Lookup(state.Units);
        ImmutableArray<HireOrder> here = [.. own.HireOrders.Where(order => order.Cell == cell)];
        int used = here.Where(order => order.Kind == HireKind.Raise).Sum(order => BuildRules.UnitCost(rules, state.Settings, order.Type) * order.Count);
        int capacityLeft = hire.Capacity - used;
        string? raiseBlocked = hire.RaiseBlocked;
        string? shortage = raiseBlocked is null ? HireOrders.OneUnitShortage(hire.RaiseOptions, capacityLeft, own.Credits) : null;
        ImmutableArray<RaiseOption> fitting = raiseBlocked is null && shortage is null
            ? [.. hire.RaiseOptions.Where(option => HireOrders.Shortage(own.Credits, option.Fee, option.UnitCost, capacityLeft) is null)]
            : [];
        HashSet<UnitId> ordered = [.. here.Where(order => order.Kind == HireKind.Rehire).Select(order => order.NeutralUnit).OfType<UnitId>()];
        ImmutableArray<HireRehireRow> rehires = [.. hire.Rehires.Where(candidate => !ordered.Contains(candidate.Unit)).Select(candidate => new HireRehireRow(candidate.Unit, HireTexts.RehireLine(names.GetValueOrDefault(candidate.Unit, UnitLabels.Of(candidate.Unit)), candidate.Fee)))];
        ImmutableArray<HireOrderRow> orders = [.. here.Select(order => OrderRow(map, state, rules, names, order))];
        bool available = (hire.Blocked is null && (!fitting.IsEmpty || shortage is not null || !rehires.IsEmpty)) || !orders.IsEmpty;
        string? unavailable = available ? null : hire.Blocked ?? raiseBlocked ?? HireMessages.NothingHere;
        bool techOn = state.Settings.Bonuses.Tech != BonusLevel.Off && strategic.Infrastructure.UrbanCells > 0;
        bool advanced = strategic.Infrastructure.UrbanCells >= rules.AdvancedMinUrbanCells;
        bool raising = !fitting.IsEmpty;
        return new HirePanelModel
        {
            Cell = cell,
            Code = code,
            Naming = naming,
            NamingRuns = SelectionPlace.Runs(map, cell),
            Flags = FlagAtlas.For(map),
            TechText = techOn ? advanced ? "Advanced" : "Basic" : null,
            TechIcon = techOn ? advanced ? TipIcon.TechAdvanced : TipIcon.TechBasic : null,
            Credits = own.Credits,
            CapacityLeft = raising ? capacityLeft : null,
            CapacityText = raising ? BuildPopupTexts.ProductionSign + capacityLeft.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) : null,
            Shortage = shortage,
            Unavailable = VisibleReason(unavailable),
            RaiseBlocked = raising || shortage is not null ? null : VisibleReason(raiseBlocked) is { } reason && reason != VisibleReason(unavailable) ? reason : null,
            Options = [.. fitting.Select(option => new HireRaiseOption(option.Type, $"{HireTexts.TypeName(option.Type)} ({HireTexts.RaiseCost(option.UnitCost, option.Fee, option.Upkeep)})", option.UnitCost, option.Fee))],
            Rehires = rehires,
            Orders = orders,
            Available = available,
        };
    }

    /// <summary>Hides the reasons that the reference does not show.</summary>
    /// <remarks>
    /// <para>Purpose: The panel stays quiet about an occupied hex, because the Neutral units on it are offered for rehire.</para>
    /// <para>When to use: For the unavailable reason and the raise reason.</para>
    /// <para>Expected outcome: The reason, or null when it is hidden or absent.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="reason">The reason.</param>
    private static string? VisibleReason(string? reason) => reason is null || string.Equals(reason, HireMessages.Occupied, StringComparison.Ordinal) ? null : reason;

    /// <summary>Makes the row of a pending order.</summary>
    /// <remarks>
    /// <para>Purpose: A raise reads as "2 Infantry (...)" and a rehire as the unit's name with its price.</para>
    /// <para>When to use: By <see cref="Create"/> for each order here.</para>
    /// <para>Expected outcome: The row.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="state">The planning state.</param>
    /// <param name="rules">The map's rules.</param>
    /// <param name="names">The unit names.</param>
    /// <param name="order">The order.</param>
    private static HireOrderRow OrderRow(GameMap map, MatchState state, MapRules rules, IReadOnlyDictionary<UnitId, string> names, HireOrder order)
    {
        int fee = HireFees.OfOrder(map, state, order);
        if (fee == 0)
        {
            fee = order.ReservedCredits;
        }

        if (order.Kind == HireKind.Rehire && order.NeutralUnit is { } unit)
        {
            return new HireOrderRow(order.Number, HireTexts.RehireLine(names.GetValueOrDefault(unit, HireTexts.TypeName(order.Type)), fee), unit);
        }

        return new HireOrderRow(order.Number, HireTexts.RaiseLine(order, BuildRules.UnitCost(rules, state.Settings, order.Type), fee), null);
    }
}
