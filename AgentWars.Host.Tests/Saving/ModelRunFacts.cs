using AgentWars.Core.Consultations;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Seats;
using AgentWars.Core.State;
using AgentWars.Host.Recording;

namespace AgentWars.Host.Tests.Saving;

/// <summary>Reads what the led seats of a recorded match did, from its stored states and its logged exchanges.</summary>
/// <remarks>
/// <para>Purpose: A model-led load test proves little when every seat stays idle, so each test asks this class whether the first run really held a move, a standing order, a build queue, a hire, a memory, a callback, an agreement, a tool call, an unreadable reply that was repaired and a failed call.</para>
/// <para>When to use: In the model-led load tests, right after the uninterrupted run.</para>
/// <para>Expected outcome: <see cref="Missing"/> is empty when every one of them happened and was applied to the state, and not only written in a reply.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class ModelRunFacts
{
    /// <summary>Lists what the led seats of a run did not do.</summary>
    /// <remarks>
    /// <para>Purpose: One assertion for all of the facts above, with a name for each one that is missing.</para>
    /// <para>When to use: After <see cref="ResumedRun.RecordAsync"/>.</para>
    /// <para>Expected outcome: Names of the missing facts, or an empty list.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="run">The uninterrupted run.</param>
    /// <param name="led">The numbers of the seats that a model leads.</param>
    /// <param name="moves">Whether the replies move units.</param>
    /// <param name="builds">Whether the replies queue units and hire.</param>
    /// <param name="talks">Whether the seats talk, and so offer an agreement and set stances.</param>
    /// <param name="faults">Whether the replies failed once and could not be read once.</param>
    /// <param name="world">Whether the match has world map turns that give moves, standing orders and build queues. A battle-only match leaves those out.</param>
    public static IReadOnlyList<string> Missing(ResumedRun run, IReadOnlySet<int> led, bool world = true, bool faults = true, bool talks = true, bool builds = true, bool moves = true)
    {
        ArgumentNullException.ThrowIfNull(run);
        ArgumentNullException.ThrowIfNull(led);
        MatchState[] states = [.. run.Operations.Select(operation => operation.State)];
        bool Led(Owner owner) => owner.Seat is { } seat && led.Contains(seat.Number);
        bool LedSeat(SeatId seat) => led.Contains(seat.Number);
        MatchState opening = states[0];
        List<ConsultationExchangeFacts> logged = [.. run.Operations.Where(operation => operation.Step is not null).SelectMany(operation => operation.Step!.Records).Where(record => record.Payload is ConsultationExchangeFacts).Select(record => (ConsultationExchangeFacts)record.Payload)];

        Dictionary<string, bool> facts = new(StringComparer.Ordinal)
        {
            ["a callback"] = states.Any(state => state.Seats.Any(seat => LedSeat(seat.Id) && !seat.Memory.Callbacks.IsDefaultOrEmpty)),
            ["a tool call before the answer"] = logged.Any(facts => facts.Request.Contains("tool_call_id", StringComparison.Ordinal)),
        };
        if (talks)
        {
            facts["a proposed agreement"] = states.Any(state => state.Diplomacy.Agreements.Any(agreement => LedSeat(agreement.Seat) && agreement.Status == AgreementStatus.Proposed));
            facts["an agreement that became active"] = states.Any(state => state.Diplomacy.Agreements.Any(agreement => LedSeat(agreement.Seat) && agreement.Status == AgreementStatus.Active));
            facts["a stance"] = states.Any(state => !state.Diplomacy.Stances.IsDefaultOrEmpty && state.Diplomacy.Stances.Any(stance => LedSeat(stance.Seat)));
        }

        if (faults)
        {
            facts["an unreadable reply that was repaired"] = logged.Any(facts => facts.Request.Contains("requestOrders repair", StringComparison.Ordinal));
            facts["a failed call"] = logged.Any(facts => facts.HttpStatus == 503);
        }

        if (world)
        {
            facts["a memory entry"] = states.Any(state => state.Seats.Any(seat => LedSeat(seat.Id) && !seat.Memory.Entries.IsDefaultOrEmpty));
            if (moves)
            {
                facts["a move"] = states.Skip(1).Any(state => state.Units.Any(unit => Led(unit.Owner) && opening.Units.FirstOrDefault(first => first.Id == unit.Id) is { } before && before.Cell != unit.Cell));
            }

            facts["a standing order"] = states.Any(state => state.StandingOrders.Keys.Any(id => state.Units.FirstOrDefault(unit => unit.Id == id) is { } unit && Led(unit.Owner)));
            if (builds)
            {
                facts["a build queue"] = states.Any(state => state.Production.Any(pair => !pair.Value.Queue.IsDefaultOrEmpty && state.Control.TryGetValue(pair.Key, out Owner owner) && Led(owner)));
                // A hire order only lives while the turn resolves, so the stored states show the result: a mercenary unit of a led seat.
                facts["a hired mercenary"] = states.Any(state => state.Units.Any(unit => Led(unit.Owner) && unit.IsMercenary));
            }
        }

        return [.. facts.Where(pair => !pair.Value).Select(pair => pair.Key)];
    }

    /// <summary>Lists the turns after the first that a led seat was not asked for orders, and the ones it was.</summary>
    /// <remarks>
    /// <para>Purpose: A mode that consults a seat only when something happens must skip some seat on some turn, or the test of it proves nothing.</para>
    /// <para>When to use: In the test of the events-only mode.</para>
    /// <para>Expected outcome: One pair for each led seat and turn from 2 to the last full turn, with whether the log holds an orders request of the seat on the world map for that turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="run">The uninterrupted run.</param>
    /// <param name="led">The numbers of the seats that a model leads.</param>
    /// <param name="lastTurn">The last turn to look at.</param>
    public static IReadOnlyList<(int Seat, int Turn, bool Asked)> Consultations(ResumedRun run, IReadOnlySet<int> led, int lastTurn)
    {
        ArgumentNullException.ThrowIfNull(run);
        ArgumentNullException.ThrowIfNull(led);
        HashSet<(int Seat, int Turn)> asked =
        [
            .. run.Operations.Where(operation => operation.Step is not null).SelectMany(operation => operation.Step!.Records)
                .Where(record => record is { Seat: not null, Payload: ConsultationExchangeFacts { Place.Battle: null } facts } && facts.Request.Contains("\"label\":\"requestOrders", StringComparison.Ordinal))
                .Select(record => (record.Seat!.Value.Number, ((ConsultationExchangeFacts)record.Payload).Place.Turn)),
        ];
        return [.. led.Order().SelectMany(seat => Enumerable.Range(2, Math.Max(0, lastTurn - 1)).Select(turn => (seat, turn, asked.Contains((seat, turn)))))];
    }
}
