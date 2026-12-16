using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Briefing;
using AgentWars.Core.Battles.Tools;
using AgentWars.Core.Briefings;
using AgentWars.Core.Briefings.Notes;
using AgentWars.Core.Briefings.Orders;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Logging;
using AgentWars.Core.Maps;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Talk;

/// <summary>Reads the input of a talk prompt inside a battle.</summary>
/// <remarks>
/// <para>Purpose: Ports the battle form of <c>readTalkPromptInput</c>: a commander may write only to the other party of its battle, when that is a seat that may be written to. The input carries the beat, the opponent, the truce text and the beat notes, and no agreements, limits or standings.</para>
/// <para>When to use: At the start of a battle talk, with the state that holds the battle.</para>
/// <para>Expected outcome: The input, the seat it may write to, if any, and its code.</para>
/// <para>Exceptions: An invalid operation exception when the state holds no battle.</para>
/// </remarks>
public static class BattleTalkPromptReader
{
    /// <summary>Reads the input for one party.</summary>
    /// <remarks>
    /// <para>Purpose: Gathers the same parts as the turn form, narrowed to the battle.</para>
    /// <para>When to use: Once for each talk of a party.</para>
    /// <para>Expected outcome: No recipient when the opponent is the neutral garrison, has left the match, or may not be written to in the match's message mode.</para>
    /// <para>Exceptions: An argument null exception when an argument is missing.</para>
    /// </remarks>
    /// <param name="map">The map being played.</param>
    /// <param name="state">The state that holds the battle.</param>
    /// <param name="seat">The party that talks.</param>
    /// <param name="notes">The beat notes the party wrote in this battle.</param>
    public static TalkPromptRead Read(GameMap map, MatchState state, SeatId seat, IEnumerable<BattleBeatNote> notes)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(notes);
        Battle battle = state.Battle ?? throw new InvalidOperationException("The match holds no battle.");
        GameLog.Debug("Reading the battle talk prompt input of {0} in battle {1}", seat, battle.Id);
        CommanderView view = CommanderView.For(map, state, seat);
        MatchSeat own = state.Seats.First(candidate => candidate.Id == seat);
        ImmutableArray<TalkSide> sides = TalkSides.Read(view, true);
        SeatId? opponentId = BattleTalk.OpponentSeat(seat, battle);
        ImmutableArray<SeatId> addressable = [.. state.Seats.Where(other => other.IsActive && other.Id == opponentId && DiplomacyGates.MayExchange(state, true, seat, other.Id)).Select(other => other.Id)];
        ImmutableArray<string> codes = [.. addressable.Select(other => state.Seats.First(candidate => candidate.Id == other).Code.ToString())];
        ImmutableArray<TalkPartner> partners = DiplomacyGates.Mode(state, true) == SideMessageMode.HumanOnly
            ? [.. addressable.Select(other => state.Seats.First(candidate => candidate.Id == other)).Select(other => new TalkPartner(other.Home.DisplayName, other.Code.ToString()))]
            : [];
        MatchSeat? opponent = state.Seats.FirstOrDefault(candidate => candidate.Id == opponentId);
        ImmutableArray<BattleBeatNote> earlier = [.. notes.Where(note => note.Beat < battle.Beat).OrderBy(note => note.Beat)];
        string? lastStrategy = earlier.Length > 0 && !string.IsNullOrWhiteSpace(earlier[^1].StrategyText) ? earlier[^1].StrategyText : null;
        var input = new TalkPromptInput
        {
            OwnSideLabel = own.Home.DisplayName,
            TurnNumber = state.TurnNumber,
            Sides = sides,
            LastStrategy = lastStrategy,
            RecentTurnsSection = BattleRecentNotes.Build(BattleView.For(map, state, seat), notes, false),
            Threads = TalkSides.Threads(state, seat, true),
            Agreements = null,
            AgreementKinds = [],
            MessagePartners = partners,
            AgreementLimitsText = null,
            StandingsText = null,
            HoldFireText = SideRecordsSection.HoldText(view, null, battle),
            Broadcasts = BroadcastsSection.Build(state, seat, 2, battle),
            Battle = new TalkBattleInput(
                battle.Beat,
                opponent?.Home.DisplayName,
                opponent is not null && addressable.Contains(opponent.Id) ? opponent.Code.ToString() : null,
                opponent is null ? null : BattleTruceReader.Read(view, battle, opponentId, opponent.Home.DisplayName),
                DiplomacyGates.AgreementsEnabled(state, true),
                DiplomacyGates.AiMessagesEnabled(state, true)),
        };
        return new TalkPromptRead(seat, input, addressable, codes);
    }
}
