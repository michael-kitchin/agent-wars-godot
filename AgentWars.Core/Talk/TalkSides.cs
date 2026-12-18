using System.Collections.Immutable;
using AgentWars.Core.Briefings;
using AgentWars.Core.Briefings.Notes;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Logging;
using AgentWars.Core.Losses;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Talk;

/// <summary>Reads the sides and the message threads that a seat sees in its prompts.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>readTalkSides</c> and <c>readSideMessageThreads</c> of the reference. Everything about other sides comes through the commander's view and its own diplomacy.</para>
/// <para>When to use: By the Messages section of the orders prompt and by the talk prompt.</para>
/// <para>Expected outcome: The sides in seat order, and the threads with the sides that the seat may write to.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class TalkSides
{
    /// <summary>The most recent lines that a thread shows.</summary>
    public const int ThreadPromptLines = 8;

    /// <summary>How many turns after an attack a friendly stance counts as in conflict with it.</summary>
    private const int StanceConflictRecentTurns = 2;

    /// <summary>Reads every side of the match as the seat sees it.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>readTalkSides</c>. A stance shows only for a side that the seat may exchange messages with.</para>
    /// <para>When to use: By the Messages section and the talk prompt.</para>
    /// <para>Expected outcome: One entry for each seat, in seat order, with the record text and the stance conflict.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="view">The seat's view.</param>
    /// <param name="talkEnabled">Whether the talk stage is on.</param>
    public static ImmutableArray<TalkSide> Read(CommanderView view, bool talkEnabled)
    {
        ArgumentNullException.ThrowIfNull(view);
        GameLog.Trace("Reading the sides of {0}", view.Seat);
        MatchState state = view.State;
        SideCombatRecordSet? set = SideRecordsSection.Records(view, view.BattleRows);
        ImmutableArray<SideStance> stances = CommanderDiplomacy.For(state, view.Seat).Stances;
        List<TalkSide> sides = [];
        foreach (MatchSeat seat in state.Seats)
        {
            bool own = seat.Id == view.Seat;
            SideStance? stance = own || !DiplomacyGates.MayExchange(state, talkEnabled, view.Seat, seat.Id) ? null : stances.FirstOrDefault(row => row.Toward == seat.Id);
            string code = seat.Code.ToString();
            SideCombatRecord? record = own ? null : set?.Records.FirstOrDefault(row => row.Side == Owner.Of(seat.Id));
            string? text = null;
            if (record is not null && set is not null)
            {
                string recordText = SideRecordsSection.Text(record, code, set.FirstTurn, set.LastTurn);
                string? conflict = Conflict(code, stance?.Stance, record.LatestTurnAttackedYou, state.TurnNumber);
                text = conflict is null ? recordText : $"{recordText} {conflict}";
            }

            sides.Add(new TalkSide
            {
                Code = code,
                Label = seat.Home.DisplayName,
                IsOwn = own,
                OutTurn = seat.Knockout?.Turn,
                Stance = stance?.Stance,
                StanceReason = stance?.Reason,
                Trust = stance?.Trust,
                Threat = stance?.Threat,
                Record = text,
            });
        }

        return [.. sides];
    }

    /// <summary>Writes the sentence about a friendly stance toward a side that destroyed units of the seat lately.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>formatStanceConflict</c>.</para>
    /// <para>When to use: When a side's record is built.</para>
    /// <para>Expected outcome: The sentence for a cordial or friendly stance and an attack in the last turns. Otherwise null.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="code">The side's code.</param>
    /// <param name="stance">The seat's stance toward it.</param>
    /// <param name="latestTurnAttackedYou">The latest turn on which it destroyed units of the seat.</param>
    /// <param name="currentTurn">The current turn.</param>
    private static string? Conflict(string code, Stance? stance, int? latestTurnAttackedYou, int currentTurn) =>
        stance is Stance.Cordial or Stance.Friendly && latestTurnAttackedYou is { } turn && turn >= currentTurn - StanceConflictRecentTurns
            ? $"Your stance toward {code} is {StanceNames.Of(stance.Value)}, but {code} destroyed your units on turn {turn}."
            : null;

    /// <summary>Reads the message threads of the seat.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>readSideMessageThreads</c>. Sides that left the match show only when a thread holds lines. A thread never holds a message that was sent to every side, or one between two other seats.</para>
    /// <para>When to use: By the Messages section and the talk prompt.</para>
    /// <para>Expected outcome: One thread for each active side that the seat may write to, then one for each departed side that has lines.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="seat">The commander's seat.</param>
    /// <param name="talkEnabled">Whether the talk stage is on.</param>
    public static ImmutableArray<TalkThread> Threads(MatchState state, SeatId seat, bool talkEnabled)
    {
        ArgumentNullException.ThrowIfNull(state);
        List<(bool Active, TalkThread Thread)> threads = [];
        foreach (MatchSeat other in state.Seats.Where(candidate => DiplomacyGates.MayExchange(state, talkEnabled, seat, candidate.Id)))
        {
            ImmutableArray<TalkLine> lines =
            [
                .. MessageRules.Thread(state.Diplomacy, seat, other.Id, ThreadPromptLines, message => StandInMessages.MayHold(state, seat, message))
                    .Select(message => new TalkLine(message.TurnNumber, message.From == seat, message.Text, message.To == seat && !message.IsSeen, message.Id)),
            ];
            threads.Add((other.IsActive, new TalkThread(other.Code.ToString(), lines)));
        }

        return [.. threads.Where(row => row.Active).Select(row => row.Thread), .. threads.Where(row => !row.Active && row.Thread.Lines.Length > 0).Select(row => row.Thread)];
    }
}
