using System.Collections.Immutable;
using AgentWars.Core.Consultations;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Memories;
using AgentWars.Core.State;

namespace AgentWars.Core.Replies;

/// <summary>Marks a consultation as done: the turn, the strategy note and the broadcast.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>markSuccessfulConsultation</c> for a strategic consultation. The next consultation reads the turn, the loss events since this one and the strategy note, and the other commanders read the broadcast.</para>
/// <para>When to use: Once for each final reply.</para>
/// <para>Expected outcome: The seat's memory in the workspace holds the marks. Messages the seat had seen are marked by the part that handles messages.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
internal static class ConsultationMarks
{
    /// <summary>Writes the marks.</summary>
    /// <remarks>
    /// <para>Purpose: Sets the last consultation turn, clears the loss events and the combat marks since the consultation, keeps the strategy text of the turn and stores the cleaned broadcast. An empty broadcast stores nothing, and a second one for the same turn replaces the first.</para>
    /// <para>When to use: Once for each final reply.</para>
    /// <para>Expected outcome: True when the workspace took the change.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="strategy">The strategy text of the reply, or null to leave the turn's note as it is.</param>
    /// <param name="propaganda">The broadcast of the reply.</param>
    /// <param name="seen">The numbers of the messages that the situation showed as new, or the default value for none.</param>
    public static bool Mark(ConsultWorkspace workspace, string? strategy, string propaganda, ImmutableArray<int> seen = default)
    {
        int turn = workspace.View.State.TurnNumber;
        string body = ReplyReader.CleanPropaganda(propaganda);
        return workspace.TryApply(state => WithSeen(state.WithSeat(workspace.Seat, seat => seat with
        {
            Memory = seat.Memory with
            {
                LastConsultationTurn = turn,
                LossEvents = [],
                CombatSinceConsultation = [],
                TurnNotes = strategy is null ? seat.Memory.TurnNotes : WithStrategy(seat.Memory.TurnNotes, turn, strategy),
                Broadcasts = body.Length == 0 ? seat.Memory.Broadcasts : WithBroadcast(seat.Memory.Broadcasts, turn, body),
            },
        }), seen));
    }

    /// <summary>Marks the messages that the situation showed as seen.</summary>
    /// <remarks>
    /// <para>Purpose: A message that the commander was shown stops being new.</para>
    /// <para>When to use: By <see cref="Mark"/>.</para>
    /// <para>Expected outcome: The state with those messages seen. With none, the same state.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="seen">The numbers of the messages, or the default value for none.</param>
    /// <summary>Marks one consultation in a battle as done for the seat.</summary>
    /// <remarks>
    /// <para>Purpose: Ports <c>markSuccessfulConsultation</c> for a battle: the same turn stamp and loss clear, with the strategy and broadcast filed under the battle and its beat instead of the turn. The marks of units that fought since the last consultation stay, because the reference clears them only when it evaluates the triggers of a strategic consultation.</para>
    /// <para>When to use: Once for each final reply of a battle consultation.</para>
    /// <para>Expected outcome: The seat's last consultation turn is this turn, its losses since the last consultation are cleared, and the beat's entry holds the strategy and the cleaned broadcast. The seen messages are marked.</para>
    /// <para>Exceptions: An argument null exception when the workspace is missing, and an invalid operation exception when it holds no battle.</para>
    /// </remarks>
    /// <param name="workspace">The consultation's workspace.</param>
    /// <param name="strategy">The strategy of the reply, or null.</param>
    /// <param name="propaganda">The broadcast of the reply, not yet cleaned.</param>
    /// <param name="seen">The message IDs the briefing showed as new.</param>
    public static bool MarkBattle(ConsultWorkspace workspace, string? strategy, string propaganda, ImmutableArray<int> seen = default)
    {
        ArgumentNullException.ThrowIfNull(workspace);
        Battles.Battle battle = workspace.Battle?.Battle ?? throw new InvalidOperationException("The workspace holds no battle.");
        int turn = workspace.View.State.TurnNumber;
        var entry = new BattleBeatEntry(battle.Id, battle.Beat, strategy, ReplyReader.CleanPropaganda(propaganda)) { StrategicTurn = battle.StrategicTurn };
        return workspace.TryApply(state => WithSeen(state.WithSeat(workspace.Seat, seat => seat with
        {
            Memory = seat.Memory with
            {
                LastConsultationTurn = turn,
                LossEvents = [],
                BattleBeats = [.. seat.Memory.BattleBeats.Where(row => row.Battle != entry.Battle || row.Beat != entry.Beat), entry],
            },
        }), seen));
    }

    /// <summary>Marks the messages a briefing showed as seen.</summary>
    /// <remarks>
    /// <para>Purpose: Both marks of a consultation share this step.</para>
    /// <para>When to use: By <see cref="Mark"/> and <see cref="MarkBattle"/>.</para>
    /// <para>Expected outcome: The state with the messages marked, or the same state when none were shown.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The match.</param>
    /// <param name="seen">The message IDs.</param>
    private static MatchState WithSeen(MatchState state, ImmutableArray<int> seen) =>
        seen.IsDefaultOrEmpty ? state : state with { Diplomacy = MessageRules.MarkSeen(state.Diplomacy, seen) };

    /// <summary>Stores the strategy text in the note of one turn.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps one note for each turn, so a second consultation in the same turn replaces the text and a new turn adds a note.</para>
    /// <para>When to use: By <see cref="Mark"/> when the reply has a strategy.</para>
    /// <para>Expected outcome: A new array in which the note of that turn holds the strategy, added when none existed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="notes">The seat's notes so far. May be the default array.</param>
    /// <param name="turn">The turn number of the consultation.</param>
    /// <param name="strategy">The strategy text of the reply.</param>
    private static ImmutableArray<TurnNote> WithStrategy(ImmutableArray<TurnNote> notes, int turn, string strategy)
    {
        List<TurnNote> list = notes.IsDefault ? [] : [.. notes];
        int place = list.FindIndex(note => note.TurnNumber == turn);
        if (place >= 0)
        {
            list[place] = list[place] with { StrategyText = strategy };
        }
        else
        {
            list.Add(new TurnNote(turn, strategy));
        }

        return [.. list];
    }

    /// <summary>Stores the broadcast of one turn.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps one broadcast for each turn, so a second one for the same turn replaces the first.</para>
    /// <para>When to use: By <see cref="Mark"/> when the cleaned broadcast is not empty.</para>
    /// <para>Expected outcome: A new array in which the broadcast of that turn holds the body, added when none existed.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="broadcasts">The seat's broadcasts so far. May be the default array.</param>
    /// <param name="turn">The turn number of the consultation.</param>
    /// <param name="body">The cleaned broadcast text.</param>
    private static ImmutableArray<Broadcast> WithBroadcast(ImmutableArray<Broadcast> broadcasts, int turn, string body)
    {
        List<Broadcast> list = broadcasts.IsDefault ? [] : [.. broadcasts];
        int place = list.FindIndex(row => row.TurnNumber == turn);
        if (place >= 0)
        {
            list[place] = new Broadcast(turn, body);
        }
        else
        {
            list.Add(new Broadcast(turn, body));
        }

        return [.. list];
    }
}
