using System.Collections.Immutable;
using AgentWars.Core.Logging;
using AgentWars.Core.Movement;
using AgentWars.Core.Maps;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Orders;
using AgentWars.Core.Production;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Edits;

/// <summary>What a seat's edit did.</summary>
/// <remarks>
/// <para>Purpose: Carries the state after the edit and the text that tells the seat why part or all of it was refused.</para>
/// <para>When to use: Returned by <see cref="SeatEdits.Apply"/>.</para>
/// <para>Expected outcome: A refusal leaves the state as it was, except that a queue edit may apply in part and still give the refusal for the entry that did not fit.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="State">The state after the edit.</param>
/// <param name="Refusal">The refusal text, or null when the whole edit applied.</param>
public sealed record EditResult(MatchState State, string? Refusal);

/// <summary>Applies a seat's planning edits to the match.</summary>
/// <remarks>
/// <para>Purpose: One entry for every change a seat may make while it plans. It calls the movement, standing order, queue, hire and dismissal rules, and each of them checks that the seat owns what it changes. A unit that the seat does not own gets the same text as a unit that does not exist, so a refusal never says that a hidden unit is there.</para>
/// <para>When to use: By the host for a client's edit and by a commander's tool for an AI seat's edit.</para>
/// <para>Expected outcome: The state after the edit and a refusal text for what could not be done.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class SeatEdits
{
    /// <summary>The text for an order or a cancellation outside planning.</summary>
    /// <remarks>
    /// <para>Purpose: Standing orders change only while the seat plans.</para>
    /// <para>When to use: By <see cref="Apply"/>.</para>
    /// <para>Expected outcome: A fixed sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string OrdersNotPlanning = "Orders can only be changed during planning.";

    /// <summary>The text for an order from a seat that is out of the match.</summary>
    /// <remarks>
    /// <para>Purpose: A knocked-out seat commands nothing.</para>
    /// <para>When to use: By <see cref="Apply"/>.</para>
    /// <para>Expected outcome: A fixed sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string OrdersNotActive = "Only a side still in the match can give orders.";

    /// <summary>The text for an edit from a seat the match does not have.</summary>
    /// <remarks>
    /// <para>Purpose: The host maps a connection to a seat, so this is a safeguard.</para>
    /// <para>When to use: By <see cref="Apply"/>.</para>
    /// <para>Expected outcome: A fixed sentence.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public const string NoSuchSeat = "That side is not in this match.";

    /// <summary>The rubble cells the queue rules see until combat adds rubble to the match.</summary>
    /// <remarks>
    /// <para>Purpose: A queue edit takes the rubble set as an input.</para>
    /// <para>When to use: By the queue edits.</para>
    /// <para>Expected outcome: An empty set.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    private static readonly IReadOnlySet<Geometry.HexCell> NoRubble = new HashSet<Geometry.HexCell>();

    /// <summary>Applies one edit for one seat.</summary>
    /// <remarks>
    /// <para>Purpose: Dispatches to the rule for the kind of edit.</para>
    /// <para>When to use: Once per edit, while the match is in its planning phase.</para>
    /// <para>Expected outcome: The state after the edit, with a refusal when part or all of it was refused.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map being played.</param>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat that sent the edit.</param>
    /// <param name="edit">The edit.</param>
    public static EditResult Apply(GameMap map, MatchState state, SeatId seat, SeatEdit edit)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(edit);
        GameLog.Debug("{0} edits with {1}", seat, edit.GetType().Name);
        if (state.Seats.All(candidate => candidate.Id != seat))
        {
            return new EditResult(state, NoSuchSeat);
        }

        return edit switch
        {
            AssignOrderEdit assign => Orders(state, seat, () => StandingOrderAssignment.Assign(map, state, Owner.Of(seat), Request(assign))),
            CancelOrderEdit cancel => Orders(state, seat, () => StandingOrderAssignment.Cancel(state, Owner.Of(seat), cancel.Unit)),
            SetQueueEdit queue => Queue(BuildQueueEdits.SetQueue(map, state, seat, queue.Cell, queue.Entries, NoRubble)),
            KeepBuildingEdit keep => Queue(BuildQueueEdits.SetKeepBuilding(map, state, seat, keep.Cell, keep.KeepBuilding)),
            PlaceHireEdit hire => Hire(HireOrders.Place(map, state, seat, new HireRequest(hire.Hiring, hire.Cell, hire.Type, hire.Count, hire.NeutralUnit))),
            RemoveHireEdit remove => Hire(HireOrders.Remove(state, seat, remove.Number)),
            DismissMercenaryEdit dismiss => Dismiss(Dismissal.Dismiss(map, state, seat, dismiss.Unit)),
            _ => throw new ArgumentOutOfRangeException(nameof(edit), edit, "Unknown edit"),
        };
    }

    /// <summary>Checks one explicit move for a seat without telling it about hidden units.</summary>
    /// <remarks>
    /// <para>Purpose: The move rules give another owner's unit its own text, as the reference does, and that text would tell a seat that the unit exists. This gives it the text of a missing unit.</para>
    /// <para>When to use: By the host for every move that comes with a seat's Ready.</para>
    /// <para>Expected outcome: Null when the move is legal, otherwise the reason.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map being played.</param>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat that sent the move.</param>
    /// <param name="move">The move.</param>
    public static string? CheckMove(GameMap map, MatchState state, SeatId seat, UnitMove move)
    {
        string? problem = MoveRules.Check(map, state, seat, move);
        return string.Equals(problem, MoveRules.NotYours, StringComparison.Ordinal) ? $"Unit not found: {UnitLabels.Of(move.Unit)}" : problem;
    }

    /// <summary>Turns an order edit into the request the order rules take.</summary>
    /// <remarks>
    /// <para>Purpose: The two have the same fields.</para>
    /// <para>When to use: By <see cref="Apply"/>.</para>
    /// <para>Expected outcome: The request.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="edit">The edit.</param>
    private static StandingOrderRequest Request(AssignOrderEdit edit) =>
        new(edit.Unit, edit.Type)
        {
            Target = edit.Target,
            TargetUnit = edit.TargetUnit,
            MaxDistance = edit.MaxDistance,
            AvoidsEnemies = edit.AvoidsEnemies,
            Waypoints = edit.Waypoints.IsDefault ? [] : edit.Waypoints,
        };

    /// <summary>Runs a standing order change after the planning and seat checks.</summary>
    /// <remarks>
    /// <para>Purpose: The order rules do not check the phase or whether the seat is still in the match, so this does.</para>
    /// <para>When to use: By <see cref="Apply"/> for an assignment or a cancellation.</para>
    /// <para>Expected outcome: The state after the change or a refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat.</param>
    /// <param name="change">The change to run.</param>
    private static EditResult Orders(MatchState state, SeatId seat, Func<StateChange> change)
    {
        if (state.Phase != MatchPhase.Planning)
        {
            return new EditResult(state, OrdersNotPlanning);
        }

        if (!state.Seats.First(candidate => candidate.Id == seat).IsActive)
        {
            return new EditResult(state, OrdersNotActive);
        }

        StateChange result = change();
        return new EditResult(result.State ?? state, result.Refusal);
    }

    /// <summary>Reads a queue edit, which may apply in part.</summary>
    /// <remarks>
    /// <para>Purpose: The reference refuses the first entry that cannot be built and keeps the others.</para>
    /// <para>When to use: By <see cref="Apply"/>.</para>
    /// <para>Expected outcome: The state, and the whole refusal or the reason for the first skipped entry.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="result">The queue rule's result.</param>
    private static EditResult Queue(BuildQueueEditResult result) =>
        new(result.State, result.Refusal ?? (result.Skipped.IsDefaultOrEmpty ? null : result.Skipped[0].Reason));

    /// <summary>Reads a hire order result.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps <see cref="Apply"/> short.</para>
    /// <para>When to use: By <see cref="Apply"/>.</para>
    /// <para>Expected outcome: The state and the refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="result">The hire rule's result.</param>
    private static EditResult Hire(HireResult result) => new(result.State, result.Refusal);

    /// <summary>Reads a dismissal result.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps <see cref="Apply"/> short.</para>
    /// <para>When to use: By <see cref="Apply"/>.</para>
    /// <para>Expected outcome: The state and the refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="result">The dismissal rule's result.</param>
    private static EditResult Dismiss(DismissResult result) => new(result.State, result.Refusal);
}
