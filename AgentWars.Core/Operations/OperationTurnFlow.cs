using System.Collections.Immutable;
using AgentWars.Core.Briefings;
using AgentWars.Core.Campaigns;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Memories;
using AgentWars.Core.Mercenaries;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Core.Units;

namespace AgentWars.Core.Operations;

/// <summary>Moves the operations of the led seats on after a turn.</summary>
/// <remarks>
/// <para>Purpose: Ports operationTurnFlow.ts. Each led seat steps its stored operations in the order of their ids, then the engine may launch one operation from the offer and one campaign lift. Seats that are out lose their operations.</para>
/// <para>When to use: Once for each resolved turn, after the turn number has gone up, knockouts are applied and the fog is refreshed.</para>
/// <para>Expected outcome: The match with the operations, cargo, standing orders and operation memory of the led seats moved on.</para>
/// <para>Exceptions: None. A failing seat keeps its operations as they were stored and is logged.</para>
/// </remarks>
public static class OperationTurnFlow
{
    /// <summary>Moves the operations of every led seat on and clears those of seats that are out.</summary>
    /// <remarks>
    /// <para>Purpose: Ports advanceOperationsAfterTurn.</para>
    /// <para>When to use: By the turn resolution.</para>
    /// <para>Expected outcome: The match after the operations of each led seat that is still in. A seat that fails keeps its operations as stored.</para>
    /// <para>Exceptions: None. A failure is logged and the turn goes on.</para>
    /// </remarks>
    /// <param name="map">The map being played.</param>
    /// <param name="state">The match after the turn.</param>
    /// <param name="ledSeats">The seats that a model leads.</param>
    public static MatchState AdvanceAfterTurn(GameMap map, MatchState state, IReadOnlySet<SeatId> ledSeats)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(ledSeats);
        GameLog.Debug("Advancing the operations after turn {0}", state.TurnNumber - 1);
        MatchState current = state;
        foreach (MatchSeat seat in state.Seats.Where(candidate => !candidate.IsActive && ledSeats.Contains(candidate.Id)))
        {
            current = current.WithSeat(seat.Id, own => own with
            {
                Memory = own.Memory with { Operations = [], OperationOffer = OperationOffer.Empty, OperationEventTurn = null, OperationNote = null },
            });
        }

        foreach (MatchSeat seat in state.Seats.Where(candidate => candidate.IsActive && ledSeats.Contains(candidate.Id)))
        {
            try
            {
                current = AdvanceForSeat(map, current, seat.Id);
            }
#pragma warning disable CA1031 // One seat's fault must not stop the turn for the others, whatever went wrong.
            catch (Exception exception)
#pragma warning restore CA1031
            {
                GameLog.Error(exception, "The operations of {0} could not be advanced and stay as stored", seat.Id);
            }
        }

        return current;
    }

    /// <summary>Moves the operations of one seat on.</summary>
    /// <remarks>
    /// <para>Purpose: Ports advanceOperationsForSeat. Units and cargo come from the view taken when the seat begins, and the standing orders from the match as the actions change it, as in the reference.</para>
    /// <para>When to use: By AdvanceAfterTurn.</para>
    /// <para>Expected outcome: The match with the seat's stored operations stepped, at most one operation launched from the offer and at most one campaign lift launched.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map being played.</param>
    /// <param name="state">The match after the turn.</param>
    /// <param name="seat">The seat.</param>
    public static MatchState AdvanceForSeat(GameMap map, MatchState state, SeatId seat)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        CommanderView view = CommanderView.ForEngine(map, state, seat);
        MatchSeat own = state.Seats.First(candidate => candidate.Id == seat);
        SeatTick tick = StepStored(view, state, seat);
        MatchState live = tick.State;
        List<Operation> kept = tick.Kept;
        HashSet<UnitId> withheld = tick.Withheld;
        bool seatEvent = tick.SeatEvent;
        OperationOffer offer = own.Memory.OperationOffer;
        bool launchedThisTick = false;
        PostureSettings settings = PostureSettings.ForSeat(own);
        ImmutableArray<CampaignCity> cities = CampaignObjectiveFlow.KnownCitiesFor(view, ImmutableHashSet<SeatId>.Empty);
        bool MayLaunch(OperationCandidate candidate) => OperationRules.EngineMayLaunch(
            candidate,
            settings.EngineLaunchMaxDefenders,
            CampaignPactPartners.HeldByPartner(state, seat, cities.FirstOrDefault(city => city.Cell == candidate.Objective)?.Owner));
        while (true)
        {
            ImmutableArray<OperationCandidate> candidates = OperationCandidates.ForSeat(new OperationCandidateRequest { View = view, Active = [.. kept], WithheldIds = withheld });
            OperationCandidate[] launchable = [.. candidates.Where(candidate => candidate.Method != OperationChoiceMethod.Land)];
            OperationOfferDecision decision = OperationOffers.Decide(state.TurnNumber, launchable.Length > 0, launchable.Any(MayLaunch), offer);
            offer = decision.Offer;
            seatEvent |= decision.Consult;
            if (!decision.Launch || launchedThisTick || launchable.FirstOrDefault(MayLaunch) is not { } chosen)
            {
                break;
            }

            var launched = new Operation
            {
                Id = OperationIds.Next(ReferenceSeatText.Of(state.Seats, seat), kept, state.TurnNumber),
                Method = chosen.Method == OperationChoiceMethod.Air ? OperationMethod.Air : OperationMethod.Sea,
                Objective = chosen.Objective,
                Muster = chosen.Muster,
                Landing = chosen.Method == OperationChoiceMethod.Air ? chosen.Landing : null,
                Units = chosen.Units,
                Carriers = chosen.Carriers,
                Phase = OperationPhase.Muster,
                Source = OperationSource.Engine,
                LaunchedTurn = state.TurnNumber,
                PhaseTurn = state.TurnNumber,
            };
            live = StepLaunched(map, view, live, seat, launched, kept);
            launchedThisTick = true;
            seatEvent = true;
        }

        int? liftLaunched = null;
        if (CampaignLiftLaunch.ForSeat(view, [.. kept], withheld) is { } lift)
        {
            int before = kept.Count;
            live = StepLaunched(map, view, live, seat, lift, kept);
            if (kept.Count > before)
            {
                seatEvent = true;
                liftLaunched = state.TurnNumber;
            }
        }

        bool offerEmpty = offer.AnnouncedTurn is null && offer.ClearOfferTurn is null;
        return live.WithSeat(seat, written =>
        {
            CommanderMemory memory = written.Memory with
            {
                Operations = [.. kept],
                OperationOffer = offerEmpty ? OperationOffer.Empty : offer,
                OperationEventTurn = seatEvent ? state.TurnNumber : written.Memory.OperationEventTurn,
            };
            return written with { Memory = liftLaunched is { } turn && memory.Campaign is { } campaign ? memory with { Campaign = campaign with { LiftLaunchedTurn = turn } } : memory };
        });
    }

    /// <summary>Steps the stored operations of a seat in the order of their ids.</summary>
    /// <remarks>
    /// <para>Purpose: The first half of <c>advanceOperationsForSeat</c>. Each operation is advanced, its actions are applied, the units it released are withheld from new operations, and a finished operation or a new phase counts as an event.</para>
    /// <para>When to use: By <see cref="AdvanceForSeat"/>, and by tests that replay a recorded tick without the engine's own launches.</para>
    /// <para>Expected outcome: The match after the actions, the operations that go on, the released units and whether the seat had an event.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view, with every unit of the match in it.</param>
    /// <param name="state">The match.</param>
    /// <param name="seat">The seat.</param>
    internal static SeatTick StepStored(CommanderView view, MatchState state, SeatId seat)
    {
        MatchSeat own = state.Seats.First(candidate => candidate.Id == seat);
        MatchState live = state;
        List<Operation> kept = [];
        HashSet<UnitId> withheld = [];
        bool seatEvent = false;
        foreach (Operation operation in own.Memory.Operations.OrderBy(stored => stored.Id, StringComparer.Ordinal))
        {
            OperationStep step = OperationAdvance.Advance(operation, OperationFactsBuilder.Build(view, operation, live));
            live = OperationActions.Apply(view.Map, live, seat, step.Actions).State;
            if (step.Next is { } next)
            {
                kept.Add(next);
            }

            withheld.UnionWith(step.ReleasedIds);
            seatEvent |= step.Outcome != OperationOutcome.Running || (step.Next is { } moved && moved.Phase != operation.Phase);
        }

        return new SeatTick(live, kept, withheld, seatEvent);
    }

    /// <summary>Takes the first step of an operation that was just launched.</summary>
    /// <remarks>
    /// <para>Purpose: The reference advances a launched operation once at once, applies its actions, and keeps it when it goes on.</para>
    /// <para>When to use: By <see cref="AdvanceForSeat"/> for the engine's launch and the campaign lift, and by tests that replay a recorded launch.</para>
    /// <para>Expected outcome: The match after the actions, with the operation added to <paramref name="kept"/> when it goes on.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="map">The map being played.</param>
    /// <param name="view">The seat's view, with every unit of the match in it.</param>
    /// <param name="live">The match as the actions of the tick have changed it.</param>
    /// <param name="seat">The seat.</param>
    /// <param name="launched">The operation, in its muster phase.</param>
    /// <param name="kept">The operations that go on.</param>
    internal static MatchState StepLaunched(GameMap map, CommanderView view, MatchState live, SeatId seat, Operation launched, List<Operation> kept)
    {
        OperationStep first = OperationAdvance.Advance(launched, OperationFactsBuilder.Build(view, launched, live));
        if (first.Next is { } started)
        {
            kept.Add(started);
        }

        return OperationActions.Apply(map, live, seat, first.Actions).State;
    }
}

/// <summary>What the stored operations of a seat did in one tick.</summary>
/// <remarks>
/// <para>Purpose: Carries the result of <see cref="OperationTurnFlow.StepStored"/> to the launches that follow.</para>
/// <para>When to use: By <see cref="OperationTurnFlow"/> and its tests.</para>
/// <para>Expected outcome: An immutable value.</para>
/// </remarks>
/// <param name="State">The match after the actions.</param>
/// <param name="Kept">The operations that go on.</param>
/// <param name="Withheld">The units that operations released.</param>
/// <param name="SeatEvent">Whether an operation ended or changed its phase.</param>
internal sealed record SeatTick(MatchState State, List<Operation> Kept, HashSet<UnitId> Withheld, bool SeatEvent);
