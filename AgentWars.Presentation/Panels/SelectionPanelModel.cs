using System.Collections.Immutable;
using System.Globalization;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Presentation.Battles.Planning;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Orders;
using AgentWars.Presentation.Tooltips;

namespace AgentWars.Presentation.Panels;

/// <summary>What the selection panel shows for the selected units.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>selectionPanelSummary</c> and <c>selectionBarText</c>: both lines of the summary bar, the chips, the rows with their orders, the aim buttons and the target types of a strike. The text that names the place waits for hex tooltips, so the panel shows the hex code and the chips.</para>
/// <para>When to use: Build with <see cref="Create"/> each time the selection, the view, the drafts or the aim changes.</para>
/// <para>Expected outcome: A model, or null when nothing is selected, because the panel never shows then.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class SelectionPanelModel
{
    /// <summary>The hint while a playback runs.</summary>
    /// <remarks>
    /// <para>Purpose: Orders are off during playback.</para>
    /// <para>When to use: By <see cref="HintFor"/>.</para>
    /// <para>Expected outcome: The reference's sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string HintPlayback = "Playback is running · right-click to deselect";

    /// <summary>The hint while an aim is on.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the player to double-click a target.</para>
    /// <para>When to use: By <see cref="HintFor"/>.</para>
    /// <para>Expected outcome: The reference's sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string HintTargeting = "Double-click a target in range";

    /// <summary>Creates a model from its parts.</summary>
    /// <remarks>
    /// <para>Purpose: <see cref="Create"/> gathers the parts.</para>
    /// <para>When to use: Only from <see cref="Create"/>.</para>
    /// <para>Expected outcome: A model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private SelectionPanelModel()
    {
    }

    /// <summary>The panel's hex code.</summary>
    /// <remarks>
    /// <para>Purpose: Shown in parentheses on the first line, in place of the naming line.</para>
    /// <para>When to use: When drawing the panel.</para>
    /// <para>Expected outcome: The two-character code of the first selected unit's hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string HexCode { get; private init; } = "";

    /// <summary>The panel's hex.</summary>
    /// <remarks>
    /// <para>Purpose: The hex of the first selected unit.</para>
    /// <para>When to use: When framing or marking the hex.</para>
    /// <para>Expected outcome: A hex of the map.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public HexCell Cell { get; private init; }

    /// <summary>The first line after the code: "N selected of M", or the unit when exactly one is selected.</summary>
    /// <remarks>
    /// <para>Purpose: Names the selection.</para>
    /// <para>When to use: When drawing the first line.</para>
    /// <para>Expected outcome: The count text, or null when <see cref="OnlyUnit"/> is set and the unit's flag and name replace it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? CountText { get; private init; }

    /// <summary>The unit that replaces the count when exactly one is selected.</summary>
    /// <remarks>
    /// <para>Purpose: Its origin flag and name show on the first line.</para>
    /// <para>When to use: When drawing the first line.</para>
    /// <para>Expected outcome: The unit, or null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public BoardUnit? OnlyUnit { get; private init; }

    /// <summary>The end of the first line: "+K elsewhere".</summary>
    /// <remarks>
    /// <para>Purpose: Selected units may stand in other hexes.</para>
    /// <para>When to use: When drawing the first line.</para>
    /// <para>Expected outcome: The text, or null when all stand in the panel's hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string? ElsewhereText { get; private init; }

    /// <summary>The second line: the hint for the next gesture.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the player what a double-click will do.</para>
    /// <para>When to use: When drawing the second line.</para>
    /// <para>Expected outcome: The first hint that applies.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public string Hint { get; private init; } = "";

    /// <summary>The line that names the panel's hex.</summary>
    /// <remarks>
    /// <para>Purpose: The hex's caption from the naming packs, with its flags, at the top of the details.</para>
    /// <para>When to use: When drawing the details.</para>
    /// <para>Expected outcome: The runs, or empty when the hex has no caption or the input had no tooltip context.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<TipRun> Place { get; private init; } = [];

    /// <summary>The chips of the panel's hex.</summary>
    /// <remarks>
    /// <para>Purpose: Terrain, and Home, "{side} home" or Neutral where they apply.</para>
    /// <para>When to use: When drawing the details.</para>
    /// <para>Expected outcome: Zero or more chips.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<PanelChip> Chips { get; private init; } = [];

    /// <summary>The unit rows, in selection order.</summary>
    /// <remarks>
    /// <para>Purpose: One row per selected unit.</para>
    /// <para>When to use: When drawing the details.</para>
    /// <para>Expected outcome: The rows.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<SelectionPanelRow> Rows { get; private init; } = [];

    /// <summary>Whether the panel describes a hex and no unit.</summary>
    /// <remarks>
    /// <para>Purpose: A watcher's panel names the hex and shows its chips, with no unit rows, hint or aim buttons.</para>
    /// <para>When to use: When drawing the first line.</para>
    /// <para>Expected outcome: True only for the model of an observed hex.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool IsHexOnly { get; private init; }

    /// <summary>The ranged, strike or launch button.</summary>
    /// <remarks>
    /// <para>Purpose: Aims the selection's weapon.</para>
    /// <para>When to use: When drawing the summary bar.</para>
    /// <para>Expected outcome: The state of the button.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Selection.AimButton Support { get; private init; } = new(AimMode.Ranged, false, false, null);

    /// <summary>The air-drop button.</summary>
    /// <remarks>
    /// <para>Purpose: Aims a drop of the infantry aboard.</para>
    /// <para>When to use: When drawing the summary bar.</para>
    /// <para>Expected outcome: The state of the button.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public Selection.AimButton Drop { get; private init; } = new(AimMode.Drop, false, false, null);

    /// <summary>Whether the target-type list of a strike shows.</summary>
    /// <remarks>
    /// <para>Purpose: The list shows while a strike is aimed.</para>
    /// <para>When to use: When drawing the summary bar.</para>
    /// <para>Expected outcome: True while the strike aim is on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool ShowsStrikeTargets { get; private init; }

    /// <summary>Whether an aim is on, which takes the attack crimson border.</summary>
    /// <remarks>
    /// <para>Purpose: The border and the pressed button change color.</para>
    /// <para>When to use: When drawing the panel.</para>
    /// <para>Expected outcome: True while any aim is on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool AimOn { get; private init; }

    /// <summary>The four target types of a strike with their labels.</summary>
    /// <remarks>
    /// <para>Purpose: Enemy Units, Production, Airports and Seaports.</para>
    /// <para>When to use: When drawing the strike list.</para>
    /// <para>Expected outcome: Four pairs in that order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public static ImmutableArray<(StrikeTarget Target, string Label)> StrikeTargets { get; } =
        [.. new[] { StrikeTarget.Units, StrikeTarget.Urban, StrikeTarget.Airport, StrikeTarget.Seaport }.Select(target => (target, OrderRows.LabelOf(target)))];

    /// <summary>Builds the model of a selection.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the selected units from the board, joins their orders from the Orders tab rows and decides every line and button.</para>
    /// <para>When to use: When the selection, the view, the drafts or the aim changes.</para>
    /// <para>Expected outcome: The model, or null when none of the selected units is on the board. While observing, the model of the picked hex without units, or null when no hex is picked.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The facts.</param>
    public static SelectionPanelModel? Create(SelectionPanelInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (input.Board.IsObserving)
        {
            return input.ObservedHex is { } observed
                ? new SelectionPanelModel { HexCode = HexCodes.For(input.Map).GetValueOrDefault(observed, "?"), Cell = observed, Place = PlaceOf(input, observed), Chips = ChipsOf(input, observed), IsHexOnly = true }
                : null;
        }

        Dictionary<UnitId, BoardUnit> byId = input.Board.Piles.SelectMany(pile => pile.Units).ToDictionary(unit => unit.Id);
        BoardUnit[] selected = [.. input.Selection.Units.Where(byId.ContainsKey).Select(id => byId[id])];
        if (selected.Length == 0)
        {
            return null;
        }

        HexCell cell = selected[0].Cell;
        int here = selected.Count(unit => unit.Cell == cell);
        int selectableHere = input.Board.PileAt(cell)?.Units.Count(unit => unit.Owner.Seat == input.Board.Viewer && unit.Carrier is null) ?? here;
        Dictionary<UnitId, string> orders = [];
        foreach (OrderRow row in OrderRows.Of(input.Map, input.View, input.Drafts).SelectMany(rows => rows))
        {
            orders.TryAdd(row.Unit, row.Detail);
        }

        var codes = HexCodes.For(input.Map);
        UnitType[] types = [.. selected.Select(unit => unit.Type)];
        bool strike = input.Aim == AimMode.Strike;
        return new SelectionPanelModel
        {
            HexCode = codes.GetValueOrDefault(cell, "?"),
            Cell = cell,
            CountText = selected.Length == 1 ? null : string.Create(CultureInfo.InvariantCulture, $"{here} selected of {Math.Max(selectableHere, here)}"),
            OnlyUnit = selected.Length == 1 ? selected[0] : null,
            ElsewhereText = selected.Count(unit => unit.Cell != cell) is var elsewhere and > 0 ? string.Create(CultureInfo.InvariantCulture, $"+{elsewhere} elsewhere") : null,
            Hint = HintFor(input.PlaybackRunning, input.Aim != AimMode.None, types),
            Place = PlaceOf(input, cell),
            Chips = ChipsOf(input, cell),
            Rows = [.. selected.Select(unit => RowOf(input, unit, cell, codes, orders))],
            Support = Selection.AimButton.Support(types),
            Drop = Selection.AimButton.Drop([.. selected.Select(unit => (unit.Type, input.Board.PileAt(unit.Cell)?.Units.Any(other => other.Carrier == unit.Id) ?? false))]),
            ShowsStrikeTargets = strike,
            AimOn = input.Aim != AimMode.None,
        };
    }

    /// <summary>Builds the model of a selection inside a battle.</summary>
    /// <remarks>
    /// <para>Purpose: The same panel as the world map's, with the battle's own hex codes ("(E8.K3)"), each row's order or "No orders", the battle's aim buttons and no Dismiss.</para>
    /// <para>When to use: When the selection, the battle, the drafts or the aim changes in a battle.</para>
    /// <para>Expected outcome: The model, or null when none of the selected units is on the battle's board.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The facts.</param>
    public static SelectionPanelModel? ForBattle(BattleSelectionInput input)
    {
        ArgumentNullException.ThrowIfNull(input);
        Dictionary<UnitId, BoardUnit> byId = input.Board.Piles.SelectMany(pile => pile.Units).ToDictionary(unit => unit.Id);
        BoardUnit[] selected = [.. input.Selection.Units.Where(byId.ContainsKey).Select(id => byId[id])];
        if (selected.Length == 0)
        {
            return null;
        }

        HexCell cell = selected[0].Cell;
        int here = selected.Count(unit => unit.Cell == cell);
        int selectableHere = input.Board.PileAt(cell)?.Units.Count(unit => unit.Owner.Seat == input.Board.Viewer && unit.Carrier is null) ?? here;
        Dictionary<UnitId, string> orders = [];
        foreach (OrderRow row in BattleOrderRows.Of(input.Planning, input.Drafts).SelectMany(rows => rows))
        {
            orders.TryAdd(row.Unit, row.Detail);
        }

        string CodeOf(HexCell at) => input.Planning.Context.Area.TryCode(at) ?? "?";
        UnitType[] types = [.. selected.Select(unit => unit.Type)];
        ImmutableArray<PanelChip> chips = input.Planning.View.Cells.FirstOrDefault(row => row.Cell == cell) is { } cellRow
            ? [new PanelChip("terrain", cellRow.Terrain.ToString(), HexTooltipTerrain.Swatch(cellRow.Terrain))]
            : [];
        return new SelectionPanelModel
        {
            HexCode = CodeOf(cell),
            Cell = cell,
            CountText = selected.Length == 1 ? null : string.Create(CultureInfo.InvariantCulture, $"{here} selected of {Math.Max(selectableHere, here)}"),
            OnlyUnit = selected.Length == 1 ? selected[0] : null,
            ElsewhereText = selected.Count(unit => unit.Cell != cell) is var elsewhere and > 0 ? string.Create(CultureInfo.InvariantCulture, $"+{elsewhere} elsewhere") : null,
            Hint = HintFor(input.PlaybackRunning, input.Aim != AimMode.None, types),
            Chips = chips,
            Rows = [.. selected.Select(unit => new SelectionPanelRow(unit, unit.Cell == cell ? null : CodeOf(unit.Cell), orders.GetValueOrDefault(unit.Id, "No orders"), orders.ContainsKey(unit.Id), DismissStep.None))],
            Support = Selection.AimButton.InBattle(types),
            Drop = Selection.AimButton.Drop([.. selected.Select(unit => (unit.Type, input.Board.PileAt(unit.Cell)?.Units.Any(other => other.Carrier == unit.Id) ?? false))]),
            ShowsStrikeTargets = input.Aim == AimMode.Strike,
            AimOn = input.Aim != AimMode.None,
        };
    }

    /// <summary>Gives the hint of the second line.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>selectionBarHint</c>: playback, targeting, all missiles, missiles mixed, all air (ferry), air mixed, and otherwise move.</para>
    /// <para>When to use: By <see cref="Create"/>.</para>
    /// <para>Expected outcome: The first hint that applies.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="playbackRunning">Whether a playback runs.</param>
    /// <param name="targeting">Whether an aim is on.</param>
    /// <param name="types">The selected unit types.</param>
    public static string HintFor(bool playbackRunning, bool targeting, IReadOnlyCollection<UnitType> types)
    {
        if (playbackRunning)
        {
            return HintPlayback;
        }

        if (targeting)
        {
            return HintTargeting;
        }

        int missiles = types.Count(type => type == UnitType.Missile);
        if (missiles > 0)
        {
            return missiles == types.Count ? "Missiles can't move · right-click to deselect" : "Missiles can't move with other units";
        }

        int air = types.Count(type => type == UnitType.Air);
        if (air > 0)
        {
            return air == types.Count ? "Double-click a hex to ferry · right-click to deselect" : "Air units can't move with other units";
        }

        return "Double-click a hex to move · right-click to deselect";
    }

    /// <summary>Builds one unit row.</summary>
    /// <remarks>
    /// <para>Purpose: Joins the unit, its order's words and its Dismiss step.</para>
    /// <para>When to use: By <see cref="Create"/>.</para>
    /// <para>Expected outcome: A row. Dismiss shows only for a mercenary of this seat, never during playback.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The facts.</param>
    /// <param name="unit">The unit.</param>
    /// <param name="panelCell">The panel's hex.</param>
    /// <param name="codes">The hex codes.</param>
    /// <param name="orders">The order text of each unit.</param>
    private static SelectionPanelRow RowOf(SelectionPanelInput input, BoardUnit unit, HexCell panelCell, IReadOnlyDictionary<HexCell, string> codes, Dictionary<UnitId, string> orders)
    {
        bool hasOrder = orders.TryGetValue(unit.Id, out string? text);
        bool canDismiss = unit.IsMercenary && !input.Board.IsObserving && unit.Owner.Seat == input.Board.Viewer && !input.PlaybackRunning;
        DismissStep step = !canDismiss ? DismissStep.None : input.DismissPending == unit.Id ? DismissStep.Confirming : DismissStep.Available;
        return new SelectionPanelRow(unit, unit.Cell == panelCell ? null : codes.GetValueOrDefault(unit.Cell, "?"), hasOrder ? text! : "No orders", hasOrder, step);
    }

    /// <summary>Names the panel's hex.</summary>
    /// <remarks>
    /// <para>Purpose: The caption of the hex, or nothing when the input has no tooltip context.</para>
    /// <para>When to use: By <see cref="Create"/>.</para>
    /// <para>Expected outcome: The runs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The facts.</param>
    /// <param name="cell">The panel's hex.</param>
    private static ImmutableArray<TipRun> PlaceOf(SelectionPanelInput input, HexCell cell) =>
        input.Context is { } context ? SelectionPlace.Caption(context, cell) : [];

    /// <summary>Gives the chips of a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Terrain, weather, tech, production, and Home, "{side} home" or Neutral, each only where it applies.</para>
    /// <para>When to use: By <see cref="Create"/>.</para>
    /// <para>Expected outcome: Zero or more chips.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="input">The facts.</param>
    /// <param name="cell">The hex.</param>
    private static ImmutableArray<PanelChip> ChipsOf(SelectionPanelInput input, HexCell cell)
    {
        ImmutableArray<PanelChip>.Builder chips = ImmutableArray.CreateBuilder<PanelChip>();
        if (input.Map.Hexes.TryGetValue(cell, out StrategicHex? hex))
        {
            if (input.Board.IsExplored(cell))
            {
                chips.Add(new PanelChip("terrain", hex.Terrain.ToString(), HexTooltipTerrain.Swatch(hex.Terrain)));
            }

            if (input.Context is { } context)
            {
                chips.AddRange(SelectionPlace.Facts(context, cell));
            }

            if (hex.Role == HexRole.NeutralBorder)
            {
                chips.Add(new PanelChip("neutral", "Neutral"));
            }
        }

        SeatSummary? owner = input.View.Seats.FirstOrDefault(seat => input.Map.Homes.Any(home => string.Equals(home.Id, seat.HomeId, StringComparison.Ordinal) && home.Hexes.Contains(cell)));
        if (owner is not null)
        {
            bool mine = owner.Id == input.Board.Viewer;
            chips.Add(new PanelChip(mine ? "home" : "enemy-home", mine ? "Home" : $"{SideNames.Of(input.Map, owner)} home"));
        }

        return chips.ToImmutable();
    }
}
