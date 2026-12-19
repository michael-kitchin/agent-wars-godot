namespace AgentWars.Host.Protocol;

/// <summary>Why the host refused a request.</summary>
/// <remarks>
/// <para>Purpose: Gives a client a stable reason to act on, apart from the human-readable detail.</para>
/// <para>When to use: Carried by <see cref="RequestRejected"/>.</para>
/// <para>Expected outcome: One reason for each rejected request.</para>
/// <para>Exceptions: None.</para>
/// </remarks>
public enum RejectionReason
{
    /// <summary>The claimed seat is not in this match.</summary>
    /// <remarks>
    /// <para>Purpose: Separates a seat this match does not have from one that is taken.</para>
    /// <para>When to use: On a claim for a seat number above the match's seat count.</para>
    /// <para>Expected outcome: Claiming the same seat again fails again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    UnknownSeat,

    /// <summary>The claimed seat is an AI seat.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps clients from taking over a commander's seat.</para>
    /// <para>When to use: On a claim for an AI seat.</para>
    /// <para>Expected outcome: Claiming the same seat again fails again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    SeatNotHuman,

    /// <summary>Another client holds the claimed seat.</summary>
    /// <remarks>
    /// <para>Purpose: Protects a seat from a second client.</para>
    /// <para>When to use: On a claim while another client holds the seat.</para>
    /// <para>Expected outcome: The claim can succeed later, if that client drops.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    SeatTaken,

    /// <summary>The client already holds a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps each connection to one seat, so a client never receives two seats' views.</para>
    /// <para>When to use: On a second claim from one connection, even for the same seat.</para>
    /// <para>Expected outcome: The client keeps the seat it has.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    AlreadySeated,

    /// <summary>The client asked for something before it claimed a seat.</summary>
    /// <remarks>
    /// <para>Purpose: Reports a request that the host cannot tie to a seat.</para>
    /// <para>When to use: On Ready, edit or un-Ready from a connection that holds no seat.</para>
    /// <para>Expected outcome: The client can claim a seat and send the request again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    NoSeat,

    /// <summary>The request named a turn that is not the current one.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps orders for one turn from counting in another.</para>
    /// <para>When to use: On Ready, edit or un-Ready that names another turn, which can happen when the turn resolves while the request is on its way.</para>
    /// <para>Expected outcome: The client can ignore it and plan from its newest view.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    StaleTurn,

    /// <summary>The moves failed the host's checks.</summary>
    /// <remarks>
    /// <para>Purpose: Reports a Ready whose moves were refused as a whole, with the reason of the first bad move in the detail.</para>
    /// <para>When to use: On Ready with an illegal move or two moves for one unit.</para>
    /// <para>Expected outcome: None of the new moves count, and moves the seat committed earlier still stand.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    InvalidOrders,

    /// <summary>The edit failed the rules.</summary>
    /// <remarks>
    /// <para>Purpose: Reports an edit that the edit rules refused, with their text in the detail.</para>
    /// <para>When to use: On an edit that cannot be applied, such as a hire without credits.</para>
    /// <para>Expected outcome: The seat's plan is unchanged, except after a queue edit with some entries that cannot be built. The other entries of that queue apply, and the seat's new view follows the rejection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    InvalidEdit,

    /// <summary>The seat is Ready, so it cannot change its plan.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps a committed plan from changing under the other seats. Ready commits a plan, and the player withdraws it first.</para>
    /// <para>When to use: On an edit from a seat that is Ready.</para>
    /// <para>Expected outcome: The client sends un-Ready, edits, and sends Ready again.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    SeatReady,

    /// <summary>The client may not observe, or may not give orders as an observer.</summary>
    /// <remarks>
    /// <para>Purpose: Keeps observers out of a match that a human still plays, and keeps observers from changing it.</para>
    /// <para>When to use: On an observe request while a human seat is playing or when the seat to watch is missing or out, and on an edit from an observer.</para>
    /// <para>Expected outcome: The client stays as it was.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    ObserveRefused,

    /// <summary>The message cannot be written or sent.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the sender why a draft was refused, with the reason in the rejection's detail.</para>
    /// <para>When to use: On a stage request that the message rules refuse: a sender who is not a player, a recipient who is out, a text with nothing in it.</para>
    /// <para>Expected outcome: The state is as it was.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    MessageRefused,

    /// <summary>A request to change the options came from a client that does not hold the host seat.</summary>
    /// <remarks>
    /// <para>Purpose: Only the host seat changes the options, as the reference's one player does.</para>
    /// <para>When to use: On a change request from a seat that is not the host seat, from a client with no seat, or while the host seat is vacant.</para>
    /// <para>Expected outcome: The options are as they were.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    NotHostSeat,

    /// <summary>A request to change the options held a value that no option has.</summary>
    /// <remarks>
    /// <para>Purpose: A process can send a missing set or a number in place of an allowance. A socket never carries one, because the codec refuses it.</para>
    /// <para>When to use: On a change request whose allowances are not all known.</para>
    /// <para>Expected outcome: The options are as they were.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    InvalidOptions,
    /// <summary>A battle is in the way of a strategic change.</summary>
    /// <remarks>
    /// <para>Purpose: While battle offers are open or a battle runs, the strategic turn does not change.</para>
    /// <para>When to use: On an edit, Ready or Unready of a seat while offers are open or a battle is queued or active.</para>
    /// <para>Expected outcome: Nothing changes. A seat that was Ready stays Ready with the same orders, and may take Ready back once no battle runs.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    BattleInProgress,

    /// <summary>The request answers a battle offer that is not open for this client, or names a hex that is not in it.</summary>
    NoBattleOffer,

    /// <summary>The request is about a battle, and no battle is in progress or the seat is no party to it.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the client that its battle request has no battle to apply to.</para>
    /// <para>When to use: For a beat request, a slot edit or an exit outside a battle.</para>
    /// <para>Expected outcome: Nothing changes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    NotInBattle,

    /// <summary>The seat cannot be handed to an AI commander now.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the host seat that its handover does not fit the match: it was not loaded, it is over, every human seat was claimed, or the named seat is not an active human seat that never came back.</para>
    /// <para>When to use: For a hand-over request that fails one of its checks. The text says which.</para>
    /// <para>Expected outcome: Nothing changes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    SeatCannotBeHandedOver,

    /// <summary>The seat is kept for another player.</summary>
    /// <remarks>
    /// <para>Purpose: Tells a player who signed in that the seat they asked for belongs to somebody else, who is away or was handed it first, and that only the host can open it.</para>
    /// <para>When to use: For a claim of a seat that the register keeps for another player.</para>
    /// <para>Expected outcome: Nothing changes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    SeatKept,

    /// <summary>No player holds the seat.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the host that the seat has no player to release or remove, for instance because it belongs to this computer or to nobody.</para>
    /// <para>When to use: For a release or a removal of a seat that no signed-in player holds.</para>
    /// <para>Expected outcome: Nothing changes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    NoSuchPlayer,

    /// <summary>The player of the seat is connected.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the host that a seat can be released only while its player is away. A connected player is removed instead.</para>
    /// <para>When to use: For a release of a seat whose player is connected.</para>
    /// <para>Expected outcome: Nothing changes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    PlayerConnected,

    /// <summary>The seat is the host's own.</summary>
    /// <remarks>
    /// <para>Purpose: The host cannot remove its own seat, because the match is its.</para>
    /// <para>When to use: For a removal of the host seat.</para>
    /// <para>Expected outcome: Nothing changes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    HostSeatKept,

    /// <summary>The clock has run out.</summary>
    /// <remarks>
    /// <para>Purpose: Tells a player that after the time is up nobody can take Ready back or start a battle in that turn.</para>
    /// <para>When to use: For an unready, a start of a battle or an unready of a beat after the clock ran out.</para>
    /// <para>Expected outcome: Nothing changes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    TimeIsUp,

    /// <summary>The match is paused.</summary>
    /// <remarks>
    /// <para>Purpose: Tells a player that nobody can start a battle while the match waits for a dropped player.</para>
    /// <para>When to use: For a start of a battle during a pause.</para>
    /// <para>Expected outcome: Nothing changes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    MatchPaused,

    /// <summary>Nothing waits for that seat.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the person in control that the seat has no dropped player to answer for.</para>
    /// <para>When to use: For an answer or a switch about a seat whose player is connected, is out of the match, or whose seat was opened to anyone.</para>
    /// <para>Expected outcome: Nothing changes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    NoQuestion,

    /// <summary>No stand-in commander is set up.</summary>
    /// <remarks>
    /// <para>Purpose: Tells the person in control that the host holds no stand-in commander, and no other commander's key stands in for one.</para>
    /// <para>When to use: For the answer that hands a dropped seat to the stand-in.</para>
    /// <para>Expected outcome: Nothing changes.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    NoStandIn,

    /// <summary>The request belongs to the lobby, and no lobby is open.</summary>
    NotInLobby,

    /// <summary>The lobby refused the request, and the text says why.</summary>
    LobbyRefused,

    /// <summary>The request would take a seat from a player, and the sender has not confirmed it.</summary>
    NeedsConfirmation,

    /// <summary>The request came too fast.</summary>
    TooFast,

    /// <summary>The match is over, and the connection waits for the host to open another lobby.</summary>
    MatchOver,
}
