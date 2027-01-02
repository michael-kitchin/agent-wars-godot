using System.Collections.Immutable;
using AgentWars.Core.Battles;
using AgentWars.Core.Battles.Beats;
using AgentWars.Core.Edits;
using AgentWars.Core.Geometry;
using AgentWars.Core.Orders;
using AgentWars.Core.Seats;
using AgentWars.Host.Clients;
using AgentWars.Presentation.Settings;

namespace AgentWars.Godot.Play;

/// <summary>What the match screen needs from the match that it shows, wherever that match runs.</summary>
/// <remarks>
/// <para>Purpose: Lets the screen play a match of this process, a match that another computer hosts and a match that the host player's own game hosts without knowing which. Requests go out from the thread pool and never block a frame, and updates are read from the main thread only.</para>
/// <para>When to use: The match screen, its chat, its battles and its commander cards hold this and never a concrete session.</para>
/// <para>Expected outcome: The first update is the opening view. A failed send is logged once and shows up as a closed connection.</para>
/// <para>Exceptions: None from the members.</para>
/// </remarks>
internal interface IMatchSession
{
    /// <summary>Raised when the player's own request is sent: an order or other edit, a message, Ready or Un-ready.</summary>
    /// <remarks>
    /// <para>Purpose: The Ready that the game presses after a battle leaves a player alone who took over.</para>
    /// <para>When to use: Subscribe once.</para>
    /// <para>Expected outcome: One event for each such request.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    event Action? Acted;

    /// <summary>The commander controls of this computer, or null where there are none.</summary>
    /// <remarks>
    /// <para>Purpose: A guest of a hosted match has no keys, no activity log and no say over another player's commanders, so the controls are an optional part and a screen hides them when this is null.</para>
    /// <para>When to use: When the Commanders tab and the commander popover are built, and each frame they are read.</para>
    /// <para>Expected outcome: The controls of a match that runs in this process, and null for a joined match.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    ICommanderControls? Commanders { get; }

    /// <summary>The state of the connection to a host on another computer, or null for a match in this process.</summary>
    /// <remarks>
    /// <para>Purpose: The screen can show that a lost connection is being mended, without the update that says the match stopped.</para>
    /// <para>When to use: Each frame, from the main thread.</para>
    /// <para>Expected outcome: The newest state of the connection.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    RemoteState? Link { get; }

    /// <summary>Gets the access to the match file that this computer hosts, or null on a guest's computer.</summary>
    /// <remarks>
    /// <para>Purpose: Save game writes a copy of the file, and the replay of a finished match reads it. Only the computer that runs the match holds the file.</para>
    /// <para>When to use: When the game menu opens, and when a file is saved or read.</para>
    /// <para>Expected outcome: The access for a solo or hosted match, and null for a joined one.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    AgentWars.Host.Replay.MatchFileAccess? Files { get; }

    /// <summary>Whether an observer's automatic next turn must wait.</summary>
    /// <remarks>
    /// <para>Purpose: While planning is off and a side has a model, the turns would run through on standing orders alone.</para>
    /// <para>When to use: Each frame while observing.</para>
    /// <para>Expected outcome: True while the models do not plan and some side has a key and a model. Always false without commander controls.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    bool CommandersWait { get; }

    /// <summary>Takes the next update without waiting.</summary>
    /// <remarks>
    /// <para>Purpose: The main thread reads at most one update a frame, or all that are waiting when nothing plays.</para>
    /// <para>When to use: From <c>_Process</c>.</para>
    /// <para>Expected outcome: True with an update, or false when none is waiting.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="update">The update.</param>
    bool TryRead(out ClientUpdate? update);

    /// <summary>Sends the options that the player changed.</summary>
    /// <remarks>
    /// <para>Purpose: Apply on the Match tab sends only what changed: the rules, the options for messages and agreements, or both, one after the other.</para>
    /// <para>When to use: When the host seat presses Apply.</para>
    /// <para>Expected outcome: The host answers with new views, or with a refusal that the session reports as a refused request.</para>
    /// <para>Exceptions: None. A failure is logged.</para>
    /// </remarks>
    /// <param name="draft">The values the player chose.</param>
    /// <param name="rules">Whether the rule, the limit or a bonus changed.</param>
    /// <param name="talk">Whether the messages option or an allowance changed.</param>
    void ChangeOptions(MatchOptionsDraft draft, bool rules, bool talk);

    /// <summary>Sends Ready with a seat's orders.</summary>
    /// <remarks>
    /// <para>Purpose: The host judges the orders and answers with a refusal or a new view.</para>
    /// <para>When to use: When the player presses Ready, or an observer asks for the next turn.</para>
    /// <para>Expected outcome: The request is on its way.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turnNumber">The turn the orders are for.</param>
    /// <param name="orders">The drafts.</param>
    void Ready(int turnNumber, OrderSet orders);

    /// <summary>Takes Ready back.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the player edit again.</para>
    /// <para>When to use: When the player presses Un-ready.</para>
    /// <para>Expected outcome: The request is on its way.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turnNumber">The turn.</param>
    void Unready(int turnNumber);

    /// <summary>Sends one edit of the seat's orders.</summary>
    /// <remarks>
    /// <para>Purpose: A march goes to the host at once as a standing order.</para>
    /// <para>When to use: When a march is given or cancelled.</para>
    /// <para>Expected outcome: The request is on its way.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turnNumber">The turn.</param>
    /// <param name="edit">The edit.</param>
    void Edit(int turnNumber, SeatEdit edit);

    /// <summary>Sends the edits of one change to many hexes.</summary>
    /// <remarks>
    /// <para>Purpose: The host answers a batch with one view, so a multi-hex build change costs one view and not one for each hex.</para>
    /// <para>When to use: When the multi-hex build popup changes its hexes.</para>
    /// <para>Expected outcome: The requests are on their way.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turnNumber">The turn.</param>
    /// <param name="edits">The edits, in order.</param>
    void Edits(int turnNumber, ImmutableArray<SeatEdit> edits);

    /// <summary>Stages a message to a side or to Public.</summary>
    /// <remarks>
    /// <para>Purpose: A message waits at the host until the turn resolves, and the host answers with a new view that holds the draft.</para>
    /// <para>When to use: When the player stages the text of the chat field.</para>
    /// <para>Expected outcome: The request is on its way.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turnNumber">The turn.</param>
    /// <param name="to">The recipient, or null for Public.</param>
    /// <param name="text">The text.</param>
    void StageMessage(int turnNumber, SeatId? to, string text);

    /// <summary>Takes back a staged message.</summary>
    /// <remarks>
    /// <para>Purpose: Cancel and Edit discard the draft that waits for a recipient.</para>
    /// <para>When to use: When the player cancels a staged line or edits it.</para>
    /// <para>Expected outcome: The request is on its way.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turnNumber">The turn.</param>
    /// <param name="to">The recipient, or null for Public.</param>
    void CancelMessage(int turnNumber, SeatId? to);

    /// <summary>Asks to observe, from every side or from one seat.</summary>
    /// <remarks>
    /// <para>Purpose: View as in the top bar, and Watch the rest after a knockout.</para>
    /// <para>When to use: When the player picks a view while observing.</para>
    /// <para>Expected outcome: The request is on its way.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="viewAs">The seat to look at, or null for every side.</param>
    void Observe(SeatId? viewAs);

    /// <summary>Tells the host that the playback of a turn is over on this screen.</summary>
    /// <remarks>
    /// <para>Purpose: The host starts a turn timer when every connected player has seen the turn play, so a player's clock never runs while the dice still roll.</para>
    /// <para>When to use: When a view is shown for good, after its playback or at once when it has none.</para>
    /// <para>Expected outcome: The request is on its way. A host with no timer ignores it, and it counts as no request of the player's own.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turnNumber">The turn whose view is on screen.</param>
    void PlaybackFinished(int turnNumber);

    /// <summary>Answers a battle offer.</summary>
    /// <remarks>
    /// <para>Purpose: The host waits for an observer's answer to every offer.</para>
    /// <para>When to use: When the offer arrives.</para>
    /// <para>Expected outcome: The request is on its way.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="turnNumber">The turn that the offer was made for.</param>
    /// <param name="fight">The hex to fight on, or null to decline.</param>
    void ChooseBattle(int turnNumber, HexCell? fight);

    /// <summary>Readies the beat of the battle on screen.</summary>
    /// <remarks>
    /// <para>Purpose: Lets the host resolve the beat once every party is ready.</para>
    /// <para>When to use: When the Ready button or the automatic press says so.</para>
    /// <para>Expected outcome: The request is on its way.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="beat">The beat that the battle view shows.</param>
    /// <param name="orders">The party's orders for the beat, or null for none.</param>
    void ReadyBeat(int beat, BeatOrders? orders = null);

    /// <summary>Starts a battle on a contested hex during planning.</summary>
    /// <remarks>
    /// <para>Purpose: The battle marker's click.</para>
    /// <para>When to use: When the player clicks a marker.</para>
    /// <para>Expected outcome: The request is on its way, after every request that was queued before it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The contested hex.</param>
    void StartBattle(HexCell cell);

    /// <summary>Tells the host whether this seat is offered tactical battles.</summary>
    /// <remarks>
    /// <para>Purpose: The "Offer tactical battles" setting of the player.</para>
    /// <para>When to use: When the first view is shown and at each change.</para>
    /// <para>Expected outcome: The request is on its way, after every request that was queued before it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="offer">Whether battles are offered.</param>
    void OfferBattles(bool offer);

    /// <summary>Edits a cargo slot in the battle on screen.</summary>
    /// <remarks>
    /// <para>Purpose: Boarding and unloading in a battle reach the host at once and before the Ready that follows.</para>
    /// <para>When to use: When a cargo order of a battle is given.</para>
    /// <para>Expected outcome: The request is on its way, after every request that was queued before it.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="cell">The battle cell of the carrier.</param>
    /// <param name="carrier">The carrier.</param>
    /// <param name="slot">The slot.</param>
    /// <param name="unit">The unit to put in the slot, or null to empty it.</param>
    void EditBattleCargo(HexCell cell, SubUnitId carrier, int slot, SubUnitId? unit);

    /// <summary>Leaves the battle that this client watches.</summary>
    /// <remarks>
    /// <para>Purpose: Exit Battle.</para>
    /// <para>When to use: When the button is pressed, and when the battle scene cannot be shown.</para>
    /// <para>Expected outcome: The request is on its way, and the host ends the battle for this watcher.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    void ExitBattle();

    /// <summary>Asks the host for the steps that can be replayed.</summary>
    /// <remarks>
    /// <para>Purpose: Playback starts with the list of the recorded turns and beats that this seat may see.</para>
    /// <para>When to use: When playback is turned on, with the number from <see cref="AgentWars.Presentation.Replay.ReplayRequestCounter"/>.</para>
    /// <para>Expected outcome: A <see cref="ReplayTimelineArrived"/> with the same request number comes back, also for a refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="request">The number of the request.</param>
    void ReplayTimeline(int request);

    /// <summary>Asks the host for one recorded step, cut to what this seat may see.</summary>
    /// <remarks>
    /// <para>Purpose: Playback needs one step at a time.</para>
    /// <para>When to use: After the list arrived, for a step in it.</para>
    /// <para>Expected outcome: A <see cref="ReplayStepArrived"/> with the same request number comes back, also for a refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="request">The number of the request.</param>
    /// <param name="step">The step.</param>
    void ReplayStep(int request, AgentWars.Core.Timelines.TimelineStep step);

    /// <summary>Asks the host for the beats of the open battle that can be replayed.</summary>
    /// <remarks>
    /// <para>Purpose: The replay of a battle starts with the list of recorded beats.</para>
    /// <para>When to use: When replay is turned on inside a battle that this client shows, with the number from <see cref="AgentWars.Presentation.Replay.ReplayRequestCounter"/>.</para>
    /// <para>Expected outcome: A <see cref="ReplayBeatsArrived"/> with the same request number comes back, also for a refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="request">The number of the request.</param>
    /// <param name="battle">The id of the battle.</param>
    void ReplayBeats(int request, string battle);

    /// <summary>Asks the host for one recorded beat of the open battle, cut to what this seat may see.</summary>
    /// <remarks>
    /// <para>Purpose: The beat replay needs one step at a time.</para>
    /// <para>When to use: After the beats arrived, for a beat in the list.</para>
    /// <para>Expected outcome: A <see cref="ReplayBeatArrived"/> with the same request number comes back, also for a refusal.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    /// <param name="request">The number of the request.</param>
    /// <param name="battle">The id of the battle.</param>
    /// <param name="beat">The beat.</param>
    void ReplayBeat(int request, string battle, int beat);

    /// <summary>Stops the match for this client and frees what it holds, without blocking the caller.</summary>
    /// <remarks>
    /// <para>Purpose: Leaving a match or closing the window must not freeze the window.</para>
    /// <para>When to use: On every way back to the new-game screen and on exit.</para>
    /// <para>Expected outcome: The work runs on the thread pool, and <see cref="MatchSession.Closings"/> counts it until it is complete. A second call does nothing.</para>
    /// <para>Exceptions: None.</para>
    /// </remarks>
    void Close();
}
