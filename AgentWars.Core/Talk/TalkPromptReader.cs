using System.Collections.Immutable;
using AgentWars.Core.Briefings;
using AgentWars.Core.Briefings.Campaign;
using AgentWars.Core.Briefings.Notes;
using AgentWars.Core.Briefings.Orders;
using AgentWars.Core.Diplomacy;
using AgentWars.Core.Logging;
using AgentWars.Core.Losses;
using AgentWars.Core.Maps;
using AgentWars.Core.Memories;
using AgentWars.Core.Seats;
using AgentWars.Core.State;

namespace AgentWars.Core.Talk;

/// <summary>Reads the input of a talk prompt from a match.</summary>
/// <remarks>
/// <para>Purpose: Ports <c>readTalkPromptInput</c> of the reference for the turn form. One function fills the record from the seat's view, its memory and the diplomacy gates, and the two texts are written from the record alone.</para>
/// <para>When to use: At the start of a talk, with the state the talk is written from.</para>
/// <para>Expected outcome: The input, the seats the seat may write to and their codes.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public static class TalkPromptReader
{
    /// <summary>Reads the input for one seat.</summary>
    /// <remarks>
    /// <para>Purpose: Gathers the sides, the standings, the agreements with their limits, the held fire, the notes, the broadcasts and the threads, and names the seats the seat may write to.</para>
    /// <para>When to use: Once for each talk of a seat.</para>
    /// <para>Expected outcome: The seats it may write to are the active ones that the message mode lets it exchange messages with. Public is never one of them. In the human-only mode those seats are also named as the partners.</para>
    /// <para>Exceptions: An argument null exception when an argument is missing.</para>
    /// </remarks>
    /// <param name="map">The map being played.</param>
    /// <param name="state">The state the talk is written from.</param>
    /// <param name="seat">The seat that talks.</param>
    public static TalkPromptRead Read(GameMap map, MatchState state, SeatId seat)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(state);
        GameLog.Debug("Reading the talk prompt input of {0} on turn {1}", seat, state.TurnNumber);
        CommanderView view = CommanderView.For(map, state, seat);
        MatchSeat own = state.Seats.First(candidate => candidate.Id == seat);
        ImmutableArray<TalkSide> sides = TalkSides.Read(view, true);
        ImmutableArray<SeatId> addressable = [.. state.Seats.Where(other => other.IsActive && DiplomacyGates.MayExchange(state, true, seat, other.Id)).Select(other => other.Id)];
        ImmutableArray<string> codes = [.. addressable.Select(other => state.Seats.First(candidate => candidate.Id == other).Code.ToString())];
        ImmutableArray<TalkPartner> partners = DiplomacyGates.Mode(state, true) == SideMessageMode.HumanOnly
            ? [.. addressable.Select(other => PartnerOf(state.Seats.First(candidate => candidate.Id == other)))]
            : [];
        bool agreementsAllowed = DiplomacyGates.AiMessagesEnabled(state, true);
        ImmutableArray<AgreementKind> kinds = agreementsAllowed ? [.. AgreementAvailability.Read(state).Kinds] : [];
        bool hidden = !agreementsAllowed || kinds.Length == 0;
        ImmutableArray<TurnNote> notes = TurnNoteHistory.Recent(own.Memory.TurnNotes, state.TurnNumber);
        string? lastStrategy = notes.Length > 0 && !string.IsNullOrWhiteSpace(notes[^1].StrategyText) ? notes[^1].StrategyText : null;
        var input = new TalkPromptInput
        {
            OwnSideLabel = own.Home.DisplayName,
            TurnNumber = state.TurnNumber,
            Sides = sides,
            LastStrategy = lastStrategy,
            RecentTurnsSection = RecentTurnNotesSection.Build(view, view.BattleRows),
            Threads = TalkSides.Threads(state, seat, true),
            Agreements = hidden ? null : OrdersSideSections.Agreements(view),
            AgreementKinds = kinds,
            MessagePartners = partners,
            AgreementLimitsText = hidden ? null : LimitsText(state, seat, sides, addressable),
            StandingsText = ScenarioProgressSection.StandingsBody(view),
            HoldFireText = SideRecordsSection.HoldText(view, SideRecordsSection.Records(view, view.BattleRows)),
            Broadcasts = BroadcastsSection.Build(state, seat, 2),
        };
        return new TalkPromptRead(seat, input, addressable, codes);
    }

    /// <summary>Names a seat as a partner.</summary>
    /// <remarks>
    /// <para>Purpose: The system text names a partner by home region and code.</para>
    /// <para>When to use: By <see cref="Read"/>.</para>
    /// <para>Expected outcome: The label and code.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="seat">The partner's seat.</param>
    private static TalkPartner PartnerOf(MatchSeat seat) => new(seat.Home.DisplayName, seat.Code.ToString());

    /// <summary>Writes the limits section for the sides the seat may write to.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the seat how many agreements of each kind it may hold, and which it could not record last turn.</para>
    /// <para>When to use: By <see cref="Read"/>, while agreements are shown.</para>
    /// <para>Expected outcome: The text, or null when the limits cannot be read.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="state">The state.</param>
    /// <param name="seat">The seat that talks.</param>
    /// <param name="sides">The sides, for their names.</param>
    /// <param name="others">The seats the limits are written for.</param>
    private static string? LimitsText(MatchState state, SeatId seat, ImmutableArray<TalkSide> sides, ImmutableArray<SeatId> others)
    {
        ImmutableArray<AgreementLimitRow>? rows = AgreementLimitRows.Read(state, seat, state.TurnNumber);
        if (rows is not { } known)
        {
            return null;
        }

        ImmutableArray<AgreementLimitSide> otherSides =
        [
            .. others.Select(other =>
            {
                string code = state.Seats.First(candidate => candidate.Id == other).Code.ToString();
                return new AgreementLimitSide(other, sides.FirstOrDefault(side => string.Equals(side.Code, code, StringComparison.Ordinal))?.Label ?? code, code);
            }),
        ];
        return AgreementLimitText.Format(known, otherSides, AgreementLimitNotes.Of(state.Diplomacy, seat));
    }
}
