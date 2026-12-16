# Execution Plan: Commander Messages and Agreements

## Goal

Build milestone G3.6, Commander Messages and Agreements, of `doc/devleopment-plan-godot-v2.md`. When the plan is done:

- Sides send each other short messages. An AI commander led by a model writes them in a talk step before its orders, and a human writes them through the protocol.
- AI commanders declare stances and record agreements of five kinds. The game limits them, closes them when a side is knocked out or an option changes, and shows them in prompts. Campaigns, operations and postures leave the cities of pact partners alone.
- Humans also have a Public channel and can write to each other. No player receives a message or an agreement that their seat may not see.
- Six match options control this. They can be set on the console, and the host seat can change them during a match. Two more options are fixed at the start.
- Every prompt, request, reply and turn matches the new golden data from the running reference, and everything that matched before still does.

Client screens are not part of this plan. The protocol carries what the later chat panel and results screen need.

The plan has five parts and 24 phases. Each phase can be committed and reviewed on its own:

| Part | Phases | Result | State at the Handover |
|---|---|---|---|
| 1. Golden data | 1 to 3 | Talks, agreements and prompts of the running reference, and agreement facts of the recorded matches | New files and tests, and one small refactoring |
| 2. State and rules | 4 to 9 | Options, messages, stances and agreements in the match state and file, with their limits | Nothing uses them in a hosted match yet |
| 3. Pacts | 10 | Campaigns, operations and postures spare pact partners. Exported turns match | No AI records a pact in a hosted match yet |
| 4. Prompts and talk | 11 to 16 | Every exported prompt, talk and reply matches | The host still opens no talks |
| 5. Host and protocol | 17 to 24 | Talk rounds, human messages, views, options, console and documents | The milestone is complete |

Take as many phases as you can finish, in order, and stop only between phases. Before you start, run the **Verify** section of the last finished phase.

### Choices the User Made

| Topic | Choice |
|---|---|
| Shape of the work | One branch and one pull request |
| Recorded matches | Read copies only. Commit no text from them, only bare agreement facts: turn, kind, sides and status |
| Real model | None while building. A later stage plays one short match |
| Match options | All six on the console, and a protocol request with which the host seat changes them during a match |
| Delivery | A human's message is delivered when the turn resolves. Until then the sender can change or cancel it by taking Ready back |
| Drafts | One for each recipient and one for Public. A new one replaces the old one |
| Knocked-out humans | An option lets them write. It is off by default, and applies while another human still plays |
| Watchers | After every human is out, they read Public, their own direct messages and every message to or from an AI, but not direct messages between other humans |
| Direct messages between humans after the match | An option, set at the start only, off by default and visible to every player. When on, every player reads them once the match ends. Until then they stay private, also from watchers |
| Agreements in a human's view | During the match, the ones that an AI recorded with that human's own side |
| AI talk | All talks finish before any commander is asked for orders. A failed talk costs only that side its talk |
| Scripted AI sides, human-only matches | Scripted sides don't talk. Humans can still write, and no model is called |
| Prompts | With one human they match the reference exactly. They never mention Public or messages between humans |
| Match file | Format version 4 |

### Out of Scope

| Left Out | Where It Belongs |
|---|---|
| Battle talk, battle truces and last-beat texts | G3.7, with battles |
| Loading a match, statistics and recording events | G3.8 |
| The chat panel, results screen and options dialog, and the sorting and grouping helpers of `sideMessageView.ts` | G4.6 and the lobby milestones |
| Charts of stances | The client milestones |
| Electron's recordings (`AgentWars.Core/Recordings`) | G4.5, being built on another branch |

## Working Rules for Every Phase

1. Follow every rule in `.cursor/rules/`. Rule 4 needs an orienting comment (Purpose, When to use, Expected outcome, Exceptions) on every type and member except an `override`, including private fields, constants, enum members, constructors, test helpers and test methods. A positional record documents its parameters with `<param>`. Copy the layout of `AgentWars.Core/Seats/SeatId.cs`. The last milestone left out hundreds, so every phase ends with the check in rule 20. The C# in this plan leaves out comments, `using` lines and log lines to save space.
2. Run everything from the repository root, in phase order. Commit only if your run's instructions permit it: one commit per phase, after its **Verify** section passes, staging files by name and never with `git add -A` or `git commit -a`. When they don't, leave every change uncommitted, finish only whole phases, and name the finished phases and their files in your report. Never stage this plan.
3. Never put labels from this plan (phase or part numbers, table rows) in commit messages, the pull request, code, tests, comments, `doc/` or the decisions log. Milestone names such as G3.6 are allowed only in `doc/`, `README.md` and `AGENTS.md`. Where a comment should name later work, write what is missing, such as "until battles are ported".
4. **Port, don't redesign.** Each phase names the reference files. Open each one at the tag before you write its code: `git -C ../agent-wars-public show v3.10.3:<path>`. The clone is read-only and its working tree is newer. A path here is under `src/main/` unless it starts with `src/`. Read its imports too, and search `AgentWars.Core` for an existing version of a helper before you write one.
5. **Never change a golden value, an expected value of a reference test, or a count to make a test pass, and never skip a case.** A difference you can't explain is a bug in the port. If you can't find it, stop and report it. The only exception is the known difference that `ConsultationReplayTests` already names.
6. Copy a bug you find in the reference, and add it to **Reference Bugs Kept Until the End of the Port** in `doc/combat-rules-v4.md` in the same phase.
7. Each phase names reference tests with the number of cases in each file (`it` and `test` calls; an `each` counts once). Port every case with the same meaning. Skip only those about code that is out of scope or about TypeScript source text. **Your report lists, for each named test file, the number of cases ported, and each skipped case with its name and the reason.** The last milestone lost some without a word.
8. **Text must be exact.** Prompts, headings, JSON field names, enum strings, table names and `game_config` keys are frozen. Copy a long text with a script, then compare it.
9. **JavaScript differs from C# in ways that change text and order.** Read **Traps** below.
10. **Every seat is a peer.** Never assume one human, a number of sides, or that a match has an AI.
11. **Nothing that a seat may not know reaches its prompt, its view or its messages.** A number can leak too: never send a player the number of a message or an agreement, because the gaps show how many others exist. The time of an update can leak as well: a request that changes nothing for other seats is answered to its own seat only.
12. `AgentWars.Core` never references Godot. Only the host changes the state, calls models or draws dice.
13. Draw game chance only through `IRandomSources`. This milestone draws in one place: the choice among new agreements.
14. **Keys, prompts, messages and reasons are private.** Never write a key, a message, the terms or reason of an agreement or stance, a prompt or a reply to a log or an exception text. Log counts, sizes, seats, kinds and turns. Test keys are clearly fake.
15. Log as rule 2 of `.cursor/rules/` says: `GameLog.Debug` at the start of a public method that does work, `GameLog.Trace` in one that only reads, `GameLog.Error` with the exception object, and never once per message, unit or hex.
16. Build with no warnings. Don't suppress one, except `CA1031` at the few places where a fault of one seat is caught, as `AiConsultations` does. Don't use the null-forgiving `!`. Keep files at 600 lines or fewer and methods at six parameters or fewer. `HostSession.cs` (635 lines) and `ReplyOrders.cs` (646) are already over it: put new behavior in other types that they call, and add only the calls.
17. Every new member of a stored record must be written to the match file and varied in `StoredStates` in the same phase. `StoredStateCoverageTests` finds one that isn't.
18. Keep temporary files in a new folder of your own in your scratchpad, never in the repository. Below, `$SCRATCH` is that folder. Stop only programs you started, by their process ID.
19. Run only the tests that each phase names. A later stage runs the full suites. No test may depend on a short time limit, a fixed port, a fixed wait, the order of tests, or the order in which messages from two clients arrive. Wait for a condition, with a limit of minutes that only a hang reaches. A filter that matches no test still ends without an error, so check that each run reports the tests you expect.
20. **End every phase** with `dotnet test AgentWars.Guardrails.Tests` and the script in **Appendix C**, which lists members without an orienting comment and files over 600 lines among the changed files. Copy it into `$SCRATCH` once and run `python $SCRATCH/check_comments.py` from the repository root in Bash. Fix everything it lists, except the length of files that were already over 600 lines. It doesn't see members without an access word, so read your own diff too.
21. `feature/vG4.5-electron-replay` is being built in the worktree `../agent-wars-godot-map`. Only read it. It builds `MatchView` and `TurnPlayback` directly, so add to `MatchView` only an `init` property with a default, and don't change `TurnPlayback`. It also changes `AgentWars.Core.Tests.csproj`, `AGENTS.md`, `README.md`, `reference/README.md`, and in `doc/` the files `README.md`, `architecture-v1.md`, `ux-specification.md`, `agent-effectiveness.md`, the G4.5 parts of the development plan and several files in `ux/`. In these, edit only the sentences about this milestone, and add lines instead of moving them. Report a new overlap.
22. Count the events defined in `doc/agent-effectiveness.md` as you work, and fill in a row for your phase. The first phase adds the table `G3.6 Commander Messages and Agreements`, in the layout of the one for G3.5. Name rows by what they build, and leave the hours blank.
23. If the code must differ from this plan, make the change, then log it as a decision.
24. When a phase makes a sentence in `doc/`, `AGENTS.md`, `README.md` or `reference/README.md` wrong, correct it in the same phase. Phase 24 writes the new documents and checks the rest.

### Traps

| In the Reference | What to Do in C# |
|---|---|
| `a.localeCompare(b)` | `ReferenceOrder.Comparer` |
| `.sort()`, `<` on text | `StringComparer.Ordinal` |
| `.sort((a, b) => ...)` | Stable. Use LINQ's `OrderBy`, never `List.Sort` |
| `Map`, `Set`, object keys | Keep the order of insertion. Never enumerate a `HashSet` or `Dictionary` into text, rows or draws |
| `JSON.stringify` | `ReferenceJson.Write` |
| `JSON.parse` of a model's reply | `ReplyJson` and `ReplyJsonText`, never `JsonDocument` directly |
| `.trim()`, `\s` | JavaScript's white space is not .NET's. Use `ReplyJsonText` and, for a message, `SideMessageText.Clean` |
| `text.length`, `slice` | Both languages count UTF-16 units. Check what the reference does with a cut surrogate pair, and do the same |
| `Number.isInteger(value)` | `5.0` in JSON is an integer in JavaScript. Use `JsValues` |
| Truthiness of `''`, `0`, `null` | Write the condition out |
| Reading the database in the middle of a change | The reference often reads rows again after a write. Pass the new state on, and check which state each read sees |
| A failed write in a batch | The reference rolls the whole transaction back. Where this plan isolates seats instead, it says so |

## Facts Checked While Planning

These were measured with the exporter in **Appendix A** and the extractor in **Appendix B**. Use them as expected counts:

- The four exported matches hold 36 talk steps with 98 talks: 85 spoke, 7 replies could not be read, and 6 calls failed. The talks recorded 119 messages, 132 stances and 134 agreement entries, and dropped 104 entries.
- They hold 106 orders consultations, 99 successful and 7 failed. Of their prompts, 98 have a `# Messages` section, 8 have `# Side Records` instead, 74 have "Your agreements:", and 38 have "(active pact)".
- The message mode is `all` in 29 talk steps, `human_only` in 5 and `off` in 2.
- Agreement decisions: 18 keep and 12 break. 48 entries were dropped because the agreement is not one of the seat's active ones, and 9 as malformed.
- New agreements are chosen by chance once for each speaking seat that sends any. That gives 0 draws in 10 talk steps, 1 in 3, 2 in 12, and 3 in 11.
- At the end, `concert` has 20 agreements, `player` 11, `fall` 16 and `duel` none, with every kind and every status. The game closed 2 as replaced and 3 as no longer allowed.
- In the 15 `drafts` steps, 28 drafts were accepted, 19 refused with "That side is no longer in the match." and 2 with "Type a message first.", and 9 cancelled. The 15 `send` steps sent 13.
- The numbers of agreements appear in prompts, so the port must give the same numbers. The numbers of messages don't, and the reference uses some up for drafts, so compare the order of messages and not their numbers.
- In the recorded match with fog on, `opponent3` held non-aggression pacts with `opponent2` and `opponent4` on turns 9 and 11.
- In the reference, agreements need AI-to-AI messages to be on. Messages between a human and an AI don't.
- All four matches of `ai-rules` were exported with the reference's flag that turns talk off, while their stored options say that AI messages are on.
- The host writes the match file when a match opens and after each resolved turn, never after an edit, a settled consultation or a request. The last state of a match is written too.
- `HostSession` stops reading requests when the match ends, so no request or claim is handled after that.
- A `ready` from a seat that is out is accepted and commits empty orders, so such a seat can count as Ready.
- `ClientConnection` replaces an unsent `SeatViewUpdate` by a newer one, so a view can arrive earlier than the messages that were queued before it.
- `CommanderPool.ModelDeadline` (675 s) already includes the 75 s of a talk round.
- `AgentWars.Godot/Play/GameClient.cs` ignores client updates it doesn't know, so a new kind doesn't break the client.

### What Can Happen at the Same Time

Everything below happens on the host's loop, one event after the other. A phase that builds one of these also tests it.

| While | This Happens | Result |
|---|---|---|
| A talk round runs | A player edits, writes a draft, or takes Ready back | Both are kept. The round only adds messages, stances and agreements |
| A talk round runs | AI messages or an allowance is changed | The results are stored by the options in force when the round ends |
| A consultation runs | An option closes an agreement, or turns AI messages off | The commander's decision on it is dropped. The rest of its plan counts |
| AI messages were off at the start of a turn | They are turned on | Commanders talk from the next turn on |
| A turn resolves | A player's request is already in the queue | It names the old turn and is refused as stale |
| A player is Ready | They write or cancel | Refused. They take Ready back first |
| A player drops | The turn resolves without them | Drafts go out if they were Ready, and wait if not |
| A turn resolves | A side falls | Messages of that turn were delivered before. Drafts that can't go out any more are deleted |

### What Each Check Covers

| Rule | Exported | Only in Ported or New Tests |
|---|---|---|
| Talk prompts, requests, replies and what they store | 98 talks | The time limit of a round, every-turn mode, battles |
| Orders prompts with messages, stances and agreements | 106 | More than one human, five or six sides |
| Limits on agreements | Every allowance, in four matches | Two sides only, with agreements allowed |
| Closing of agreements | A partner's knockout, an option change, the last turn, a replacement | A joint action whose third side is knocked out |
| Whole turns with messages and agreements | 36 | Several human seats |
| A human's drafts | One human | Several humans, Public, delivery in the host |
| Pacts in campaigns | 106 briefings and 36 turns, and the recorded briefings on turns 8, 9 and 11 | |

---

# Part 1: Golden Data

## Phase 1: Talks Exported From the Reference

### Steps

1. Create `reference/talk-rules/export-talk.cjs` with exactly the text in **Appendix A**. Copy it with a script.
2. Make a compiled copy of the reference at the tag in `$SCRATCH`, as `reference/README.md` describes. Set `TEMP` and `TMP` to a new folder in `$SCRATCH`.
3. In the copy, run `node <repository>/reference/talk-rules/export-talk.cjs <output folder>` twice with Node 24, into two folders in `$SCRATCH`. One run takes about 100 seconds, and uses no key and no network. The reference logs refused arguments and failed calls on the error stream, which is expected. Both runs must exit with 0.
4. Compare both `manifest.json` files with each other and with this one, then copy one output into `reference/talk-rules/`:

```json
{
  "appVersion": "3.10.3",
  "files": {
    "concert": {
      "cases": 80,
      "sha256": "6ccf6ad687adc286796582cf463b93a6cd4d1326873c6026477c18dd96ac8db3"
    },
    "player": {
      "cases": 83,
      "sha256": "305591864dcb9c2e9cf0e8cb2d09286858e7fed9c273ec8d09c9525fb3d132ea"
    },
    "fall": {
      "cases": 62,
      "sha256": "07635ed5fa5dd3986f6349a6cf8c4ff12928dc284a1228a9935b541bfc2a2ff3"
    },
    "duel": {
      "cases": 32,
      "sha256": "c20c42ca3cd497cd81bae827583e8c696dadeb266ebe1e703d81bbfa4ad455f2"
    },
    "lines": {
      "cases": 11570,
      "sha256": "a6d943b6a2b10a004a06b8ab7fd730421fd2e16fc84325dcd8678651a400d1bb"
    }
  }
}
```

   If yours agree with each other but not with this one, find the first step that differs and report it before you go on.

5. Link the files in `AgentWars.Core.Tests/AgentWars.Core.Tests.csproj` with the `LinkBase` `ExportedTalk`, like the `ExportedAi` line.
6. Add `AgentWars.Core.Tests/Support/ExportedTalk.cs`. The lines, the `changes` and the table of texts have the format of `reference/ai-rules/`, so move the reader inside `ExportedAi` into a shared class that takes a folder name, and let both use it. The steps:

| Step | Fields Beyond the State's `changes` |
|---|---|
| `options` | `change`: the options that change between two turns |
| `talk` | `mode`, `spoken` (for each seat `parameters`, `addressable`, `prompt`, `request`, `reply`, `result`, and sometimes `refused`), `limitDraws`, and `evaluations` (the `overrides` and `subscriptions` of each seat) |
| `consult` | As in `ai-rules` |
| `gather` | The complete orders of each AI seat |
| `drafts` | `seat`, and `actions`, each a `stage` or `cancel` with its result |
| `send` | `sent`: the drafts that became messages |
| `losses`, `coup` | The exporter takes units or hexes from a side, so that it is knocked out |
| `turn` | `draws` and `facts`, as in `ai-rules` |

   The tables also include `side_messages`, `side_stances` and `side_agreements`, and `game_config` holds `ai_messages`, `side_agreement_options` and `side_agreement_limit_note_<seat>`.

7. Add a section on `talk-rules/` to `reference/README.md`: the four matches and what each one is for, the format, what is not covered, and how to write the files again. The exporter replaces the reference's `Math.random` with a seeded one, and runs the talks of a round one after another. Say that neither changes a prompt, because nothing is stored before the round closes.

### Tests

`Support/ExportedTalkFileTests.cs`: the manifest hashes, the counts in **Facts Checked While Planning**, every step kind, and that no line or row holds `sk-or-`, `openrouter_api_key`, a drive path or a home-folder prefix. `ExportedAiFileTests` must still pass after the reader moves.

### Docs

`reference/README.md`, the command in **Reference Data** of `AGENTS.md`, and the new table in `doc/agent-effectiveness.md`.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~ExportedTalkFileTests|FullyQualifiedName~ExportedAiFileTests"
dotnet test AgentWars.Guardrails.Tests
```

---

## Phase 2: Agreements of the Recorded Matches

### Steps

1. Create `reference/recordings/extract-recorded-agreements.cjs` with exactly the text in **Appendix B**. It writes only the turn of each recorded state and the kind, two sides, first and last turn, and status of each agreement.
2. Copy the two recorded matches into `$SCRATCH`. If you don't know where they are, stop and report it under the question protocol of your run. Never open the originals with a program that can write, and never commit a copy or its path.
3. Run `node reference/recordings/extract-recorded-agreements.cjs <output folder> fog-off=<copy> fog-on=<copy>` twice with Node 24. Compare with this manifest, then copy one output to `reference/recordings/agreements/`:

```json
{
  "files": {
    "fog-off": {
      "cases": 24,
      "sha256": "bea62b7e2026cc5396a1b3a1110bd9335e44ee4ef18b6317ef8856ad2fd636a0"
    },
    "fog-on": {
      "cases": 23,
      "sha256": "1179445c3a6178523609c30ad65c060e74b0a0ba33ed15334d100b7d3ebd5ddb"
    }
  }
}
```

4. Link the files with the `LinkBase` `RecordedAgreements`, and add `Support/RecordedAgreements.cs`. A line is one recorded state, in order. Most turns have two: one at the start, and one after the talks. `AtConsultation(match, turn)` returns the last one of the turn, because the orders prompts were written after the talks.
5. Describe the files in `reference/README.md`, and add the command to `AGENTS.md`.

### Tests

`Support/RecordedAgreementsFileTests.cs`: the hashes, 24 and 23 states, only the six named fields in a row, and the pacts of `opponent3` in `fog-on` named in **Facts Checked While Planning**.

### Verify

```powershell
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~RecordedAgreementsFileTests"
dotnet test AgentWars.Guardrails.Tests
```

---

## Phase 3: A Tool That Fails

A small gap of the last milestone: nothing tests what a model is told when a tool throws.

### Steps

1. In `AgentWars.Core/CommanderTools/ToolRunner.cs`, move the `try` block of `Run` into an internal method that takes the tool function to call. The public method looks the function up and passes it on. Behavior stays the same, with at most six parameters.
2. Don't make the table of tools changeable, and don't add a switch to production code for the test.

### Tests

`CommanderTools/ToolRunnerTests.cs`, beside `ToolRunnerLogTests.cs`: a tool that throws gives exactly `{"error":"The tool failed due to an internal error."}`, the answer doesn't hold the exception's text, the error is logged with the exception object, and the next call on the same workspace still works.

### Verify

```powershell
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~ToolRunner"
dotnet test AgentWars.Guardrails.Tests
```

**Handover:** the golden data is in the repository and proven. No game rule has changed.

---

# Part 2: State and Rules

All state types of this part go in `AgentWars.Core/Diplomacy`, with tests in `AgentWars.Core.Tests/Diplomacy`. `MatchState` gets one new member, `Diplomacy`. It is deliberately outside `MatchSeat.Memory`, because a consultation that ends puts its whole copy of that memory back, which would undo what others stored meanwhile.

## Phase 4: Match Options and Who May Write to Whom

Reference: in `src/shared/` the files `aiMessagesSetting.ts`, `sideAgreementOptions.ts`, `sideMessageMode.ts` and `sideMessages.ts`, and `sideMessages/aiMessagesGate.ts`, `sideMessages/sideMessageModeGate.ts`, `openRouter/sideAgreementGate.ts`, `gameDb/sideAgreementOptionsConfig.ts`.

### Steps

1. Add the types:

```csharp
public enum AgreementKind { NonAggression, CeasefireInPlace, NoEntryZone, JointAction, InformationSharing }
public enum AgreementAllowance { Off, Exclusive, Limited, Unlimited }

public sealed record AgreementOptions(AgreementAllowance NonAggression, AgreementAllowance CeasefireInPlace, AgreementAllowance NoEntryZone, AgreementAllowance JointAction, AgreementAllowance InformationSharing)
{
    public static AgreementOptions Default { get; }   // every kind Limited
    public AgreementAllowance For(AgreementKind kind);
    public AgreementOptions With(AgreementKind kind, AgreementAllowance allowance);
}

public sealed record DiplomacySettings
{
    public static DiplomacySettings Default { get; }
    public bool AiMessages { get; init; } = true;
    public AgreementOptions Agreements { get; init; } = AgreementOptions.Default;
    public bool KnockedOutMayMessage { get; init; }        // fixed at the start
    public bool RevealDirectMessages { get; init; }        // fixed at the start
}
```

   `MatchSettings` gets `public DiplomacySettings Diplomacy { get; init; } = DiplomacySettings.Default;`. The settings are already part of every view, so every player sees all eight values.

2. Port the mode (`all`, `human_only`, `off`) and who may exchange messages. The reference knows one active human. Here a human is any human seat still in the match, and the mode is `human_only` when AI messages are off and at least one human plays.
3. Port which kinds are offered, which pact kinds are offered, and when agreements are in play, which is only while `AiMessages` is on.
4. Storage: `game_config` keys `ai_messages` (`1` or `0`), `side_agreement_options` (the reference's JSON) and two new ones, `knocked_out_messages` and `reveal_direct_messages` (`1` or `0`), in one new `IConfigGroup`, which you add to `ConfigGroups.All`. A missing `ai_messages` reads as on, and a missing or unreadable allowance as `unlimited`, as in the reference. Its tests settle the details. A missing new key reads as off. Today every hosted match uses the fixed `HostedMatch.Settings`, which keep the default here. Raise `MatchFileSettings.FormatVersion` from 3 to 4, and correct its comment, which says 3. This one raise covers every table and key that the later phases of this milestone add, so don't raise it again. The reader already refuses older files.
5. The reference has an environment flag that turns all talk off, and all four matches of `ai-rules` were exported with it. Add `public bool Messages { get; init; } = true;` to `ConsultSettings`. When it is false, the mode is `off`, agreements are not in play, and no text or section of this milestone appears, whatever the match options say. The runner never sets it. Its comment says that it exists for golden data and tests.
6. Replay every consultation of `ai-rules` with `Messages = false`, and leave the options of its states as they were exported (AI messages on, every kind `limited`). No prompt reads the flag yet, so this only prepares later phases.

### Tests

Port `aiMessagesSetting` (3 cases), `sideAgreementOptions` (6), `sideMessageMode` (3), `sideMessages` (4), `aiMessagesGate` (4), `sideMessageModeGate` (5), `sideAgreementGate` (6), `sideAgreementOptionsConfig` (3). Skip only the cases about an environment flag or a missing database.

New: the mode with two humans of whom one is knocked out, with only humans, and with only AIs. A file with each option at a value other than its default keeps it. A file of version 3 is refused.

### Docs

The sentence in `doc/architecture-v1.md` that names the format version, if there is one.

### Verify

```powershell
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Diplomacy|FullyQualifiedName~Storage|FullyQualifiedName~ConsultationReplayTests"
dotnet test AgentWars.Guardrails.Tests
```

---

## Phase 5: Messages, Drafts and Stances in the State

Reference: in `gameDb/` the files `sideMessageStore.ts`, `sideMessageDrafts.ts` and `sideMessageTables.ts`, and the limits in `src/shared/sideMessages.ts`.

### Steps

1. Add the types, and read the nullable fields in the reference:

```csharp
public enum Stance { Hostile, Wary, Neutral, Cordial, Friendly }

public sealed record SideMessage(int Id, SeatId From, SeatId? To, string Text, int TurnNumber, bool IsSeen);   // To null: Public
public sealed record MessageDraft(SeatId From, SeatId? To, string Text);
public sealed record SideStance(SeatId Seat, SeatId Toward, Stance Stance, string Reason, int TurnNumber)
{
    public int? Trust { get; init; }    // 0 to 4
    public int? Threat { get; init; }   // 0 to 4
}

public sealed record MatchDiplomacy
{
    public static MatchDiplomacy Empty { get; }
    public ImmutableArray<SideMessage> Messages { get; init; } = [];
    public ImmutableArray<MessageDraft> Drafts { get; init; } = [];
    public ImmutableArray<SideStance> Stances { get; init; } = [];
}
```

   `MatchState` gets `public MatchDiplomacy Diplomacy { get; init; } = MatchDiplomacy.Empty;`. The number of the next message is one more than the highest, so it isn't stored.

2. Put the changes in pure functions that take a `MatchDiplomacy` and return a new one (`MessageRules`, `StanceRules`): add a sent message, stage and cancel a draft, send the drafts of some seats, mark messages seen by number, mark all AI-to-AI messages seen, read the thread of two seats, count unread messages for a seat, and insert or replace a stance. `StanceRules` also returns whether the stance changed.
3. Tables `side_messages` and `side_stances`, with the reference's columns, checks and indexes. Until battles are ported, `scope` is always `strategic`, `battle_id` is empty and `beat_number` is 0. A Public message has the `to_seat_id` `public`. A draft is a row with the status `staged`, the current turn, and a number after the last message. The whole table is written again each time, so a draft's number means nothing, and `MessageDraft` has none. Rows keep the order of the arrays. Write one `IMatchTable` for each, and add them to `MatchTables.All`.
4. `SideMessageText.Clean` exists since propaganda was ported. Use it for messages (280 characters) and reasons (160). Don't write a second one.
5. Add `CommanderDiplomacy.For(state, seat)`: the messages that the seat sent or received, its own stances, and, from the next phase on, its own agreements and limit note. `CommanderView` holds the whole `MatchState`, so nothing else keeps a prompt from reading another seat's messages. Every builder in `Briefings`, `Prompts` and `Talk` reads messages, stances and agreements only through this type, never through `state.Diplomacy`.

### Tests

Port `sideMessageStore` (4). New: drafts for two recipients and Public live side by side, and each is replaced on its own. Sending one seat's drafts leaves the others. Public messages and drafts survive a round trip in the file. A thread of two seats never holds a Public message. `CommanderDiplomacy` holds nothing of other seats, nor a Public message.

### Verify

```powershell
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Diplomacy|FullyQualifiedName~Storage"
dotnet test AgentWars.Guardrails.Tests
```

---

## Phase 6: Agreements in the State

Reference: `src/shared/sideAgreements.ts`, in `gameDb/` the files `sideAgreementStore.ts`, `sideAgreementTable.ts` and `sideAgreementLimitNotes.ts`, and in `sideAgreements/` the files `sideAgreementLedger.ts` and `sideAgreementGameClose.ts`.

### Steps

1. Add `SideAgreement`, a record with six positional parameters (`Id`, `Seat`, `Counterpart`, `Kind`, `StartTurn`, `EndTurn`) and `init` properties for the other columns of the table: terms, zone, the side it is against, status, intent, reason, the turn of its last update, and the commander's decision with its reason and turn. Status, intent and decision are enums with their stored text in `StoredText`.
2. `MatchDiplomacy` gets `Agreements` and `LimitNotes`. A note has the seat, the turn, and the entries that were not recorded, as the reference stores them. `CommanderDiplomacy` gets the seat's own ones. The number of the next agreement is one more than the highest, as no row is ever deleted.
3. Port the pure rules: the standing of an agreement on a turn (an agreement stored as active can have expired or lapsed), whether two entries are the same, and what counts as open. Limits: terms 160 characters, a zone of at most 6 hexes, at most 10 turns, 5 open for each side, 15 decisions in a reply, and closed ones shown for 2 turns.
4. Port the ledger, which is what one seat sees of its own agreements.
5. Table `side_agreements` with the reference's columns and checks, and the `game_config` keys `side_agreement_limit_note_<seat>`.

### Tests

Port `sideAgreements` (5), `sideAgreementStore` (6), `sideAgreementLedger` (8), `sideAgreementLimitNotes` (3). New: an agreement of each kind, status, intent and decision through a round trip in the file.

### Verify

```powershell
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Diplomacy|FullyQualifiedName~Storage"
dotnet test AgentWars.Guardrails.Tests
```

---

## Phase 7: Limits, and Recording What a Reply Offers

Reference: `src/shared/sideAgreementCapRules.ts`, and in `sideAgreements/` the files `sideAgreementAvailability.ts`, `sideAgreementLimitRows.ts`, `sideAgreementTalkPersistence.ts` and `sideAgreementZoneCodes.ts`.

### Steps

1. Port the caps for `n` other sides still in the match:

| Allowance | Cap | With One Other Side |
|---|---|---|
| Off | 0 | 0 |
| Exclusive | 1 | 0 |
| Limited | n − 1 | 0 |
| Unlimited | n | 1 |

   A joint action needs a third side, so its cap is 0 with fewer than two others. Read the code for what counts against a cap.

2. Port the recording of one seat's entries. The order matters: changes to existing agreements first, then the choice among new ones by chance, then the new ones. A new entry equal to an open one counts as a change of it, an active agreement never goes back to proposed, and the game closes one that is replaced.
3. The entries come from a parsed reply. Define their type here (`OfferedAgreement`), from `openRouter/talk/sideAgreementReply.ts`. Phase 15 ports the parser.
4. The choice draws with `RandomPurpose.AgreementLimits` through `IRandomSources`, as `new RandomSequence(RandomPurpose.AgreementLimits, null)`, because that purpose has no seed. Open one stream for each seat's choice. Draw exactly when the reference draws, even when nothing has to be left out.
5. The function takes the state, the map's codes (`MapCodes`, for the codes of a zone), the seat, the entries, the limits and the random sources, and returns the new state with the entries that were not recorded. The limits are read once when a round is stored, not again after each seat.

### Tests

Port `sideAgreementCapRules` (14), `sideAgreementAvailability` (3), `sideAgreementLimitRows` (3), `sideAgreementTalkPersistence` (25), `sideAgreementZoneCodes` (4). New: the caps for 1 to 5 other sides and each allowance, and a random source that fails the test when something draws without need.

### Verify

```powershell
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Diplomacy"
dotnet test AgentWars.Guardrails.Tests
```

---

## Phase 8: Knockouts and Changed Options

Reference: `sideAgreements/sideAgreementLimitEnforcement.ts`, `gameActions/knockoutConsequences.ts`, and the message and agreement parts of `gameDb/matchOptionsWrite.ts`.

### Steps

1. Port the enforcement of the limits after something changed, with the causes `knockout` and `options_changed`. The third cause, an opened match, waits until matches can be loaded. Leave it out, and say so in the comment.
2. Extend the existing `KnockoutConsequences`, in the order of the reference: the knockout clears every commander's limit note with the seat's other private data, and the limits are enforced after it, once for each knockout, with the number of the turn that is ending. `TurnLifecycle.FinishTurn` marks every knocked-out seat before it applies the first knockout, as the reference does. Read what that closes, such as a joint action whose third side is out.
3. Leave the drafts to a side that is out alone here. The host deletes them (Phase 18).
4. Add `DiplomacyOptionChange.Apply(state, choice)` for the six options that can change. Turning AI messages on marks every unread AI-to-AI message as seen, changed allowances clear every limit note, and then the limits are enforced. Its input is `DiplomacyChoice(bool AiMessages, AgreementOptions Agreements)`, without the two options that are fixed at the start, so no caller can change those.

### Tests

Port `sideAgreementLimitEnforcement` (14), `knockoutConsequences` (4: compare with those already ported, and add what was left out) and the cases of `matchOptionsWrite` (17) about messages and agreements. Name the rest as skipped. New: two sides knocked out on one turn, and a choice that changes nothing.

### Verify

```powershell
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Diplomacy|FullyQualifiedName~Knockout|FullyQualifiedName~EndOfTurn"
dotnet test AgentWars.Guardrails.Tests
```

---

## Phase 9: Exported States With Messages and Agreements

Reference: `sideMessages/humanSideMessages.ts`.

### Steps

1. Extend the test support that turns exported tables into a `MatchState` (`AiStates`, `AiMemoryStates`), so that it reads the three new tables and the config keys. Share it between `ExportedAi` and `ExportedTalk`.
2. Extend `AiComparison`: compare messages in order with their sides, text, turn and seen mark, but not their numbers, and agreements with their numbers.
3. Port the refusals of a human's draft as one function in `Diplomacy`, with the exact texts "Only a player in the match can send messages.", "That side is no longer in the match." and "Type a message first.". Port the sending of drafts, which first deletes those to a side that is out. Phase 18 extends both for several humans.
4. Replay the 7 `options` steps with `DiplomacyOptionChange`, and the 15 `drafts` and 15 `send` steps with the draft rules.

### Tests

`Diplomacy/ExportedDiplomacyTests.cs`: every state of the four matches builds, survives the match file and equals itself. The 7, 15 and 15 steps end in the exported tables, with the counts and refusals in **Facts Checked While Planning**. Port `humanSideMessages` (5).

### Verify

```powershell
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Diplomacy|FullyQualifiedName~Exported"
dotnet test AgentWars.Guardrails.Tests
```

**Handover:** messages, stances and agreements are stored, limited and closed as in the reference. Nothing creates one in a hosted match.

---

# Part 3: Pacts

## Phase 10: Campaigns, Operations and Postures Spare Partners

Reference: `openRouter/campaignPactPartners.ts`, and every caller of it.

### Steps

1. Give `PartnersOf` in `AgentWars.Core/Campaigns/CampaignPactPartners.cs` its rule: the active sides with which the seat itself recorded a non-aggression or ceasefire agreement whose standing is active on this turn, only while agreements are in play. An agreement that only the other side recorded doesn't count. Read the agreements only through `CommanderDiplomacy`.
2. Read every caller, and compare it with the reference's. The last milestone could not test them, so expect mistakes. Look at choosing and dropping campaign targets, a target that the commander set and that a partner holds, operation choices and launches, postures, automatic attacks, and the briefing sections that name a pact.
3. Replay the 36 `turn` steps of `talk-rules` whole, with the exported orders and draws, the way the turns of `ai-rules` are replayed. Use the state after the `send` step.
4. Settle **To Settle in G3.6** of the development plan. Build the recorded states of `fog-on` with the recorded agreements of Phase 2 and the default options, and read the campaign plan: on turns 9 and 11 `opponent3` should have none, so no campaign section, and on turn 8 one seat's section should name a pact.
5. Then compare the briefings themselves, with a throwaway program in `$SCRATCH` on the copies of the recordings: the sections on the campaign, its orders and the options of every seat on turns 8, 9 and 11. Commit neither the program nor any text. Report only section names, turns and counts. If one doesn't match, find out why before you go on.

### Tests

Port `campaignPactPartners` (4), and the cases with a pact in `campaignObjectiveResolution`, `campaignRules`, `campaignSeaRules`, `campaignTargetOverride`, `campaignTargetSelection`, `briefingSectionsCampaign`, `briefingSectionsOperations`, `cityHexStandingsPrompts` and `postureFit` (in `openRouter/`), and in `operations/campaignLiftLaunch`, `operations/operationRules` and `operations/operationTurnFlow`. Find them with `git -C ../agent-wars-public grep -n -i "pact\|agreement" v3.10.3 -- <file>.test.ts`, and report the count for each file.

New: `Diplomacy/ExportedTalkTurnTests.cs` for the 36 turns, and `Campaigns/RecordedPactTests.cs` for step 4, as far as the committed extracts hold what the plan needs. If they don't, say so in the report and rely on step 5.

### Docs

In `doc/devleopment-plan-godot-v2.md`, replace **To Settle in G3.6** with what the comparison found. In `doc/hybrid-ai.md`, remove "Pact rules do nothing yet".

### Verify

```powershell
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Campaign|FullyQualifiedName~Operation|FullyQualifiedName~Posture|FullyQualifiedName~Diplomacy"
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~ConsultationReplayTests"
dotnet test AgentWars.Guardrails.Tests
```

**Handover:** 36 exported turns with messages and agreements match, and the open question about the recorded briefings is settled.

---

# Part 4: Prompts and Talk

The sections of an orders prompt go beside the existing ones in `AgentWars.Core/Briefings` and `AgentWars.Core/Prompts`. The talk step gets its own folder, `AgentWars.Core/Talk`, with tests in `AgentWars.Core.Tests/Talk`.

## Phase 11: The Rules Text and the Answer Format

Reference: in `openRouter/promptSpec/` the files `diplomacyRuleText.ts`, `sideMessageRuleText.ts`, `holdAutomaticFireAgainstRuleText.ts`, `coachingTextStrategic.ts`, `campaignRuleText.ts`, `operationRuleText.ts`, `envelopeContract.ts` and `envelopeJsonSchema.ts`, and `openRouter/promptContracts.ts`, `openRouter/consultPromptParts.ts`.

### Steps

1. Port the rule texts of messages and agreements. Copy the constants with a script. Leave out the battle truce, last-beat and battle talk texts.
2. Add one record, `DiplomacyGates`, that holds what the texts depend on: the mode, whether agreements are in play, the offered kinds, the offered pact kinds, whether promises to hold fire are allowed, and the partners of a side that may write only to some. Build it in one function from the state, the seat and `ConsultSettings.Messages`. Every text of this milestone takes it, so no two texts can disagree.
3. `SystemPrompt`, `StrategicCoachingText`, `CampaignRuleText`, `OperationRuleText`, `HoldAutomaticFireAgainstRuleText`, `EnvelopeContract` and `AnswerSchema` (`AgentWars.Core/Prompts`) have the wording of a match without messages. Give them the reference's variants, with `agreementDecisions` after `posture`.
4. With AI messages off and exactly one human still in the match to write to, the texts name that side, as in the reference. With several, the reference has no wording. Use these forms, where each side is written as the reference writes the one, in seat order. The first is a list with commas. The last joins its final two sides with "and", such as "A (h1), B (h2) and C (h3)":
   - "Send one short message to each of these sides: A (h1), B (h2). In this match, those are the only sides you can exchange messages with." and the rest of the sentence as in the reference.
   - "The Messages section of the situation shows the recent messages between you and the sides you can exchange messages with."
   - "These are the most recent messages between you and A (h1) and B (h2), the only sides you exchange messages with in this match." and the rest as in the reference.
5. Keep the files under 600 lines. `AnswerSchema.cs` and `StrategicCoachingText.cs` are over 330 already, so put new texts in files of their own (`DiplomacyRuleText`, `SideMessageRuleText`).

### Tests

Port `diplomacyRuleText` (15 cases, without those about battles), `sideMessageRuleText` (5), and the message and agreement cases of `campaignRuleText`, `coachingText`, `consultationContract`, `envelopeContract`, `envelopeJsonSchema`, `holdAutomaticFireAgainstRuleText`, `operationRuleText`, `propagandaRuleText` (in `promptSpec/`), `promptContracts` and `consultPromptParts`.

`Prompts/ExportedTalkSystemPromptTests.cs`: all 106 system prompts and response formats of the `consult` steps, character by character. All 140 of `ai-rules` still match. `ConsultPromptTests`, `SystemPromptTests` and the `ManySidesTests` of `Consultations` build their own states, which now have messages and agreements on. Where such a test is about something else, give it `Messages = false`. Don't loosen what it checks. New: the three wordings for several humans, and that no text holds the word "Public" as a channel.

### Verify

```powershell
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Prompts|FullyQualifiedName~Consultations|FullyQualifiedName~Commanders"
dotnet test AgentWars.Guardrails.Tests
```

---

## Phase 12: Messages, Stances and Agreements in the Situation

Reference: in `openRouter/talk/` the files `ordersMessagesBlock.ts`, `ordersSideSections.ts`, `sideAgreementPromptLines.ts`, `sideAgreementLimitText.ts`, `holdAutomaticFireAgainstText.ts` and `talkSideCodes.ts`, and in `sideAgreements/` the files `pactContactLines.ts` and `sideAgreementEvidence.ts`.

### Steps

1. Port the `# Messages` section: threads of the last 8 lines with their unread marks, stances, side records and the seat's agreements. It returns its text and the numbers of the messages it shows, because a consultation marks exactly those as seen. With the mode off, the prompt has `# Side Records` instead, as the port writes it now.
2. Port the lines about agreements: their standing, the evidence against a partner, the contact lines for pacts, and the limits with the note of what was not recorded.
3. Read other sides only through `CommanderView`, and everything of `Diplomacy` only through `CommanderDiplomacy`. `SideRecordsSection.Build(view, [])` takes an empty list today. Read what it is for, and pass what the reference passes.
4. `ConsultPrompt` puts the section where the reference puts it, and its result carries the shown message numbers.
5. A state with the default options now has messages on, so existing tests that compare an orders prompt or a briefing with a golden text and build their state by default need `Messages = false`, as in Phase 11. Don't loosen what they check.

### Tests

Port `ordersMessagesBlock` (19), `ordersSideSections` (3), `sideAgreementPromptLines` (6), `sideAgreementLimitText` (8), `holdAutomaticFireAgainstText` (5), `pactContactLines` (6), `sideAgreementEvidence` (2). Compare `propagandaSection` (8) with what the port already has, and add only what was left out.

`Consultations/ExportedTalkSituationTests.cs`: all 106 situation texts, character by character. All 140 of `ai-rules` still match. New: a human's Public message and a message between two humans appear in no prompt.

### Verify

```powershell
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Briefings|FullyQualifiedName~Situation|FullyQualifiedName~Prompts|FullyQualifiedName~Consultations|FullyQualifiedName~Commanders"
dotnet test AgentWars.Guardrails.Tests
```

---

## Phase 13: What an Orders Reply Decides

Reference: `openRouter/sideAgreementDecisionParsing.ts`, `sideAgreements/sideAgreementDecisionApply.ts`, `openRouter/requestOrdersConsultationMarks.ts`, and the calls in `openRouter/orderResponseParsing.ts` and `openRouter/requestOrdersApplyParsed.ts`.

### Steps

1. Read `agreementDecisions` from a reply and apply it at the reference's place in the order of changes, with its drop reasons in the same order as the others. Put this in new types. `ReplyOrders.cs` gets only the one call.
2. Mark the shown messages as seen when the consultation succeeds, or ends because its budget ran out, as the reference does. After a failure they stay unread.
3. A consultation works on its own copy of the state, while others change the live one. `SeatPlanning` must therefore carry only what this seat did: the numbers of the messages it has seen, and its decisions by agreement number. `Of(start, current, seat)` finds both by comparing the two states, so its callers stay the same. `PutInto` applies them to the live state, and drops a decision on an agreement that is no longer active there, or when agreements are no longer in play. It never puts the copied messages, stances or agreements back.
4. When applying a reply fails, the port takes the whole reply back. Check that this includes the decisions.

### Tests

Port `sideAgreementDecisionParsing` (4), `sideAgreementDecisionApply` (3), and the message and agreement cases of `orderResponseParsing`, `requestOrdersConsultationMarks`, `briefingSectionsCampaign` and `commanderPoolConsultContracts`.

Extend `ConsultationReplayTests` (or add a sibling that shares its code) to the 106 consultations: requests, tool answers, replies, the stored state after each, and the 7 failures. Expect 18 keeps, 12 breaks, 48 and 9 dropped entries. Find out whether the known difference of `islands` has a counterpart here before you name a new exception.

`SeatPlanningTests`: a message stored, an agreement closed and an option changed while a consultation runs all survive `PutInto`, and two seats' results in either order give the same state.

### Verify

```powershell
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Consultations|FullyQualifiedName~Replies|FullyQualifiedName~Diplomacy"
dotnet test AgentWars.Guardrails.Tests
```

---

## Phase 14: The Talk Prompt

Reference: in `openRouter/talk/` the files `talkPromptInput.ts`, `talkPrompt.ts` and `talkSystemText.ts`.

### Steps

1. Port the input as a record that one function fills from the `CommanderView`, the seat's memory and `DiplomacyGates`, then the two texts from that record alone. Leave the battle fields out.
2. The function also returns the sides that the seat may write to, with their codes. These are the active seats the mode allows, humans and AIs. It never offers Public.
3. With several humans and AI messages off, use the wording for several partners of Phase 11.
4. The exported `talk` steps hold the changes of the whole step, which mix the evaluation of events that comes before the prompts with the results that the talks store afterwards. The state that a prompt was written from is therefore the state before the step with `ConsultEvents.Evaluate` applied to each AI seat in seat order, as the exporter's order does. Build it that way in the tests of this phase and of Phase 16, and check against the `evaluations` of the step. Only if no talk prompt reads anything that evaluation changes may a test skip it. Say so in the report.

### Tests

Port `talkPrompt` (27), `talkPromptInput` (5), `talkPromptStandings` (3), `talkSystemText` (2). Skip the battle cases, and name them.

`Talk/ExportedTalkPromptTests.cs`: the system and situation texts of all 98 talks, and their `addressable` sides.

### Verify

```powershell
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Talk"
dotnet test AgentWars.Guardrails.Tests
```

---

## Phase 15: The Talk Request and Its Reply

Reference: in `openRouter/talk/` the files `requestTalk.ts`, `talkReply.ts`, `talkReplySchema.ts` and `sideAgreementReply.ts`, and `openRouter/commanderPoolTalk.ts`.

### Steps

1. Port the reply parser and the JSON schema. A bad entry drops only itself and is counted. A reply with no readable object counts as unread.
2. `TalkRequest.RunAsync(prompt, model, calls, time, cancellation)` sends one call through `IModelCalls`: no tools, the schema only for a model that supports it, and no second try for an unreadable reply. `IModelCalls` already handles a transport retry and a model that refuses the schema. It returns a `TalkResult`: spoken with the parsed reply, or silent with a reason (`abstained`, `failed`, `timed_out`, `unparsed`, `cancelled`, `no_recipients`), and the cost.
3. One call has 60 seconds (`new CancellationTokenSource(limit, time)`, linked with the caller's token). Reaching it is `timed_out`, and the caller's token is `cancelled`.
   `SettableTimeProvider` and `StepClock` only answer what time it is, and their timers run on the real clock. Add one `TimeProvider` with timers that the test moves by hand (`ManualTimeProvider` in `AgentWars.Core.Tests/Support`), and link the file into `AgentWars.Host.Tests`, as its project file links `ScriptedModelServer.cs`.
4. Every exception becomes a silent result with the reason `failed`, after it is logged. Log one information line for each talk, with the seat, turn, result, counts, cost and duration. An exception of the transport can hold a piece of the reply, so check that its text can't reach the log.
5. `ModelCommander` keeps its calls, model and clock private, so give it the method that the host calls. It builds the prompt itself, so a fault there costs only this seat its talk:

```csharp
public Task<TalkResult> TalkAsync(GameMap map, MatchState state, SeatId seat, CancellationToken cancellationToken);
```

   With `ConsultSettings.Messages` off, it returns `abstained` and sends nothing.

### Tests

Port `talkReply` (8), `sideAgreementReply` (6), `requestTalk` (14), `commanderPoolTalk` (3).

`Talk/ExportedTalkReplyTests.cs`: the requests of all 98 talks, and their results from the exported replies: 85 spoken, 7 unread and 6 failed. New: the reply `5.0` for a whole number, a reply with JavaScript's white space around it, a call that ends at its time limit under a fake clock, and that no log line holds a message or a key.

### Verify

```powershell
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Talk"
dotnet test AgentWars.Guardrails.Tests
```

---

## Phase 16: One Round of Talks

Reference: `openRouter/talk/talkRound.ts`, `openRouter/talk/talkRoundPersistence.ts`, and the parts about talk in `openRouter/afterResolution.ts` and `openRouter/commanderPoolRounds.ts`.

### Steps

1. Add the round:

```csharp
public sealed record TalkJob(SeatId Seat, Func<CancellationToken, Task<TalkResult>> Run);

public static class TalkRound
{
    public static readonly TimeSpan Limit = TimeSpan.FromSeconds(75);
    public static Task<ImmutableSortedDictionary<int, TalkResult>> RunAsync(ImmutableArray<TalkJob> talks, TimeSpan limit, TimeProvider time, CancellationToken stop);   // by seat number
}
```

   It runs the jobs at the same time, each started with `Task.Run`, off the host's loop and on one immutable state, and returns a result for each seat. It ends when every talk has, or when the limit is reached. A seat that isn't done then counts as `timed_out`, its call is cancelled, and a late answer is ignored, also when the call doesn't react to the cancellation. A job that throws counts as `failed`. The method never throws, except when `stop` is cancelled.
2. `TalkResults.Store(map, state, turn, results, random)` puts a round into a state: for each seat that spoke, in seat order, its messages, then its stances, then its agreements and its limit note. It skips a recipient that is out or that the mode no longer allows, and the agreements when AI messages are off. It reads the mode and limits from the state it is given, so an option that changed during the round counts. A seat that spoke and offered no agreement still gets its old limit note removed.
3. **A difference from the reference:** there, one failed write drops the whole round. Here, each seat's results are applied to the state in a `try` of their own, so a fault drops only that seat's, and the next seat starts from the state before it. Describe it in `doc/hybrid-ai.md`, **Differences From the Reference**.
4. A round of no seats, and a state with the mode off, changes nothing.

### Tests

Port `talkRound` (5), `talkRoundPersistence` (8), `afterResolutionTalk` (3), and the talk cases of `afterResolutionConsultationGates`. Use a fake clock for the time limit.

`Talk/ExportedTalkRoundTests.cs`: all 36 talk steps from state to state, with the exported draws. A draw that is left over or missing fails the test. Expect 119 messages, 132 stances and 134 agreement entries. New: a reply whose storing throws for one seat leaves the other seats' results, and a seat that was knocked out since.

### Docs

`doc/hybrid-ai.md`.

### Verify

```powershell
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Talk|FullyQualifiedName~Diplomacy"
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~ConsultationReplayTests"
dotnet test AgentWars.Guardrails.Tests
```

**Handover:** the core does everything the reference does between battles, proven by 98 talks, 106 consultations and 36 turns. `TalkRound` and `TalkResults` have no caller in the host yet.

---

# Part 5: Host and Protocol

Read `AgentWars.Host/Sessions/HostSession.cs` and `AiConsultations.cs` whole before you start. Everything that changes the state runs on the session's one loop. Model calls run off it, and report back with a `SessionEvent`.

## Phase 17: Talk Rounds in the Host

Reference: `openRouter/commanderPool.ts`, `commanderPoolConsult.ts`, `commanderPoolRounds.ts`, `commanderPoolSettle.ts` (in `openRouter/`).

### Steps

1. Split `ConsultOpening.Open` in two: `Evaluate`, which decides whether the seat is consulted and returns the state to store, and `Begin`, which prepares the workspace from the live state. `Begin` must come after the talks, because preparing it updates the seat's campaign, which spares pact partners. `Open` stays and calls both, for existing callers. `HostedMatch` is the only class that changes the state, so it gets the two methods, and one that stores a round.
2. At the start of a turn, on the loop, for the AI seats led by a model:
   1. Evaluate every seat and store its state. A fault in one costs only that seat its consultation, as `AiConsultations` does now.
   2. If the mode is off, or no seat speaks, go on with the fourth item of this list at once. The seats whose policy asked for a consultation speak. The others abstain, and so does one whose `ConsultSettings.Messages` is off. In every-turn mode, all speak.
   3. Run `TalkRound` off the loop. When it ends, for whatever reason, post exactly one `TalkRoundSettled` event with the turn and the results. If the round itself fails, the event holds no results. The loop stores them with `TalkResults`, and then sends every client a new view, because an agreement with a human can be new. An event for an earlier turn is ignored.
   4. Open the orders consultation of each seat that its policy chose or that has unread messages now. The rest settle without one, as today. A fault in storing or in opening one seat settles that seat with no orders, so the turn can always end.
3. The deadline of an orders consultation is `CommanderPool.ModelDeadline` minus the time since the round opened, or all of it when there was no round. `SessionOptions` gets `public TimeProvider Time { get; init; } = TimeProvider.System;`, and the round, its limit and this time all use it.
4. Scripted AI seats start at once, as today, and never talk.
5. A seat counts as busy from the start of the turn until its consultation settles, so a turn can't resolve during a talk round. Check that `TurnCommitments` and `CanResolve` already give that.
6. Put this in a new type, `TalkRounds`, beside `AiConsultations`. `HostSession` gets the event in its switch, and no more:

```csharp
internal sealed record TalkRoundSettled(int TurnNumber, ImmutableSortedDictionary<int, TalkResult> Results) : SessionEvent;
```

7. When the host stops, the round is cancelled and awaited with the consultations.
8. A led seat now makes a talk call before its orders call, also in a match with a human and AI messages off. Existing tests count calls or answer them by position. `ModelSessionHarness` therefore gets a parameter for `ConsultSettings.Messages`, off by default, which the tests of talk turn on. `ModelMatchTests` uses the real runner, so give its server enough replies, and check what it answers when its list is empty. A fake that must tell the two calls apart looks for `# Diplomacy: turn` in the last message of the request.

### Tests

Port the talk cases of `commanderPool`, `commanderPoolConsultContracts` and `commanderPoolSupport`.

`Sessions/HostSessionTalkTests.cs`, with `FakeModelCalls` and `ModelSessionHarness`:

- Two model-led seats talk before either is asked for orders, and the second request of each holds the other's message.
- One seat's talk throws, fails, can't be read, or never ends (with a fake clock): the others' messages arrive, all seats still get orders, and the match goes on.
- A seat whose policy says no is consulted when a message reached it, and only then.
- A human is Ready before the talks end: the turn resolves only after the consultations.
- A human edits, drops and returns during a talk round: their edit and the talk's results are both in the state.
- One seat's storing or opening throws: that seat plays its standing orders, and the turn resolves.
- A scripted seat and a human-only match call no model.
- Stopping the host during a talk round ends without an error.

### Docs

`doc/architecture-v1.md` on the commander pool.

### Verify

```powershell
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Consultations|FullyQualifiedName~Talk"
dotnet test AgentWars.Host.Tests --filter "(FullyQualifiedName~Sessions|FullyQualifiedName~Runner)&Category!=TwoProcess"
dotnet test AgentWars.Guardrails.Tests
```

---

## Phase 18: Messages That Humans Write

Reference: `sideMessages/humanSideMessages.ts`, `ipc/sideMessageIpcHandler.ts`, and `doc/multiplayer-v1.md`, **Messages**.

### Steps

1. Add two requests, with their kinds in `ClientMessage` and the codec:

```csharp
public sealed record StageMessageRequest(int TurnNumber, SeatId? To, string Text) : ClientMessage;   // "stageMessage", To null: Public
public sealed record CancelMessageRequest(int TurnNumber, SeatId? To) : ClientMessage;               // "cancelMessage"
```

   The sender is always the seat that the client holds. Never read a seat from the message.

2. Extend the draft rules of Phase 9 to several humans, in the core:

| Case | Result |
|---|---|
| The seat isn't an active human's. Phase 20 later lets some knocked-out humans write | "Only a player in the match can send messages." |
| The recipient is the sender, unknown, or out | "That side is no longer in the match." |
| Public, with no other human seat in the match | The same text |
| Nothing left after cleaning | "Type a message first." |
| More than 280 characters | Cut, as the reference does |
| Text is null, which only an in-process client can send | "Type a message first." |
| Cancelling a draft that isn't there | Nothing happens |

   Human messages don't depend on the option for AI messages.

   Put who may write to whom in one core function, `MessageAudience`, in `Diplomacy`, which the request here and `SeatDiplomacy` in Phase 19 both use. For now it knows only active humans: each may write to every other active side, and to Public when another human is in the match. Phase 20 adds the knocked-out rows to it.

3. The host refuses both requests while an active seat is Ready (`SeatReady`), for an old turn (`StaleTurn`) and from a client without a seat (`NoSeat`). A seat that is out can commit empty orders, so its Ready doesn't count here. Add one `RejectionReason`, `MessageRefused`, for the table above, with the text as its detail. After the end of a match no request is read, so it needs no case.
4. An accepted request is answered with a new view to the sender's own client only, as an edit is. `HandleRequest` sends every client a view after any request it doesn't name, which would tell the others that this player is writing.
5. Deliver at the very start of `HostedMatch.Resolve`, before anything else reads the state: the drafts, in seat order and then in the order of writing, become messages of that turn. First delete drafts to a side that is out. AI commanders read them in the next turn's talk.

   The reference sends them right after the resolution, so there a message to a side that falls in the same turn is dropped, and here it is delivered. Nothing in the resolution reads messages, so nothing else differs. Name it in `doc/hybrid-ai.md`, **Differences From the Reference**.
6. Deliver only the drafts of seats that are Ready, which are the keys of the orders that `Resolve` is given, and, once Phase 20 lets some knocked-out seats write, theirs. Until then no knocked-out seat has a draft. A player who was Ready and then dropped stays Ready, so their drafts go out with their orders. When a turn resolves without a dropped player who wasn't Ready, their drafts stay until they come back and are Ready, because they never confirmed them.
7. At the end of `Resolve`, delete each draft that its sender may no longer send, such as one to a side that just fell. A view then never shows a draft that can't go out.
8. Put the host side in a new type, `MessageRequests`, which calls `HostedMatch`, the only class that changes the state. The match file is written when a turn has resolved, so it holds a draft only when that turn didn't deliver it. That is how edits work today, so don't add a write.
9. `SeatClient` gets `StageMessageAsync` and `CancelMessageAsync`.

### Tests

Port `sideMessageIpcHandler` (4). New, core: the table above with three humans and two AIs. `Sessions/HostSessionMessageTests.cs`: a draft isn't delivered before the turn resolves, can be replaced and cancelled after taking Ready back, and is refused while Ready. A client can't write for another seat. Another player's client gets no update when a draft is written or cancelled. A player who drops while Ready has their drafts delivered, and one who drops while planning has them kept, also in the match file, and delivered after they return and are Ready. `MessageCodecTests` for both requests, and one with text of 280 characters that JSON must escape. A request over the socket without the field `to` is refused as unreadable, so that a forgotten recipient never becomes Public.

### Docs

In `doc/architecture-v1.md`, the table of messages and **Views**, which names the edit as the only request that is answered to its own seat.

### Verify

```powershell
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Diplomacy"
dotnet test AgentWars.Host.Tests --filter "FullyQualifiedName~Message"
dotnet test AgentWars.Guardrails.Tests
```

---

## Phase 19: What Each Player Receives

### Steps

1. `AgentWars.Core/Views/MessageVisibility.cs` decides who may read a message. It is the only place that does:

| Reader | Public | To or From the Reader | Any Message of an AI | Between Two Other Humans |
|---|---|---|---|---|
| A human seat during the match, in or out of it, fog on or off | Yes | Yes | No | No |
| A watcher: a client that observes, which the host allows only when no human plays | Yes | Own seat's, if it has one | Yes | No |
| Everyone after the match | Yes | Yes | Yes | Only if `RevealDirectMessages` is on |

   A knocked-out player who hasn't asked to observe keeps the first row, like the rest of their view, even when no human plays any more. A client with no seat that doesn't observe gets nothing, as with views.

2. Messages don't go in the view, which is sent again after every edit and must stay under 1 MiB. Add a host message:

```csharp
public sealed record MessagesUpdate(bool IsRestart, ImmutableArray<MessageLine> Messages) : HostMessage;   // "messages"
public sealed record MessageLine(SeatId From, SeatId? To, string Text, int TurnNumber);
```

   It has no message number and no seen mark, because both would tell a player something hidden.

3. `AgentWars.Host/Sessions/MessageFeed.cs` remembers for each client the row of the table it reads by and the last message it has had. `HostSession` calls it after every `SendViews`, and it sends only what is new:
   - A client that has just claimed a seat or started to observe, or whose row changed, gets the whole visible history in parts of at most 200 lines, with `IsRestart` on the first part only. An empty history is sent too, as one empty part, so the client knows that it has everything. Changing the side an observer watches as changes nothing here.
   - Any other client gets the lines since its last one, or no message when there are none. New lines appear when a talk round is stored, in the middle of a turn's planning, and when a turn resolves.
   - Forget a client when it drops. Who holds a seat comes from `SeatClaims`, and who observes from `Observers`.
4. `MatchView` gets one `init` property, with a default so that code building a view directly still compiles:

```csharp
public SeatDiplomacy Diplomacy { get; init; } = SeatDiplomacy.None;

public sealed record SeatDiplomacy(bool CanWritePublic, ImmutableArray<SeatId> Recipients, ImmutableArray<MessageDraft> Drafts, ImmutableArray<AgreementWithYou> Agreements);
public sealed record AgreementWithYou(SeatId Commander, AgreementKind Kind, int StartTurn, int EndTurn, AgreementState State);
public enum AgreementState { Proposed, Active, Ended, Broken, Expired, Lapsed }
```

   `Drafts` are only the seat's own. `Recipients` are the seats it may write to now, in seat order. Once the match has ended, nobody may write, so `CanWritePublic` is false and `Recipients` and `Drafts` are empty.

   Only the view of a human seat fills this in. `MatchViewProjection.For` also makes the view of an AI seat, for a scripted commander and for an observer who watches as that seat, and there it stays `SeatDiplomacy.None`. Otherwise an observer would read the agreements between two AIs.

5. `Agreements` holds only those that an AI recorded with this seat as the partner, in the order of their recording, while AI messages are on and the seat is in the match. Closed ones stay for two turns, by the rule of the ledger. An agreement whose commander is out is `Lapsed`: the standing rule looks only at the partner, so check the commander here. The player sees the commander, kind, turns and state, and nothing else. Hidden are the terms, zone, third side, reason, intent, the commander's decision to keep or break it, the limit notes, stances, trust and threat, and who broke it. An agreement between two AIs is never shown.
6. `AllSidesView` leaves `Diplomacy` at its default. A watcher gets messages, and neither drafts nor agreements.
7. `SeatClient`, `UpdatePairing` and `ClientUpdate` get a `MessagesArrived` update. `AgentWars.Godot/Play/GameClient.cs` ignores updates it doesn't know, so don't change the Godot project. Check that it still builds.

### Tests

`Views/MessageVisibilityTests.cs`: every cell of the table, for matches with one to three humans. `Views/SeatDiplomacyTests.cs`: each state, each hidden fact, the two turns, a commander that is out, and that the view of an AI seat has none.

`Sessions/MessageFeedTests.cs` and `HostSessionMessageTests.cs`: a player who claims a seat late gets the history once, new lines arrive once, 500 messages arrive in order in parts, and a reclaimed seat starts again. A line that an AI wrote to a player arrives before the turn resolves. `MessageSizeTests`: a part of 200 lines, each of 280 characters outside the basic plane (an emoji is one character to the limit and 12 bytes in JSON), stays under the limit, and so does the largest view with five agreements of each other side.

`HostSessionHiddenStateTests`: write each message, term and reason as a unique word. Then search everything each client was sent, as JSON, and find only the words it may read.

### Docs

The messages paragraph of `doc/multiplayer-v1.md`, and the table of messages in `doc/architecture-v1.md`.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Views"
dotnet test AgentWars.Host.Tests --filter "(FullyQualifiedName~Message|FullyQualifiedName~HiddenState|FullyQualifiedName~Clients)&Category!=TwoProcess"
dotnet test AgentWars.Presentation.Tests
dotnet test AgentWars.Guardrails.Tests
```

---

## Phase 20: Knocked-Out Players, Watchers and the End of the Match

### Steps

1. Extend `MessageAudience` of Phase 18, which both the request and `SeatDiplomacy` use, to these rows:

| Sender | Option `KnockedOutMayMessage` | Another Human Still Plays | May Write To |
|---|---|---|---|
| An active human | Any | Any | Public when there is another human reader, every active side, and knocked-out humans only when the option is on |
| A knocked-out human | On | Yes | Public and other humans, not AI commanders |
| A knocked-out human | Off | Any | Nobody |
| A knocked-out human | On | No | Nobody |

   A human reader of Public is an active one, or a knocked-out one while the option is on. An AI commander is never offered a side that is out, in either direction, as in the reference.

   "Another human still plays" means that a human seat is still in the match, even a vacant one, as the observe rule counts it.

2. The drafts of a knocked-out human can change until the turn resolves, whether or not their client sent `ready`, and are delivered then, even when they have dropped, because such a seat has nothing to confirm.
3. When the last human is knocked out, nobody can write, so the deletion at the end of `Resolve` removes every draft that is left. A client gets the watcher's history when it starts to observe.
4. When the match ends, every seated or observing client gets a restarted history by the last row of the table of Phase 19. Send it before `MatchEnded`, which stays the last message: a client may close the connection as soon as it has that one.

### Tests

Core: every row, with two and three humans. `HostSessionKnockoutTests` and `HostSessionObserverTests`: the option off and on, the last human knocked out with and without a request to observe, a watcher of an all-AI match, and the end of the match with the reveal option off and on, where off leaves direct messages between humans out of every client's data but their own.

### Docs

In `doc/multiplayer-v1.md`, the paragraphs on knocked-out players and on the end of the match (line 310 still says "Direct messages between humans stay private forever") and the two rows of its table of decisions. The same sentences in `doc/ux-specification.md`, **Match Over** and **Decisions**.

### Verify

```powershell
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Diplomacy|FullyQualifiedName~Views"
dotnet test AgentWars.Host.Tests --filter "(FullyQualifiedName~Message|FullyQualifiedName~Knockout|FullyQualifiedName~Observer|FullyQualifiedName~HiddenState)&Category!=TwoProcess"
dotnet test AgentWars.Guardrails.Tests
```

---

## Phase 21: Changing the Options During a Match

Reference: `ipc/matchOptionsIpcHandler.ts`.

### Steps

1. `SessionOptions` gets `public SeatId? HostSeat { get; init; }`. `MatchRunner.CreateSession` and `LocalMatch.StartAsync`, which the Godot client uses, set it to the first human seat, as `doc/multiplayer-v1.md` says for a dedicated host. A match without a human has none.
2. Add the request, with AI messages and all five allowances in one:

```csharp
public sealed record ChangeOptionsRequest(bool AiMessages, AgreementOptions Agreements) : ClientMessage;   // "changeOptions"
```

3. The host accepts it from the client that holds the host seat, whether the seat is Ready or knocked out, and also while that client observes. While the host seat is vacant, nobody can change them. It applies `DiplomacyOptionChange`. Add two values to `RejectionReason`: `NotHostSeat`, and `InvalidOptions` for a missing or undefined value. Only an in-process client can send one, because over a socket the codec refuses it and drops the client, as with any unreadable message.
4. Every client then gets a new view, because the settings, recipients and agreements can change.
5. `SeatViewUpdate` and `ObserverViewUpdate` get `public bool CanChangeOptions { get; init; }`, and `ViewArrived` the same. `HostSession` makes a `SeatViewUpdate` in two places and `SessionBroadcast` in a third, so build it in one method of `SessionBroadcast`, so that a client knows whether to offer the controls. `SeatClient` gets `ChangeOptionsAsync`.
6. A change during a talk round or a consultation needs no special care: results are stored by the options in force then (Phases 13 and 16). Test it.

### Tests

Put them in `Sessions/HostSessionOptionsTests.cs`, so that the filter below finds them, and the codec cases in `MessageCodecTests`. Port `matchOptionsIpcHandler` (5), as far as they concern these six options. New: another seat and a watcher without the host seat are refused, the holder of the host seat can change them while observing, the request can't carry the two options that are fixed at the start, every client sees the new settings, agreements over a lowered allowance close, AI messages turned off during a talk round store nothing between AIs, and the file holds the new values after the next turn. A decision on an agreement is dropped when the option went off during the consultation.

### Verify

```powershell
dotnet test AgentWars.Host.Tests --filter "(FullyQualifiedName~Option|FullyQualifiedName~Codec|FullyQualifiedName~Talk)&Category!=TwoProcess"
dotnet test AgentWars.Guardrails.Tests
```

---

## Phase 22: Options on the Console

### Steps

1. Add the options for `local` and `host`, in a new file beside `RunnerOptions.cs` (395 lines), the way `ModelOptions.cs` is:

| Option | Values | Default |
|---|---|---|
| `--ai-messages` | `on`, `off` | `on` |
| `--agreements` | One allowance for all kinds (`off`, `exclusive`, `limited`, `unlimited`), or a list such as `non_aggression=exclusive,joint_action=off`, where kinds that aren't named keep the default | `limited` |
| `--knocked-out-messages` | `on`, `off` | `off` |
| `--reveal-direct` | `on`, `off` | `off` |

   An unknown value, an unknown kind, a kind named twice, or one of these options with `join` is a bad option: exit code 2 and the usage line.

2. `HostedMatch` has fixed settings. Pass the `DiplomacySettings` in through the runner, as one more parameter of the public constructor (which then has six, the most that rule 10 allows), and keep the defaults for callers that give none.
3. The scripted players of human seats write fixed lines, so that the path runs in every match: on every third turn a Public line and a direct message to the next active side, staged before they are Ready. `ScriptedPlayer` throws on a rejection it doesn't know, so let it log `MessageRefused` and go on.
4. The host logs the eight options once at the start, and after each turn the number of messages, stances and agreements. The scripted players log how many lines from other sides they received, before they return. Never log a text.

### Tests

`Runner/RunnerOptionsTests.cs` and a new file for these options: every value, the list, and every bad form. `LocalMatchTests`: a ten-turn match of two humans and a scripted AI ends normally, with messages in its file. `ModelMatchTests`: a match with two model-led seats on fake calls ends with messages, stances and agreements in its file.

### Docs

**Playing a Match** in `AGENTS.md`, and `README.md` if it lists options.

### Verify

```powershell
dotnet test AgentWars.Host.Tests --filter "(FullyQualifiedName~Runner|FullyQualifiedName~Clients|FullyQualifiedName~Transports)&Category!=TwoProcess"
dotnet test AgentWars.Guardrails.Tests
```

The scripted players now write lines in every local and hosted match, so the `Clients` and `Transports` tests are in the run. Playing a match by hand with `dotnet run` waits for the stage that tries the feature.

---

## Phase 23: Several Humans, Many Sides and Hidden Facts

This phase adds tests for what no golden data covers, and fixes what they find.

### Steps

1. Core, with two to six sides and up to three humans, on states built in tests:
   - For each mix of seats, a commander's prompts hold only messages that it sent or received, and its own stances and agreements.
   - Changing a hidden message, stance, agreement, draft, reason or intent of other seats leaves a commander's prompts, a player's view and their messages the same.
   - With exactly one human, texts use the reference's wording. With two, the wording for several.
   - Caps and limits for five other sides.
2. Host, with `ManySidesSessionTests` as the pattern: six seats (two humans, two model-led, two scripted) for six turns over both transports, with a player who drops and returns, a knockout, an option change by the host seat, and one model-led seat whose talk always fails. Compare the messages that each client collected with what `MessageVisibility` gives for the final state. Don't assert the order between clients.
3. One `TwoProcess` test, in `Transports/TwoProcessMatchTests.cs`: a `host` and a `join` process, where each player receives the other's message, read from the count that both log.

### Tests

The above, in `Diplomacy/ManySidesDiplomacyTests.cs`, `Talk/SeveralHumansTalkTests.cs` and `Sessions/ManySidesMessageTests.cs`.

### Verify

```powershell
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~ManySides|FullyQualifiedName~SeveralHumans"
dotnet test AgentWars.Host.Tests --filter "FullyQualifiedName~ManySides"
dotnet test AgentWars.Host.Tests --filter "Category=TwoProcess"
dotnet test AgentWars.Guardrails.Tests
```

---

## Phase 24: Documents and the Last Check

### Steps

1. Write `doc/commander-messages.md`, the counterpart of the reference document of that name (`git -C ../agent-wars-public show v3.10.3:doc/commander-messages.md`), with C# names, several humans, the host's talk round, what each player receives, what is hidden, and what the match file holds for a later load: sent messages with their seen marks, undelivered drafts, stances, agreements, limit notes and the eight options. It doesn't hold an unfinished turn, so a load starts that turn again with its talks, and it doesn't hold the host seat or what each client has had. Leave out battles, or say that they aren't ported.
2. Write `doc/ai-commander-prompts/talk-prompt.md` the same way, and correct the files beside it that describe prompts without messages.
3. Check and correct:

| File | What |
|---|---|
| `doc/README.md` | The index rows of the two new documents, and **Growing the Suite** |
| `doc/devleopment-plan-godot-v2.md` | The status of G3.6, an **Outcome of G3.6** like the one of G3.5, and the row on messages after the match. Nothing about G4.5 |
| `doc/multiplayer-v1.md` | The status paragraph, the options at the start of a match and which of them are fixed then, delivery (a message is delivered when the turn resolves, not when its sender is Ready), agreements in a human's view, and who may change options |
| `doc/ux-specification.md` | The match options in the lobby (the reveal option is new), what a human sees of agreements, and messages after the match |
| `doc/architecture-v1.md` | The protocol messages, the talk round, storage, the golden data |
| `doc/combat-rules-v4.md` | Sentences that call agreements unported, and the list of kept bugs |
| `doc/hybrid-ai.md` | The order of a turn, and the differences |
| `doc/ux/new-game-dialog.md` | Only if it lists the match options |
| `AGENTS.md`, `README.md`, `reference/README.md` | Status, options, commands |

4. Search for what may be left: `git grep -n -i "until agreements\|agreements are not\|not ported\|G3.6" -- doc AGENTS.md README.md AgentWars.*`.
5. Compare the list of reference tests in this plan with your reports. Every case is ported, or named as skipped with a reason. Port what is missing.
6. Run the check of rule 20 on everything this branch changed, not only on your own phase: `python $SCRATCH/check_comments.py $(git diff --name-only --diff-filter=d $(git merge-base origin/main HEAD) -- '*.cs')` in Bash, plus the files that aren't committed yet.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Diplomacy|FullyQualifiedName~Talk|FullyQualifiedName~Exported"
dotnet test AgentWars.Guardrails.Tests
git diff --check
```

**Handover:** milestone G3.6 is complete. Battle talk waits for battles, and the chat panel for the client.

---

# Appendix A: `reference/talk-rules/export-talk.cjs`

```js
// Exports what the reference's AI commanders say to each other, what they agree on, and how that changes their orders.
// It is the sibling of ../ai-rules/export-ai.cjs, which plays with messages switched off.
// Run it in a compiled copy of the reference at its tag. It calls no model and needs no key or network.
// Usage: node export-talk.cjs <output folder>
const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');
const zlib = require('node:zlib');
const crypto = require('node:crypto');
const Module = require('node:module');

delete process.env.AGENT_WARS_DISABLE_TALK;
const userData = fs.mkdtempSync(path.join(os.tmpdir(), 'aw-ai-user-'));
const loadModule = Module._load;
Module._load = function load(request, parent, isMain) {
  if (request === 'electron') return { app: { getPath: () => userData }, safeStorage: { isEncryptionAvailable: () => false } };
  return loadModule.call(this, request, parent, isMain);
};

const from = (file) => require(path.join(process.cwd(), 'dist', file));
const { gameDbOps } = from('main/gameDb/dbConnection');
const gameDb = from('main/gameDb');
const openRouter = from('main/openRouter/openRouter');
const capabilities = from('main/openRouter/openRouterModelCapabilities');
const callbackEvaluation = from('main/callbackEvaluation');
const { afterResolution } = from('main/openRouter/afterResolution');
const { gatherCommanderOrdersForReady } = from('main/openRouter/commanderReadyGather');
const { ready, resolveMeleeIntercept, submitOrders } = from('main/gameActions/gameActionsCore');
const { getValidDestinations } = from('main/oneStepMoveDestinations');
const { createStrategicUnit } = from('main/gameActions/strategicUnitSpawn');
const { captureRandomDraws } = from('main/randomDrawCapture');
const { createSeededRng } = from('main/seededRng');
const { openCommanderTalkRoundAt, setCommanderTalkRunnerForTests } = from('main/openRouter/commanderPoolRounds');
const { readTalkPromptInput } = from('main/openRouter/talk/talkPromptInput');
const { readSideMessageMode } = from('main/sideMessages/sideMessageModeGate');
const { stageHumanSideMessage, cancelStagedHumanSideMessage, sendStagedHumanSideMessages } = from('main/sideMessages/humanSideMessages');
const { strategicStep } = from('shared/matchRecording');
const { validateMatchOptionsUpdate, writeMatchOptions } = from('main/gameDb/matchOptionsWrite');
const { enforceSideAgreementLimits } = from('main/sideAgreements/sideAgreementLimitEnforcement');

// The reference picks between new agreements that fit equally well with Math.random. A seeded source makes the files repeat, and the list keeps what it gave.
const unseeded = { draws: [] };
const unseededSource = createSeededRng(36);
Math.random = () => { const value = unseededSource(); unseeded.draws.push(value); return value; };

const output = process.argv[2];
const MODEL = 'test/model';
/** What the stand-in model is said to support, in turn: nothing known, an answer format, and no tools. */
const PROFILES = [null, ['tools', 'tool_choice', 'response_format', 'structured_outputs'], null, ['tools', 'tool_choice', 'response_format', 'structured_outputs'], ['temperature']];
const all = (sql, params) => gameDbOps.getAll(sql, params);
const values = (sql, params) => all(sql, params).map((row) => Object.values(row));
const byText = (left, right) => (left < right ? -1 : left > right ? 1 : 0);

/** The tables of the match file that a commander, a tool or a turn reads or changes. Secrets, times and the recorder's rows stay out. */
const TABLES = {
  units: 'SELECT * FROM units ORDER BY rowid',
  turn_state: 'SELECT * FROM turn_state',
  seats: 'SELECT seat_id, seat_order, kind, home_region, nickname, doctrine_choice, doctrine, out_turn, out_by, out_reasons, place FROM seats ORDER BY seat_order',
  unit_transport_assignments: 'SELECT * FROM unit_transport_assignments ORDER BY land_unit_id',
  standing_orders: 'SELECT * FROM standing_orders ORDER BY player_id, unit_id',
  ai_memory: 'SELECT * FROM ai_memory ORDER BY player_id, key',
  ai_callback_subscriptions: 'SELECT player_id, event_type, params, subscribed_turn FROM ai_callback_subscriptions ORDER BY id',
  ai_combat_since_consultation: 'SELECT * FROM ai_combat_since_consultation ORDER BY player_id, unit_id',
  ai_loss_events_since_consultation: 'SELECT * FROM ai_loss_events_since_consultation ORDER BY player_id, turn_number, victim_unit_id',
  turn_notes_history: 'SELECT * FROM turn_notes_history ORDER BY seat_id, scope, battle_id, turn_number',
  commander_propaganda: 'SELECT seat_id, turn_number, battle_id, body FROM commander_propaganda ORDER BY seat_id, turn_number, battle_id',
  player_hex_intel: 'SELECT * FROM player_hex_intel ORDER BY player_id, h3_index',
  player_unit_intel: 'SELECT * FROM player_unit_intel ORDER BY player_id, enemy_unit_id',
  res_s_control: 'SELECT * FROM res_s_control ORDER BY h3_index',
  res_s_build_queue: 'SELECT h3_index, queue_index, unit_type, remaining_count FROM res_s_build_queue ORDER BY h3_index, queue_index',
  res_s_build_progress: 'SELECT * FROM res_s_build_progress ORDER BY h3_index',
  res_s_treasury: 'SELECT * FROM res_s_treasury ORDER BY player_id',
  res_s_hire_orders: 'SELECT * FROM res_s_hire_orders ORDER BY id',
  rubble: 'SELECT * FROM res_t_feature_overrides WHERE is_rubble = 1 OR is_fortified = 1 ORDER BY h3_index',
  infrastructure: `SELECT * FROM res_s_infrastructure WHERE h3_index IN
    (SELECT parent_h3_index FROM res_t_feature_overrides WHERE is_rubble = 1 OR is_fortified = 1) ORDER BY h3_index`,
  side_messages: 'SELECT * FROM side_messages ORDER BY message_id',
  side_stances: 'SELECT * FROM side_stances ORDER BY seat_id, toward_seat_id',
  side_agreements: 'SELECT * FROM side_agreements ORDER BY agreement_id',
  game_config: "SELECT key, value FROM game_config WHERE key NOT LIKE 'openrouter%' AND key NOT IN ('match_id', 'playthrough_id') ORDER BY key",
};

/** Reads every table as rows with their column names, so that a schema difference shows in the file. */
const readTables = () => Object.fromEntries(Object.entries(TABLES).map(([name, sql]) => [name, all(sql)]));

/** Returns the rows that were added or changed and the keys of rows that are gone, for each table that differs. */
function changesBetween(before, after) {
  const changes = {};
  for (const name of Object.keys(TABLES)) {
    const old = before[name].map((row) => JSON.stringify(row));
    const now = after[name].map((row) => JSON.stringify(row));
    if (old.length === now.length && old.every((row, index) => row === now[index])) continue;
    const kept = new Map();
    old.forEach((row, index) => { if (!kept.has(row)) kept.set(row, index); });
    // A number is the place of an unchanged row in the table before, and an object is a new row.
    changes[name] = now.map((row, index) => kept.get(row) ?? after[name][index]);
  }
  return changes;
}

/** Holds every line of every text once, because the prompts of one match repeat most of their lines. */
function createLineTable() {
  const places = new Map();
  const lines = [];
  return {
    lines,
    add: (text) => text.split('\n').map((line) => {
      if (!places.has(line)) { places.set(line, lines.length); lines.push(line); }
      return places.get(line);
    }),
  };
}

/** Reads the rows of the Markdown table that follows `heading` in a briefing. */
function tableAfter(text, heading) {
  const start = text.indexOf(`${heading}\n`);
  if (start < 0) return [];
  const rows = [];
  for (const line of text.slice(start + heading.length + 1).split('\n')) {
    if (line.startsWith('#')) break;
    if (line.startsWith('| ') && !line.startsWith('| ---')) rows.push(line.slice(2, -2).split(' | '));
  }
  return rows.slice(1);
}

/** Reads the second table of the missile section, which lists the targets. */
function missileTargets(text) {
  const start = text.indexOf('| Target | Owner | City Cells |');
  return start < 0 ? [] : tableAfter(`## Targets\n${text.slice(start)}`, '## Targets');
}

/** Reads the agreements that a prompt lists. */
const agreementsIn = (text) => [...text.matchAll(/^- Agreement (\d+) with .*? \(([ah]\d)\): (\w+), turns (\d+) to (\d+), (\w+)/gm)]
  .map(([, id, code, kind, start, end, standing]) => ({ id: Number(id), code, kind, start: Number(start), end: Number(end), standing }));

const KINDS = ['non_aggression', 'ceasefire_in_place', 'no_entry_zone', 'joint_action', 'information_sharing'];
const SAYINGS = ['Hold your line and we hold ours.', 'We offer peace until the next season.', 'Your ships are too close to our ports.', 'Strike them from the east, we strike from the west.',
  'He said "never" and we believe him.', 'Two\nlines  and\ttabs.', 'Hidden\u200bmarks \u202eturn back.', 'Café, naïve, 東京, \u{1F6A2}.', `Long words: ${'on and on '.repeat(40)}`];

/** Writes one reply of the talk round: messages, stances and agreements, with odd and bad rows among them. */
function talkReply(random, text, codes) {
  const pick = (items) => items[Math.floor(random() * items.length)];
  const chance = (share) => random() < share;
  const turn = Number(text.match(/# Diplomacy: turn (\d+)/)[1]);
  const sides = tableAfter(text, '## Sides');
  const own = sides.find((row) => row[0].endsWith('(you)'))[1];
  const others = sides.filter((row) => row[1] !== own && row[2] === 'Active').map((row) => row[1]);
  const messages = others.filter(() => chance(0.6)).map((to) => ({ to, text: pick(SAYINGS) }));
  if (chance(0.2)) messages.push(pick([{ to: own, text: 'To myself.' }, { to: 'q7', text: 'To nobody.' }, { to: others[0], text: ' \u200b ' }, { to: others[0], text: 'Again.' }, 'no object', { to: 7 }]));
  const stances = others.filter(() => chance(0.6)).map((toward) => ({ toward, stance: pick(['hostile', 'wary', 'neutral', 'cordial', 'friendly']),
    trust: pick([0, 1, 2, 3, 4, 2.5, 9, '3']), threat: pick([0, 1, 2, 3, 4, -1]), reason: pick(['They kept their word.', 'They broke it.', '']) }));
  if (chance(0.15)) stances.push(pick([{ toward: others[0], stance: 'jealous' }, { toward: own, stance: 'friendly' }, null]));
  const changes = agreementsIn(text).filter(() => chance(0.35)).map((row) => ({ id: chance(0.05) ? 9999 : row.id, with: row.code, kind: row.kind, terms: pick(['Keep to it.', 'Changed terms.']),
    zone: row.kind === 'no_entry_zone' ? [pick(codes) ?? 'ZZ'] : [], against: 'none', endTurn: row.end + pick([0, 1, 3]), status: pick(['active', 'active', 'proposed', 'ended', 'broken_by_them', 'broken_by_me']), intent: 'keep', reason: 'Reviewed.' }));
  const added = Array.from({ length: pick([0, 1, 2, 4]) }, () => {
    const partner = chance(0.95) ? pick(others) : pick([own, 'q7']);
    const kind = pick([KINDS[0], KINDS[0], ...KINDS, KINDS[3], 'marriage']);
    return { id: 0, with: partner, kind, terms: pick(['No attacks on each other.', 'NO ATTACKS ON EACH OTHER.', 'Share what we see.', '']),
      zone: kind === 'no_entry_zone' ? Array.from({ length: pick([1, 3, 8]) }, () => (chance(0.9) ? pick(codes) ?? 'ZZ' : 'ZZ')) : [],
      against: kind === 'joint_action' ? pick([...others, 'none']) : 'none', endTurn: turn + pick([-1, 0, 2, 5, 15]), status: chance(0.8) ? 'active' : pick(['proposed', 'ended']), intent: pick(['keep', 'opportunistic', 'plan_to_break']), reason: 'It suits us.' };
  });
  const json = JSON.stringify({ messages, stances, agreements: chance(0.5) ? [...changes, ...added] : [...added, ...changes] });
  return pick([json, json, json, `Here it is:\n\`\`\`json\n${json}\n\`\`\``]);
}

/** A stand-in for a model. It reads the briefing as a model would and answers with a mix of good, odd and bad rows. */
function createScriptedModel(random, style) {
  const pick = (items) => items[Math.floor(random() * items.length)];
  const chance = (share) => random() < share;
  const codesIn = (text) => [...new Set([...text.matchAll(/\| ([A-Z0-9]{2}) \|/g)].map((match) => match[1]))].filter((code) => /[A-Z]/.test(code));

  /** Asks each offered tool for something that the briefing names, and sometimes for nonsense. */
  function toolCalls(body, text) {
    const units = tableAfter(text, '## Unit Status and Threats').map((row) => row[0]);
    const codes = codesIn(text);
    const unit = () => (chance(0.1) ? 'x9-i9' : pick(units) ?? 'x9-i9');
    const code = () => (chance(0.08) ? 'ZZ' : pick(codes) ?? 'ZZ');
    const args = {
      plan_route: () => ({ unitId: unit(), destination: code(), ...(chance(0.4) ? { options: { avoidEnemies: chance(0.5), maxTurns: 1 + Math.floor(random() * 6) } } : {}) }),
      check_distance: () => ({ from: code(), to: code(), unitType: pick(['infantry', 'armor', 'naval', 'air']) }),
      get_map: () => ({ center: code(), ...(chance(0.7) ? { radius: Math.floor(random() * 10) } : {}) }),
      rules: () => ({ topic: pick(body.tools.find((tool) => tool.function.name === 'rules').function.parameters.properties.topic.enum) }),
      assess_unit: () => ({ unitId: unit(), ...(chance(0.5) ? { radius: 1 + Math.floor(random() * 6) } : {}) }),
      assess_hex: () => ({ position: code(), ...(chance(0.5) ? { forUnitType: pick(['infantry', 'armor', 'naval', 'air', 'missile']) } : {}) }),
      estimate_combat: () => ({ engagementType: pick(['ranged', 'melee']), attackers: chance(0.7) ? { units: [unit(), unit()] } : { assumed: [{ type: pick(['infantry', 'armor', 'naval']), count: 1 + Math.floor(random() * 3) }] },
        targetHex: code(), ...(chance(0.6) ? { defenders: { assumed: [{ type: pick(['infantry', 'armor', 'naval']), count: 1 + Math.floor(random() * 3) }] } } : {}) }),
      memory_read: () => pick([{ all: true }, { tier: 'persistent' }, { key: 'plan' }, {}]),
      query_orders: () => (chance(0.5) ? { all: true } : { unitId: unit() }),
      query_production: () => (chance(0.4) ? { all: true } : { hex: code() }),
      set_build_queue: () => ({ hex: code(), unitType: pick(['infantry', 'armor', 'naval', 'air', 'missile', 'fortification', 'credits']), count: pick([1, 2, 3, 0, 100]) }),
      query_mercenaries: () => (chance(0.5) ? {} : { hex: code() }),
      hire_mercenaries: () => pick([{ action: 'raise', hex: code(), unitType: pick(['infantry', 'armor']), count: 1 }, { action: 'cancel', orderId: 1 }, { action: 'rehire', unitId: unit() }]),
    };
    return (body.tools ?? []).filter(() => chance(0.75)).flatMap((tool) => Array.from({ length: chance(0.3) ? 2 : 1 }, () => [tool.function.name, args[tool.function.name]()]));
  }

  /** Writes one answer with every field that the reply format offers. */
  function envelope(body, text) {
    const turn = Number(text.match(/Current turn: (\d+)/)[1]);
    const orders = [];
    const airStrikes = [];
    const ferryOrders = [];
    const airDrops = [];
    const missileLaunches = [];
    const codes = codesIn(text);
    for (const [ids, action, hexes] of tableAfter(text, '### Best Options This Turn')) {
      const unitIds = ids.split(', ');
      const target = pick(hexes.split(', '));
      if (chance(style.idle)) continue;
      if (action === 'air strike') airStrikes.push({ unitIds, targetHexCode: target, targetType: pick(['units', 'urban', 'airport', 'seaport']) });
      else if (action === 'ferry') ferryOrders.push({ unitIds, destination: target });
      else if (action === 'air drop') airDrops.push({ unitIds, destination: target });
      else if (action.includes('ranged')) orders.push({ action: 'ranged_attack', unitIds, targetHexCode: target });
      else orders.push({ action: 'explicit_move', unitIds, destination: target });
    }
    for (const [target, , , , , , , missiles] of missileTargets(text)) {
      if (chance(0.15)) missileLaunches.push({ unitId: pick(missiles.split(', ')), targetHexCode: target });
    }
    for (const [unit, type, destination] of tableAfter(text, '### Units Without Standing Orders')) {
      const to = /^[A-Z0-9]{2}$/.test(destination ?? '') ? destination : pick(codes);
      const order = type === 'air' || type === 'missile' ? { type: 'hold_fire' } : pick([
        { type: 'march', destination: to }, { type: 'march', destination: to, engageEnRoute: true, avoidEnemies: chance(0.5) },
        { type: 'defend', defendHex: to }, { type: 'patrol', waypoints: [to, pick(codes)] }, { type: 'hold_fire' }]);
      if (chance(0.7)) orders.push({ action: 'assign_order', unitId: unit, order });
    }
    const roster = tableAfter(text, '## Unit Status and Threats');
    const ships = roster.filter((row) => row[1] === 'naval' || row[1] === 'air');
    for (const [unit, type, hex] of roster) {
      const ship = ships.find((row) => row[2] === hex);
      if (ship && (type === 'infantry' || type === 'armor') && chance(0.35 * style.noise)) orders.push({ action: 'embark', unitId: unit, navalUnitId: ship[0] });
      if (chance(0.08 * style.noise)) orders.push({ action: 'cancel_order', unitId: unit });
      if (chance(0.1 * style.noise)) orders.push({ action: 'explicit_move', unitId: unit, destination: pick(codes) });
      if (chance(0.05 * style.noise)) orders.push({ action: pick(['disembark', 'transport_move', 'dance']), unitId: unit, destination: pick(codes), navalUnitId: ships[0]?.[0] });
    }
    for (const [unit, , , campaign] of tableAfter(text, '### Campaign Orders')) {
      const to = campaign?.match(/\b([A-Z0-9]{2})\b(?!.*\b[A-Z0-9]{2}\b)/)?.[1];
      if (unit !== '—' && to && chance(0.8)) orders.push({ action: 'assign_order', unitId: unit, order: { type: 'march', destination: to } });
    }
    const queues = tableAfter(text, '### Controlled Hex Queues').filter(() => chance(0.5)).map(([hex, , , , , , types]) =>
      ({ action: 'set_build_queue', hex, unitType: chance(0.95) ? pick(types.split(', ')) : 'zeppelin', count: 1 + Math.floor(random() * 3) }));
    const raises = tableAfter(text, '### Raise Options').filter(() => chance(0.2))
      .map(([hex, , , , , , types]) => ({ action: 'raise_mercenaries', hex, unitType: chance(0.9) ? pick(types.split('; ')).split(' ')[0] : 'armor', count: 1 }));
    const rehires = tableAfter(text, '### Rehire Candidates').filter(() => chance(0.4)).map(([unitId]) => ({ action: 'rehire_mercenary', unitId }));
    const dismissals = tableAfter(text, '### Your Mercenaries').filter((row) => chance(0.15) || (turn === 1 && row[1] === 'naval')).map(([unitId]) => ({ action: 'dismiss_mercenary', unitId }));
    const options = tableAfter(text, '### Operation Options').map((row) => row[0]);
    const active = [...text.matchAll(/^- (campaign|[a-z0-9]+-op\d+): /gm)].map((match) => match[1]);
    const operations = chance(0.6 * style.noise) && options.length > 0 ? [{ action: 'launch', option: pick(options) }]
      : chance(0.25 * style.noise) && active.length > 0 ? [{ action: 'cancel', id: pick(active) }] : chance(0.2) ? [{ action: 'launch', objective: pick(codes), method: pick(['land', 'sea', 'air']) }] : [];
    const others = [...new Set([...text.matchAll(/\(([ah]\d)\)/g)].map((match) => match[1]))];
    const decisions = agreementsIn(text).filter(() => chance(0.5)).map((row) => ({ id: row.id, decision: pick(['keep', 'keep', 'break']), reason: pick(['It still suits us.', '']) }));
    if (chance(0.15)) decisions.push(pick([{ id: 9999, decision: 'keep', reason: 'x' }, { id: '1', decision: 'keep' }, { id: 1, decision: 'maybe' }]));
    return {
      strategy: `Turn ${turn}: take ${pick(codes)} and hold ${pick(codes)}.`,
      propaganda: `Day ${turn}. ${pick(['Our lines hold.', 'The enemy tires.', 'Forward!'])}`,
      orders: chance(0.5) ? orders : orders.reverse(), airStrikes, ferryOrders, airDrops, missileLaunches,
      callbacks: [pick(['turns(2)', 'unit_destroyed(own)', { event: 'turns', params: { n: 3 } }, { event: 'unit_arrived', params: { unitId: roster[0]?.[0] } }, { event: 'infrastructure_destroyed', params: { targetType: 'urban' } }, { event: 'weather' }])],
      memoryUpdates: [pick([{ action: 'write', key: 'plan', content: `Turn ${turn}: press on.`, tier: 'persistent' }, { action: 'write', key: `note_${turn}`, content: 'Seen.', tier: 'stored' }, { action: 'delete', key: 'plan' }, { action: 'write', key: 'bad key', content: 'x', tier: 'stored' }])],
      productionOrders: [...queues, ...raises, ...rehires, ...dismissals],
      ...(chance(0.2 * style.noise) ? { campaignTarget: pick([...codes, 'nowhere']) } : {}),
      operations,
      posture: pick(style.postures),
      ...(decisions.length > 0 || chance(0.1) ? { agreementDecisions: decisions } : {}),
      ...(chance(0.4) ? { holdAutomaticFireAgainst: pick([['none'], [], others.slice(0, 1), ['q7']]) } : {}),
    };
  }

  // A mute model never answers with JSON, so its consultation fails after the repair.
  const mute = chance(0.05);
  let rounds = 0;
  return {
    reply(body) {
      const text = body.messages.map((message) => message.content ?? '').find((content) => content.includes('# Current Situation')) ?? '';
      rounds += 1;
      const calls = rounds === 1 && (body.tools ?? []).length > 0 && chance(0.8) ? toolCalls(body, text) : [];
      if (calls.length > 0) {
        return { content: null, tool_calls: calls.map(([name, args], index) => ({ id: `call_${index}`, type: 'function', function: { name, arguments: JSON.stringify(args) } })) };
      }
      if (mute || (rounds <= 2 && chance(0.08))) return { content: 'I will hold the line. No JSON today.' };
      const json = JSON.stringify(envelope(body, text));
      return { content: pick([json, json, json, `Here is my plan.\n\`\`\`json\n${json}\n\`\`\``]) };
    },
  };
}

/** Gives each AI seat the ships, land units, missiles and credits that the match asks for, on its own ports and cities. */
function equip(match) {
  for (const { seat_id: seat } of all("SELECT seat_id FROM seats WHERE kind = 'ai' ORDER BY seat_order")) {
    const held = (column) => values(`SELECT c.h3_index FROM res_s_control c JOIN res_s_infrastructure i ON i.h3_index = c.h3_index
      WHERE c.controller_player_id = ? AND i.${column} > 0 ORDER BY c.h3_index`, [seat]).map(([cell]) => cell);
    const ports = held('seaport_count');
    const cities = held('urban_hex_count');
    for (const [unitType, count] of Object.entries(match.extra ?? {})) {
      const places = unitType === 'missile' ? cities : unitType === 'air' ? held('airport_count') : ports;
      for (let made = 0; made < count && places.length > 0; made += 1) {
        // The first three units of a kind share a port, so that a lift has a force to load.
        createStrategicUnit({ owner: seat, unitType, h3Index: places[Math.floor(made / 3) % places.length], turnNumber: 1, isMercenary: false });
      }
    }
    if (match.loadedMercenaryShip && ports.length > 0) {
      // A commander may not dismiss a mercenary ship that carries a unit.
      const ship = createStrategicUnit({ owner: seat, unitType: 'naval', h3Index: ports[0], turnNumber: 1, isMercenary: true });
      const passenger = createStrategicUnit({ owner: seat, unitType: 'infantry', h3Index: ports[0], turnNumber: 1, isMercenary: true });
      gameDbOps.run('INSERT INTO unit_transport_assignments (land_unit_id, naval_unit_id) VALUES (?, ?)', [passenger, ship]);
    }
    if (match.credits) gameDbOps.run('INSERT OR REPLACE INTO res_s_treasury (player_id, credits) VALUES (?, ?)', [seat, match.credits]);
  }
  gameDb.refreshFogOfWarIntelFromCurrentState();
}

/** Plays one match and returns its steps: the consultations and the turns, in order. */
async function playMatch(match, lines) {
  const key = match.mapId === 'global' ? 'homeRegion' : 'sideGroupId';
  const commander = { modelId: MODEL, reasoningEffort: null, providerSort: 'price', doctrineChoice: 'random' };
  const [originBonusLevel, terrainBonusLevel, weatherBonusLevel, techBonusLevel] = match.levels;
  const folder = fs.mkdtempSync(path.join(os.tmpdir(), 'aw-ai-'));
  gameDb.openGameDatabaseAtPathForTests(path.join(folder, 't.sqlite'));
  try {
    gameDb.resetGameForNewMatch({
      gameMapId: match.mapId, gameSeed: match.seed, gameSize: match.size, fogOfWarEnabled: match.fog, startMonth: match.startMonth,
      originBonusLevel, terrainBonusLevel, weatherBonusLevel, techBonusLevel, aiOnlyBattles: match.battles ?? 'none', turnLimit: match.turnLimit,
      ...(match.aiMessages === undefined ? {} : { aiMessages: match.aiMessages }), ...(match.allowances ? { sideAgreementOptions: match.allowances } : {}),
      ...(match.turnLimit ? { victoryRule: 'most_city_hexes_at_turn_limit' } : {}),
      seats: match.homes.map((home, index) => (match.kinds[index] === 'ai' ? { kind: 'ai', [key]: home, commander } : { kind: 'human', [key]: home })),
    });
    openRouter.saveKey('test-key');
    openRouter.setSelectedModel(MODEL);
    const random = createSeededRng(match.seed);
    const groups = openRouter.TOOL_GROUP_REGISTRY.map((group) => group.id);
    equip(match);
    const opening = readTables();
    let stored = opening;
    const steps = [];
    const note = (step) => {
      const now = readTables();
      steps.push({ ...step, changes: changesBetween(stored, now) });
      stored = now;
    };
    let consults = 0;
    let talks = 0;
    const codesBySeat = new Map();
    let last = { success: true };
    for (let turn = 1; turn <= match.turns; turn += 1) {
      if (match.coup?.turn === turn + 1) {
        // The side that falls next turn plays one turn without a unit, because a commander without units is still consulted.
        gameDbOps.run('DELETE FROM unit_transport_assignments WHERE land_unit_id IN (SELECT id FROM units WHERE player = ?)', [match.coup.from]);
        gameDbOps.run('DELETE FROM units WHERE player = ?', [match.coup.from]);
        note({ step: 'losses', turn });
      }
      const change = match.options?.[turn];
      if (change) {
        // The player changes the options while the turn is planned, before any commander is asked.
        const current = gameDb.getGameState();
        const stored = Object.fromEntries(all("SELECT key, value FROM game_config WHERE key IN ('sight_cues', 'ai_messages', 'side_agreement_options')").map((row) => [row.key, row.value]));
        const checked = validateMatchOptionsUpdate({ victoryRule: match.turnLimit ? 'most_city_hexes_at_turn_limit' : 'last_side_standing', turnLimit: match.turnLimit ?? null, aiOnlyBattles: 'none', aiOnlyBeatLimit: null,
          sightCues: stored.sight_cues === '1', aiMessages: change.aiMessages ?? stored.ai_messages === '1', originBonusLevel, terrainBonusLevel, weatherBonusLevel, techBonusLevel,
          sideAgreementOptions: { ...JSON.parse(stored.side_agreement_options), ...change.allowances } }, current.turnNumber);
        if (!checked.ok) throw new Error(checked.reason);
        writeMatchOptions(checked.update);
        enforceSideAgreementLimits({ cause: 'options_changed' });
        note({ step: 'options', turn, change });
      }
      const active = () => all("SELECT seat_id FROM seats WHERE out_turn IS NULL AND kind = 'ai' ORDER BY seat_order").map((row) => row.seat_id);
      const seats = active();
      const mode = readSideMessageMode();
      const spoken = new Map();
      let line = Promise.resolve();
      // The seats talk at once in the game. Here one speaks after the other, which gives the same prompts, because nothing is stored before the round closes.
      setCommanderTalkRunnerForTests((request) => {
        const turnToSpeak = line.then(async () => {
          const number = talks;
          talks += 1;
          const parameters = PROFILES[number % PROFILES.length];
          capabilities.resetOpenRouterModelCapabilitiesForTests();
          if (parameters) capabilities.rememberOpenRouterModels([{ id: MODEL, name: MODEL, supported_parameters: parameters }]);
          const { addressableSeatIds } = readTalkPromptInput({ seatId: request.seatId, turnNumber: turn, battle: null });
          const row = { seat: request.seatId, parameters, addressable: addressableSeatIds };
          openRouter.setChatTransportOverrideForTests(async (payload) => {
            const body = payload.body;
            row.prompt = body.messages.map((message) => [message.role, lines.add(message.content)]);
            row.request = lines.add(JSON.stringify({ ...body, messages: undefined }, null, 1));
            if (number % 13 === 12) { row.refused = true; return { ok: false, error: 'The service is out of order.' }; }
            row.reply = number % 11 === 10 ? 'I have nothing to say { today.' : talkReply(random, body.messages[1].content, codesBySeat.get(request.seatId) ?? []);
            return { ok: true, status: 200, headers: {}, bodyText: JSON.stringify({ choices: [{ message: { content: row.reply }, finish_reason: 'stop' }] }) };
          });
          const result = await openRouter.requestTalk({ seatId: request.seatId, modelId: MODEL, turnNumber: turn, battle: null, signal: request.signal });
          row.result = result;
          spoken.set(request.seatId, row);
          return result;
        });
        line = turnToSpeak.catch(() => undefined);
        return turnToSpeak;
      });
      const round = openCommanderTalkRoundAt({ seatIds: seats, theater: 'strategic', battle: null, turnNumber: turn, talkRoundTimeoutMs: 75000, schedule: () => ({ cancel: () => undefined }) });
      const runs = seats.map((seat) => {
        // The caller adds the campaign and operation events to this list later, so it is written out only at the end.
        const fired = {};
        for (const name of ['evaluateMandatoryOverrides', 'evaluateSubscriptionEvents']) {
          const original = callbackEvaluation[name].original ?? callbackEvaluation[name];
          callbackEvaluation[name] = (...args) => { const rows = original(...args); fired[name] = rows; return rows; };
          callbackEvaluation[name].original = original;
        }
        const run = { seat, fired, answer: null, exchanges: [], about: {} };
        run.mayOrder = new Promise((resolve) => { run.release = resolve; });
        run.done = afterResolution(gameDb.getGameStateForPlayer(seat, { maskUnexploredTerrain: false }), last, {
          modelId: MODEL, enabledToolNames: openRouter.getToolNamesForEnabledGroups(groups), hasKey: () => true, talkRound: round,
          requestOrders: async (_state, modelId, options) => {
            await run.mayOrder;
            const model = createScriptedModel(random, match.style);
            openRouter.setChatTransportOverrideForTests(async (payload) => {
              const body = payload.body;
              const message = model.reply(body);
              run.exchanges.push({ body: JSON.parse(JSON.stringify(body)), message });
              return { ok: true, status: 200, headers: {}, bodyText: JSON.stringify({ choices: [{ message, finish_reason: message.tool_calls ? 'tool_calls' : 'stop' }] }) };
            });
            const number = consults;
            consults += 1;
            const parameters = PROFILES[number % PROFILES.length];
            capabilities.resetOpenRouterModelCapabilitiesForTests();
            if (parameters) capabilities.rememberOpenRouterModels([{ id: MODEL, name: MODEL, supported_parameters: parameters }]);
            run.about = { groups, usePrecomputation: true, parameters };
            // Read again, because the commanders before this one have changed the match since the round opened.
            run.answer = await openRouter.requestOrders(gameDb.getGameStateForPlayer(seat, { maskUnexploredTerrain: false }), modelId, options);
            return run.answer;
          },
        }, seat);
        return run;
      });
      unseeded.draws.length = 0;
      if (round) await round.whenClosed();
      note({ step: 'talk', turn, mode, spoken: seats.flatMap((seat) => (spoken.has(seat) ? [spoken.get(seat)] : [])), limitDraws: [...unseeded.draws],
        evaluations: runs.map(({ seat, fired }) => ({ seat, overrides: fired.evaluateMandatoryOverrides, subscriptions: fired.evaluateSubscriptionEvents })) });
      for (const run of runs) {
        run.release();
        const result = await run.done;
        const first = run.exchanges[0]?.body;
        if (first) codesBySeat.set(run.seat, [...new Set([...first.messages.map((message) => message.content).join('\n').matchAll(/\| ([A-Z0-9]{2}) \|/g)].map((found) => found[1]))].filter((code) => /[A-Z]/.test(code)));
        note({
          step: 'consult', turn, seat: run.seat, consulted: result.consulted, ...run.about,
          ...(first ? {
            prompt: first.messages.map((message) => [message.role, lines.add(message.content)]),
            request: lines.add(JSON.stringify({ ...first, messages: undefined }, null, 1)),
            exchanges: run.exchanges.map(({ body, message }, index) => ({
              // The messages that this request added to the one before it.
              added: index === 0 ? [] : body.messages.slice(run.exchanges[index - 1].body.messages.length).map((row) => ({ ...row, content: row.content === null ? null : lines.add(row.content) })),
              toolChoice: body.tool_choice ?? null, offersTools: (body.tools ?? []).length > 0, hasFormat: body.response_format !== undefined,
              reply: message,
            })),
            answer: { ...run.answer, wallClockMs: undefined },
          } : {}),
        });
      }
      if (match.coup?.turn === turn) {
        // One side loses its units and every hex it holds, so that the turn knocks it out.
        gameDbOps.run('DELETE FROM unit_transport_assignments WHERE land_unit_id IN (SELECT id FROM units WHERE player = ?)', [match.coup.from]);
        gameDbOps.run('DELETE FROM units WHERE player = ?', [match.coup.from]);
        gameDbOps.run('DELETE FROM res_s_hire_orders WHERE player_id = ?', [match.coup.from]);
        gameDbOps.run('UPDATE res_s_control SET controller_player_id = ? WHERE controller_player_id = ?', [match.coup.to, match.coup.from]);
        note({ step: 'coup', turn });
      }
      const humans = all("SELECT seat_id FROM seats WHERE out_turn IS NULL AND kind = 'human'").map((row) => row.seat_id);
      for (const seat of humans) {
        const state = gameDb.getGameState();
        const moves = state.units.filter((unit) => unit.player === seat && ['infantry', 'armor', 'naval'].includes(unit.unitType) && random() < 0.6).flatMap((unit) => {
          const to = getValidDestinations(unit, state).filter((cell) => cell !== unit.h3Index).sort(byText);
          return to.length > 0 ? [{ unitId: unit.id, toH3Index: to[Math.floor(random() * to.length)] }] : [];
        });
        const submitted = submitOrders({ movementOrders: moves });
        if (!submitted.success) throw new Error(`The reference refused the human moves: ${submitted.reason}`);
      }
      const humanMoves = values('SELECT unit_id, to_h3_index FROM pending_orders ORDER BY unit_id');
      const orders = await gatherCommanderOrdersForReady({ useEventDriven: true, turnNumber: turn, aiPlanningRunEnabled: true, hasKey: true,
        getGameStateForPlayer: (seat) => gameDb.getGameStateForPlayer(seat, { maskUnexploredTerrain: false }) });
      note({ step: 'gather', turn, orders: [...orders], humanMoves });
      if (humans.length > 0) {
        // The player writes, changes and takes back messages, and Ready sends what is left.
        const actions = [...all('SELECT seat_id FROM seats ORDER BY seat_order').map((row) => row.seat_id), 'opponent9'].filter(() => random() < 0.6).flatMap((to) => {
          const text = SAYINGS[Math.floor(random() * SAYINGS.length)];
          const rows = [{ action: 'stage', to, text: random() < 0.1 ? ' \n ' : text, result: null }];
          if (random() < 0.2) rows.push({ action: 'stage', to, text: 'On second thought, no.', result: null });
          if (random() < 0.15) rows.push({ action: 'cancel', to });
          return rows;
        });
        for (const row of actions) {
          if (row.action === 'stage') row.result = stageHumanSideMessage(row.to, row.text);
          else cancelStagedHumanSideMessage(row.to);
        }
        note({ step: 'drafts', turn, seat: humans[0], actions });
        note({ step: 'send', turn, seat: humans[0], sent: sendStagedHumanSideMessages(strategicStep(turn)) });
      }
      const logs = [];
      const run = (action) => {
        const { result, log } = captureRandomDraws(action);
        logs.push(log);
        if (!result.success) throw new Error(`Turn ${turn} failed: ${result.reason}`);
        return result;
      };
      last = run(() => ready(orders));
      const draws = () => logs.flatMap((log) => log.streams.map((stream, index) => [stream.purpose, stream.seed, log.draws.filter(([at]) => at === index).map(([, value]) => value)]));
      if (last.awaitingMeleeDecision) {
        const { meleeDecisionToken } = last;
        last = run(() => resolveMeleeIntercept({ decision: 'ignore', meleeDecisionToken }));
      }
      note({ step: 'turn', turn, draws: draws(), facts: { combatants: last.combatParticipantUnitIdsBySeat ?? {}, removed: last.removedUnitIds ?? [], removedBySeat: last.removedUnitIdsBySeat ?? {},
        destroyed: last.infrastructureDestroyedEvents ?? [], marched: last.hadStrategicMarchResolutionBySeat ?? {} } });
      if (last.gameOver || active().length === 0) break;
    }
    return { match, opening, steps };
  } finally {
    openRouter.setChatTransportOverrideForTests(null);
    setCommanderTalkRunnerForTests(null);
    gameDb.closeGameDatabaseForTests();
    fs.rmSync(folder, { recursive: true, force: true });
  }
}

/** How the stand-in for a model plays. `idle` is the share of offered actions it leaves out, and `noise` scales its odd and bad rows. */
const BUSY = { postures: ['overland', 'maritime', 'strangle', 'blitz', 'blitz', 'siege'], idle: 0.45, noise: 1 };

/** Every kind of agreement with one allowance. */
const everyKind = (allowance) => Object.fromEntries(KINDS.map((kind) => [kind, allowance]));

const MATCHES = [
  // The default options, then messages between commanders switched off, and on again.
  { name: 'concert', mapId: 'western_europe', homes: ['southern_france', 'northern_france_belgium', 'netherlands_northern_germany', 'southern_eastern_germany_austria_switzerland'], kinds: ['ai', 'ai', 'ai', 'ai'],
    size: 'small', fog: true, levels: ['low', 'low', 'low', 'low'], startMonth: 1, seed: 7101, turns: 11, style: BUSY, options: { 7: { aiMessages: false }, 9: { aiMessages: true } } },
  // One player. Each kind has its own allowance, and the options change twice.
  { name: 'player', mapId: 'global', homes: ['Northern America', 'Eastern Asia', 'Southern Africa', 'Western Europe'], kinds: ['human', 'ai', 'ai', 'ai'],
    size: 'small', fog: true, levels: ['low', 'low', 'low', 'low'], startMonth: 4, seed: 7102, turns: 10, style: BUSY,
    allowances: { non_aggression: 'exclusive', ceasefire_in_place: 'limited', no_entry_zone: 'unlimited', joint_action: 'exclusive', information_sharing: 'off' },
    options: { 5: { aiMessages: false }, 7: { aiMessages: true, allowances: { non_aggression: 'unlimited', no_entry_zone: 'exclusive' } } } },
  // Every side may agree with every other, until the options are tightened and one of them falls.
  { name: 'fall', mapId: 'caribbean', homes: ['puerto_rico_leeward_islands', 'hispaniola', 'cuba_jamaica_bahamas'], kinds: ['ai', 'ai', 'ai'],
    size: 'small', fog: false, levels: ['off', 'off', 'off', 'off'], startMonth: 9, seed: 7103, turns: 10, style: BUSY, allowances: everyKind('unlimited'),
    options: { 4: { allowances: { ceasefire_in_place: 'exclusive', joint_action: 'limited' } }, 6: { allowances: { non_aggression: 'exclusive', information_sharing: 'off' } } }, coup: { turn: 7, from: 'opponent3', to: 'opponent2' } },
  // Two sides and the default options, which offer no agreement. Messages between commanders are off from the start.
  { name: 'duel', mapId: 'northern_america', homes: ['pacific_british_columbia', 'northeast_quebec_maritimes'], kinds: ['human', 'ai'],
    size: 'small', fog: false, levels: ['off', 'off', 'off', 'off'], startMonth: 1, seed: 7104, turns: 5, turnLimit: 30, style: BUSY, options: { 3: { aiMessages: false } } },
];

/** Writes one golden file and returns its manifest entry. */
function write(name, rows) {
  const text = rows.map((entry) => `${JSON.stringify({ args: entry })}\n`).join('');
  fs.writeFileSync(path.join(output, `${name}.jsonl.gz`), zlib.gzipSync(Buffer.from(text, 'utf8'), { level: 9 }));
  return { cases: rows.length, sha256: crypto.createHash('sha256').update(text, 'utf8').digest('hex') };
}

async function main() {
  fs.mkdirSync(output, { recursive: true });
  const files = {};
  const lines = createLineTable();
  const only = process.env.ONLY;
  for (const match of MATCHES.filter((row) => !only || row.name === only)) {
    const started = Date.now();
    const { opening, steps } = await playMatch(match, lines);
    files[match.name] = write(match.name, [{ match, opening }, ...steps]);
    console.error(match.name, steps.length, 'steps', Date.now() - started, 'ms');
  }
  files.lines = write('lines', lines.lines);
  const version = JSON.parse(fs.readFileSync('package.json', 'utf8')).version;
  fs.writeFileSync(path.join(output, 'manifest.json'), `${JSON.stringify({ appVersion: version, files }, null, 2)}\n`);
  fs.rmSync(userData, { recursive: true, force: true });
}

main().catch((error) => { console.error(error); process.exitCode = 1; });
```

# Appendix B: `reference/recordings/extract-recorded-agreements.cjs`

```js
// Extracts which agreements the AI commanders of full-detail saved matches held at the start of each recorded state: kind, sides, turns and status.
// It reads no prompt, reply or message, and leaves out the numbers, terms, reasons, intents and zones of the agreements.
// Usage: node extract-recorded-agreements.cjs <output folder> <name>=<copy of an .agentwars file> ...   (Node 24)
const fs = require('node:fs');
const path = require('node:path');
const zlib = require('node:zlib');
const crypto = require('node:crypto');
const { DatabaseSync } = require('node:sqlite');

const [output, ...matches] = process.argv.slice(2);

/** Turns one recorded table, which is a column list and rows, into objects. A match recorded before the table existed has none. */
const table = (tables, name) => (tables[name]?.rows ?? []).map((row) => Object.fromEntries(tables[name].columns.map((column, index) => [column, row[index]])));

/** Reads every recorded state of a match's planning, in order. */
function extract(file) {
  const db = new DatabaseSync(file, { readOnly: true });
  const states = db.prepare("SELECT turn_number, payload FROM match_records WHERE record_type = 'state' AND scope = 'strategic' ORDER BY record_id").all();
  db.close();
  return states.map((row) => {
    const { tables } = JSON.parse(zlib.inflateSync(row.payload).toString('utf8'));
    const agreements = table(tables, 'side_agreements').sort((left, right) => left.agreement_id - right.agreement_id)
      .map((entry) => ({ kind: entry.kind, seat: entry.seat_id, counterpart: entry.counterpart_seat_id, startTurn: entry.start_turn, endTurn: entry.end_turn, status: entry.status }));
    return { args: { turn: row.turn_number }, result: agreements };
  });
}

const files = {};
fs.mkdirSync(output, { recursive: true });
for (const match of matches) {
  const [name, file] = match.split('=');
  const rows = extract(file);
  const text = rows.map((row) => `${JSON.stringify(row)}\n`).join('');
  fs.writeFileSync(path.join(output, `${name}.jsonl.gz`), zlib.gzipSync(Buffer.from(text, 'utf8'), { level: 9 }));
  files[name] = { cases: rows.length, sha256: crypto.createHash('sha256').update(text, 'utf8').digest('hex') };
}
fs.writeFileSync(path.join(output, 'manifest.json'), `${JSON.stringify({ files }, null, 2)}\n`);
```

# Appendix C: `$SCRATCH/check_comments.py`, Never Committed

```python
"""Lists C# declarations without an orienting comment, and files over 600 lines, among the files changed since HEAD.

Usage, from the repository root: python check_comments.py [file ...]
"""
import re
import subprocess
import sys

ACCESS = r"(?:public|private|internal|protected|file)"
WORDS = r"(?:static|readonly|const|sealed|abstract|virtual|async|partial|required|new|extern|unsafe|volatile)"
MEMBER = re.compile(rf"^\s*{ACCESS}\s+(?:{ACCESS}\s+)?(?:{WORDS}\s+)*[\w(]")
ENUM_VALUE = re.compile(r"^\s+[A-Z]\w*(?:\s*=\s*[^;]+)?,?\s*$")


def changed():
    tracked = subprocess.run(["git", "diff", "--name-only", "--diff-filter=d", "HEAD"], capture_output=True, text=True, check=True).stdout
    added = subprocess.run(["git", "ls-files", "--others", "--exclude-standard"], capture_output=True, text=True, check=True).stdout
    return [name for name in (tracked + added).splitlines() if name.endswith(".cs")]


def check(name):
    with open(name, encoding="utf-8-sig") as source:
        lines = source.read().split("\n")
    problems = []
    in_enum = False
    in_text = False
    for number, line in enumerate(lines):
        if line.count('"""') == 1:
            in_text = not in_text
            continue
        if in_text:
            continue
        if re.match(rf"^\s*(?:{ACCESS}\s+)?enum\s", line):
            in_enum = True
        elif in_enum and line.strip() == "}":
            in_enum = False
        if " override " in line or not (MEMBER.match(line) or (in_enum and ENUM_VALUE.match(line))):
            continue
        above = number - 1
        while above >= 0 and re.match(r"^\s*(\[.*\]?|#pragma.*|\s*\)\]|)\s*$", lines[above]) and lines[above].strip():
            above -= 1
        if above < 0 or not lines[above].lstrip().startswith("///"):
            problems.append(f"{name}:{number + 1}: {line.strip()[:110]}")
    if len(lines) > 601:
        problems.append(f"{name}: {len(lines) - 1} lines")
    return problems


found = [problem for name in (sys.argv[1:] or changed()) for problem in check(name)]
print("\n".join(found) or "Nothing to fix.")
sys.exit(1 if found else 0)
```
