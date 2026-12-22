using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Briefings;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Randomness;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Talk;

/// <summary>Puts the results of a round of talks into a match.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>persistTalkRound</c> of the reference for the turn form: for each seat that spoke, in seat order, its messages, then its stances, then its agreements and its limit note.</para>
/// <para>When to use: Once for each round, after <see cref="TalkRound.RunAsync"/>, on the host's loop.</para>
/// <para>Expected outcome: The state with every seat's talk stored. A recipient that is out or that the mode no longer allows is skipped, and so are the agreements when AI messages are off.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class TalkResults
{
    /// <summary>Stores a round.</summary>
    /// <remarks>
    /// <para>Purpose: Reads the mode and the limits from the state it is given, so an option that changed during the round counts. A seat that spoke and offered no agreement still gets its old limit note removed.</para>
    /// <para>When to use: After the round has ended.</para>
    /// <para>Expected outcome: The stored state. A round of no results and a state with the mode off change nothing. A fault while one seat's results are stored drops only that seat's results, and the next seat starts from the state before it. This differs from the reference, where one failed write drops the whole round.</para>
    /// <para>Exceptions: An argument null exception when an argument is missing.</para>
    /// </remarks>
    /// <param name="map">The map being played.</param>
    /// <param name="state">The state to store into.</param>
    /// <param name="turn">The turn of the talks.</param>
    /// <param name="results">The results by seat number.</param>
    /// <param name="random">The random sources, for the draw that picks which new agreements pass a limit.</param>
    /// <param name="battle">The battle and beat that the talk was written in, or null for a talk of a turn.</param>
    public static TalkStored Store(GameMap map, MatchState state, int turn, ImmutableSortedDictionary<int, TalkResult> results, IRandomSources random, (BattleId Id, int Beat)? battle = null)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(results);
        ArgumentNullException.ThrowIfNull(random);
        ImmutableSortedDictionary<int, ImmutableArray<SideMessage>>.Builder sent = ImmutableSortedDictionary.CreateBuilder<int, ImmutableArray<SideMessage>>();
        ImmutableSortedDictionary<int, ImmutableArray<AgreementRecorded>>.Builder recorded = ImmutableSortedDictionary.CreateBuilder<int, ImmutableArray<AgreementRecorded>>();
        if (DiplomacyGates.Mode(state, true) == SideMessageMode.Off)
        {
            return new TalkStored(state, sent.ToImmutable(), recorded.ToImmutable());
        }

        MapCodes codes = MapCodes.For(map);
        MatchState current = state;
        foreach ((int number, TalkResult result) in results)
        {
            if (result.Reply is not { } reply || current.Seats.FirstOrDefault(seat => seat.Id.Number == number) is not { } seat)
            {
                continue;
            }

            try
            {
                (MatchState next, ImmutableArray<SideMessage> messages, ImmutableArray<AgreementRecorded> changes) = StoreSeat(current, codes, seat.Id, turn, reply, random, battle);
                current = next;
                if (!messages.IsEmpty)
                {
                    sent[number] = messages;
                }

                if (!changes.IsEmpty)
                {
                    recorded[number] = changes;
                }
            }
#pragma warning disable CA1031 // A fault while one seat's results are stored drops only that seat's results.
            catch (Exception exception)
#pragma warning restore CA1031
            {
                GameLog.Error(exception, "The talk of {0} could not be stored and is dropped", seat.Id);
            }
        }

        GameLog.Info("Stored a round of talks: {0} seats spoke of {1}", results.Count(pair => pair.Value.Reply is not null), results.Count);
        return new TalkStored(current, sent.ToImmutable(), recorded.ToImmutable());
    }

    /// <summary>Stores one seat's reply.</summary>
    /// <remarks>
    /// <para>Purpose: Messages first, then stances, then agreements with the limit note.</para>
    /// <para>When to use: By <see cref="Store"/>, once for each seat that spoke.</para>
    /// <para>Expected outcome: The new state, the messages stored and the agreement changes stored.</para>
    /// <para>Exceptions: Whatever a store step throws, which the caller turns into a dropped talk.</para>
    /// </remarks>
    /// <param name="state">The state before this seat.</param>
    /// <param name="codes">The codes of the map.</param>
    /// <param name="seat">The seat that spoke.</param>
    /// <param name="turn">The turn of the talk.</param>
    /// <param name="reply">What the seat said.</param>
    /// <param name="random">The random sources.</param>
    /// <param name="battle">The battle and beat that the talk was written in, or null.</param>
    private static (MatchState State, ImmutableArray<SideMessage> Messages, ImmutableArray<AgreementRecorded> Recorded) StoreSeat(MatchState state, MapCodes codes, SeatId seat, int turn, ParsedTalkReply reply, IRandomSources random, (BattleId Id, int Beat)? battle)
    {
        MatchState current = state;
        HashSet<SeatId> active = [.. state.Seats.Where(other => other.IsActive).Select(other => other.Id)];
        List<SideMessage> messages = [];
        foreach (TalkMessage message in reply.Messages)
        {
            if (!DiplomacyGates.MayExchange(current, true, seat, message.To) || !active.Contains(message.To))
            {
                continue;
            }

            (MatchDiplomacy withMessage, SideMessage added) = MessageRules.AddSent(current.Diplomacy, seat, message.To, message.Text, turn, battle);
            (MatchDiplomacy marked, ImmutableArray<SideMessage> stored) = StandInMessages.Stamp(current, withMessage, [added]);
            current = current with { Diplomacy = marked };
            messages.Add(stored[0]);
        }

        foreach (TalkStance stance in reply.Stances)
        {
            if (!DiplomacyGates.MayExchange(current, true, seat, stance.Toward))
            {
                continue;
            }

            (MatchDiplomacy withStance, _, _) = StanceRules.Upsert(current.Diplomacy, new SideStance(seat, stance.Toward, stance.Stance, stance.Reason, turn) { Trust = stance.Trust, Threat = stance.Threat });
            current = current with { Diplomacy = withStance };
        }

        ImmutableArray<AgreementRecorded> recorded = [];
        // The reference stores agreements and writes the limit note only for a strategic talk, so a talk inside a battle leaves the note of the last strategic reply as it was.
        if (battle is null && DiplomacyGates.AiMessagesEnabled(current, true))
        {
            AgreementRecordResult? outcome = reply.Agreements.IsEmpty ? null : AgreementRecording.Record(current, codes, seat, reply.Agreements, AgreementAvailability.Read(current).Limits, random);
            if (outcome is not null)
            {
                current = outcome.State;
                recorded = outcome.Recorded;
            }

            current = current with { Diplomacy = AgreementLimitNotes.Write(current.Diplomacy, seat, new AgreementLimitNote(seat, turn, outcome?.NotRecorded ?? [])) };
        }

        return (current, [.. messages], recorded);
    }
}
