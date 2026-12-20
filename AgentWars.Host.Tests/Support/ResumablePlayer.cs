using System.Runtime.CompilerServices;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Commanders;
using AgentWars.Core.Edits;
using AgentWars.Core.Geometry;
using AgentWars.Core.Maps;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Orders;
using AgentWars.Core.Production;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;
using AgentWars.Core.Views;
using AgentWars.Host.Protocol;
using AgentWars.Host.Transports;

namespace AgentWars.Host.Tests.Support;

/// <summary>A human player whose play is a fixed function of the first view of each turn.</summary>
/// <remarks>
/// <para>Purpose: Plays a human seat in a match that is loaded again from a saved moment. It gives a build queue edit, a hire and a standing order, in that order, each only when its view does not show it yet, then the moves and fire of the scripted play, and Ready last. A player that starts from a state that already holds some of the edits gives only the rest, so the second run ends where the first one did.</para>
/// <para>When to use: As the player of every human seat in <see cref="ResumedRun"/>.</para>
/// <para>Expected outcome: The same orders for the same view. It answers each battle offer with Ignore, and it returns the final view when the match ends.</para>
/// <para>Exceptions: <see cref="IOException"/> when the host closes the connection before the match ends.</para>
/// </remarks>
internal static class ResumablePlayer
{
    /// <summary>Plays one seat to the end of the match.</summary>
    /// <remarks>
    /// <para>Purpose: The player's loop: claim, then plan once for each new turn, and when it fights, answer each beat of a battle that it is a party to.</para>
    /// <para>When to use: Once for each human seat, on its own task.</para>
    /// <para>Expected outcome: Returns the final view after the match ended.</para>
    /// <para>Exceptions: <see cref="InvalidOperationException"/> for a rejection that the script does not expect.</para>
    /// </remarks>
    /// <param name="transport">The connection to the host.</param>
    /// <param name="seat">The seat to play.</param>
    /// <param name="map">The map of the match.</param>
    /// <param name="cancellationToken">Stops the player.</param>
    /// <param name="options">What the player does about battles, or null to ignore every offer and start none.</param>
    public static async Task<MatchView> PlayAsync(ITransport<ClientMessage, HostMessage> transport, SeatId seat, GameMap map, CancellationToken cancellationToken, PlayerOptions? options = null)
    {
        bool fights = options?.Fights == true;
        ArgumentNullException.ThrowIfNull(transport);
        ArgumentNullException.ThrowIfNull(map);
        await using ConfiguredAsyncDisposable closing = transport.ConfigureAwait(false);
        await transport.SendAsync(new ClaimSeatRequest(seat), cancellationToken).ConfigureAwait(false);
        Owner me = Owner.Of(seat);
        int plannedTurn = 0;
        bool needsPlan = false;
        (string Battle, int Beat) answered = (string.Empty, 0);
        while (await transport.ReceiveAsync(cancellationToken).ConfigureAwait(false) is { } message)
        {
            switch (message)
            {
                case MatchEnded ended:
                    return ended.FinalView;
                case BattleOfferUpdate offer:
                    await transport.SendAsync(new BattleChoiceRequest(offer.TurnNumber, fights && offer.TurnNumber <= (options?.FightUntilTurn ?? int.MaxValue) && !offer.Offered.IsEmpty ? offer.Offered[0].Hex : null), cancellationToken).ConfigureAwait(false);
                    break;
                case BattleUpdate { View: { } fight } when fight.Lead == me || fight.Opposing == me:
                    if (answered != (fight.Id, fight.Beat))
                    {
                        answered = (fight.Id, fight.Beat);
                        foreach (ClientMessage answer in BattleAnswers(fight, me))
                        {
                            await transport.SendAsync(answer, cancellationToken).ConfigureAwait(false);
                        }
                    }

                    break;
                case RequestRejected { Reason: RejectionReason.BattleInProgress }:
                    // The host takes no edit or Ready while a battle is open or waits. A person would give them again when it ends, so the player plans again at the next view.
                    needsPlan = true;
                    break;
                case RequestRejected { Reason: RejectionReason.InvalidOrders } when answered.Beat > 0:
                    await transport.SendAsync(new BeatReadyRequest(answered.Beat, BeatOrders.None), cancellationToken).ConfigureAwait(false);
                    break;
                case RequestRejected { Reason: RejectionReason.StaleTurn or RejectionReason.InvalidEdit or RejectionReason.MessageRefused or RejectionReason.NoBattleOffer or RejectionReason.NotInBattle or RejectionReason.InvalidOrders }:
                    // The turn resolved first, an edit of the script did not fit, or the offer had passed: the next view says what stands.
                    break;
                case RequestRejected rejected:
                    throw new InvalidOperationException($"The host rejected a request: {rejected.Reason}. {rejected.Detail}");
                case SeatViewUpdate { View.Phase: MatchPhase.Planning } update:
                    needsPlan |= update.View.TurnNumber > plannedTurn;
                    if (needsPlan && update.View.ActiveBattle is null && !(options?.AfterTheAi == true && update.Seats.Any(status => status.Kind == SeatKind.Ai && status.Phase == SeatPhase.Planning)))
                    {
                        needsPlan = false;
                        plannedTurn = update.View.TurnNumber;
                        foreach (SeatEdit edit in options?.Passive == true ? [] : MissingEdits(update.View, map))
                        {
                            await transport.SendAsync(new EditRequest(plannedTurn, edit), cancellationToken).ConfigureAwait(false);
                        }

                        if (options?.StartBattleOn is { } hex && update.View is { TurnNumber: 1, Own.FoughtThisTurn: false })
                        {
                            await transport.SendAsync(new StartBattleRequest(hex), cancellationToken).ConfigureAwait(false);
                        }

                        if (options?.Word is { } word && options.WriteTo is { } partner)
                        {
                            await transport.SendAsync(new StageMessageRequest(plannedTurn, partner, word), cancellationToken).ConfigureAwait(false);
                        }

                        await transport.SendAsync(new ReadyRequest(plannedTurn, options?.Passive == true ? OrderSet.Empty : ScriptedPlay.Plan(update.View, map).Orders), cancellationToken).ConfigureAwait(false);
                    }

                    break;
            }
        }

        throw new IOException("The host closed the connection before the match ended.");
    }

    /// <summary>Gives the answers of a player to one beat of a battle.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the battle play a fixed function of the battle view. A cargo slot edit comes first when a carrier and an unembarked unit stand on one hex and nothing is embarked yet. Then the beat's orders: a step of the first unit toward the other side in the first three beats, and Exit Battle after them, so that a battle always ends.</para>
    /// <para>When to use: Once for each beat that the party sees.</para>
    /// <para>Expected outcome: One or two messages.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="fight">The seat's view of the battle.</param>
    /// <param name="me">The seat's owner.</param>
    private static List<ClientMessage> BattleAnswers(BattleView fight, Owner me)
    {
        List<ClientMessage> answers = [];
        BattleUnitView[] own = [.. fight.Units.Where(unit => unit.Owner == me).OrderBy(unit => unit.Id, StringComparer.Ordinal)];
        BattleUnitView[] other = [.. fight.Units.Where(unit => unit.Owner != me).OrderBy(unit => unit.Id, StringComparer.Ordinal)];
        BattleUnitView? carrier = own.FirstOrDefault(unit => unit.Type == UnitType.Naval);
        BattleUnitView? passenger = carrier is null ? null : own.FirstOrDefault(unit => unit.Type == UnitType.Infantry && unit.Cell == carrier.Cell && unit.EmbarkedOn is null);
        if (carrier is not null && passenger is not null && own.All(unit => unit.EmbarkedOn is null) && SubUnitId.TryParse(carrier.Id) is { } ship && SubUnitId.TryParse(passenger.Id) is { } rider)
        {
            answers.Add(new BattleCargoSlotRequest(carrier.Cell, ship, 1, rider));
        }

        if (fight.Beat > 3)
        {
            answers.Add(new ExitBattleRequest());
            return answers;
        }

        BattleUnitView? walker = own.FirstOrDefault(unit => unit.Type is UnitType.Infantry or UnitType.Armor && unit.EmbarkedOn is null && unit.Id != passenger?.Id);
        if (walker is null || other.Length == 0 || SubUnitId.TryParse(walker.Id) is not { } walkerId)
        {
            answers.Add(new BeatReadyRequest(fight.Beat, BeatOrders.None));
            return answers;
        }

        LatLng target = HexGrid.Center(other[0].Cell);
        HexCell? step = HexGrid.Disk(walker.Cell, 1).Where(cell => cell != walker.Cell && fight.Cells.Any(row => row.Cell == cell))
            .OrderBy(cell => Squared(HexGrid.Center(cell), target)).ThenBy(cell => cell.ToString(), StringComparer.Ordinal).Select(cell => (HexCell?)cell).FirstOrDefault();
        answers.Add(new BeatReadyRequest(fight.Beat, step is { } to ? BeatOrders.None with { Moves = [new BeatMove(walkerId, to)] } : BeatOrders.None));
        return answers;
    }

    /// <summary>Measures how far apart two points are, for ordering only.</summary>
    /// <remarks>
    /// <para>Purpose: Picks the neighbor hex that is nearest to a target without a map projection.</para>
    /// <para>When to use: By <see cref="BattleAnswers"/>.</para>
    /// <para>Expected outcome: The squared difference of latitude and longitude.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="from">One point.</param>
    /// <param name="to">The other.</param>
    private static double Squared(LatLng from, LatLng to) => ((from.Latitude - to.Latitude) * (from.Latitude - to.Latitude)) + ((from.Longitude - to.Longitude) * (from.Longitude - to.Longitude));

    /// <summary>Lists the edits that the view does not show yet, in the order they are given.</summary>
    /// <remarks>
    /// <para>Purpose: Makes the player a function of its view: the queue holds infantry equal to the turn number, one hire order stands, and one unit has a standing march.</para>
    /// <para>When to use: At the first view of each turn, including the first view after a load.</para>
    /// <para>Expected outcome: Between none and three edits. A view that shows all three gives none.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view of the turn.</param>
    /// <param name="map">The map of the match.</param>
    public static IReadOnlyList<SeatEdit> MissingEdits(MatchView view, GameMap map)
    {
        List<SeatEdit> edits = [];
        HexCell[] owned = [.. view.Controllers.Where(control => control.Owner == Owner.Of(view.Seat)).Select(control => control.Cell).Order()];
        if (owned.Length > 0 && !HoldsQueue(view, owned[0]))
        {
            edits.Add(new SetQueueEdit(owned[0], [new QueueEntry(QueueItem.Infantry, view.TurnNumber)]));
        }

        if (view.Own.HireOrders.IsDefaultOrEmpty && owned.Length > 0)
        {
            edits.Add(new PlaceHireEdit(HireKind.Raise, owned[^1], UnitType.Infantry, 1, null));
        }

        if (view.Own.StandingOrders.IsDefaultOrEmpty && ScriptedPlay.Plan(view, map).Orders.Moves is { IsDefaultOrEmpty: false } moves)
        {
            edits.Add(new AssignOrderEdit(moves[0].Unit, StandingOrderType.March, moves[0].To, null, null, [], null));
        }

        return edits;
    }

    /// <summary>Tells whether the view shows the wanted queue on a hex.</summary>
    /// <remarks>
    /// <para>Purpose: Decides whether the queue edit is still to be given.</para>
    /// <para>When to use: By <see cref="MissingEdits"/>.</para>
    /// <para>Expected outcome: True when the plan of the hex has exactly one entry, infantry, as many as the turn number.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view of the turn.</param>
    /// <param name="cell">The hex.</param>
    private static bool HoldsQueue(MatchView view, HexCell cell) =>
        !view.Own.Queues.IsDefaultOrEmpty && view.Own.Queues.Any(plan => plan.Cell == cell && plan.Queue.Length == 1 && plan.Queue[0] == new QueueEntry(QueueItem.Infantry, view.TurnNumber));
}

/// <summary>What a <see cref="ResumablePlayer"/> does about battles.</summary>
/// <remarks>
/// <para>Purpose: Keeps the battle behavior of a player in one value that a run script can hold.</para>
/// <para>When to use: In <see cref="RunScript.Player"/> choices of the saving tests.</para>
/// <para>Expected outcome: The player fights the first offered battle when <paramref name="Fights"/> is true, and starts a battle on the given hex in the first planning of the first turn, once, after its edits and before its Ready.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Fights">Whether to fight the first battle of each offer.</param>
/// <param name="StartBattleOn">The hex to start a battle on during the first planning, or null.</param>
/// <param name="Word">A line to write to another seat each turn before Ready, or null.</param>
/// <param name="WriteTo">The seat that the line is written to.</param>
/// <param name="FightUntilTurn">The last turn whose offers the player fights, or null for every turn. A contested hex is offered every turn, so a match that must play on past its last battle ignores the offers of the later turns.</param>
/// <param name="Passive">Whether the player gives no edit and no order and only presses Ready, so that its units stay where they are.</param>
/// <param name="AfterTheAi">Whether the player plans a turn only when every AI seat has its orders in, so that what the AI seats consulted is in a write before the player's first edit.</param>
internal sealed record PlayerOptions(bool Fights, HexCell? StartBattleOn = null, string? Word = null, SeatId? WriteTo = null, bool Passive = false, int? FightUntilTurn = null, bool AfterTheAi = false);
