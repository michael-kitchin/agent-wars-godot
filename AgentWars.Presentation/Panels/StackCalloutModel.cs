using System.Collections.Immutable;
using AgentWars.Presentation.Tooltips;
using AgentWars.Presentation.Orders;
using AgentWars.Core.Strength;
using AgentWars.Core.Bonuses;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Presentation.Board;
using AgentWars.Presentation.Selection;

namespace AgentWars.Presentation.Panels;

/// <summary>What the stack callout lists for one hex.</summary>
/// <remarks>
/// <para>Purpose: The rows of the callout in pile order, which of them have a toggle, and what the All control does with and without Shift.</para>
/// <para>When to use: Build with <see cref="Create"/> when the callout opens and when the selection changes while it is open.</para>
/// <para>Expected outcome: Enemy rows have no toggle and never become selected. An embarked land unit is not selectable.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed class StackCalloutModel
{
    /// <summary>Creates a model from its parts.</summary>
    /// <remarks>
    /// <para>Purpose: <see cref="Create"/> gathers the parts.</para>
    /// <para>When to use: Only from <see cref="Create"/>.</para>
    /// <para>Expected outcome: A model.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="rows">The rows.</param>
    /// <param name="selectable">The units that the All control acts on.</param>
    /// <param name="selection">The selection.</param>
    private StackCalloutModel(ImmutableArray<CalloutRow> rows, ImmutableArray<UnitId> selectable, UnitSelection selection)
    {
        Rows = rows;
        Selectable = selectable;
        _selection = selection;
    }

    /// <summary>The selection when the model was built.</summary>
    private readonly UnitSelection _selection;

    /// <summary>The rows, in pile order.</summary>
    /// <remarks>
    /// <para>Purpose: One row per unit that the viewer sees in the hex.</para>
    /// <para>When to use: When drawing the callout.</para>
    /// <para>Expected outcome: The units of the pile.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<CalloutRow> Rows { get; }

    /// <summary>The units that the All control selects: this seat's units in the hex that are not aboard.</summary>
    /// <remarks>
    /// <para>Purpose: "+ All" and "- All" act on these.</para>
    /// <para>When to use: When the All control is pressed.</para>
    /// <para>Expected outcome: The IDs, in row order.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<UnitId> Selectable { get; }

    /// <summary>Whether the All control is shown at all.</summary>
    /// <remarks>
    /// <para>Purpose: A hex without a selectable unit has nothing to select.</para>
    /// <para>When to use: When drawing the callout.</para>
    /// <para>Expected outcome: True when at least one unit is selectable.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool HasAll => !Selectable.IsEmpty;

    /// <summary>Builds the model of a pile.</summary>
    /// <remarks>
    /// <para>Purpose: Names each unit and decides what each row can do.</para>
    /// <para>When to use: When the callout opens.</para>
    /// <para>Expected outcome: A model. In a match of three or more seats, another seat's unit reads "{side} · {unit}" with its seat flag. A two-seat match and Neutral units keep the plain name.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map.</param>
    /// <param name="view">The view.</param>
    /// <param name="pile">The pile of the hex.</param>
    /// <param name="selection">The current selection.</param>
    /// <param name="viewer">The seat that this client plays, or null while observing.</param>
    public static StackCalloutModel Create(GameMap map, MatchView view, UnitPile pile, UnitSelection selection, SeatId? viewer)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(view);
        StackCalloutModel model = Create(owner => SideNames.Of(map, view, owner), view.Seats.Length >= 3, pile, selection, viewer, view.Settings);
        return view.Settings.StepLosses ? model.WithMarks(map, view, viewer) : model;
    }

    /// <summary>Builds the model of a stack from a way to name sides.</summary>
    /// <remarks>
    /// <para>Purpose: A battle has no map and match view of this kind, so the names of its sides come from a function.</para>
    /// <para>When to use: By the battle's callout, and by the overload above.</para>
    /// <para>Expected outcome: One row per unit, in the order of the world map's list. With step losses on, each row but a missile's has its damage mark, and none has a weather mark, because weather wears nothing down in a battle.</para>
    /// <para>Exceptions: <see cref="ArgumentNullException"/> for a null argument.</para>
    /// </remarks>
    /// <param name="sideName">Names the side of an owner.</param>
    /// <param name="named">Whether another side's units carry its name, as with three or more sides.</param>
    /// <param name="pile">The stack.</param>
    /// <param name="selection">The selection.</param>
    /// <param name="viewer">The viewing seat.</param>
    /// <param name="settings">The options of the match.</param>
    public static StackCalloutModel Create(Func<Owner, string> sideName, bool named, UnitPile pile, UnitSelection selection, SeatId? viewer, MatchSettings settings)
    {
        ArgumentNullException.ThrowIfNull(sideName);
        ArgumentNullException.ThrowIfNull(pile);
        ArgumentNullException.ThrowIfNull(selection);
        ArgumentNullException.ThrowIfNull(settings);
        ImmutableArray<CalloutRow> rows =
        [
            .. CalloutOrder.Of(pile.Units)
                .Select(unit =>
            {
                bool own = viewer is { } seat && unit.Owner.Seat == seat;
                bool prefixed = named && !own && unit.Owner.Seat is not null;
                string text = prefixed ? $"{sideName(unit.Owner)} · {unit.Name}" : unit.Name;
                return new CalloutRow(unit, text, prefixed ? unit.Owner.Seat : null, own && unit.Carrier is null, selection.Contains(unit.Id))
                {
                    DamageMark = unit.Id.Type == UnitType.Missile ? TipIcon.None : DamageMarks.Of(settings, unit.Id.Type, unit.StepsLost),
                };
            }),
        ];
        return new StackCalloutModel(rows, [.. rows.Where(row => row.HasToggle).Select(row => row.Unit.Id)], selection);
    }

    /// <summary>Adds the damage mark of each unit and the weather mark of exposed ones.</summary>
    /// <remarks>
    /// <para>Purpose: The exposed test is the turn's own, asked of the state the view shows.</para>
    /// <para>When to use: With step losses on.</para>
    /// <para>Expected outcome: Every row gets its damage mark, and only the viewer's own units get a weather mark, because another side's birth tags are not known.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="view">The seat's view.</param>
    /// <param name="viewer">The viewing seat, or null.</param>
    private StackCalloutModel WithMarks(GameMap map, MatchView view, SeatId? viewer)
    {
        Dictionary<UnitId, TipIcon> exposed = Exposed(map, view, viewer, [.. Rows.Select(row => row.Unit.Id)]);
        ImmutableArray<CalloutRow> rows =
        [
            .. Rows.Select(row => row with
            {
                DamageMark = DamageMarks.Of(view.Settings, row.Unit.Type, row.Unit.StepsLost),
                WeatherMark = exposed.TryGetValue(row.Unit.Id, out TipIcon icon) ? icon : null,
            }),
        ];
        return new StackCalloutModel(rows, Selectable, _selection);
    }

    /// <summary>The viewer's units that would roll for attrition, with the weather of their hex.</summary>
    /// <remarks>
    /// <para>Purpose: Asks <see cref="AttritionRules.IsExposed"/>.</para>
    /// <para>When to use: By the callout.</para>
    /// <para>Expected outcome: Empty for an observer and with the weather bonus off.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The loaded map.</param>
    /// <param name="view">The seat's view.</param>
    /// <param name="viewer">The viewing seat, or null.</param>
    /// <param name="shown">The units of the callout's rows, the only ones asked about.</param>
    private static Dictionary<UnitId, TipIcon> Exposed(GameMap map, MatchView view, SeatId? viewer, HashSet<UnitId> shown)
    {
        if (viewer != view.Seat || view.Settings.Bonuses.Weather == BonusLevel.Off)
        {
            return [];
        }

        MatchState state = PlanningState.From(map, view);
        return state.Units
            .Where(unit => shown.Contains(unit.Id) && unit.Owner.Seat == view.Seat && AttritionRules.IsExposed(map, state, unit, view.TurnNumber))
            .ToDictionary(unit => unit.Id, unit => HexTooltipTerrain.WeatherIcon(WeatherRules.StateAt(map, unit.Cell, view.TurnNumber, view.Settings.Bonuses.StartMonth)));
    }

    /// <summary>Applies the "+ All" control to a selection.</summary>
    /// <remarks>
    /// <para>Purpose: Without Shift it makes the selectable units the selection and closes the callout. With Shift it adds them to the selection and leaves the callout open, as the reference's Add All.</para>
    /// <para>When to use: When "+ All" is pressed.</para>
    /// <para>Expected outcome: The new selection and whether the callout closes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="shift">Whether Shift is held.</param>
    public (UnitSelection Selection, bool Closes) PressAll(bool shift) =>
        !shift ? (UnitSelection.Of(Selectable), true) : (_selection.With(Selectable), false);

    /// <summary>Applies the "- All" control to a selection.</summary>
    /// <remarks>
    /// <para>Purpose: The reference shows "- All" beside "+ All" while Shift is held. It takes the selectable units out of the selection and leaves the callout open.</para>
    /// <para>When to use: When "- All" is pressed.</para>
    /// <para>Expected outcome: The new selection, and the callout stays open.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public (UnitSelection Selection, bool Closes) PressRemoveAll() => (_selection.Without(Selectable), false);

    /// <summary>Applies a click on a row's toggle.</summary>
    /// <remarks>
    /// <para>Purpose: A plain click on an unselected row replaces the selection with that unit and closes. A plain click on a selected row removes it and closes. Shift toggles the unit and leaves the callout open. Rows without a toggle do nothing.</para>
    /// <para>When to use: When a toggle is clicked.</para>
    /// <para>Expected outcome: The new selection and whether the callout closes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="row">The row.</param>
    /// <param name="shift">Whether Shift is held.</param>
    public (UnitSelection Selection, bool Closes) PressToggle(CalloutRow row, bool shift)
    {
        ArgumentNullException.ThrowIfNull(row);
        if (!row.HasToggle)
        {
            return (_selection, false);
        }

        if (shift)
        {
            return (_selection.Toggle(row.Unit.Id), false);
        }

        return (row.IsSelected ? _selection.Without([row.Unit.Id]) : UnitSelection.Of([row.Unit.Id]), true);
    }

    /// <summary>Whether every selectable unit is selected.</summary>
    /// <remarks>
    /// <para>Purpose: Decides between "+ All" and "- All" while Shift is held.</para>
    /// <para>When to use: By the methods of this class.</para>
    /// <para>Expected outcome: True when there are selectable units and all are selected.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
}
