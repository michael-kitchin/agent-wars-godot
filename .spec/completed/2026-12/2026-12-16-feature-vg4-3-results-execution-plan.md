# Execution Plan: Full End-of-Match Screen (G4.3)

This plan builds the full end-of-match screen of Milestone G4.3 in [doc/devleopment-plan-godot-v2.md](../doc/devleopment-plan-godot-v2.md). The screen replaces the simple result built in G4.6. It ports the reference's standings into the Result section of the new-game panel: one row per seat with its place, status, commander line and knockout credit, and then "Model cost this match". The last phase adds the same standings to the result panel of an Electron recording's replay.

Read the decisions log first: [2026-12-16-feature-vg4-3-results-decisions.md](2026-12-16-feature-vg4-3-results-decisions.md). Its **User** rows bind you. The Design section below follows them.

## Before You Start

### Read These

1. `AGENTS.md` and every rule in `.cursor/rules/`. These rules apply to every phase:
   - 04: orienting comments. Every type and member gets Purpose, When to use, Expected outcome and Exceptions, as the existing code does.
   - 09: 600 lines is desirable and 1000 is the hard limit. Don't split one class over `partial` files to stay under it.
   - 10: at most 6 parameters.
   - 11: no commits unless your run allows one.
   - 12: no plan labels in code, docs or commits.
   - 13, 14 and 17.
2. `doc/ux-specification.md`: The Interface Matches the Reference, and Match Over.
3. `doc/ux/new-game-dialog.md`, especially Result state, Not Built Yet and Known Deviations. Also `doc/ux/modes-and-transitions.md` (Match Over) and `doc/ux/replay-panel.md` (The result, and Known Deviations).
4. `doc/ui-style-guide.md`, numbered seat flag. A flag stands beside every seat name, including in the end-of-match dialog.
5. The reference at tag `v3.10.3`. Read it with `git -C ../agent-wars-public show v3.10.3:<path>`. It is read-only.
   - `src/shared/standings.ts` is the model this plan ports. `src/shared/standings.test.ts` holds the cases to port.
   - `src/shared/thinkTimeLabel.ts` and `src/shared/thinkTimeLabel.test.ts`, plus `formatCommanderClock` in `src/shared/commanderCardState.ts`.
   - `src/shared/commanderSummary.ts`.
   - `src/renderer/gameplay/gameOverStandings.ts`, which shows how the rows are painted.
   - `static/newGameChrome.css`, lines 687 to 750 (`.game-over-standings*`), for sizes and colors.
   - `src/main/openRouter/commanderPoolSettle.ts` (`recordSeatConsultation`, `recordSettledThinkTime`) and `src/main/gameDb/seatRosterStore.ts` (`recordSeatThinkTime`, `recordSeatConsultation`), for what is counted.
   - `doc/ux/new-game-dialog.md` and `doc/ux/modes-and-transitions.md` (Game over).
6. The port code this plan builds on:
   - `AgentWars.Presentation/Panels/MatchResults.cs`, `MatchResultText.cs`, `ResultRun` (same folder), `EndDialogs.cs` (`MatchOver`, the heading and the ordinal).
   - `AgentWars.Presentation/Commanders/CommanderTexts.cs` (`Summary`, `ModelDisplayName`, `CapitalEffort`, `DoctrineName`, `NoModelSummary`), `CommanderCard.cs` (`Clock`, `Dollars`), `CommanderReport.cs` and `CommandersModel.cs` (`Report`, `Reported`).
   - `AgentWars.Presentation/Board/SideNames.cs`.
   - `AgentWars.Host/Commanders/CommanderStatusBoard.cs`, `CommanderStatus.cs` and `SeatWatcher.cs`.
   - `AgentWars.Core/Views/MatchView.cs` (`SeatSummary`), `MatchViewProjection.cs`, `AllSidesView.cs` and `ViewJson.cs`. Also `AgentWars.Core/State/MatchSeat.cs` and `SeatDoctrine.cs`.
   - `AgentWars.Godot/Play/PlayedMatch.cs` (around line 526, where `ResultReady` fires), `MatchCommanders.cs` and `MatchCommanderSettings.cs` (`SummaryOf`, `ChoiceOf`).
   - `AgentWars.Godot/Chrome/LobbyResult.cs`, `LobbyParts.cs`, `FlagWords.cs`, `SeatBadge` and `MatchOverLine.cs`.
   - `AgentWars.Godot/Replay/ReplayResultPanel.cs` and `ReplayScreen.cs` (`ShowFrame`).
   - The last phase also needs `AgentWars.Core/Recordings/RecordingRows.cs` (`Unpack` and its size limits), `AgentWars.Core/Recordings/SnapshotJson.cs` (`SnapshotSeatJson`), `SnapshotViews.cs` (`Seats`, `CityCounts`), `MatchRecording.cs` (`Open`), `RecordingNames.cs` (`From`, `Seat`, `Damaged`) and `AgentWars.Core/Storage/StoredText.cs` (`ParseDoctrineChoice`, `ParseDoctrine`).
   - Tests:
     - `AgentWars.Presentation.Tests/Panels/MatchResultsTests.cs`, which shows how to build a finished view.
     - `AgentWars.Host.Tests/Commanders/CommanderStatusTests.cs`, which shows how to drive the board. The test project links `ManualTimeProvider` from `AgentWars.Core.Tests/Support`.
     - `AgentWars.Core.Tests/Views/MatchViewProjectionTests.cs`, which serializes views with `ViewJson.Options`, and `AllSidesViewTests.cs`.
     - `AgentWars.Host.Tests/Protocol/MessageCodecTests.cs`, which round-trips protocol messages through `MessageCodec`.
     - `AgentWars.Core.Tests/Recordings/MatchRecordingTests.cs` with `Support/SnapshotFactory.cs` and `Support/RecordingBuilder.cs`.

### What Already Exists and Must Not Be Rebuilt

- **The heading, the date line and the result line.** `MatchResults.Build` and `EndDialogs.MatchOver` already port them, with their tests. Keep them, and add the rows and the total beside them.
- **The commander summary.** `CommanderTexts.Summary` already writes "GPT X · High · Aggressive", and "Random, drew Cautious" once it gets the drawn doctrine. Reuse it. Don't write a second summary.
- **Each seat's model cost.** `CommanderStatusBoard.AddCost` sums it, and it already reaches `CommanderCard.CostUsd` through `CommanderStatus`, `MatchCommanders.Reported`, `CommanderReport` and `CommandersModel.Reported`. The new counts travel the same way.
- **Side names and flags.** `SideNames.Of(map, seat)` gives the name. `FlagWords.AddSide` and `FlagWords.AddWords` draw words with flags. `SeatBadge` draws one flag.
- **Charts over the result.** The charts dialog already opens on C over the result screen ([doc/ux/charts-dialog.md](../doc/ux/charts-dialog.md)). Add nothing for it.

### Do Not Touch

- `AgentWars.Host/Sessions`, including `AiConsultations.cs`, as well as `StrategicTurn`, `StoredStates` and the match file format. The tactical battle branch owns them and has already rewritten `AiConsultations`. Keep the signature of `CommanderStatusBoard.Set` unchanged, because that branch calls it.
- `AgentWars.Godot/Play/GameClient.cs`. Git lists it as modified, but its content matches the index. Don't edit or stage it. The plan doesn't need it, because `ResultReady` already carries a `MatchResultText`.
- `AgentWars.Godot/Chrome/LobbyScreen.cs` (560 lines). The result already reaches it through `LobbyResult.Build`, so change `LobbyResult` instead.
- The lobby's seat rows for the next match. Their commander buttons keep showing "Random" (see Design).
- `reference/recordings/extract-recorded-replay.cjs` and every committed file under `reference/`.
- The reference clone.

### Files Near Their Size Limit

Check each file you edit with `wc -l` after every phase.

| File | Lines now | What to do |
|---|---|---|
| `AgentWars.Godot/Play/PlayedMatch.cs` | 559 | Change one expression only, the `MatchResults.Build(...)` call. Add no lines |
| `AgentWars.Godot/Play/MatchCommanderSettings.cs` | 319 | Add two small public methods |
| `AgentWars.Godot/Play/MatchCommanders.cs` | 270 | Add one method, one small news-reading helper and two property copies |
| `AgentWars.Presentation/Panels/MatchResults.cs` | 142 | Put the row building in a new `StandingRows.cs` and the text formats in `StandingTexts.cs`. Keep `MatchResults` under 220 lines |
| `AgentWars.Core/Recordings/SnapshotViews.cs` | 356 | Change two expressions. Put the reading of commanders in a new file |

### Commands

Run these from the repository root in PowerShell:

```powershell
$env:GODOT_PATH = [Environment]::GetEnvironmentVariable('GODOT_PATH', 'User')
dotnet build
dotnet test <project> --filter "FullyQualifiedName~<name>"
```

- `dotnet build` must finish with no warnings, because warnings are errors here.
- For the Host tests, always add `Category!=TwoProcess`: `--filter "Category!=TwoProcess&FullyQualifiedName~CommanderStatus"`.
- Each phase lists its targeted test filter. Run no full suite, no Godot load check and no smoke test in these phases. The final review stage runs every suite and `python tools/check_scene.py`.
- Build before you trust a test command that doesn't build.
- Keep each file's line endings. Some files use CRLF.

---

## Design

This section settles what the specification leaves open. The decisions log records each choice.

### What the Screen Shows

The Result section of the new-game panel, in its result state, holds these from top to bottom. Each item gives the reference's look, from `newGameChrome.css`.

1. The section title "RESULT" and the muted date line "Turn N · date". Both exist already.
2. The result line, with flags. It exists already. The reference gives it a margin of 8 px above and 12 px below.
3. **One row per seat,** best place first. Ties keep seat order, and a seat with no place goes last. Rows are 10 px apart. Each row has three columns:
   - The place, as a number 20 px wide, or "–" (U+2013) when the seat has no place.
   - The seat's **numbered flag**, which takes the place of the reference's 8 px dot (style guide).
   - A body:
     - The title line: the name in semibold, with " (you)" on the viewer's own row, and the status at the right end in muted text. The status is "Winner", "Out, turn N" or "N city hexes" ("1 city hex" for one).
     - The commander line, for AI seats only. It is muted, 12 px, 2 px below the title, and joins its parts with single spaces, as the reference does: the summary, "N consultations" ("1 consultation" for one), "m:ss thinking" ("h:mm:ss thinking" from one hour), and the cost "$0.00".
     - The knockout line, only when a seat is credited with the knockout. It is muted, 12 px, 2 px below, and reads "Knocked out by {flag}{Side}", or "Knocked out by you" when the credited seat is the viewer. If the credited seat isn't in the list, it reads "Knocked out by A side".
4. **The total line,** 12 px, 12 px below the rows: "Model cost this match" at the left and the dollar sum of every seat's cost at the right.

The reference's status, the "Winner" rule and the knockout lines come from `statusFor` and `knockedOutBy` in `standings.ts`:

- A seat that is out shows "Out, turn N".
- Otherwise, the seat shows "Winner" when the reason is last side standing, first place is one seat, and that seat's place is 1.
- Otherwise, the seat shows its city hexes, from `view.CityCounts`, or 0 when the view has none.

### The Commander Line

- **A seat that a model leads:** `CommanderTexts.Summary(modelLabel, effort, choice, drawn)`.
  - `choice` and `drawn` come from the view's `SeatSummary.RevealedDoctrine`, which is filled only after the match ends.
  - When an AI seat has no doctrine in the view, leave the doctrine part out. The summary is then the model's display name, and the capitalized effort when there is one, joined by " · ". Never guess a doctrine.
  - `CommanderTexts.Summary` takes a non-nullable `DoctrineChoice` today. Make that parameter `DoctrineChoice?`, where null leaves the doctrine part out, and update its orienting comment. Every existing caller passes a value and keeps compiling. Leave `ButtonText` as it is. Add a `CommanderTextsTests` case for the null choice.
- **A seat that the scripted commander played** (no model on its card): "Built-in commander", followed by the usual consultations, thinking time and cost. Those are always 0, 0:00 and $0.00, because a scripted seat never plans with a model. This is the user's choice, and it is recorded as a deviation. Add the text as `CommanderTexts.BuiltInSummary = "Built-in commander"`.
- **An Electron seat with no model, in a replay:** the reference's own words, `CommanderTexts.NoModelSummary` ("No model · standing orders only"). The Electron game ran standing orders for such a seat, so the reference's words are true there.
- **A human seat:** no commander line.
- **A client with no commanders model** (a joined client of a match that another process hosts, which gets no commander news): `Standings()` is empty, so AI seats show no commander line and the total reads "$0.00". Say so in `doc/ux/new-game-dialog.md` Known Deviations.

### Model Labels and Efforts

- **In a live match,** the model comes from the commander card (`CommanderCard.Model`, the model ID), and its label from the model list. `MatchCommanderSettings` already finds the label in `SummaryOf`, so move that lookup into a public method, `ModelLabelOf(string modelId)`. It returns the list's label, or the ID when the list doesn't have the model. The effort is the seat's current choice (`ChoiceOf(seat.Number).Effort`). With no `MatchCommanderSettings`, the label is the ID and the effort is null. `CommanderTexts.ModelDisplayName` shortens a label as the reference does.
- **In a replay,** the label is the recorded model ID and the effort is the recorded `reasoningEffort`. A replay has no model list.

### Consultations and Thinking Time

These are worked out on `CommanderStatusBoard` from status changes. Nothing in `AgentWars.Host/Sessions` changes. `CommanderStatus` gains `int Consultations` and `TimeSpan ThinkTime`, which start at 0. Inside `Set`, when the old state is `Planning` and the new state is not:

| New state | Thinking time | Consultations |
|---|---|---|
| `Ready` | Add `now − PlanningSince` (never negative) | +1 |
| `TimedOut` | Add `now − PlanningSince` | +1, but only when `CostUsd` rose since planning began |
| Anything else (`StandingOrders` after a stop, `Out`, `BuiltIn`) | Nothing | Nothing |

- The board keeps each seat's cost at the moment planning began in a private `Dictionary<SeatId, double>` under its lock. Don't add it to `CommanderStatus`, which is sent to the client.
- Setting `Planning` again while a seat already plans keeps the first `PlanningSince`, as it does now, so the time is not counted twice.
- **The difference from the reference** (logged): a consultation that fails without spending anything still counts once, because `AiConsultations` marks a failed seat `Ready`. The reference counts a failure only when it cost money.
- A stop that the player makes adds no thinking time, as in the reference.

### The Drawn Doctrine in the View

- `SeatSummary` gains an init property, `SeatDoctrine? RevealedDoctrine`, which is null by default.
- `MatchViewProjection` and `AllSidesView` fill it from `MatchSeat.Doctrine` only when `state.Result` is not null. While the match runs, it stays null for every client.
- Keep the positional parameters of `SeatSummary` as they are, so that the other branch's edits to those files still merge. That branch adds one `ActiveBattle = ...` line to the `MatchView` object initializer of `MatchViewProjection.For` and of `AllSidesView.For`, and one property after `Diplomacy` in `MatchView.cs`. Don't touch those initializers or the lines next to them: put the new initializer on the `new SeatSummary(...)` expression inside the seats `Select`, which that branch leaves alone.
- **City hexes in the every-side view.** `AllSidesView` counts city hexes only under a turn limit, while `MatchViewProjection` also counts them once the match has ended. An observer, or a knocked-out human whose client switches to the every-side view, would then see "0 city hexes" in every status, and "0 city hexes each" in the share sentence, after a Deathmatch that ends by mutual elimination or by a human. Change its condition to the projection's, `state.Settings.Victory.TurnLimit is null && state.Phase != MatchPhase.Ended ? null : ...`. This changes only the `counts` statement near the top of the method, away from the other branch's line.
- The wire format is the host protocol's `MessageCodec`, which writes camelCase names and camelCase enum texts (`"cautious"`). `ViewJson.Options` writes enum names as declared (`"Cautious"`). Test both (Phase 1).
- The lobby's seat rows for the next match are not changed: they are the next match's choices.

### The Cost Format

`StandingTexts.Dollars(double)` follows `formatMatchCost`:

- `cents = Math.Round(value * 100, MidpointRounding.AwayFromZero)` for a finite value, and 0 otherwise. For values that are not negative, this matches JavaScript's `Math.round`.
- A negative value keeps its "-" sign, as in the reference, although costs are never negative.
- Write the dollars as `Math.Floor(abs / 100)` and the cents as `abs % 100` with doubles and the `"F0"` and `"00"` formats, as the reference does. Never cast to `int` or `long`, so that an absurd recorded cost can't overflow.
- Write it with `CultureInfo.InvariantCulture`.
- The total adds only finite costs, as the reference's `reduce` does, so one bad value doesn't zero the total.

Don't reuse `CommanderCard.Dollars`, which clamps at 0 and rounds through format strings.

### The Recording's Standings

These are covered by the last phase.

- **What is read.** `SnapshotSeatJson` gains only `ConsultationCount`, `CostUsd`, `ThinkTimeMs` and `Commander`, each as `JsonElement?`. From `commander` only the four members `modelId`, `reasoningEffort`, `doctrineChoice` and `doctrine` are read, by name, and only when each is a JSON string. Nothing else of the commander is read, including `hasApiKey` and `providerSort`. The reference's names are those of `SeatRecord` and `SeatCommander` in `src/shared/seatRoster.ts`.
- **Why `JsonElement`.** `RecordingRows.Unpack` turns every `JsonException` into `RecordingProblem.Damaged`, so a typed `int?` that meets `"3"`, `3.5` or a number past `int.MaxValue` would refuse the whole recording. Reading the elements by hand is the only way to keep the rule below.
- **Size limits.** Nothing new is read from the file. The commanders come from the last snapshot that `Open` already unpacks, and the doctrines from the snapshots that `SnapshotViews.Build` already gets, so `MaxUnpackedBytes` and `MaxPackedBytes` already bound them. Walk the seats through `RecordingNames.Seats`, which `RecordingNames.From` has already checked against `MaxListLength`, and never through the raw list.
- **Nothing is logged** from these fields: no model ID, effort or doctrine text. A log line may give a count, as `RecordingCharts` does.
- **Missing or bad fields.** The replay never refuses a recording because of these fields.
  - An AI seat with no `commander` object has no commander line, as in the reference (`ai = seat.commander !== null`).
  - A `commander` member that is not a JSON object counts as no commander object.
  - A missing, negative or non-finite number, a number of the wrong JSON kind, a count that isn't a whole number in `int` range, and a thinking time past `TimeSpan.MaxValue.TotalMilliseconds` all count as 0, which is the reference database's default. `TimeSpan.FromMilliseconds` throws on an overflow, so check before calling it.
  - A model ID that is missing or blank gives "No model · standing orders only".
  - A doctrine text that `StoredText` can't parse makes the doctrine missing. The summary then has no doctrine part.
  - Human seats never get a commander line.
- **The drawn doctrine** of a recording fills `SeatSummary.RevealedDoctrine` only when `snapshot.GameOver == true` and both doctrine texts parse.
- **City hexes.** `SnapshotViews` counts them for every finished match too, as the live projection does: `settings.Victory.TurnLimit is null && !over ? null : CityCounts(...)`.
- **The committed extract and its extractor stay as they are.** Re-running the extractor would need the user's private recordings. Tests write the fields into synthetic snapshots with `SnapshotFactory`, using made-up model IDs.

---

## Phases

Each phase ends with a green build and its targeted tests. Each phase also updates the documents that its change makes wrong, in the same change.

### Phase 1: The Drawn Doctrine in the Seat Summary

**Goal:** after a match ends, every view tells each AI seat's doctrine choice and what Random drew.

1. In `AgentWars.Core/Views/MatchView.cs`, add `public SeatDoctrine? RevealedDoctrine { get; init; }` to `SeatSummary`, with a full orienting comment. It is null while the match runs, and filled for AI seats once it has ended. `SeatSummary` is a one-line positional record today, so it gains a body. Don't edit the `MatchView` record above it.
2. In `MatchViewProjection.For` and `AllSidesView`, set `RevealedDoctrine = state.Result is null ? null : candidate.Doctrine` on each `SeatSummary` that is built. Use an object initializer after the existing constructor call, and don't change the constructor's arguments.
3. In `AllSidesView`, count city hexes after the end too, as in Design.
4. Tests in a new `AgentWars.Core.Tests/Views/SeatSummaryDoctrineTests.cs`, and the city count case in `AllSidesViewTests.cs`:
   - During a match, every seat's `RevealedDoctrine` is null, for a seat's view and for the every-side view.
   - With `state with { Result = ... }`, an AI seat whose doctrine is `new SeatDoctrine(DoctrineChoice.Random, Doctrine.Cautious)` shows that value. A human seat shows null.
   - **View JSON:** serialize the finished view with `ViewJson.Options`, deserialize it as `MatchView`, and assert that the seat's `RevealedDoctrine` equals the original.
   - **Absence while running:** parse the JSON of a running match with `JsonDocument` and assert that every seat's `RevealedDoctrine` member is null. Don't search for a doctrine word, which could appear elsewhere.
   - **The every-side view** of an ended Deathmatch holds city counts, and that of a running Deathmatch doesn't.
   - **The wire:** in `AgentWars.Host.Tests/Protocol/MessageCodecTests.cs`, a `MatchEnded` message (or a `SeatViewUpdate`) holding a finished view round-trips through `MessageCodec` with its `RevealedDoctrine`, and its JSON writes the doctrine as `"cautious"`.
5. Docs: search `doc/` for `SeatSummary` and for the sentences that list what a view holds (`doc/multiplayer-v1.md`, `doc/architecture-v1.md`). Add one sentence where views are described: the doctrine of each AI seat is revealed to every client when the match ends. Where a document says when views hold city counts, add that the every-side view holds them after the end too.

**Verify:** `dotnet build`, then `dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~MatchViewProjection|FullyQualifiedName~SeatSummaryDoctrine|FullyQualifiedName~AllSidesView"` and `dotnet test AgentWars.Host.Tests --filter "Category!=TwoProcess&FullyQualifiedName~MessageCodec"`.

### Phase 2: Consultations and Thinking Time on the Status Board

**Goal:** the host's commander status board counts each seat's consultations and thinking time, as in the Consultations and Thinking Time section of Design.

1. `AgentWars.Host/Commanders/CommanderStatus.cs`: add `public int Consultations { get; init; }` and `public TimeSpan ThinkTime { get; init; }`, with orienting comments that state the rule.
2. `CommanderStatusBoard.Set`: inside the existing `Change` lambda, apply the table. Read `now` from `time.GetUtcNow()` once per call.
   - Record the cost when planning begins: when the new state is `Planning` and the old one isn't, store `old.CostUsd` in `_planningCost[seat]`.
   - Read the stored cost when planning ends, whatever the next state is (`Out` and `BuiltIn` included), and then remove the entry, so that no entry outlives its planning.
   - `Change` runs the lambda under `_gate`, so the dictionary needs no lock of its own. Keep the `changed == old` shortcut working: a repeated `Planning` must still produce an equal record.
   - Write the rule as one small private static method, `Settle(CommanderStatus old, CommanderState next, DateTimeOffset now, double costAtStart)`, which returns `(TimeSpan Added, int Counted)`, so that it can be read and tested on its own.
   - Don't change `Set`'s parameters, `AddCost` or `WaitedBy`. The battle branch moves the calls to `Set` into a new `CommanderMarks` class in `AgentWars.Host/Sessions`, with the same arguments, so nothing here may depend on who calls it.
3. Tests in a new `AgentWars.Host.Tests/Commanders/CommanderThinkTimeTests.cs`, because `CommanderStatusTests.cs` already has 482 lines. Follow how `CommanderStatusTests` builds the board and reads its news. Use `ManualTimeProvider` and advance it by fixed amounts. Read the result from the last `Status` news item.
   - Planning for 90 s, then Ready: 1 consultation, 1:30.
   - Planning, then TimedOut with no cost: 0 consultations, with the time added.
   - Planning, `AddCost(seat, 0.05)`, then TimedOut: 1 consultation.
   - Planning, then StandingOrders (a stop): 0 and 0.
   - Planning set twice, then Ready: the time counts from the first Planning only.
   - Two finished consultations add up.
   - A seat that goes from BuiltIn to Ready (a scripted seat) counts nothing.
   - Planning, then Out: nothing counted, and a later Planning then Ready counts only its own cost rise.
4. Docs: `doc/hybrid-ai.md`. Its Known Deviations item "No counts for each seat in the match file" (around line 142) says the counts stay at 0. Rewrite it: the host's commander status board now counts each seat's consultations, thinking time and cost from status changes and shows them at the end of the match, but the match file's `seats` columns still stay at 0, because the match file waits for save and load. Add the difference for a failure that cost nothing, and say that only the strategic consultations that the board shows are counted.

**Verify:** `dotnet build`, then `dotnet test AgentWars.Host.Tests --filter "Category!=TwoProcess&(FullyQualifiedName~CommanderStatus|FullyQualifiedName~CommanderThinkTime)"`. Keep the parentheses: without them the `|` would drop the category filter from one side.

### Phase 3: Carry the Counts to the Client's Cards

**Goal:** `CommanderCard` holds `Consultations` and `ThinkTime` the same way it holds `CostUsd`.

1. `CommanderReport` and `CommanderCard`: add `int Consultations` and `TimeSpan ThinkTime` as init properties, with orienting comments.
2. `CommandersModel.Reported`: copy both.
3. `AgentWars.Godot/Play/MatchCommanders.Reported`: copy both from `CommanderStatus`.
4. Test in `AgentWars.Presentation.Tests/Commanders/CommandersModelTests.cs`: a report with 3 consultations and 2:05 of thinking time reaches the card.

**Verify:** `dotnet build`, then `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~CommandersModel"`.

### Phase 4: The Standings Model

**Goal:** `MatchResults.Build` returns the rows and the total as well, all as tested text.

1. New `AgentWars.Presentation/Panels/StandingCommander.cs`:

   ```csharp
   public sealed record StandingCommander(SeatId Seat, double CostUsd, int Consultations, TimeSpan ThinkTime)
   {
       public string? ModelLabel { get; init; }   // null: no model
       public string? Effort { get; init; }
       public bool BuiltIn { get; init; }         // true: "Built-in commander" when there is no model
   }
   ```

   It is the facts about one AI seat's commander that the client knows. Live matches and replays both make it.
2. New `StandingRow.cs`:

   ```csharp
   public sealed record StandingRow(SeatId Seat, int? Place, string Name, string Status)
   {
       public string PlaceText => Place?.ToString(CultureInfo.InvariantCulture) ?? "–";
       public string? Summary { get; init; }
       public string? Consultations { get; init; }
       public string? ThinkTime { get; init; }
       public string? Cost { get; init; }
       public string? CommanderLine => /* the non-null parts of the four above, joined by " " */;
       public ImmutableArray<ResultRun> KnockedOutBy { get; init; } = [];
   }
   ```

3. New `StandingTexts.cs`, with ported tests:
   - `CityHexes(int)` gives "1 city hex" or "N city hexes". Make `MatchResults.Share` use it too.
   - `Consultations(int)` gives "1 consultation" or "N consultations".
   - `ThinkTime(TimeSpan)` gives "m:ss thinking" under an hour and "h:mm:ss thinking" from an hour. A negative value gives "0:00 thinking". Seconds are floored. Port every case of `thinkTimeLabel.test.ts`.
   - `Dollars(double)`, as in Design.
   - `const string TotalLabel = "Model cost this match"`.
4. `CommanderTexts.Summary`: make the doctrine choice nullable, as in Design (The Commander Line), with its test in `CommanderTextsTests`.
5. New `StandingRows.cs`, with `Build(GameMap map, MatchView view, SeatId? viewer, ImmutableArray<StandingCommander> commanders)`:
   - It orders the rows and writes the status, the commander parts and the knockout runs, as in Design.
   - An AI seat with no matching `StandingCommander` has no commander line. This is the replay's "no commander object" case.
   - The doctrine comes from `seat.RevealedDoctrine`.
6. `MatchResultText`: add `ImmutableArray<StandingRow> Rows { get; init; } = []` and `string TotalCost { get; init; } = "$0.00"`, as init properties, so existing callers keep compiling.
7. `MatchResults.Build(GameMap map, MatchView view, SeatId? viewer, ImmutableArray<StandingCommander> commanders)` fills `Rows` from `StandingRows.Build`, but only when `view.Result` is not null (the reference builds standings only for a finished match). A view with no result keeps `Rows` empty and `TotalCost` at "$0.00". `TotalCost` is `StandingTexts.Dollars` of the sum of the commanders' finite costs. Update the existing callers: `PlayedMatch` can pass `[]` until phase 5, and the tests pass `[]`.
8. Tests in new `AgentWars.Presentation.Tests/Panels/StandingRowsTests.cs` and `StandingTextsTests.cs` (rule 03 names a test file after the type it covers; the formats, the dollars and the think time go in the second). Use the finished-view helper of `MatchResultsTests`: move it into a shared `Support` helper if both files need it. Port each `buildStandings` case of `standings.test.ts` that has a meaning here:
   - Four places, with the order, the statuses "Winner" and "Out, turn N", a revealed Random ("Random, drew Cautious"), "1 consultation", the thinking time, the costs and the total.
   - Shared first place with city hexes as the status.
   - A watched match: no " (you)".
   - "Knocked out by you", and "Knocked out by {Side}" with the seat's run.
   - A nickname in place of the home name.
   - A place that is null shows "–" and goes last.

   Add these cases of the port's own:
   - A built-in seat gives "Built-in commander 0 consultations 0:00 thinking $0.00".
   - A model-led seat with no revealed doctrine gives the summary without a doctrine.
   - A human row has no `CommanderLine`.
   - `Dollars(0.125)` gives "$0.13", `Dollars(double.NaN)` gives "$0.00", `Dollars(1.92)` gives "$1.92", and `Dollars(1e15)` gives "$1000000000000000.00" without throwing.
   - The total skips a NaN cost and still adds the others.
   - A view with no result gives no rows.
   - `ThinkTime` of 100 hours gives "100:00:00 thinking", and never casts the total seconds to `int`.

**Verify:** `dotnet build`, then `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~StandingRows|FullyQualifiedName~StandingTexts|FullyQualifiedName~MatchResults|FullyQualifiedName~CommanderTexts"`.

### Phase 5: Draw the Standings on the Result Screen

**Goal:** the new-game panel's result state shows the rows and the total of a live match.

1. `MatchCommanderSettings`:
   - Make the model label lookup of `SummaryOf` a public `ModelLabelOf(string modelId)`, and let `SummaryOf` call it.
   - Add `public string? EffortOf(SeatId seat)`, which gives the choice's effort, or null for a seat it doesn't know.
2. `MatchCommanders`: add `public ImmutableArray<StandingCommander> Standings()`. It first takes every waiting news item, with the same `TryReadNews` and `Take` loop that `Process` starts with (move that loop into a small private method that both call), because the final view can arrive in the frame before `Process` reads the last Ready. It then makes one entry for each card:
   - From the card: `CostUsd`, `Consultations` and `ThinkTime`.
   - `ModelLabel = card.Model is { } id ? _settings?.ModelLabelOf(id) ?? id : null`.
   - `Effort = card.Model is null ? null : _settings?.EffortOf(card.Seat)`.
   - `BuiltIn = card.Model is null`.
3. `PlayedMatch`: change only the build call to `MatchResults.Build(Start.Loaded.Map, view.View, player, _commanders?.Standings() ?? [])`.
4. New `AgentWars.Godot/Chrome/StandingsList.cs`, an internal static builder. `Build(MatchResultText result)` returns a `VBoxContainer` with:
   - The rows, 10 px apart. Each row is an `HBoxContainer` with 8 px between its columns (the reference's grid gap), aligned to the top:
     - A place label 20 px wide.
     - A `SeatBadge`.
     - A body `VBoxContainer` with:
       - The title, an `HBoxContainer` with the name in `ChromeTheme.SemiBold`, an expanding spacer, and the muted status.
       - The muted 12 px commander line, autowrapped.
       - The muted 12 px knockout line, built with `FlagWords.Flow()`, `AddWords` and `AddSide`.
   - The total row: muted 12 px, label left, cost right, 12 px above.

   Take colors from `ChromeColors` and `LobbyParts.Muted`. Never hard-code a color. Give the name label room to wrap or clip, so a long nickname can't push the status out of the panel.

   Set `MouseFilter = Ignore` on every control the builder makes, the `FlagWords` flows included. The replay's result panel lies over the map and must let the map pan under it. In the lobby this changes nothing, because the rows hold nothing to click.
5. `LobbyResult.Build`: after the result line, add `StandingsList.Build(result)` when `result.Rows` is not empty. Give the result line the reference's margins: 8 px above and 12 px below.
6. Docs, in the same change:
   - `doc/ux/new-game-dialog.md`:
     - Rewrite the Result state bullets with the rows and the total, as in Design.
     - Remove "The result state is the simple one" from Not Built Yet.
     - Add these to Known Deviations, each with its reason: the numbered flag in place of the dot (style guide), "Built-in commander" (the user's decision), and the zero-cost failure counting (the commanders' status board counts from status changes).
     - Add `StandingRows`, `StandingTexts`, `StandingCommander` and `StandingsList` to Code Entry Points.
   - `doc/ux/modes-and-transitions.md`, Match Over: one sentence saying that the Result section lists every seat and the model cost.
   - `doc/devleopment-plan-godot-v2.md`: in the G4.3 row, say the full end-of-match screen is built and that the replay of the port's own matches and the save and load screens remain. Also fix the four lines that say the standings or the seat rows are still to come (search the file for "standings" and "seat rows", around the G4.6 section: "To G4.3: the standings under the result", the simple end-of-match screen and "What it leaves out" lines, and "The seat rows and Model cost this match"). Change only those sentences, because the other branch edits this file.
   - The status sentence in `AGENTS.md` and `README.md`, if they say only "its result": one short change, because the other branch shares these lines.

**Verify:** `dotnet build`, then the Phase 4 filter again. There is no automated Godot test. The final stage runs `python tools/check_scene.py`.

### Phase 6: Standings in an Electron Recording's Replay

This phase is late and stands alone. Phases 1 to 5 can land without it.

**Goal:** on the last turn of a finished recording, the replay's result panel also shows the rows and the total, read from the recording's seats.

1. `AgentWars.Core/Recordings/SnapshotJson.cs`:
   - Add `ConsultationCount`, `CostUsd`, `ThinkTimeMs` and `Commander` to `SnapshotSeatJson`, each as `JsonElement?` (see Design for why).
   - Each property's comment says what is read from it, and that nothing else of the commander is read.
2. New `AgentWars.Core/Recordings/RecordedCommander.cs`:
   - `public sealed record RecordedCommander(SeatId Seat, string? ModelId, string? Effort, double CostUsd, int Consultations, TimeSpan ThinkTime)`.
   - An internal static `RecordedCommanders` (its own file if `RecordedCommander.cs` would hold two types against the repository's habit) with:
     - `Read(RecordingNames names)`, which walks `names.Seats` and applies the missing-field rules of Design. It returns entries only for AI seats whose `commander` is a JSON object, in seat order. It never throws for these fields. A blank model ID or effort becomes null.
     - The small readers that `SnapshotViews` shares: one that gives a string member of the commander object or null, and `TryDoctrine(SnapshotSeatJson seat)`, which gives a `SeatDoctrine` or null.
   - `TryDoctrine` reads both texts through `StoredText.ParseDoctrineChoice` and `ParseDoctrine`, and gives null when either is missing or unknown, by catching only `MatchStorageException`.
3. `MatchRecording`: add `public ImmutableArray<RecordedCommander> Commanders { get; }`. Read it in `Open` from the last snapshot, next to `RecordingCharts`, with the same `RecordingNames.From(snapshot.Seats)` (build it once and pass it to both). Pass it through the private constructor.
4. `SnapshotViews`:
   - In `Seats`, set `RevealedDoctrine` from `RecordedCommanders.TryDoctrine` when the snapshot is over. Pass `over` in, and compute it before `Seats` is called.
   - In `Build`, count city hexes for a finished match, as in Design.
5. Presentation: add `StandingCommander.From(RecordedCommander)`, either as a static method on `StandingCommander` or in a new `ReplayStandings.cs`. It maps `ModelId` to `ModelLabel` and `Effort` to `Effort`, with `BuiltIn = false`, so a missing model reads "No model · standing orders only".
6. `ReplayScreen.ShowFrame`: when the result shows, build `MatchResults.Build(map, frame.View, viewer, [.. Opened.Recording.Commanders.Select(StandingCommander.From)])`, and pass it to `ReplayResultPanel.Present` together with the existing `MatchOverText`.
7. `ReplayResultPanel`:
   - Keep "Match over" and the `MatchOverLine`.
   - Below them, add the muted date line, the result line (a `FlagWords` flow, as in `LobbyResult`) and `StandingsList.Build(result)`.
   - `ShowFrame` runs on every step, back and forth. Keep these new controls in one container of their own, and free its old children (`QueueFree`) before adding new ones each time `Present` runs, and when it hides the panel, so rows never pile up.
   - Put the shared part of the result line's flow in one helper that `LobbyResult` and the panel both call, rather than copying the loop.
   - Give the body a fixed width of 408 px, so that its labels wrap.
   - The panel stays `MouseFilter = Ignore`, so the map still pans under it.
   - If a 6-seat result is taller than the window under the top bar, note it in your report, and don't add a scroll container. The try stage checks it.
8. Tests:
   - A new `AgentWars.Core.Tests/Recordings/RecordedCommandersTests.cs` (`MatchRecordingTests.cs` already has 397 lines), with `SnapshotFactory` extended by optional commander fields and `RecordingBuilder` writing the file:
     - A finished recording with full fields gives the commanders with cost, count, thinking time, model and effort, and the drawn doctrine in the last view.
     - A recording without these fields opens. It gives no commanders, every `RevealedDoctrine` is null, and its views are unchanged otherwise.
     - Negative numbers, numbers written as text, a fractional or too large count, a huge `thinkTimeMs` such as `1e300`, a `commander` that is a string, and a model ID that is a number all open the recording, as 0 or as missing.
     - An unknown doctrine text gives a null doctrine.
     - A running (not over) recording reveals no doctrine.
     - A finished Deathmatch recording has city counts in its last view.
   - `AgentWars.Presentation.Tests/Panels/StandingRowsTests.cs`: a recorded seat with no model reads "No model · standing orders only 0 consultations 0:00 thinking $0.00".
   - Run the existing recording and replay tests, which must stay green after the city-count change.
9. Docs, in the same change:
   - `doc/ux/replay-panel.md`:
     - The result bullet: the panel now holds the date, the result line, the rows and the total.
     - Replace the deviation "A smaller result … The standings come with G4.3" with the remaining difference: one small panel instead of the whole results screen.
     - Add the rules for missing fields.
   - `doc/match-statistics.md`, What Is Read From a Recording, or `reference/README.md` if it lists what the reader takes: the seat's cost, consultation count, thinking time, model ID, effort and doctrine are read, and never a key flag, prompt, reply, message or path.

**Verify:** `dotnet build`, then:

- `dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Recording|FullyQualifiedName~RecordedReplay|FullyQualifiedName~RecordedCommanders"`. `SampleRecordingTests` fails on a second run into the same folder. That is a known failure (`.spec/known-test-failures.md`), so compare against it.
- `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~StandingRows|FullyQualifiedName~Replay"`.

---

## After the Phases

- **Each phase is one commit** when the run allows commits. Stage the decisions log with every commit, as the run's preamble says.
- **The try stage** plays a short match to its end with `match=western_europe sides=3` and `matches=` a scratch folder.
  - Getting there: Settings, Match tab, set a turn limit equal to the current turn. Or play until a side is knocked out.
  - It checks the standings on the result screen beside the Electron game's.
  - It opens a finished sample recording with `recording=` on its last turn, to see the replay's standings.
  - The sample recordings come from `SampleRecordingTests`, with `AGENT_WARS_SAMPLE_RECORDINGS` set to a fresh scratch folder. They hold no commander fields, so they show no commander lines. That is expected.
  - It also tries an observed match (`observe=on`) to its end, because the observer's result comes from the every-side view.
- **The final review stage** runs every suite and the Godot load check. When `AGENT_WARS_RECORDING_FOG_OFF` or `AGENT_WARS_RECORDING_FOG_ON` is set on the machine, it also runs `WholeRecordingTests`, which are the only tests that read real commander fields. It never prints what they hold.
