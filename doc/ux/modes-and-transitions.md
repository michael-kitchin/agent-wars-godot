# Modes and Transitions

The client is in one primary mode at a time. A few conditions, such as a wait on commanders, change a control inside a mode without replacing the mode.

## Purpose

Name the modes this client has, what starts and ends each one, and what planning state survives the change. Later documents use these names only. The full table of modes, including those that need lobbies and networks, is in [../ux-specification.md](../ux-specification.md).

## Availability

Every mode of the full table is built: Lobby, Join, Strategic planning, Waiting, Resolving, Playback, Knocked out, Observe, Battle (for an observer, for a player who fights it, and for a player who watches one between others), the Tactical Battles list that a battle offer opens, the annihilation result of a battle, and Match over. The lobby and the join screen of a match between computers have documents of their own ([network-lobby.md](network-lobby.md), [join-screen.md](join-screen.md)), and the sections below describe the rest. The replay of an Electron recording is a screen of its own, described below.

## Information Displayed

### Lobby

The new-game screen, laid out as the reference's setup panel: the map, two to the map's maximum of sides, each side's home with a randomize button, an Observe only choice and Start. See [new-game-dialog.md](new-game-dialog.md). A map's packs must be installed to be listed.

Start leads to a loading screen with the map's name, the current step (map data, terrain, starting the match), a progress bar that moves through the steps and flows when a step takes more than 5 seconds, and Cancel. Cancel frees what was loaded and returns to the lobby with its choices kept. A load error shows one sentence, Open log folder and Back. A start that failed because its match file could not be written says so, and every other failure says that the map's data may be missing or damaged. Each says that the log has the details.

Start on the global map while its preview is already drawn skips the loading screen: the drawn map stays as a still picture until the match's first picture is ready ([new-game-dialog.md](new-game-dialog.md)). A failure there brings the loading screen back with its sentence.

The `load=` launch option, Load game… and the title screen's Continue use the same loading screen and lead into the turn or the battle that the file holds ([save-and-load.md](save-and-load.md)). A refused file shows its own sentence there ([../save-files.md](../save-files.md), When a File Is Refused).

### Strategic Planning

The top bar, the map and the console. The top bar shows "Turn N · Planning" with the date. This seat can pan and zoom, select, give orders, and press Ready while no commander is planning. The status line of the console footer names the commander state.

While a commander is planning, Ready is disabled and reads "AI: {m:ss} (x{n})", where m:ss is the longest current planning time of the planning commanders and n counts them. A commander that has not committed but is not planning holds nothing.

### Waiting

Ready was pressed. The button reads Un-ready, with "Waiting on {n}" below it, where n counts every seat still in the match that isn't ready, or "AI: {m:ss} (x{n})" when only seats that plan themselves are left and a commander is planning. In a match with more than one human, Ready reads "{ready} of {humans} ready" before it is pressed, where a person who is away and an empty seat do not count. The map is usable. Orders and selection are frozen. Un-ready takes Ready back and returns to Strategic planning, with the drafts as they were.

### Resolving

The host is resolving the turn. The button reads "Ready" and is disabled, as in the reference. Nothing can be edited.

### Playback

The turn's resolution plays on the map, stage by stage, with dice chips. The date block already shows the next turn. The button still reads "Ready" and is disabled.

Map gestures that change orders or the selection are ignored. Pan, zoom and right-click work, and the selection panel's close control clears the selection. Playback has no skip or pause. It ends when its last stage ends. A turn in which nothing happens goes straight to planning. See [resolution-playback.md](resolution-playback.md).

### Knocked Out

When a turn knocks this seat out and the match goes on, a dialog titled "You're out" opens after that turn's playback. It says who knocked this seat out ("{OutBy} knocked you out on turn {N}.") or, when no side is credited, why, and then "You placed {ordinal} of {n}."

- **Watch the rest** closes the dialog and observes every side, with the checkbox "Start the next turn when every commander is ready" ticked.
- **Leave** ends the match and returns to the lobby. So does the game menu's Leave match, after a question in a match between computers ([game-menu.md](game-menu.md)). The game menu's New game… opens the lobby's panel over the match without leaving it: the match stays in its mode and goes on, and the panel's Start replaces the match ([new-game-dialog.md](new-game-dialog.md)).

The map, bar and console take no input while the dialog is open. A seat that is out loses its knowledge of the map, so when no other human still plays the client starts to observe as the dialog opens, and the map behind it shows every side. A match that ends in the same turn shows only the result screen.

### Observe

A match with no human seat in play: a match started as Observe only, or after Watch the rest. The top bar says "Observing" and lists every seat. View as offers "All sides, no fog" and then each seat. A knocked-out seat is disabled. The Orders tab holds only a note that there is nothing to order, and selection and orders are off. A click selects the hex only.

The button reads "Ready", as in the reference. It is enabled when every commander still in the match is ready and playback is over. The footer holds the checkbox "Start the next turn when every commander is ready", unticked at first. While it is ticked, the next turn starts by itself, except that it waits while planning is off and a side still in the match has a model, and the camera follows the visible units ([map-surface.md](map-surface.md), Camera).

The host allows observing only when no human seat is still playing. See [../multiplayer-v1.md](../multiplayer-v1.md).

### Battle

A tactical battle, either between two AI sides watched by an observer of a match with AI-only battles on ([new-game-dialog.md](new-game-dialog.md)), or one that the player fights.

A battle starts in one of three ways:

- **Observer:** the client answers the host's offer at once.
- **Player, after Ready:** the client opens the Tactical Battles list while the turn waits, and sends the choice ([tactical-battles-list.md](tactical-battles-list.md)).
- **Player, in planning:** a click on a marker starts the battle ([tactical-entry-markers.md](tactical-entry-markers.md)).

After an offer, the turn that led to the battle plays on the world map first. A battle from a marker has no turn to play. The camera then glides toward the battle's hex while the battle loads, and the battle's own scene covers the world map. The battle header takes the place of the top bar's sides, View as, readouts and date ([top-bar.md](top-bar.md)).

Each beat plays back with its dice when it arrives. Ready starts the next beat, and so does an observer's ticked checkbox "Start the next turn when every commander is ready" ([console-command-bar.md](console-command-bar.md)). Exit Battle leaves the battle ([tactical-battle-controls.md](tactical-battle-controls.md)). When the battle ends, its result window may show, and then the world map comes back with the camera as it was. The result waits until the last beat has played. After a battle that the player fought, the game presses Ready for the player (The Ready After a Battle, below).

A battle whose scene cannot be loaded or shown says "The battle could not be shown." and is left, so that the match goes on.

The world map's views, the turn's report and toast, and the result of the match that arrive during a battle are held, and shown in order when it closes. An observer who views as a side that cannot see the battle's hex is switched to "All sides, no fog" while the battle shows, and goes back to that side when it closes. A side that sees the hex keeps its own fog. A seat that plays sees the battle it fights, or one that it chose to watch from a banner ([tactical-battle-controls.md](tactical-battle-controls.md), Several Humans), and its view never switches.

### Replay of a Recording

A recording of the Electron game, opened from the new-game screen or with a launch option. The client shows the map and the interface as an observer of every side sees them, with the replay panel at the bottom left. Ready is disabled. No host runs, and no order can be given.

The replay is not part of a match, so it has no Playback, Waiting or Match over mode of its own. [replay-panel.md](replay-panel.md) describes its controls, its result panel and how it is left.

### Replay over a Match

P, or Playback… in the game menu, turns it on while a match runs and no turn is resolving, on the world map or inside a battle that the client shows. The map and the interface show a past step of the match, a turn or a battle beat, as the client's seat saw it, or of every side for an observer, with the replay panel at the selection panel's place.

Ready is disabled, no order can be given, and everything that happens in the live match waits: its views, its battle offers, the automatic Ready and the commanders' windows. A live battle is set aside and comes back with its camera, selection and drafts.

P, Escape and unchecking Playback… leave it and show the present. After the match has ended it works from the match's file on the computer that hosted it, and the result screen shows only on the last step. [replay-panel.md](replay-panel.md) describes it.

### Match Over

The new-game screen opens over the finished match in its result state ([new-game-dialog.md](new-game-dialog.md)): the heading "You placed {ordinal} of {n}." when this client played a seat, "{Winner} wins." when it only watched, or "No side won.", then the Result section with the date, the result line, a row for every side and the model cost of the match. It opens after the last turn's playback, with a chime, and has no close button. New game starts a match with the screen's choices. A match that ends while the screen is open over it switches that screen to the result.

## Inputs and Responses

### Transitions

| From | To | When |
|---|---|---|
| Startup | Splash, then the title screen | A start with no option that opens something else |
| Title screen | Lobby | New game |
| Lobby | Title screen | Back |
| Lobby | Loading, then Strategic planning or Observe | Start, when the first view arrives |
| Lobby | A still picture of the map, then Strategic planning or Observe | Start on the global map while its preview is drawn ([new-game-dialog.md](new-game-dialog.md)) |
| Lobby | Loading, then Replay of a recording | A recording is chosen, when its first step is read |
| Loading | Lobby | Cancel, or Back after an error |
| Title screen | Loading, then the saved match | Continue, or a file chosen in the Load panel |
| Lobby | Loading, then the saved match | A file chosen in the Load panel of Load game… |
| Loading of a saved match | Title screen | Cancel, or Back after an error, when the load began on the title screen |
| Any match mode | The same mode, with the new-game panel over it | New game… in the game menu. The close button and Escape close the panel |
| Any match mode, with the panel open | Loading, then a new match | Start, after the question while the match runs |
| Any match mode in solo play | Loading, then the saved match | A file chosen in the Load panel of the game menu's Load game…, after the question while the match runs |
| Strategic planning | Waiting | Ready |
| Waiting | Strategic planning | Un-ready |
| Waiting | Resolving | Every commander is ready |
| Resolving | Playback | The host sent the turn's playback and the next view |
| Playback | Strategic planning | The last stage ended |
| Playback | Knocked out | The last stage ended and this seat was knocked out |
| Playback | Match over | The last stage ended and the match ended |
| Knocked out | Observe | Watch the rest |
| Observe | Battle | The host offers a battle between AI sides and the turn's playback has ended |
| Battle | Observe | The battle ends, after its result window when one shows, or its scene could not be shown |
| Waiting | Tactical Battles list | The host offers the seat battles after Ready. Fight, Ignore, Escape or a click on the dimmed area answers |
| Tactical Battles list | Playback, then Battle | Fight: the turn plays on the world map, then the battle opens |
| Strategic planning | Battle | A marker is pressed and the host starts a battle. No turn plays first |
| Battle | Strategic planning, or Waiting | The battle ends, after its result window when one shows. The game then presses Ready, as described below |
| Knocked out, Observe | Lobby | Leave |
| Match over | Loading | New game |
| Replay of a recording | Lobby | Close recording, P or Escape |
| Strategic planning, Observe, Battle, Match over | Replay over a match | P or Playback…, when no turn or beat is resolving and this seat has not pressed Ready |
| Replay over a match | The mode it came from | P, Escape or Playback…, or the match ends while the host serves the replay, with a toast. What waited goes on |

### Carried Across a Transition

- Resolving to Strategic planning: submitted drafts are cleared. Standing marches stay.
- Un-ready: drafts, selection and the camera stay as they were.
- A new view while the camera is moving: the board updates at once, and the camera stays where the player left it.
- Any way back to the lobby frees the match and the terrain. The lobby keeps the last choices.
- Battle to Observe: the world map's camera and the View as choice are as they were before the battle, and the views held during it show in order.
- Battle to the world map for a player: the camera, the selection and the map are as they were, the views held during the battle show in order, and Ready is pressed for the player.
- Selection clears on knockout, on Observe and at the end of the match. The selection panel closes with it.

### The Ready After a Battle

As in the reference, Ready is pressed for the player, once, after every battle that the player fought, a battle chosen from the list included. After a battle that was offered when the turn started the AI sides have planned already, so the press follows at once, as in the reference. After a battle that the player started during planning the host lets AI sides plan only after the battle, so the press waits until the button unlocks, and the toast "AI planning is still running. Ready will unlock when it finishes." tells the player. When another battle of the same turn follows, the press waits for that one too.

Nothing is pressed when:

- the match has ended, the connection closed, or the seat is out;
- the shown turn is no longer the current one;
- the seat is already Ready, or a battle offer is open;
- the button is disabled because the commanders wait for Start;
- the player has taken over since the battle closed, by giving or cancelling an order, writing or cancelling a message, changing a build queue or a hire, or pressing Ready or Un-ready.

After Exit, the list can offer the same hex again in the turn that this Ready resolves, because the sides still meet there. The reference does the same.

## States

Ready's states and the checkbox are described in [console-command-bar.md](console-command-bar.md).

## Invariants

- Waiting on commanders is a condition on Ready inside Strategic planning, not a mode. It never locks the map or the console.
- Ready never ends the turn while the match is over, while a Ready request is in flight, or while playback runs.
- Observe never selects a unit and never queues an order.
- Closing the window or leaving a match never freezes the window, and nothing writes to the engine's log after the match is gone.
- The knocked-out dialog and the result screen close only by an explicit choice.

## Strategic and Tactical Differences

Battle is the one tactical mode. An observer and a player who fights enter it. The other modes belong to the strategic turn.

## Several Humans

The client plays one seat. A seat that is not Ready shows as Planning in every other seat's top bar, and the Ready button counts the humans that have pressed it. The host owns every wait, so another client's animation never holds this one.

## Related Documents

- [../ux-specification.md](../ux-specification.md)
- [selection-model.md](selection-model.md)
- [input-map.md](input-map.md)
- [order-lifecycle.md](order-lifecycle.md)
- [notifications-and-feedback.md](notifications-and-feedback.md)
- [tactical-battle-controls.md](tactical-battle-controls.md)
- [top-bar.md](top-bar.md)

## Known Deviations

- **Open log folder** on the loading screen's failure has no counterpart in the reference, which has no log that a player is sent to.
- **Waiting and Un-ready** are new, because several humans can be in one match.
- **Leave** takes the place of the reference's "End game", by the user's decision. The dialogs' other differences are in [notifications-and-feedback.md](notifications-and-feedback.md).
- **The map behind the result screen** stays this seat's last view, because the host stops serving requests when a match ends. For a seat that went out on the last turn that view is unexplored, where the reference shows every side.
- **The title screen** is outside these modes ([title-screen.md](title-screen.md)): the client opens on it, and the lobby's Back returns to it.
- **Replay over a match** covers the turns of the world map and the beats of every battle in one timeline ([replay-panel.md](replay-panel.md)). Saving and loading are built ([save-and-load.md](save-and-load.md)).
- **An observer's view turns to every side during a battle** when the side it views as cannot see the battle's hex, by the user's decision. The reference's battles have no fog, and a side that does not see the hex would otherwise watch an empty battle.
- **The turn plays before a battle from the list opens.** The reference opens the battle at once and plays the turn's world-map resolution afterwards. The port plays the turn on the world map first, by the user's decision of December 17, 2026. A battle from a marker opens at once here too.
- **The Ready after a battle waits for AI planning,** by the user's decision that Ready is always pressed. The reference presses it at once, and so does the host after an offered battle. After a battle that the player started during planning the host lets AI sides plan only after it, so the press waits for the button to unlock and says so in a toast.
- **The result waits until the last beat has played.** The reference shows the notice that a battle was won, lost or wiped out at once. The user decided this on December 17, 2026.

## Open Questions

None.

## Code Entry Points

`GameClient`, `PlayedMatch`, `MatchStarter` and `MatchSession` in `AgentWars.Godot/Play`, `EndDialogLayer`, `KnockedOutDialog`, `LobbyScreen` and `LobbyResult` in `AgentWars.Godot/Chrome`, `NewGameOverMatch` in `AgentWars.Godot/Play`, `MatchResults` in `AgentWars.Presentation/Panels`, `EndDialogs` and `AutoAdvance` in `AgentWars.Presentation/Panels`, `ReadyState` and `ConsoleState` in `AgentWars.Presentation/Panels`, `BattleHost` and `BattleOpener` in `AgentWars.Godot/Battles`, `HeldViews` and `ViewAsDuringBattle` in `AgentWars.Presentation/Battles`, `AutomaticReady` and `BattleOpening` in `AgentWars.Presentation/Battles/Entry`, and `AutomaticReadyHost` in `AgentWars.Godot/Play`.
