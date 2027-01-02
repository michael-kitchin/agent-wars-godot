# Save Files

How the host writes a match to a file, what the file holds and leaves out, what a load brings back, and how the recorder adds the history that a replay reads.

**Match files are private.** Every file holds what each side knows, plans and says, with no fog: units, orders, messages, strategies and reports. A file written with full detail also holds every prompt and every reply of the AI commanders. Share one only with people who may read all of it.

The code is the authority. The symbols named below are the ones to check when this page and the code disagree. For the reference's own format, read `doc/save-files.md` and `doc/match-recording.md` at `v3.10.3`. The port's files are not compatible with them.

## What a Match File Is

One SQLite file holds one match, from its first turn on. `MatchDatabase` (in `AgentWars.Core/Storage`) writes it on a background loop while the match runs, and nothing else touches its connection.

- **Where it goes.** The folder of `--matches` or `matches=`, or `AgentWars/matches` under the local application data folder (`MatchesFolder.Default`), which is `%LOCALAPPDATA%\AgentWars\matches` on Windows. The log names the file in the line `Match database: <path>`. The name is `match-YYYYMMDDTHHMMSSZ-<id>.sqlite`, with the time in UTC and the match's ID (`MatchFileSettings.FileName`).
- **Its own format.** The `application_id` is `AWGD` and the `user_version` is `MatchFileSettings.FormatVersion`, 12 today. A file of version 8, 9, 10 or 11 is upgraded once, in place, when a load opens it for writing (`MatchFileUpgrade`): one transaction adds the columns that the file lacks and sets the version, so a failure leaves the old version untouched, and no row changes. Version 9 added three columns (the options of several humans and the marks of the stand-in) and version 10 adds `steps_lost` to `units`, which is 0 for every unit of an upgraded file. Version 11 adds the service records (`unit_service_records` in `game_config`) and no column or row, so a file upgraded from version 10 only gets the new version and has no records. Version 12 keeps the steps that each battle sub-unit has lost inside the stored battle, again with no column or row. An older file that was saved in a battle loads with every sub-unit whole, and a unit that entered that battle damaged keeps the sub-units it has and gets no new ones. Such a unit counts the ones it never brought as unhurt, at the hits it entered with, and leaves with no more hits than it entered with. An upgraded file has no `step_losses_enabled` key, which reads as off. **An upgraded file no longer opens in an earlier build.** A file outside the matches folder is copied first, so its original keeps its version, and inspecting a file never changes it. Every other version, older or newer, is refused. Raise the version whenever a table or a stored value changes, and add the upgrade from the version before it. `turn_plans` and `consult_basis` are the two exceptions (below).
- **One program at a time.** The file is locked exclusively while it is open. `SaveCopyAsync` copies it with SQLite's online backup, so a copy can be made during a match.
- **Nobody has to save.** The host writes every match it hosts by itself. The client's `load=` option and the console's `--load` open one.
- **Three screens.** The game menu's Save game… copies the running match to a file, and Load game… (on the game menu and the new-game bar) opens one, in solo play or for the host player of a match between computers, from a list of the newest or with Browse…, and a `.agentwars` file always as a copy ([ux/save-and-load.md](ux/save-and-load.md)). The multiplayer lobby's Load saved match opens one for several people ([ux/network-lobby.md](ux/network-lobby.md)).

**Two keys without a new version.** By the owner's decision, `turn_plans` and `consult_basis` in `game_config` (see What a Load Brings Back) were added while the version stayed 8. A file without them is complete and loads as before. The upgrade from version 8 neither adds nor removes them, so an upgraded file keeps them as they were. An earlier program of version 8 ignores both keys in a newer file: it asks every led side, and in a turn that opened with a battle it applies the AI sides' plans twice. The rule stands for every other change.

### How to Load a Match

Run these from the repository root, in PowerShell. The first plays on in the client, and the second plays ten more turns in the console:

```powershell
& $env:GODOT_PATH --path AgentWars.Godot -- "load=<match file>"
dotnet run --project AgentWars.Host -- local --load <match file> --turns 10
```

To let the AI play a seat that a person held, add `ai-seats=2` in the client or `--ai-seats 2` in the console. To give that seat back at a later load, use `human-seats=2` or `--human-seats 2`. The sections below say what each choice changes.

## What the File Holds

Everything that a load needs to go on with the turn or the battle it finds:

- **The state tables,** with the reference's names and columns where it has them ([architecture-v1.md](architecture-v1.md), Storage as Built, lists them). They include the seats with their side codes, the units, orders that were accepted this turn, build queues, messages, stances and agreements, the commanders' memory, the history for the charts, and an open battle with its notes and the battles that wait after it.
- **Each AI seat's model settings,** the model's ID, the reasoning effort and the provider sort, and its tally: the cost, the number of consultations and the thinking time.
- **Who held a seat.** A seat that was handed to the AI keeps that a person held it and their nickname. The file never sends either to a client.
- **The options of the match,** including Sight cues and the units that each seat saw the turn before (`sight_cues` and `sight_cue_seen_units` in `game_config`), so an old contact is not new again after a load. They include Step losses (`step_losses_enabled`), and the units table keeps the steps each unit has lost (`steps_lost`).
- **Each unit's service record** (`unit_service_records` in `game_config`, `ServiceRecordConfig`): what the unit has done in the match, one entry for each unit that has a record, holding only the members that are not empty. A file or a history frame without the key reads as no records.
- **The options for several people.** The turn timer, what a drop does, when the match pauses, what a knocked-out player sees and the beat limit of a battle between two humans are `game_config` keys, and a missing key reads as its default.
- **The marks of a stand-in commander.** A seat that the stand-in plays, and a message that it wrote or received, carry a mark.
  - Handing a seat to the stand-in (`SeatHandover.ToStandIn`) sets the seat's mark and leaves its player's name, orders and unsent messages in the state. A message that is stored gets the marks of who plays its two seats at that moment.
  - A load turns every marked seat back into a vacant human seat (`LoadedStates.Prepare`), so a loaded match never starts with a stand-in. The messages keep their marks, so the returning player can still tell what the stand-in said.
  - The stand-in's model and key are never stored.
- **The recorder's table,** `match_records` (see The Recorder).

## What the File Leaves Out

- **A model key.** It is never in a table, a record, a log line or a copy. The tests search the file's bytes and its decompressed records for a made-up key.
- **Orders that were not accepted.** A human's moves and attacks that were drafted or committed in the unresolved turn, and everything that the AI sides did in it: their talks, their plans and their consultations. A turn that opened with a battle keeps the plans that are finished (Plans of a Turn That Opens With a Battle, below). The host writes only between whole steps, so a load restarts the turn or the beat, as the reference does.
- **The text of consultations,** unless full detail is on. The file keeps a summary of each consultation with no free text. The strategy notes, broadcasts and messages that came out of a consultation are part of the match, so they are always stored.
- **Connections and claims.** Which client holds which seat, whether planning is on, and the client's own choices.

## What a Load Brings Back

A load restarts the turn or the beat that it finds. Every human seat is open again, and any client may claim it.

| Comes back | Is lost |
|---|---|
| Standing orders, build queues, hires, dismissals and cargo edits that the host accepted in the turn | Moves and attacks that a human drafted or committed. The player gives them and presses Ready again |
| Unsent messages and their cancellation, the options and the rules, and the commanders' names, doctrines, models and efforts as changed in the turn | Everything the AI sides did in the turn, except the finished plans of a turn that opens with a battle (below). Their talks and consultations start again |
| An open battle at its stored beat, with its notes, its slot edits and the battles that wait after it | Plans already given for that beat. Every model-led party is asked again |

- **A battle that does not fit** is dropped by `RestoreIfConsistent`, and the next chosen battle starts. The first battle update after a load has no playback and can have a beat above 1.
- **The first turn after a load** has no figures for what was lost in the turn before, because the file holds none ([match-statistics.md](match-statistics.md)).
- **A finished match** can be opened but not played on. The session sends its result to the first client that claims a seat or observes, refuses every request that would change the match with "The match is over.", ignores every command for a commander, and writes nothing. The file's bytes stay the same, and no seat is shown as planning. The console logs `The match is finished and cannot be played on` and exits with 0.
- **A match that the console's `--turns` stopped** is not finished. The last thing written is the open state of the next turn, with any battle that had started, so a later load plays on. Only a match that its own victory rule ended is stored as finished.

### How the File Shows the Open Turn

While the AI sides plan, the live state already holds half of their work, and writing it would give them a different turn. The keeper (`SessionKeeper`) therefore keeps a copy of the state from just before the consultations start. It applies every accepted change of a human or of the host to the copy too, and writes the copy during planning. The results of the AI plans reach the file with the resolved turn.

In a turn that opens with a battle, the copy is kept until every asked AI seat has answered. The live state is written after that. When a player or the observer leaves the battle earlier, or the person in control gives up an absent party with standing orders, the battle ends in the copy too, and the battle that waited behind it starts there.

If the copy cannot take that exit, which needs the battle functions to fail on the copy alone, the file keeps the copy as it was, with the battle still open and the battle that followed it waiting. A load before every side has answered then opens the battle that the player had left. The live state isn't written there, because it holds the turn's talks without the plans, and a load would play the talks a second time.

### Plans of a Turn That Opens With a Battle

The AI sides plan while the battle is open, and the live state then holds their hires and builds. A load that asked them again would apply those twice, so the file keeps their plans in the key `turn_plans` in `game_config`. Only such a turn writes the key. It holds the open turn and, for each seat whose plan the written state already holds:

- Whether a model made the plan.
- Whether it is only standing orders.
- Its orders, or null when a model gave none.

While the sides still plan, the file holds the state from before them and an empty list. Afterwards it holds the live state and the seats with a plan.

**What a load does with it:**

- It uses a plan only for the open turn, only when the battle could be restored, and only for a seat that stays an AI seat.
- When it keeps at least one plan, the stored state already holds the turn's talks, so no side talks a second time in that turn.
- It asks every other AI seat at once when the battle is at its first beat or when none is open. When a beat was played, it asks them when planning opens.
- With a battle open and no key, the AI sides plan after the battles. That is a battle that a player started in planning, or a file from before the key.

### Whom a Load Asks

The key `consult_basis` in `game_config` lets a load ask exactly the AI sides that the uninterrupted match asks. Its JSON holds:

| Field | Holds |
|---|---|
| `turn` | The open turn |
| `seats` | For each seat that a model led when the last turn resolved, in seat order: `seat`, `combatants`, `removedOwn`, `marched` and `observed` |
| `removed`, `destroyed` | What the last turn removed and destroyed, which the subscriptions read |
| `battle` | Null, or the battle's ID (`battle`), the `beat`, and `skipped`, the led seats that the policy leaves alone at that beat |

The facts are kept, and not the verdict on each seat, because evaluating a turn also changes a seat's memory. Callbacks and unread messages are read when the seat is asked, with the commander's settings of the load.

- **When it is written:** when a seat entry or a battle verdict exists.
- **When it counts:** only for the open turn, and the verdict only for the open battle's beat that it names.
- **Who is asked anyway:** a seat with no entry. So a seat that changes hands at the load, and a seat that no model led before, are asked. A file without the key asks every led seat on its open turn and at its open beat.
- **A seat that changes hands during the match:** when the stand-in takes a seat or its player gets it back, the host drops the seat's entry and takes it out of the open beat's `skipped`, so the file written next holds neither. A load gives a stand-in's seat back to its player, so its entry is dropped there too.

### What the Two Keys Have in Common

Neither key is shown to a client or written to a log, and the loaded session clears both from its state. A value with a missing or repeated part refuses the file as damaged (`StoredJson.ReadWhole`).

## Where a Loaded Match Writes

A file directly in the matches folder is opened where it is, and the match goes on writing to it, unless its extension is `.agentwars`. A `.agentwars` file is a saved copy, and it is always copied first, wherever it lies, so a copy that a player saved is never written to and two files never share a match ID. A file of version 8, 9 or 10 there is upgraded in place first (see Its own format), so it no longer opens in an earlier build.

A file from anywhere else is copied into the matches folder first, with its journal, checked, and given a new file name and a new match ID (`MatchFileCopy.PrepareAsync`). An original is never opened for writing, and the original and the copy go on as two matches. The copy can be written also when the original is marked as read-only, such as a file from a backup. An automatic save is such a file, because it lies in a folder below, so loading one leaves it unchanged.

A load that is refused or canceled after the copy was made, such as one with a wrong model list, deletes the copy again (`OpenedMatch.DiscardAsync`).

A dedicated host (`dedicated --load <file>`) opens the file the same way, then waits in a lobby whose map, options and seats the file fixes. Its active human seats are open to anyone who joins. A stop of the host, from a signal, finishes the file first, so a later `dedicated --load` plays on from the last turn that was resolved. A finished match is reported and not hosted.

## When a File Is Refused

`MatchFileInspector.Inspect` reads a file's header (the map, the turn, whether it ended, and each seat) without the map and without writing. `MatchDatabase.OpenAsync` then opens it. A file that cannot be opened throws a `MatchStorageException` whose `Problem` has one sentence in `MatchFileMessages`:

| Problem | Sentence |
|---|---|
| `Missing` | The match file was not found. |
| `NotAMatchFile` | This file is not an Agent Wars match. |
| `OtherVersion` | This match was saved by a different version of Agent Wars. This version cannot load it. |
| `NoMatch` | This file has no match in it. |
| `UnknownMap` | This match uses a map that is not installed. |
| `InUse` | This match is already open in another window or program. |
| `Damaged` | This match file is damaged and cannot be loaded. |
| `ElectronRecording` | This file is a recording of the Electron version of Agent Wars. Open it with Watch a recording. |

The first 100 bytes are read before SQLite opens a file (`MatchFileChecks.CheckFirstBytes`). A database of another program is refused there, so SQLite never undoes a journal in it or leaves its own files beside it.

A file that asks for recovery is inspected in a temporary copy of it and its journal, and the original is left alone.

A failure of the disk has no row in the table. Its exception has no `Problem`, the console ends with exit code 1, and the client shows the last sentence of the list below.

Neither these sentences nor the exceptions and log lines of the load hold a path that the player gave, because a folder name can hold a person's name. The log names the turn, the map and the kind of problem. The console logs a refusal as `The match cannot be loaded: <sentence>`, then the usage line, and exits with 2. The client shows the sentence on its loading screen.

The client adds three sentences, which `FailureTexts.ForLoad` chooses:

- A seat list that leaves more than one active human seat: "Seats 1 and 3 would still have players, and solo play keeps one. Choose the seats for the AI with ai-seats=, such as ai-seats=2,3." It names the seats that would stay human and suggests a list that keeps the lowest one (or the one given back with `human-seats=`). Two or more seats given back get "Give back at most one seat with human-seats=." instead. The client checks the lists against the header before it loads the map, and the host's own check stays as a safety net, whose older sentence ("This match has more than one player. Choose the seats for the AI with ai-seats=.") is the fallback.
- A seat list that does not fit the file: "The seats named for this match do not fit it."
- Anything else: "The saved game could not be loaded. The log has the details."

## Opening a Match From the Console and the Client

| | Console | Client |
|---|---|---|
| Load | `local\|host --load <file>` | `load=<file>` |
| Turn a human seat over to the AI | `--ai-seats 2,3` | `ai-seats=2,3` |
| Give a seat back to a person | `--human-seats 2` | `human-seats=2` |
| Keep every prompt, reply and random draw | `--full-detail on\|off`, off by default | `full-detail=on\|off`, off by default |
| Sight cues, for a new match only | `--sight-cues on\|off`, on by default | The Sight cues check of Game Options |

Full detail also works for a new match, in the console and with `match=` or the new-game screen of the client.

- **Allowed with a load:** `--turns` (10 by default, counted from the loaded turn), `--data`, `--matches`, `--logs`, `--port` (in `host` mode), `--log-level`, `--ai-models`, `--ai-efforts`, `--ai-sorts`, `--consult` and `--full-detail`. In the client, `matches`, `models`, `full-detail`, `screenshot`, `measure`, `view`, `look`, `turn` and `relief`.
- **Refused with a load,** because the file holds them: `--seats`, `--map`, `--seed`, `--ai-doctrines`, `--sight-cues` and every message, agreement and battle option. The console ends with the usage line and exit code 2. In the client, `match`, `map`, `select`, `battle`, `busy`, `sides`, `observe`, `seed`, `ai-only-battles` and `battles` are a problem and are ignored, and `recording=` wins over `load=`.
- **Offer tactical battles is the exception.** The file holds each seat's setting, and the console uses it. The client sends the player's own setting of the game menu with the first view, as the reference keeps it in the browser and not in the save ([ux/game-menu.md](ux/game-menu.md)).
- **Seat lists.** A seat that neither list names stays what the file says. `--human-seats` works only for a seat that a person held before. A seat that cannot change hands, a seat in both lists, and a list for a finished match end the load with one sentence.
- **A list that is not seat numbers from 1 to 6,** such as `ai-seats=x`, is a bad option. The console ends with the usage line. The client notes the problem, ignores the list and goes on with the load.
- **The end of a console run.** The last line is `The run ended after turn N of the match`, because turns count from the start of the match.
- **The client plays one human seat.** `ai-seats=` must name every active human seat but one, and the client checks that before it loads the map. A human seat that is knocked out and that nobody claims does not hold the match.

## Who Leads the AI Seats After a Load

A stored model leads its seat when a key is there. Without one, the built-in scripted commander plays the seat, and the stored model stays in the file for a later load.

- **The console** reads the key from `AGENT_WARS_OPENROUTER_KEY`, and the stored models play at once. `--ai-models scripted` says scripted for every AI seat, and a list names each seat. The host logs one line for each AI seat, for example `seat2 will be led by the model openai/gpt-4o, as the match file says`, and never quotes the key. A key that is set but cannot be used, such as one with a space in it, counts as no key for a stored model.
- **The client** uses the key that it remembers. **Planning is off after a load until the player presses Start**, as in the reference, and the console opens on the Command tab, where Start is (a finished match leaves it folded). Until then the AI sides with a model follow their standing orders, also inside a battle, and no model is called. The commander cards show the stored model, effort, provider and cost, and the Start button looks as it does after Stop. This holds also for a match that the client observes. Loading does not change the remembered last game. The same holds for a saved match that the client's multiplayer lobby opens (Load saved match and `host=on load=`), whose host player presses Start. A New match after a loaded one starts with planning on.
- **A dedicated host and the console** keep planning on after a load (`dedicated --load`, `host --load` and `local --load`), because nobody there can press Start.
- **An override is stored** as the seat's new setting. `--ai-efforts` and `--ai-sorts` without `--ai-models` change only those values.

## Handing Over a Seat and Giving It Back

The host can turn an active human seat into an AI seat at three moments:

- **While it loads,** with `--ai-seats`, `ai-seats=` or Play as AI in the lobby's load dialog.
- **In the lobby of the saved match,** when the host player chooses Give to AI in the seat's drop-down.
- **While the loaded match waits for its players,** when the player in control sends `HandSeatToAiRequest`. Some human seat must not have been claimed since the load, and the named seat must be human, active and itself never claimed. The Players tab sends the request from its Give to AI button, on the rows that the host flags.

Only a later load can turn the seat back, with `--human-seats`, `human-seats=` or the load dialog. Nothing turns a seat back in a running match.

This is what happens to each part of the seat:

| | Human to AI | Back to human, at a load only |
|---|---|---|
| Who may be named | An active human seat | An active AI seat that a person held before |
| Side code, units, orders, builds, credits, tally, sent messages and agreement records | Stay | Stay |
| Nickname | Cleared, so the side shows its home's name. Kept in the file | Restored |
| Doctrine | Balanced | None |
| Commander | Scripted until the host picks a model | Cleared |
| Unsent drafts | Cleared | None exist |
| Commander memory | Stays | Stays, except that its callbacks, spared sides, planned attacks and battle notes are cleared, so that no AI promise holds a person's fire |

Agreements of a seat that goes back to a person stay in the records and bind nobody on that side. The side code is stored, and the interface translates codes with the stored ones, so messages written before a handover still name the right sides.

### A Battle After a Handover

The AI fights on in an open battle. The parties are worked out again from the new kinds, and the battle follows the existing rules for its new shape. No beat rule changes.

| Before | After |
|---|---|
| Human against AI, the human is handed over | Two AI sides, a battle of two parties |
| Human against Neutral, the human is handed over | The AI against Neutral, a battle of two parties with the seat as lead. Neutral holds its cells and fires by the sweep |
| Two humans, one handed over | A human against an AI side, and the other human leads |
| Two AI sides, one goes back to a person | A human against an AI side, and that person leads |
| Human against AI, and the AI goes back to a person | Two humans |

- The sub-units, the beat number, the battle's id, the transports and the destroyed list stay. The dice come from the seed, the turn, the beat and the unit layout, so a handover draws no number.
- The beat limit counts all beats from the battle's start, so a battle already past the limit ends after one more beat.
- A scripted party commits empty orders and the sweep fires for it. A model-led party is not asked for orders in a battle against Neutral.
- **How the beats advance.** With an observer, each beat waits for the observer's Ready. Without one, in the console, the beats play by themselves. While another human seat plays, the beats play by themselves once every human seat has claimed. A battle between AI sides runs while a human plays only after such a handover, or when a stand-in takes over a party ([multiplayer-v1.md](multiplayer-v1.md), Battles of AI Sides).
- A battle that was chosen and has not started when its human side is handed over starts as a battle of two AI sides. Against Neutral it cannot start, and the next one in the queue does.
- A handover of a party while the match waits takes back the plan that this seat gave for the open beat and its wish to leave. What the other party gave stands. Each client gets the battle again in the same beat. A handover of any other seat leaves the battle's plans alone.
- A person who only watches the battle gets Ready and Exit Battle disabled, because the host refuses both from a seat that is no party.

## Automatic Saves

A match that the client or a dedicated host starts or loads keeps the newest five automatic saves in the folder `autosaves` inside the matches folder. All matches of that folder share the five, so a new match replaces the saves of the one before. The console's `local` and `host` modes write none.

An automatic save is a whole copy of the match file, so it is as private as the file. It holds the prompts and replies when the match was recorded with full detail.

- **The name** is `autosave-YYYYMMDD-HHMMSS-mmm-turn-N.sqlite`, with `-battle-turn-T` before the extension inside a battle. The reference names its files with local time. The port uses UTC, because old files are deleted by name order and a change of the clock in local time would break that order (`AutosaveFolder`).
- **When.** After the writer has written the waiting steps, it copies the file once for the newest step, with the same code as `SaveCopyAsync`, and prunes. This makes one save for each turn and each beat while the file keeps up with the match. A step that was saved or loaded is not saved again, so a load alone writes no automatic save (`Autosaver`).
- **Pruning** keeps the file just written and the newest others by name in ordinal order, five in all, and deletes nothing else: only a file whose whole name has the form above can go. It never deletes the file just written, also when the computer's clock went back.
- **A failed automatic save** is logged and changes nothing else. It never fails a step, a flush or a close.

## The Recorder

The recorder keeps what the replay of the port's own matches reads ([ux/replay-panel.md](ux/replay-panel.md)). The match file's tables hold the state of the latest step, and `match_records` is one append-only table that `MatchTables.Replace` never clears:

```sql
CREATE TABLE match_records (
  sequence INTEGER PRIMARY KEY AUTOINCREMENT,
  step_key TEXT NOT NULL,
  kind TEXT NOT NULL CHECK (kind IN ('frame', 'event')),
  record_type TEXT NOT NULL,
  record_version INTEGER NOT NULL,
  scope TEXT NOT NULL CHECK (scope IN ('strategic', 'tactical')),
  turn_number INTEGER NOT NULL,
  battle_id TEXT NOT NULL DEFAULT '',
  beat_number INTEGER NOT NULL DEFAULT 0,
  seat_id TEXT,
  payload BLOB NOT NULL
)
```

A payload is JSON, compressed with Deflate (`RecordPayload`). `record_version` is the version of that form, 1 today.

### Steps and Frames

- **The step key** is `s{turn}`, or `s{turn}-b{battle}-t{beat}` inside a battle (`StepKey`), as in the reference.
- **An event** carries the key of the step in which it happened. **A frame** carries the key of the state it shows, which is the opening of its turn. Resolving turn 4 writes events at `s4` and a frame at `s5`. When the resolved turn starts a battle at once, the frame shows the battle, and the frame `s5` comes with the step that ends the last battle.
- **A frame** is the rows of the state tables, as JSON by table name, compressed, with the history tables left out because the file keeps them whole (`turn_notes_history`, `side_messages`, `commander_propaganda`, `relations_history` and `statistics_history`) and `hexes`, which never changes. `MatchRecordReader` reads a frame by filling an in-memory SQLite file with the rows and using the normal table readers. It opens a closed file or a saved copy.
- **One step is one transaction:** the state tables, the events and the frame. A step that fails to write leaves nothing of itself.

### The Queue

`MatchDatabase.Store` keeps only the newest state, so it can skip a turn, which is right for changes inside a turn. A whole step goes through `Append` instead (`IMatchStore.Append`, `StoreQueue`).

- **Order.** Steps wait in an ordered list that only a successful write shortens. A step's state replaces a waiting loose state, and a state stored after it is written after it.
- **A failed write** leaves the step at the head, and the next wake, flush, copy or close tries it again. Steps that still wait when the file closes are tried once more, and what is left is logged with its turns.
- **Quitting the client** waits until the file is complete, for at most ten seconds, and shows "Saving the match…" meanwhile. After that the program ends anyway, and the log says that the last turns may be missing. `ProgramExit` in the client owns the wait, for the window's close button and for every Quit.
- **Leaving a match keeps the open turn open.** The match stops before the player's seat is given up (`LocalMatch.LeaveAsync`, and `HostedGame.LeaveAsync` for the host player of a hosted game). In the other order the seat would be vacant for a moment, and the host could play the turn without the player and write it.
- **A match that plays faster than its file is written waits for it.** The session starts no new turn or beat while more than four steps wait (`IMatchStore.WaitForRoomAsync`), so a crash costs about five steps at most. A match of scripted sides can wait. One at a person's pace hardly ever does.
- **While a write fails the match does not wait,** so a full disk never holds it. When more than 50 steps wait, the host logs one error with the count.

### The Events

A payload that has no JSON form is written as `record_failed` with the type of the record. The log names the record's type, the turn and the type of the exception, never its text.

| `record_type` | When | Seat | Holds |
|---|---|---|---|
| `match_started` | With the first frame of a new match | None | The program's version, the map, whether full detail is on |
| `match_loaded` | At the start of a loaded match, with a frame only when seats changed hands | None | The same, and the seats that changed hands |
| `orders_committed` | With the turn, for each seat that committed | The seat | Its orders |
| `strategic_resolution` | With the turn | None | The playback with its dice, every report and the spent missiles |
| `seat_playback` | With the turn, for each seat | The seat | Its playback and report |
| `sight_cues` | With the turn, for each seat that has lines | The seat | The lines |
| `consultation` | With the step that is open when a model's run ends | The seat | A summary: the kind, turn, battle and beat, model, effort and sort, the outcome, the time, the calls and attempts, the tokens and cost, the tool counts and the orders by kind. A failure is a kind and an HTTP status, never the provider's words |
| `battle_started` | With the write that starts a battle, with a frame | None | The battle's id, hex and parties |
| `seat_handed_over` | With a handover while the match waits, with a frame | None | The seat, and the battle's new parties when it was in one |
| `tactical_orders_committed` | With the beat, for each party | The party | Its orders |
| `tactical_resolution` | With the beat | None | The beat's playback with its dice |
| `battle_ended` | With the step that ended the battle, once for each battle | None | The battle's id, the reason (none when a party left), who won an elimination, and the destroyed parents |
| `match_ended` | With the last frame of a match that its victory rule ended, and never for a run limit | None | The result, and each seat's place and tally |
| `consultation_exchange` | Full detail only, for each model call | The seat | The request and the reply, the status and the time |
| `random_draws` | Full detail only | None | The streams and the draws since the last step |
| `record_failed` | In place of a record that cannot be written | As the record | The record's type |

### Who May See a Row

`seat_id` names the only seat that may see the row. A null seat means that the row holds facts of every side and is only for an all-sides observer. A row with a seat holds only that seat's orders, playback, lines or summary. A row never goes to a client as it is stored, and the file's own path never goes anywhere.

The host enforces it: a replay request is answered from the open file on the writer's own connection, and `ReplaySteps` projects the recorded frame for the asking seat, or for every side when the client observes every side or the match is over. A beat step is cut with the battle's own sight rule (`BattleViews`) instead. In older match files, beats that were played while a planning base was held have no frame of their own, and they are left out of the replay. A match that version 0.1.0-preview.1 ended with the answer to a battle offer lacks its last turn and its result, so it opens on that turn as an unfinished match.

In the timeline of turns and beats (`ReplayTimeline`), a seat holds exactly the beats whose own frame passes that rule, which is every beat of a battle that it fights. The host keeps that answer in memory for the seats of people (`BattleSightIndex`), so a list of steps never reads a frame: a running match notes each beat as it writes it, and a loaded match that plays on reads the frames of the beats that it must before it writes or serves anything. A step that is not in a seat's timeline is refused in the same words as one that does not exist.

### Full Detail

Off by default, and turned on with `--full-detail on` or `full-detail=on`:

> When it is on, the match file also holds every prompt that was sent to a model, every reply, and every random draw. The file grows much larger and holds everything that every commander was told, so share it only with people who may read all of it. A key is never stored.

It counts for one run, is not stored as a setting, and has no row in Settings. A later load without it adds no more detail, but what the file already holds stays in it, and in every copy and automatic save made from it.

`match_started` and `match_loaded` say whether it was on, and the host logs once `Full detail is on: this match file will hold every prompt, reply and random draw`.

- **The draws** come from a `RecordingRandomSources` around the sources, made before the match opens so that the opening draws count too. With the switch off nothing is wrapped. The draws played back through `ReplayRandomSources` resolve the same turn to the same state.
- **Every string of an exchange** goes through `ApiKey.Redact` after it is decoded, also strings of JSON inside a reply, such as a tool call's arguments. The finished payload is searched for the key and for its JSON-escaped form, and one that still holds either is not written: a `record_failed` takes its place. The request never includes headers. A failed call keeps its status and its time and not its body. Arguments that cannot be read as JSON are kept as plain text, also without the key, and a fault while the record is made never fails the call. The key is also taken out of the model ID and the effort in the summary, because a person types them beside the key.

### Reference Records Without a Counterpart

The reference's table has types that the port does not write. Each fact is somewhere else in the file:

| Reference record | Where the port keeps the fact |
|---|---|
| `message_sent` | `side_messages` |
| `stance_declared`, `agreement_recorded`, `agreement_decision` | `side_stances`, `side_agreements` and `relations_history` |
| `commander_propaganda`, `commander_strategy` | `commander_propaganda` and the turn notes in `turn_notes_history` |
| `side_statistics`, `losses_attributed` | `statistics_history`, and the reports in `strategic_resolution` |
| `hold_automatic_fire_against_changed` | The commander's spared sides in the stored memory |
| `view_snapshot`, `resolution_view`, `seat_view` | None. A replay rebuilds a view from the frame and the playback |
| `resolution_input` | None. The frame and `orders_committed` hold the state and the orders, and the draws are in `random_draws` |

### Beats and Battles

The recorder takes a beat from what `ResolveBeat` returns and never from `LastBeat`. A beat that is refused records nothing, and a battle that ends without a beat is noticed by the keeper's comparison of the state before and after each event of the session loop, and has no reason. A run limit and a handover end no battle in the file.

## Differences From the Reference

- **Its own format.** The reference writes `.agentwars` files with another `application_id` and other columns. Neither program loads the other's matches. The port only replays Electron recordings ([ux/replay-panel.md](ux/replay-panel.md)).
- **The match file is the save.** The reference plays in one database and saves a copy of it when the player asks. The port gives each match a file of its own and goes on writing to it.
- **A load from the matches folder goes on in that file, for a `.sqlite` file.** The reference always loads a copy. The port does the same for a `.agentwars` file wherever it lies, and copies any other file only from outside the folder, so a `.sqlite` file that the host wrote in the matches folder goes on in place, by the user's decision.
- **Seats can change hands.** The reference has one human seat and no such choice. With several humans, a person may not come back ([multiplayer-v1.md](multiplayer-v1.md), Save and Load).
- **Nothing has to be removed from a save.** The reference removes keys and other settings of the computer from each save. The port never writes them to a match file.
- **Automatic saves are named in UTC,** for the reason given in Automatic Saves.
- **Fewer recorded events.** Other tables hold the same facts, and a replay rebuilds the views (Reference Records Without a Counterpart).
- **Full detail is an option of one run.** The reference reads the environment variable `AGENT_WARS_RECORD_FULL_DETAIL`. An option is easier to see, and a person should choose it on purpose each time.

## What Is Not Built

- **A screen that gives a seat back to a person.** `human-seats=` and `--human-seats` do it.

## Related Documents

- [architecture-v1.md](architecture-v1.md), Storage as Built
- [multiplayer-v1.md](multiplayer-v1.md), Save and Load
- [commander-messages.md](commander-messages.md), The Match File
- [match-statistics.md](match-statistics.md)
