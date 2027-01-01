using System.Collections.Immutable;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Geometry;
using AgentWars.Core.Relations;
using AgentWars.Core.Statistics;
using AgentWars.Core.Seats;
using AgentWars.Core.Recordings;
using AgentWars.Core.Turns;
using AgentWars.Core.Views;
using AgentWars.Host.Protocol;

namespace AgentWars.Host.Clients;

/// <summary>One thing that a screen takes from a <see cref="SeatClient"/>.</summary>
/// <remarks>
/// <para>Purpose: The host's messages arrive in an order the screen should not have to handle: a view may come before the playback of the turn that led to it. The client turns them into updates that a screen takes one at a time.</para>
/// <para>When to use: Read with <see cref="SeatClient.TryRead"/> and switch on the derived type.</para>
/// <para>Expected outcome: One of the derived records.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public abstract record ClientUpdate;

/// <summary>A new view, with the playback of the turn that led to it.</summary>
/// <remarks>
/// <para>Purpose: Lets a screen play back a turn and then show the state it ended in, from one update.</para>
/// <para>When to use: Handle it when it is read.</para>
/// <para>Expected outcome: The playback is null for the first view and for a view of the turn the screen already has.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="View">The view.</param>
/// <param name="Viewer">The seat the view belongs to, or null for every side. It comes from the message, because the host may have changed it.</param>
/// <param name="IsObserving">Whether the view is an observer's.</param>
/// <param name="Seats">The public status of every seat.</param>
/// <param name="Playback">What happened in the turn before, or null.</param>
public sealed record ViewArrived(MatchView View, SeatId? Viewer, bool IsObserving, ImmutableArray<SeatStatus> Seats, TurnPlayback? Playback) : ClientUpdate
{
    /// <summary>Whether this client may change the options for messages and agreements.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the screen whether to offer the controls.</para>
    /// <para>When to use: Read it with each view.</para>
    /// <para>Expected outcome: True only for the client that holds the host seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public bool CanChangeOptions { get; init; }

    /// <summary>The birth records of the units and casualties that the view names.</summary>
    /// <remarks>
    /// <para>Purpose: A human player reads the Bonuses tooltip of every unit it sees, and of a casualty in the turn summary.</para>
    /// <para>When to use: Read it with the view. It is never part of <see cref="MatchView"/>, so no AI side gets it.</para>
    /// <para>Expected outcome: One record for each unit in the view and each casualty of the last turn that the seat's report names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<UnitBirth> Births { get; init; } = [];

    /// <summary>The sight lines of the turn that the playback shows.</summary>
    /// <remarks>
    /// <para>Purpose: An observer's playback starts with lines from each AI commander's units to the units they saw. They come with the turn, beside the playback.</para>
    /// <para>When to use: Read with <see cref="Playback"/>.</para>
    /// <para>Expected outcome: Empty unless the host sent lines for this turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<SightBeam> Sights { get; init; } = [];

    /// <summary>The hexes that the seat lost without a fight, which the playback marks.</summary>
    /// <remarks>
    /// <para>Purpose: The melee combat stage marks them, as in the reference.</para>
    /// <para>When to use: Read with <see cref="Playback"/>.</para>
    /// <para>Expected outcome: Empty unless the host named hexes for this turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<HexCell> LostHexes { get; init; } = [];

    /// <summary>Every seat's last report, when the view is of every side.</summary>
    /// <remarks>
    /// <para>Purpose: A client that watches every side has no seat of its own, so no last report. The host sends each seat's last report instead, so the turn summary can name what every side did.</para>
    /// <para>When to use: Read it when the view is of every side.</para>
    /// <para>Expected outcome: One report for each seat that has one, in seat order, only when the observer sees every side. Empty for a player and for an observer who views as one seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<TurnReport> Reports { get; init; } = [];
}

/// <summary>The match has ended.</summary>
/// <remarks>
/// <para>Purpose: Carries the final view and the playback of the last turn, so it can be watched.</para>
/// <para>When to use: Handle it when it is read.</para>
/// <para>Expected outcome: The playback is null when the last turn has none for this client.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="View">The final view.</param>
/// <param name="Viewer">The seat the view belongs to, or null for every side.</param>
/// <param name="IsObserving">Whether the view is an observer's.</param>
/// <param name="Playback">What happened in the last turn, or null.</param>
public sealed record MatchFinished(MatchView View, SeatId? Viewer, bool IsObserving, TurnPlayback? Playback) : ClientUpdate
{
    /// <summary>Every seat's last report, when the view is of every side.</summary>
    /// <remarks>
    /// <para>Purpose: A client that watches every side has no seat of its own, so no last report. The host sends each seat's last report instead, so the turn summary can name what every side did.</para>
    /// <para>When to use: Read it when the view is of every side.</para>
    /// <para>Expected outcome: One report for each seat that has one, in seat order, only when the observer sees every side. Empty for a player and for an observer who views as one seat.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<TurnReport> Reports { get; init; } = [];

    /// <summary>The birth records of the units and casualties that the view names.</summary>
    /// <remarks>
    /// <para>Purpose: A human player reads the Bonuses tooltip of every unit it sees, and of a casualty in the turn summary.</para>
    /// <para>When to use: Read it with the view. It is never part of <see cref="MatchView"/>, so no AI side gets it.</para>
    /// <para>Expected outcome: One record for each unit in the view and each casualty of the last turn that the seat's report names.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<UnitBirth> Births { get; init; } = [];

    /// <summary>The sight lines of the turn that the playback shows.</summary>
    /// <remarks>
    /// <para>Purpose: An observer's playback starts with lines from each AI commander's units to the units they saw. They come with the turn, beside the playback.</para>
    /// <para>When to use: Read with <see cref="Playback"/>.</para>
    /// <para>Expected outcome: Empty unless the host sent lines for this turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<SightBeam> Sights { get; init; } = [];

    /// <summary>The hexes that the seat lost without a fight, which the playback marks.</summary>
    /// <remarks>
    /// <para>Purpose: The melee combat stage marks them, as in the reference.</para>
    /// <para>When to use: Read with <see cref="Playback"/>.</para>
    /// <para>Expected outcome: Empty unless the host named hexes for this turn.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<HexCell> LostHexes { get; init; } = [];
}

/// <summary>Messages that the client may read.</summary>
/// <remarks>
/// <para>Purpose: Keeps the history of messages apart from the view, which is sent again after every edit.</para>
/// <para>When to use: Handle it when it is read. A restart replaces the history that the screen has, and every other update adds lines after it.</para>
/// <para>Expected outcome: At most 200 lines in one update, oldest first. Nothing in a line tells a reader what it may not know.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="IsRestart">True on the first part of a whole history.</param>
/// <param name="Messages">The lines.</param>
public sealed record MessagesArrived(bool IsRestart, ImmutableArray<MessageLine> Messages) : ClientUpdate;

/// <summary>The broadcasts and strategy notes of the AI commanders arrived.</summary>
/// <remarks>
/// <para>Purpose: Tells the screen what every AI commander has said, whether its player is in, out or only watching.</para>
/// <para>When to use: Handle it when it is read, in order.</para>
/// <para>Expected outcome: At most 100 lines in one update. A line replaces an earlier one of the same side and turn, and a restart empties the list first. It is never a prompt, a reply or a memory.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="IsRestart">True on the first part of a whole history.</param>
/// <param name="Lines">The lines.</param>
public sealed record CommanderWordsArrived(bool IsRestart, ImmutableArray<CommanderWords> Lines) : ClientUpdate;

/// <summary>The agreements, stances and postures of the AI commanders arrived.</summary>
/// <remarks>
/// <para>Purpose: Tells the screen what the AI commanders agreed, felt and did, turn by turn, for the charts.</para>
/// <para>When to use: Merge it into the store when it is read, in order.</para>
/// <para>Expected outcome: At most 200 records. A restart empties the store first.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="IsRestart">True on the first part of a whole history.</param>
/// <param name="Records">The records of this part.</param>
public sealed record RelationsArrived(bool IsRestart, RelationsHistory Records) : ClientUpdate;

/// <summary>The side statistics that this client may see arrived.</summary>
/// <remarks>
/// <para>Purpose: Tells the screen the numbers behind the charts, turn by turn.</para>
/// <para>When to use: Merge it into the store when it is read, in order.</para>
/// <para>Expected outcome: At most 200 records. A restart empties the store first.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="IsRestart">True on the first part of a whole history.</param>
/// <param name="Records">The records of this part.</param>
public sealed record StatisticsArrived(bool IsRestart, StatisticsHistory Records) : ClientUpdate;

/// <summary>The host refused a request.</summary>
/// <remarks>
/// <para>Purpose: Tells the screen why, so it can say so.</para>
/// <para>When to use: Handle it when it is read. It is never held back.</para>
/// <para>Expected outcome: A reason and one sentence of detail.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Reason">Why the request was refused.</param>
/// <param name="Detail">One sentence of detail.</param>
public sealed record RequestRefused(RejectionReason Reason, string Detail) : ClientUpdate;

/// <summary>The host offers the seat tactical battles to answer.</summary>
/// <remarks>
/// <para>Purpose: Asks the screen which battle, if any, to fight.</para>
/// <para>When to use: Handle it when it is read, and always answer with a battle choice.</para>
/// <para>Expected outcome: The offered hexes of the turn.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="TurnNumber">The turn of the offer.</param>
/// <param name="Offered">The hexes that may be fought.</param>
public sealed record BattleOffered(int TurnNumber, ImmutableArray<OfferedHex> Offered) : ClientUpdate
{
    /// <summary>The contested hexes that the seat sees and cannot fight, which resolve on the world map.</summary>
    /// <remarks>
    /// <para>Purpose: The list's "Resolve on the world map this turn" part.</para>
    /// <para>When to use: Read with <see cref="Offered"/>.</para>
    /// <para>Expected outcome: Empty for an observer's offer.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    public ImmutableArray<OfferedHex> WorldMapOnly { get; init; } = [];
}

/// <summary>The host told this client of the battle in progress, or of its end.</summary>
/// <remarks>
/// <para>Purpose: Delivers a battle update in arrival order. It is never paired with a view, because the host sends views first and the battle after them.</para>
/// <para>When to use: Handle it when it is read.</para>
/// <para>Expected outcome: A view or a notice, and the playback of the beat before when the viewer may see it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="View">The whole battle, or null.</param>
/// <param name="Notice">That a battle is fought or has ended, or null when the client has the view.</param>
/// <param name="Playback">The beat that was just played, or null.</param>
public sealed record BattleArrived(BattleView? View, BattleNotice? Notice, BeatPlayback? Playback) : ClientUpdate
{
    /// <summary>The battle as it stands after the beat that ended it, or null.</summary>
    public BattleView? Final { get; init; }
}

/// <summary>The host kept a seat for this player and sent the token that takes it back.</summary>
/// <remarks>
/// <para>Purpose: Lets the client remember the token for the run, so that a lost connection can sign in again without the password.</para>
/// <para>When to use: Handle it when it is read. It arrives once, when the player takes a seat, and never to a player of the host's own process.</para>
/// <para>Expected outcome: The client keeps the token in memory. It is never logged or shown.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Seat">The seat the token is for.</param>
/// <param name="Token">The 32 bytes of the token.</param>
public sealed record SeatTokenArrived(SeatId Seat, byte[] Token) : ClientUpdate;

/// <summary>A clock started, stopped, went on or ended.</summary>
/// <remarks>
/// <para>Purpose: Lets the match screen show the clock and count it down.</para>
/// <para>When to use: Read from <see cref="SeatClient.TryRead"/>.</para>
/// <para>Expected outcome: A total of zero means that no clock of this kind is active.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Kind">The clock.</param>
/// <param name="Total">The whole time of the clock.</param>
/// <param name="Remaining">The time left when the host sent this.</param>
/// <param name="Running">Whether the time runs down.</param>
public sealed record ClockChanged(ClockKind Kind, TimeSpan Total, TimeSpan Remaining, bool Running) : ClientUpdate;

/// <summary>The host asks for the draft orders because a clock ran out.</summary>
/// <remarks>
/// <para>Purpose: The screen answers with its drafts through the same code as Ready and locks its order panel.</para>
/// <para>When to use: Read from <see cref="SeatClient.TryRead"/>.</para>
/// <para>Expected outcome: The answer goes out through <see cref="SeatClient.TimedReadyAsync"/> or <see cref="SeatClient.TimedBeatReadyAsync"/>.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Kind">A turn or a beat.</param>
/// <param name="Number">The turn number or the beat number.</param>
public sealed record SendNowArrived(ClockKind Kind, int Number) : ClientUpdate;

/// <summary>The host dropped some draft orders when time ran out.</summary>
/// <remarks>
/// <para>Purpose: Lets the screen tell the player what was dropped.</para>
/// <para>When to use: Read from <see cref="SeatClient.TryRead"/>.</para>
/// <para>Expected outcome: One sentence for each dropped order.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Kind">Whether the orders were for a turn or a beat.</param>
/// <param name="Problems">The reasons.</param>
public sealed record OrdersDroppedArrived(ClockKind Kind, ImmutableArray<string> Problems) : ClientUpdate;

/// <summary>The lobby's state changed.</summary>
/// <remarks>
/// <para>Purpose: Gives the host and join screens the seats, the options and what this player may do, as the host sent them.</para>
/// <para>When to use: Handle it when it is read, while the stage is the lobby.</para>
/// <para>Expected outcome: The newest state; an older one is never read after it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="State">The state as the host sent it.</param>
public sealed record LobbyChanged(LobbyStateUpdate State) : ClientUpdate;

/// <summary>Lines of the lobby's chat arrived.</summary>
/// <remarks>
/// <para>Purpose: Gives the chat panel the lines it has not seen.</para>
/// <para>When to use: Handle it when it is read.</para>
/// <para>Expected outcome: At most the last hundred lines. A restart replaces the panel's lines instead of adding to them.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="IsRestart">Whether the lines replace what the panel holds.</param>
/// <param name="Lines">The lines.</param>
public sealed record LobbyChatArrived(bool IsRestart, ImmutableArray<LobbyChatLine> Lines) : ClientUpdate;

/// <summary>The lobby is about to become a match.</summary>
/// <remarks>
/// <para>Purpose: Tells the client to load the map and wait for its first view.</para>
/// <para>When to use: Handle it when it is read.</para>
/// <para>Expected outcome: Followed by the first view of the match, or by the lobby's state again when the start failed.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="MapId">The map to load.</param>
/// <param name="Seat">The seat this player holds in the match, from 1, or null for a player who watches.</param>
public sealed record MatchStarted(string MapId, int? Seat) : ClientUpdate;

/// <summary>The match was held or let go.</summary>
/// <remarks>
/// <para>Purpose: Gives the banner and the Players tab the reason, the seats that are waited for and the open question.</para>
/// <para>When to use: Handle it when it is read.</para>
/// <para>Expected outcome: The newest pause state.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Pause">The state as the host sent it.</param>
public sealed record PauseChanged(PauseUpdate Pause) : ClientUpdate;

/// <summary>The players of the match changed.</summary>
/// <remarks>
/// <para>Purpose: Gives the Players tab a row for each seat with the name, presence and round trip.</para>
/// <para>When to use: Handle it when it is read.</para>
/// <para>Expected outcome: The newest list.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Players">The list as the host sent it.</param>
public sealed record PlayersChanged(PlayersUpdate Players) : ClientUpdate;

/// <summary>The commanders' status changed.</summary>
/// <remarks>
/// <para>Purpose: Gives the Command tab the state, cost and think time of each commander.</para>
/// <para>When to use: Handle it when it is read.</para>
/// <para>Expected outcome: The newest rows, for the sides this seat may see.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Rows">The rows as the host sent them.</param>
public sealed record CommanderStatusArrived(ImmutableArray<CommanderStatusRow> Rows) : ClientUpdate;

/// <summary>The host answered a request for the steps of the playback.</summary>
/// <remarks>
/// <para>Purpose: Carries the list, or why there is none.</para>
/// <para>When to use: Read from the client's updates.</para>
/// <para>Expected outcome: The answer, with its request number.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Answer">The answer.</param>
public sealed record ReplayTimelineArrived(ReplayTimelineUpdate Answer) : ClientUpdate;

/// <summary>The host answered a request for the turns of a replay.</summary>
/// <remarks>
/// <para>Purpose: Gives the replay the turns it can show, or the sentence that says why none.</para>
/// <para>When to use: Handle it when it is read, and drop it when its request number is not the newest.</para>
/// <para>Expected outcome: Carries the number of the request it answers.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Answer">The answer as the host sent it.</param>
public sealed record ReplayTurnsArrived(ReplayTurnsUpdate Answer) : ClientUpdate;

/// <summary>The host answered a request for one turn of a replay.</summary>
/// <remarks>
/// <para>Purpose: Gives the replay one recorded turn, cut to what this seat may see.</para>
/// <para>When to use: Handle it when it is read, and drop it when its request number is not the newest.</para>
/// <para>Expected outcome: Carries the number of the request it answers.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Answer">The answer as the host sent it.</param>
public sealed record ReplayStepArrived(ReplayStepUpdate Answer) : ClientUpdate;

/// <summary>The host answered a request for the beats of a battle's replay.</summary>
/// <remarks>
/// <para>Purpose: Gives the beat replay the beats it can show, or the sentence that says why none.</para>
/// <para>When to use: Handle it when it is read, and drop it when its request number is not the newest.</para>
/// <para>Expected outcome: Carries the number of the request it answers.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Answer">The answer as the host sent it.</param>
public sealed record ReplayBeatsArrived(ReplayBeatsUpdate Answer) : ClientUpdate;

/// <summary>The host answered a request for one beat of a battle's replay.</summary>
/// <remarks>
/// <para>Purpose: Gives the beat replay one recorded beat, cut to what this seat may see of the battle.</para>
/// <para>When to use: Handle it when it is read, and drop it when its request number is not the newest.</para>
/// <para>Expected outcome: Carries the number of the request it answers.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Answer">The answer as the host sent it.</param>
public sealed record ReplayBeatArrived(ReplayBeatUpdate Answer) : ClientUpdate;

/// <summary>The host said why it ends the connection.</summary>
/// <remarks>
/// <para>Purpose: Lets the screen show the reason, and tells it not to try again when the host chose to end the connection.</para>
/// <para>When to use: Handle it when it is read. It comes just before <see cref="ConnectionClosed"/>.</para>
/// <para>Expected outcome: The connection closes after it. A screen that does not know it can ignore it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
/// <param name="Reason">Why the host ended the connection.</param>
public sealed record GoodbyeArrived(GoodbyeReason Reason) : ClientUpdate;

/// <summary>The connection to the host has closed.</summary>
/// <remarks>
/// <para>Purpose: Tells the screen that nothing more will arrive.</para>
/// <para>When to use: Handle it when it is read. It is the last update.</para>
/// <para>Expected outcome: Nothing follows it.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public sealed record ConnectionClosed : ClientUpdate;
