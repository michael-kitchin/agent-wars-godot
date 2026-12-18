# Save Files

How the host writes a match to a file, what the file holds and leaves out, what a load brings back, and how the recorder adds the history that a later replay will read.

The code is the authority. The symbols named below are the ones to check when this page and the code disagree. For the reference's own format, read `doc/save-files.md` and `doc/match-recording.md` at `v3.10.3`. The port's files are not compatible with them.

## What a Match File Is

One SQLite file holds one match, from its first turn on. `MatchDatabase` (in `AgentWars.Core/Storage`) writes it on a background loop while the match runs, and nothing else touches its connection.

- **Where it goes.** The folder of `--matches` or `matches=`, or `AgentWars/matches` under the local application data folder (`MatchesFolder.Default`). The name is `match-YYYYMMDDTHHMMSSZ-<id>.sqlite`, with the time in UTC and the match's ID (`MatchFileSettings.FileName`).
- **Its own format.** The `application_id` is `AWGD` and the `user_version` is `MatchFileSettings.FormatVersion`, 8 today. A file of any other version is refused and never upgraded. Raise the version whenever a table or a stored value changes.
- **One program at a time.** The file is locked exclusively while it is open. `SaveCopyAsync` copies it with SQLite's online backup, so a copy can be made during a match.
- **No save screen yet.** The host writes every match it hosts, and the client's `load=` option and the console's `--load` open one. The screens for saving, loading and the list of recent games come with G4.3.

## What the File Holds

Everything that a load needs to go on with the turn or the battle it finds:

- **The state tables,** with the reference's names and columns where it has them ([architecture-v1.md](architecture-v1.md), Storage as Built, lists them). They include the seats with their side codes, the units, orders that were accepted this turn, build queues, messages, stances and agreements, the commanders' memory, the history for the charts, and an open battle with its notes and the battles that wait after it.
- **Each AI seat's model settings,** the model's ID, the reasoning effort and the provider sort, and its tally: the cost, the number of consultations and the thinking time. **A key is never stored.**
- **Who held a seat.** A seat that was handed to the AI keeps that a person held it and their nickname. The file never sends either to a client.
- **The options of the match,** including Sight cues and the units that each seat saw the turn before (`sight_cues` and `sight_cue_seen_units` in `game_config`), so an old contact is not new again after a load.
- **The recorder's table,** `match_records` (see The Recorder).

## What the File Leaves Out

- **A key.** Not in any table, record, log line or copy. A made-up key is searched for in the file's bytes and in its decompressed records by the tests.
- **Orders that were not accepted.** A human's moves and attacks that were drafted or committed in the unresolved turn, and everything that the AI sides did in it: their talks, their plans and their consultations. The host writes only between whole steps, so a load restarts the turn or the beat, as the reference does.
- **The text of consultations,** unless full detail is on. The file keeps a summary of each consultation with no free text.
- **Connections and claims.** Which client holds which seat, whether planning is on, and the client's own choices.

## What a Load Brings Back

A load restarts the turn or the beat that it finds.

| Comes back | Is lost |
|---|---|
| Standing orders, build queues, hires, dismissals and cargo edits that the host accepted in the turn | Moves and attacks that a human drafted or committed. The player gives them and presses Ready again |
| Unsent messages and their cancellation, the options and the rules, and the commanders' names, doctrines, models and efforts as changed in the turn | Everything the AI sides did in the turn. Their talks and consultations start again |
| An open battle at its stored beat, with its notes, its slot edits and the battles that wait after it | Plans already given for that beat. Every model-led party is asked again |

- **How the file shows the turn.** While the AI sides plan, the live state already holds half of their work, and writing it would give them a different turn. The keeper (`SessionKeeper`) therefore keeps a copy of the state from just before the consultations start, applies every accepted change of a human or of the host to the copy too, and writes the copy during planning. The results of the AI plans reach the file with the resolved turn. While a battle is open the live state is written.
- **A battle that does not fit** is dropped by `RestoreIfConsistent`, and the next chosen battle starts. The first battle update after a load has no playback and can have a beat above 1.
- **The first turn after a load** has no figures for what was lost in the turn before, because the file holds none ([match-statistics.md](match-statistics.md)).
- **A finished match** can be opened but not played on. The session sends its result to the first client that claims a seat or observes, refuses every request that would change the match with "The match is over.", and writes nothing. The file's bytes stay the same.
- **A match that the console's `--turns` stopped** is not finished. The last thing written is the open state of the next turn, with any battle that had started, so a later load plays on. Only a match that its own victory rule ended is stored as finished.

## Where a Loaded Match Writes

A file directly in the matches folder is opened where it is, and the match goes on writing to it. A file from anywhere else is copied into the matches folder first, with its journal, checked, and given a new file name and a new match ID, so an original is never opened for writing and the original and the copy go on as two matches (`MatchFileCopy.PrepareAsync`). An automatic save is such a file, so loading one leaves it unchanged.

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

A file that asks for recovery is inspected in a temporary copy of it and its journal, and the original is left alone. A failure of the disk has no problem. Neither these sentences nor the exceptions and log lines of the load hold a path that the player gave, because a folder name can hold a person's name. The log names the turn, the map and the kind of problem.

The client adds three sentences, which `FailureTexts.ForLoad` chooses:

- A file with more than one active human seat: "This match has more than one player. Choose the seats for the AI with ai-seats=."
- A seat list that does not fit the file: "The seats named for this match do not fit it."
- Anything else: "The saved game could not be loaded. The log has the details."

## Opening a Match From the Console and the Client

| | Console | Client |
|---|---|---|
| Load | `local\|host --load <file>` | `load=<file>` |
| Turn a human seat over to the AI | `--ai-seats 2,3` | `ai-seats=2,3` |
| Give a seat back to a person | `--human-seats 2` | `human-seats=2` |
| Keep every prompt, reply and random draw | `--full-detail on` | `full-detail=on` |
| Sight cues, for a new match | `--sight-cues on\|off` | The Sight cues check |

- **Allowed with a load:** `--turns` (which counts from the loaded turn), `--data`, `--matches`, `--port`, `--log-level`, `--ai-models`, `--ai-efforts`, `--ai-sorts`, `--consult` and `--full-detail`. In the client, `matches`, `models`, `full-detail`, `screenshot`, `measure`, `view`, `look`, `turn` and `relief`.
- **Refused with a load,** because the file holds them: `--seats`, `--map`, `--seed`, `--ai-doctrines`, `--sight-cues` and every message, agreement and battle option. The console ends with the usage line and exit code 2. In the client, `match`, `map`, `select`, `battle`, `busy`, `sides`, `observe`, `seed` and `ai-only-battles` are a problem and are ignored, and `recording=` wins over `load=`.
- **Seat lists.** A seat that neither list names stays what the file says. `--human-seats` works only for a seat that a person held before. A bad seat, a seat in both lists, and a list for a finished match end the load with one sentence.
- **The client plays one human seat.** A file with another active human seat needs `ai-seats=` for it. A human seat that is knocked out and that nobody claims does not hold the match.

## Who Leads the AI Seats After a Load

The stored settings count when a key is there.

- **The console** reads the key from `AGENT_WARS_OPENROUTER_KEY`, and the stored models play at once. `--ai-models scripted` says scripted for every AI seat, and a list names each seat. The host logs one line for each AI seat, for example `seat2 will be led by the model openai/gpt-4o, as the match file says`, and never quotes the key. A key that is set but cannot be used, such as one with a space in it, counts as no key for a stored model. A model that plays scripted only because the key is missing stays stored.
- **The client** uses the key that it remembers. **Planning is off after a load until the player presses Start**, as in the reference. Until then the AI sides with a model follow their standing orders, also inside a battle, and no model is called. The commander cards show the stored model, effort, provider and cost, and the Start button looks as it does after Stop. This holds also for a match that the client observes. Loading does not change the remembered last game.
- **An override is stored** as the seat's new setting. `--ai-efforts` and `--ai-sorts` without `--ai-models` change only those values.

## Handing Over a Seat and Giving It Back

The host can turn an active human seat into an AI seat while it loads (`--ai-seats`, `ai-seats=`), and on request while a loaded match waits for its players: `HandSeatToAiRequest`, from the host seat only, when some human seat has never been claimed and the named seat is human, active and itself never claimed. No screen sends the request yet. A later load can turn the seat back (`--human-seats`, `human-seats=`). Nothing turns a seat back in a running match.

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
- **How the beats advance.** With an observer, each beat waits for the observer's Ready. Without one, in the console, the beats play by themselves. While another human seat plays, nobody may observe, so the beats play by themselves once every human seat has claimed. This is the one case where a battle between AI sides runs while a human plays ([multiplayer-v1.md](multiplayer-v1.md)).
- A battle that was chosen and has not started when its human side is handed over starts as a battle of two AI sides. Against Neutral it cannot start, and the next one in the queue does.
- A handover while the match waits clears the plans given for the open beat, so a second human party readies it again, and each client gets the battle again in the same beat. A person who only watches the battle gets Ready and Exit Battle disabled, because the host refuses both from a seat that is no party.

## Automatic Saves

A match that the client starts or loads keeps the newest five automatic saves in the folder `autosaves` inside the matches folder. The console writes none.

- **The name** is `autosave-YYYYMMDD-HHMMSS-mmm-turn-N.sqlite`, with `-battle-turn-T` before the extension inside a battle. The reference names its files with local time. The port uses UTC, because old files are deleted by name order and a change of the clock in local time would break that order (`AutosaveFolder`).
- **When.** After the writer has written the waiting steps, it copies the file once for the newest step, with the same code as `SaveCopyAsync`, and prunes. A step that was saved or loaded is not saved again, so a load alone writes no automatic save (`Autosaver`).
- **Pruning** keeps the file just written and the newest others by name in ordinal order, five in all, and deletes nothing else: only a file whose whole name has the form above can go. It never deletes the file just written, also when the computer's clock went back.
- **A failed automatic save** is logged and changes nothing else. It never fails a step, a flush or a close.

## The Recorder

The recorder keeps what a later replay of the port's own matches will need. The replay itself is not built yet. The match file's tables hold the state of the latest step, and `match_records` is one append-only table that `MatchTables.Replace` never clears:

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

### Steps and Frames

- **The step key** is `s{turn}`, or `s{turn}-b{battle}-t{beat}` inside a battle (`StepKey`), as in the reference.
- **An event** carries the key of the step in which it happened. **A frame** carries the key of the state it shows, which is the opening of its turn. Resolving turn 4 writes events at `s4` and a frame at `s5`. When the resolved turn starts a battle at once, the frame shows the battle, and the frame `s5` comes with the step that ends the last battle.
- **A frame** is the rows of the state tables, as JSON by table name, compressed, with the history tables left out because the file keeps them whole (`turn_notes_history`, `side_messages`, `commander_propaganda`, `relations_history` and `statistics_history`) and `hexes`, which never changes. `MatchRecordReader` reads a frame by filling an in-memory SQLite file with the rows and using the normal table readers. It opens a closed file or a saved copy.
- **One step is one transaction:** the state tables, the events and the frame. A step that fails to write leaves nothing of itself.

### The Queue

`MatchDatabase.Store` keeps only the newest state, so it can skip a turn, which is right for changes inside a turn. A whole step goes through `Append` instead (`IMatchStore.Append`, `StoreQueue`). Steps wait in an ordered list that only a successful write shortens. A failed write leaves the step at the head, and the next wake, flush, copy or close tries it again, so a turn is never dropped. When more than 50 steps wait, the host logs one error with the count. Steps that still wait when the file closes are tried once more, and what is left is logged with its turns. A step's state replaces a waiting loose state, and a state stored after it is written after it.

### The Events

A payload that has no JSON form is written as `record_failed` with the type of the record. The log names the record's type, the turn and the type of the exception, never its text.

| `record_type` | When | Seat | Holds |
|---|---|---|---|
| `match_started` | With the first frame of a new match | None | The program's version, the map, whether full detail is on |
| `match_loaded` | At the start of a loaded match | None | The same, and the seats that changed hands |
| `orders_committed` | With the turn, for each seat that committed | The seat | Its orders |
| `strategic_resolution` | With the turn | None | The playback with its dice, every report and the spent missiles |
| `seat_playback` | With the turn, for each seat | The seat | Its playback and report |
| `sight_cues` | With the turn, for each seat that has lines | The seat | The lines |
| `consultation` | With the step that is open when a model's run ends | The seat | A summary: the kind, turn, battle and beat, model, effort and sort, the outcome, the time, the calls and attempts, the tokens and cost, the tool counts and the orders by kind. A failure is a kind and an HTTP status, never the provider's words |
| `battle_started` | With the write that starts a battle, with a frame | None | The battle's id, hex and parties |
| `seat_handed_over` | With a handover while the match waits, with a frame | None | The seat, and the battle's new parties when it was in one |
| `tactical_orders_committed` | With the beat, for each party | The party | Its orders |
| `tactical_resolution` | With the beat | None | The beat's playback with its dice |
| `battle_ended` | With the step that ended the battle, once for each battle | None | The battle's id, the reason, who won an elimination, and the destroyed parents |
| `match_ended` | With the last frame of a match that its victory rule ended, and never for a run limit | None | The result, and each seat's place and tally |
| `consultation_exchange` | Full detail only | The seat | The request and the reply, the status and the time |
| `random_draws` | Full detail only | None | The streams and the draws since the last step |
| `record_failed` | In place of a record that cannot be written | As the record | The record's type |

### Who May See a Row

`seat_id` names the only seat that may see the row. A null seat means that the row holds facts of every side and is only for an all-sides observer. A row with a seat holds only that seat's orders, playback, lines or summary. Nothing in the host sends a row to a client yet, so this rule is for the replay that will read them.

### Full Detail

> Off by default. When it is on, the match file also holds every prompt that was sent to a model, every reply, and every random draw. The file grows much larger and holds everything that every commander was told, so share it only with people who may read all of it. A key is never stored.

It counts for one run, is not stored as a setting, and has no row in Settings. `match_started` and `match_loaded` say whether it was on, and the host logs once `Full detail is on: this match file will hold every prompt, reply and random draw`.

- **The draws** come from a `RecordingRandomSources` around the sources, made before the match opens so that the opening draws count too. With the switch off nothing is wrapped. The draws played back through `ReplayRandomSources` resolve the same turn to the same state.
- **Every string of an exchange** goes through `ApiKey.Redact` after it is decoded, also strings of JSON inside a reply, such as a tool call's arguments. The finished payload is searched for the key and for its JSON-escaped form, and one that still holds either is not written: a `record_failed` takes its place. The request never includes headers. A failed call keeps its status and its time and not its body.

### Reference Records Without a Counterpart

The reference's table has types that the port does not write. Each fact is somewhere else in the file:

| Reference record | Where the port keeps the fact |
|---|---|
| `message_sent` | `side_messages` |
| `stance_declared`, `agreement_recorded`, `agreement_decision` | `side_stances`, `side_agreements` and `relations_history` |
| `commander_propaganda`, `commander_strategy` | `commander_propaganda` and the turn notes in `turn_notes_history` |
| `side_statistics`, `losses_attributed` | `statistics_history`, and the reports in `strategic_resolution` |
| `hold_automatic_fire_against_changed` | The commander's spared sides in the stored memory |
| `view_snapshot`, `resolution_view`, `seat_view` | None. A replay will rebuild a view from the frame and the playback |
| `resolution_input` | None. The frame and `orders_committed` hold the state and the orders, and the draws are in `random_draws` |

### Beats and Battles

The recorder takes a beat from what `ResolveBeat` returns and never from `LastBeat`. A beat that is refused records nothing, and a battle that ends without a beat is noticed by the keeper's comparison of the state before and after each event of the session loop, and has no reason. A run limit and a handover end no battle in the file.

### What Is Not Built

The recorder's replay, the screens that list and open matches, and any message that sends a recorded row to a client. [ux/replay-panel.md](ux/replay-panel.md) says what the replay of the port's own matches still needs.
