# Execution Plan: Faster Multi-Hex Build Edits, the Build Tab's Footer and Trimmed Option Forms

This plan builds the six items of [2026-12-25-build-feature-changes.md](2026-12-25-build-feature-changes.md):

- A tool that times a build edit of 40 hexes.
- The client shows only the newest of a run of waiting views.
- Each hex gets only the build entries it can build.
- The edits of many hexes go to the host in one request.
- The Build tab's two buttons sit in equal columns and show counts.
- The Settings Match tab and the Game Options popover lose the empty margin at their right edge.

Read the decisions log first: [2026-12-25-feature-ux-gaps-5-decisions.md](2026-12-25-feature-ux-gaps-5-decisions.md). Its **User** rows bind you. The **Agent** rows are the planner's calls, and the phases follow them. When you make a call of your own, add a row as your run's prompt says.

The phases run in the order of the table. Each one ends at a state that builds, passes its targeted tests, updates its documents and can be committed on its own. Commit only when your run's prompt allows it (rule 11).

| Phase | What it delivers | Needs |
|---|---|---|
| 1 | A sample match with 40 build hexes, and the rules of the `buildtime=` option and its report | None |
| 2 | The client's timing trial, and the numbers before any fix | 1 |
| 3 | The client skips a waiting view that a newer one replaces | 2 |
| 4 | Each hex gets only the entries it can build | None |
| 5 | The host takes a batch of build edits in one request | 4 |
| 6 | The client and the scripted players send batches | 3, 5 |
| 7 | The Build tab's buttons in two equal columns | None |
| 8 | The counts on the Build tab's buttons | 7 |
| 9 | The Settings Match tab and Game Options without the right margin | None |

Phase 4 comes before the batch. The change list puts it last, but its own note says to build it before or with the batch, so that a batch never has to refuse an entry that some hexes can't build. The decisions log records this.

## Before You Start

### Read These

1. `AGENTS.md` and every rule in `.cursor/rules/`. These rules matter most in this plan:
   - **02:** logging. Each new host path logs one Debug line when it answers a request, as `SeatRequests` does.
   - **04:** orienting comments. Every new type and member gets Purpose, When to use, Expected outcome and Exceptions, as the code around it does.
   - **09:** 600 lines is desirable and 1000 is the limit. Count the file before you edit it. These files are at or near 600 lines, so add no net line to them, or move code out into a new small type as the phase says:
     - `GameClient.cs` (600)
     - `BuildHost.cs` (593)
     - `PlayedMatch.cs` (591)
     - `ConsoleFrame.cs` (583)
     - `SeatClient.cs` (572)
     - `MapLaunchOptions.cs` (570)
     - `MatchChrome.cs` (559)
   - **10:** at most 6 parameters. A positional record's parameters count. A record with more than 6 members uses `required` `init` properties.
   - **11:** no commits unless your run's prompt allows them.
   - **12:** no plan labels (phase numbers, run numbers, decision numbers) in code, `doc/`, the decisions log or commit messages.
   - **13, 14** and `doc/naming-conventions.md`; **16** for Markdown; **17** for Godot C#.
2. The design rules in `doc/architecture-v1.md`. The host checks every request. The Godot project holds no rules: every number and decision that can live in `AgentWars.Presentation` lives there, with tests.
3. `doc/ux-specification.md`, The Interface Matches the Reference. Read the reference at tag `v3.10.3` only, with `git -C ../agent-wars-public show v3.10.3:<path>`. Never read its working tree, and never edit it.
4. The element documents that each phase names. Each phase updates the documents it makes wrong, in the same change.

### What the Planner Found

Check each claim again before you build on it.

- **The waiting views.** `MatchUpdateReader.Handle` makes a `PlaybackRunner.PendingView` for each `ViewArrived` and queues it through `BattleHost` (`sinks.Battles.Queue`). `BattleHost` either holds it in `BattleHolds` while a battle is on, or releases it to `PlaybackRunner.Enqueue`. `PlaybackRunner.Process` dequeues every waiting view in one loop and shows each one through `PlayedMatch.ShowView`. `ShowView` redraws the map, the reports, the commanders, the players, the messages, chat, the Build and Forces tabs and the charts. Every one of their `OnView` methods reads the whole view, so a newer view of the same turn and viewer carries everything that an older plain view had. Messages are sent apart from views (`MatchView.Diplomacy`'s comment says so).
- **Births and reports are snapshots.** A `SeatViewUpdate`'s `Births` holds one record for every unit in the view (`SessionBroadcast.SeatView`, `BirthLedger.For`), so it is never empty for a seat that has units. An observer's `Reports` is every seat's last report (`SessionBroadcast.ReportsFor`), the same in every view of a turn. Neither is something that only one view brings, so the skip rule doesn't test them. `HeldFacts.IsPlain` does test them, which is why `HeldViews` rarely merges; leave it alone.
- **The AI seat's commit sends a view.** A settled consultation commits the AI seat and calls `_cycle.SendViews()` (`HostSession`, the `ConsultationSettled` case), and scripted seats consult whether planning is on or off (`AiConsultations`). `IMatchSession.CommandersWait` is always false with scripted seats, so it doesn't tell the trial that the AI has committed. The seat statuses of the last shown view do: `SeatStatus.Phase` is `SeatPhase.Ready` once a seat has committed.
- **The line limit.** The socket transport refuses a line over `SocketLimits.MaxLineBytes` (1 MiB) in either direction, and `SeatClient.SendAsync` swallows the failure as a closed connection, so a request that is too long vanishes. A batch must stay under it.
- **The scripted players' edits.** `ScriptedPlay.Plan` makes at most one edit a turn, a `KeepBuildingEdit`, so a rule that batches only runs of two would never send a batch from a scripted player or a two-process test.
- **There are two scripted players.** `ScriptedPlayer` plays over a raw transport: the in-process seats of `local` and `host`, and the session tests. `ScriptedClientPlayer` plays over a `RemoteConnection`: the console's `join`, so the joiners of the two-process tests. Each has its own loop that sends one `EditRequest` for each edit, so both must change.
- **The battle rule already exists.** `AgentWars.Presentation/Battles/HeldViews.cs` replaces a plain held view with a newer one of the same turn and viewer. Its `HeldFacts.IsPlain` means: no playback, no reports, no births. Leave `HeldViews` and `BattleHolds` alone, as the change list says. The new rule is a separate type with its own tests.
- **The multi-hex edits.** `BuildHost.SeedTemplate`, `BuildHost.Change` and `BuildHost.SendAll` raise one `EditChosen` for each hex. `MatchChrome` forwards it to `ChromeEvents.RaiseEdit`, and `PlayedMatch` sends it with `_session.Edit`. That reaches `SeatRequestSession.Edit` and then `SeatClient.EditAsync`, which sends `EditRequest`. The same path serves solo play, a hosted game and a joined one.
- **The host's answer.** `SessionRequests.Handle` sends an accepted edit's seat a full `SeatView`. A refused edit gets a `RequestRejected`, and also a view when the state changed (a queue edit that kept some entries). `SeatRequests.Edit` calls `match.ApplyEdit` and then `keeper.Changed`.
- **Skipped entries.** `BuildQueueEdits.SetQueue` keeps the entries that a hex can build and reports the rest. `SeatEdits` turns the first skip into the refusal text, and the client toasts it (`MatchUpdateReader`, `RequestRefused`). At a seaport without sea access, the ships already queued take the place of the first refused naval row.
- **The reference.** `executeApplyBuildQueueTemplateToHexes` (`src/main/gameActions/buildQueue.ts`) writes each hex separately and keeps going past a failed hex. It skips unavailable types silently (`buildQueueMultiPopup.ts`: "including a silent eligibility skip"), and gives a hex that can build none of the rows an empty queue. Its `filterTemplateForBuildHex` (`buildQueueMultiSelect.ts`) is the same filter as the one in Phase 4.
- **Edit Selected.** `BuildTabHost.OnEditSelected` takes the selection (`TakeSelected` clears the tab's own), starts the camera glide (`_map.FocusOn`) and calls `BuildHost.OpenListed`. The edits leave only when the glide has settled, from `BuildHost.OpenWhenSettled` through `SeedTemplate`. So the time from the press includes the glide, and the time from the first edit doesn't.
- **The console's tabs.** `ConsoleFrame` has no general method that opens a tab. Its only one is `OpenPlayers()`.
- **The Build tab's footer.** It is built in `BuildTab._Ready`: an `HBoxContainer` with `_editSelected`, an expanding spacer and `_selectAll`. `BuildTab.Show` sets `Disabled` from `BuildTabState.CanEditSelected` (and playback) and from `CanSelectAll`. `ButtonFloor` only ever raises a button's `CustomMinimumSize` to 30 px. It never lowers it.
- **The option forms.** `MatchOptionsPage.Rebuild` puts a `FormColumns { PairsPerRow = 2, RowGap = 6f, Rules = FormLayoutRules.NarrowLists }` inside a `FormScroll`. `FormScroll` always reserves its 8 px gap and the scroll bar's width at the right (`NeededWidth`, the `margin_right` of its pad), even when nothing scrolls. `SettingsDialog` sets a 440 px floor on its panel. `GameOptionsPopover` uses a `FormColumns { PairsPerRow = 2, Rules = FormLayoutRules.NarrowLists }` and a 400 px floor (`PopoverWidth`). The lobby uses the same popover (`panel=lobby-options`). Self-labelled checks go through `FormColumns.AddSelfLabelled`, and `FormCheckColumns.Solve` places their two columns.
- **The protocol number.** `SignInProtocol.Number` is 2. Its comment says to raise it whenever a message is added. `doc/architecture-v1.md` (the `greeting` row) and `doc/multiplayer-v1.md` (The versions and the map) state the number.
- **Other form scrolls.** `NetworkSetupColumn` also uses a `FormScroll`, made with `fillsParent: true`.

### Commands

Run these from the repository root in PowerShell:

```powershell
$env:GODOT_PATH = [Environment]::GetEnvironmentVariable('GODOT_PATH', 'User')
Remove-Item Env:AGENT_WARS_OPENROUTER_KEY -ErrorAction SilentlyContinue
dotnet build
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~<name>"
dotnet test AgentWars.Host.Tests --filter "FullyQualifiedName~<name>&Category!=TwoProcess"
dotnet test AgentWars.Guardrails.Tests
python tools/check_scene.py
```

- **Build.** `dotnet build` builds the whole solution, the Godot project included. It must end with no warnings. Confirm that it succeeded before you trust a test command.
- **A locked test program.** If a test program fails to copy with MSB3021, build and test that project with `-p:BaseOutputPath=bin/alt/`.
- **Targeted tests only.** Each phase names its tests. Run no full suite, no `TwoProcess` test, no baseline and no smoke test. The final review stage runs everything.
- **Guardrails.** Run `dotnet test AgentWars.Guardrails.Tests` in every phase that adds a file. It checks names, comments, uid files, line endings and notices.
- **The scene check.** Run `python tools/check_scene.py` in every phase that changes `AgentWars.Godot`. It sets scratch user folders by itself.
- **A new `.cs` file under `AgentWars.Godot`** needs its `.cs.uid`:
  1. Build.
  2. Run `& $env:GODOT_PATH --headless --path AgentWars.Godot --import` with `APPDATA` and `LOCALAPPDATA` set to new folders under your scratch folder.
  3. Keep the new `.cs.uid`.
  4. Undo Godot's rewrites with `git checkout -- AgentWars.Godot/Assets`.
- **Known failures.** Tests that already fail on main are listed in `.spec/known-test-failures.md`.
- **Line endings.** Keep each file's line endings. No tracked text file may use CR line endings alone.
- **Scratch folders.** Every client run sets `APPDATA` and `LOCALAPPDATA` to a new pair of folders under your scratch folder. Never use the user's own profile, match files, a model or a key, and never use the godot-run or godot-scene MCP servers, which run on the user's real profile. Stop only the programs you started, by their ID, and wait for each to end before you report.

### How to Test Godot Code

Godot types can't be unit tested here. Put every number and decision in a Presentation type (which view to skip, which entries a hex gets, a label, a width, a wrap width) and test that. The Godot class only applies what the Presentation type says.

### Pictures

Some phases check a layout with pictures saved into your scratch folder, never into `doc/media`. Take only the pictures the phase names, a "before" picture once and an "after" picture once for each round of fixes. A run that fails is reported with its output. Don't retry it in a loop. The `panel=` names are in AGENTS.md (Running the Map). Pass `--resolution 1920x1080` before `--`:

```powershell
$env:APPDATA = "$SCRATCH\appdata-1"; $env:LOCALAPPDATA = "$SCRATCH\local-1"
& $env:GODOT_PATH --resolution 1920x1080 --path AgentWars.Godot -- match=western_europe sides=3 battles=off panel=settings-match screenshot=$SCRATCH\settings-match.png
```

### The Numbers

Phases 2, 3 and 6 time the 40-hex edit with the trial of Phase 2 and write the numbers into **Measurements** at the end of this plan. Name each row by its stage ("before any fix", "after the client skips views", "after the batch"), never by a phase number, because the table may be copied into the pull request.

### Do Not Touch

- The rules of the game. `BuildQueueEdits`, `SeatEdits` and the rest of `AgentWars.Core` keep their behavior.
- `HeldViews`, `BattleHolds` and the battle hold of views.
- The match file format.
- The reference clone, `reference/`, `F:\Data`, and anything in the user's Documents folder.

---

## Phase 1: The Sample Match and the Rules of the Timing Option

Nothing in the client changes yet. This phase writes a sample file and the Presentation rules of the new launch option and its report.

### The Sample Match

Add `AgentWars.Host.Tests/Sessions/SampleBuildMatchTests.cs`, modelled on `SampleOrderMatchTests`:

- The variable is `AGENT_WARS_SAMPLE_BUILDS`. Without it the test is skipped with `Assert.SkipUnless`, as there.
- The map is `global`, loaded with `GameMapLoader.Load(PackFolder.Root(), "global")` inside the test. `MapFixture` loads only Western Europe. The change list says the cost matters most on the big maps.
- The seats are `SessionTestHarness.SeatsFor("HA")`: seat 1 a person, seat 2 a scripted AI. Fog of war is off, so every hex counts as explored (`BuildMarkers.IsBuildHex` needs `IsExplored`).
- Seat 1 ends up with exactly 40 build hexes: hexes it controls with `state.Infrastructure[hex].UrbanCells > 0`, which is the rule of `BuildMarkers.IsBuildHex` with fog off. The urban hexes it already holds at the start count. Add to `state.Control` the first further urban hexes in `HexCell` order that no seat controls and that are not `HexRole.NeutralBorder`, until there are 40. Take nothing away from seat 1 or seat 2, so neither side's home changes. Assert that all 40 can build `QueueItem.Infantry`, and that at least one can build `QueueItem.Armor` and at least one can't, by `BuildRules.AvailableItems`, so the selection is mixed. A check of the global map with seed 1 found 20 urban hexes held at the start, 237 more to take from, and 33 of the 40 able to build armor. If the global map can't give these, report it and stop.
- Each of the 40 hexes gets the queue `[new QueueEntry(QueueItem.Infantry, 2)]` with `state.WithProduction`.
- The file is `build-forty.sqlite`, written with `MatchDatabase` and copied as in `SampleOrderMatchTests`.
- The test reads the file back and asserts that seat 1 controls the 40 hexes. Use the reading code that the other sample tests or `MatchDatabase` already have. Don't write a new reader.

### The Launch Option

The option is `buildtime=<file>`. It needs `load=`, takes `screenshot=`, and is a problem with `match`, `map`, `select`, `battle`, `busy`, `measure`, `recording`, `join`, `host`, `panel` and `docshot`. A problem is reported and the option is ignored, as `busy` without `measure` is.

1. Add `AgentWars.Presentation/Map/BuildTimeLaunch.cs`, a static class that holds the clash list and one method, `Check`. `Check` takes the given option names and the parsed options, and gives the options with `BuildTime` cleared plus the problem texts. Follow the way `MapLaunchOptions` reports the problems of `busy` (around line 396), and the shape of `LaunchPanels.Check` and `DocShots.Check`, which it already calls. Its `Clashes` helper is private, so `BuildTimeLaunch` writes the same one-line `Where(given.Contains)`.
2. In `MapLaunchOptions` add only:
   - the property `public string? BuildTime { get; init; }`, with its orienting comment;
   - the `case "buildtime" when value.Length > 0:` line of the parser;
   - one call to `BuildTimeLaunch.Check` where the other checks run.

   The file must stay under 600 lines. If it would pass that, move the existing clash arrays (`ProofOnly`, `MatchClashes`, `RecordingClashes`, `LoadClashes`) into a new `LaunchClashes` static class first.
3. Tests in `AgentWars.Presentation.Tests` (add them to the file that tests the other options of `MapLaunchOptions`, or to a new `BuildTimeLaunchTests.cs` if that file is near 600 lines):
   - `buildtime=` with `load=` is kept, with no problem.
   - Without `load=` it is a problem and is cleared.
   - Each clash gives a problem and clears it (a `[Theory]` over the names).
   - With `screenshot=` both are kept.

### The Report

Add `AgentWars.Presentation/Build/BuildTimeReport.cs`:

- `public sealed record BuildTimeRun` with `required` `init` properties:
  - `PressToLastViewMs` (double): the time from the press of Edit Selected to the start of the frame after the one on which the last answering view was shown, so that frame's layout and drawing count. It includes the camera glide.
  - `FirstEditToLastViewMs` (double): the same, from the moment the first edit was raised. It leaves the glide out.
  - `Edits` (int): the edits raised in the run.
  - `Requests` (int): the requests that carried them.
  - `ViewsShown` (int) and `ViewsSkipped` (int).
- `public sealed record BuildTimeReport(ImmutableArray<BuildTimeRun> Runs, string? Refusal)` with:
  - `MedianPressToLastViewMs` and `MedianFirstEditToLastViewMs`. For an even count, the median is the mean of the two middle values. With no runs it is 0.
  - `public string ToJson()`: `System.Text.Json` with camel-case names, indented, `\n` line endings, invariant culture, holding the runs, both medians and `refusal`.
- The number of runs is `public const int RunCount = 5;` on `BuildTimeReport`.

Tests, `AgentWars.Presentation.Tests/Build/BuildTimeReportTests.cs`: the median of an odd and an even count, and of no runs; the JSON has the field names `runs`, `medianPressToLastViewMs`, `medianFirstEditToLastViewMs` and `refusal`, has no `\r`, and writes `12.5` with a dot.

### Documents

- `AGENTS.md`, under Running the Map: a `buildtime` row in the options table. Say what the option does, that it needs `load=` and a window, what it writes, that it exits with 0 and with 1, the clashes, and that `screenshot=` saves the Build tab's footer after the last run. Under Playing a Match in the Client, beside the other sample files: a paragraph on `AGENT_WARS_SAMPLE_BUILDS` and `build-forty.sqlite`, with the commands:

  ```powershell
  $env:AGENT_WARS_SAMPLE_BUILDS = "$SCRATCH/builds"
  dotnet test AgentWars.Host.Tests --filter "FullyQualifiedName~SampleBuildMatchTests"
  & $env:GODOT_PATH --resolution 1920x1080 --path AgentWars.Godot -- load=$SCRATCH/builds/build-forty.sqlite matches=$SCRATCH/matches buildtime=$SCRATCH/build-time.json
  ```

  Phase 2 builds what the row describes. Write the row now and check it again in Phase 2.

**Tests:** the new Presentation tests; `SampleBuildMatchTests` with `AGENT_WARS_SAMPLE_BUILDS` set to a new scratch folder (it must pass and write the file), and once without the variable (skipped); Guardrails.

---

## Phase 2: The Timing Trial, and the Numbers Before Any Fix

The client gets the trial, and the first numbers are taken on code that has no fix yet.

### Counters

1. `PlaybackRunner`: add `public int Shown { get; private set; }`, raised by 1 in `Show`, and `public PendingView? LastShown { get; private set; }`, set in `Show`. Phase 3 adds `Skipped`. For now add `public int Skipped => 0;` with a comment that the skip rule sets it, so the trial compiles unchanged after Phase 3.
2. `ChromeEvents`: add `public int EditsRaised { get; private set; }` and `public int RequestsRaised { get; private set; }`. `RaiseEdit` raises both by 1. Phase 6 adds a batch event that raises `EditsRaised` by its count and `RequestsRaised` by the number of requests it makes.

### The Trial

Add `AgentWars.Godot/Play/BuildTimeTrial.cs`, an `internal sealed partial class BuildTimeTrial : Node`. Give it everything it uses through one parameter record, `BuildTimeTrialParts`, with `required` `init` properties: the `PlayedMatch`, the file, the optional screenshot file, and `Func<bool>`s for the facts below. Its `_Process` runs a small state machine:

1. **Wait.** It waits until all of these hold:
   - The match is drawn (`PlayedMatch.IsDrawn`).
   - The runner has shown at least one view and is not `Busy`.
   - No playback runs (`MatchChrome.Playing`).
   - Every AI seat in the last shown view's seat statuses (`Runner.LastShown.Seats`, `Kind == SeatKind.Ai`) has `Phase == SeatPhase.Ready`. The AI seat's commit sends a view of its own, so a run must not start before it. A model-led seat with planning off never gets there, and the wait limit below ends the trial.

   Until then it does nothing. If Select All can't be pressed once all of these hold, the trial ends with the refusal "No build hex is listed."
2. **Open the Build tab.** `ConsoleFrame` has no method that opens any tab, only `OpenPlayers()`. Replace it with `public void Open(ConsoleTab tab)`, the same body with the tab as a parameter and its comment widened, and change its one caller to `Open(ConsoleTab.Players)`. The file gains no line. The trial calls `Open(ConsoleTab.Build)` once. The edit is timed with the tab showing, as a player sees it.
3. **One run.** For each of `BuildTimeReport.RunCount` runs:
   1. Press Select All.
   2. On the next frame, note the counters (runner `Shown` and `Skipped`, `EditsRaised`, `RequestsRaised`), start a `Stopwatch`, and press Edit Selected.
   3. Note the time when the first edit is raised. Read it in a handler of `ChromeEvents.EditChosen` (and, from Phase 6, `EditsChosen`) that the trial adds and removes, not by polling, so the stamp isn't a frame late.
   4. The condition holds on the first frame when all of these hold:
      - The build popup is open (`BuildHost.IsOpen`).
      - At least one edit was raised.
      - The views counted since the press (`Shown` plus `Skipped`) are at least the requests raised since the press.
      - The runner is not `Busy`.
   5. On the next frame, stop the `Stopwatch` and record a `BuildTimeRun`.

   The host answers every accepted or partly applied request with exactly one view, which is what the count relies on. A request refused whole with no change gets no view, so with the sample, where every hex can build infantry, none is refused. The AI seat has committed by step 1, so no other view arrives.
4. **Press the buttons as the player does.** Add `internal bool PressSelectAll()` and `internal bool PressEditSelected()` to `BuildTab`. Each emits its button's `Pressed` signal only when the button is enabled, and says whether it did, so the trial goes through the same handlers as a click. A press that can't be made ends the trial with a refusal that names the button.
5. **The end.** It writes `BuildTimeReport.ToJson()` to the file and logs one Info line, "Build time written to {0}: {1} runs". Without `screenshot=` it exits with 0 through `ProgramExit.Quit`. With `screenshot=` it presses Select All once more and adds a `MapScreenshot` with that file and `IsReady = () => true`, which settles, saves the picture and quits with 0, as it does for every other picture.
   - `GameClient` adds its own `MapScreenshot` at start whenever `screenshot=` is given, which would save the first drawn frame and quit before the trial ends. Add `&& _options.BuildTime is null` to that `if` (around line 246), in the same line.
6. **A hang.** A run that hasn't ended after 120 seconds, or a wait that lasts longer than 300 seconds, ends the trial with a refusal that names the step. It writes the report with the runs it has and exits with 1. These limits only catch a hang. Don't shorten them.
   - A match that fails to load never adds the trial, so the window stays on the error, as with `measure=`. Run the trial with a command timeout of several minutes, and if it times out, stop the program you started by its ID and report its output. The `buildtime` row in `AGENTS.md` says this.

### Wiring

- `PlayedMatch` (591 lines) gets two one-line properties, each with a one-line `/// <summary>` as the properties at the top of the class have: `internal MatchChrome? Chrome => _chrome;` and `internal PlaybackRunner? Runner => _runner;`. That is four lines, and Phase 6 adds one more, which keeps the file under 600. The trial reads the Build tab, the console, the build host and the events through `Chrome`, and the counters and the last shown view through `Runner`.
- `GameClient` (600 lines) adds no net line. Move the two option blocks at the end of `ShowMatch` (the battles-screenshot `AutoAdvance` and the `measure` block) into a new static class `AgentWars.Godot/Play/MatchLaunchTools.cs` with one method `Attach(GameClient client, PlayedMatch played, Started started, MapLaunchOptions options)`. Add the `buildtime` case there: `client.AddChild(new BuildTimeTrial { ... })`. `ShowMatch` calls `MatchLaunchTools.Attach(this, played, started, _options)`.
- Where `Main.cs` and `GameClient` treat `options.Measure` as a reason for a standard window and no saved window mode (search `Measure is null`), treat `BuildTime` the same.
- With `buildtime=`, the client answers every battle offer with Ignore, as `measure=` does. Search `Options.Measure is null` in `PlayedMatch` (the `OfferOn` line) and add `&& Options.BuildTime is null` in the same expression.

### The Numbers Before Any Fix

1. Write the sample with Phase 1's test into a scratch folder.
2. Run the trial three times with the command from Phase 1, each with fresh `APPDATA`, `LOCALAPPDATA` and `matches=` folders.
3. Write the three medians into **Measurements** as "before any fix". Expect 40 edits, 40 requests and 0 skipped views in each run.
4. Keep the JSON files in your scratch folder and name them in your report.

### Documents

- Check the `buildtime` row and paragraph of Phase 1 against what you built, and fix them.
- `doc/architecture-v1.md`: if it lists the client's measuring tools (search `measure=` and `measure_busy_map`), add one sentence for the trial.

**Tests:** build, the Phase 1 tests again, the tests of the console's tabs if any call `OpenPlayers` (search the test projects; there should be none, because `ConsoleFrame` is a Godot type), `python tools/check_scene.py`, Guardrails, and the three trial runs above. If the trial can't run because Godot or a window is missing, say so in your report, and don't report numbers.

---

## Phase 3: Skip a Waiting View That a Newer One Replaces

### Presentation

Add `AgentWars.Presentation/Playback/WaitingViews.cs`:

- `public sealed record WaitingViewFacts` with `required` `init` properties:
  - `Turn` (int)
  - `Viewer` (`SeatId?`)
  - `Observing` (bool)
  - `Phase` (`MatchPhase`)
  - `HasPlayback` (bool)
  - `HasMarks` (bool, for sight lines or lost hexes)
  - `IsResult` (bool)
- `public static class WaitingViews` with `public static bool CanSkip(WaitingViewFacts older, WaitingViewFacts newer)`. It is true only when all of these hold:
  - Both views have the same turn, viewer, observing state and phase.
  - The older view has no playback, no marks, and is not a result.
  - The newer view has no playback and is not a result.

  The orienting comment says why each condition is there: a playback must play from the board shown before it, so the view before a playback is shown too; marks start a playback and are shown once; a result ends the match; and a change of phase changes what the chrome offers. It also says why births and reports are not tested: every view carries the births of all its units and an observer's view every seat's last report, so a newer view of the same turn brings the same facts.
- Tests, `AgentWars.Presentation.Tests/Playback/WaitingViewsTests.cs`:
  - Two plain views of one turn and viewer: true.
  - One test for each condition, each flipping that one fact: false.

### Godot

`PlaybackRunner`:

- Replace the temporary `Skipped => 0` with a counter, `public int Skipped { get; private set; }`.
- Add `private static WaitingViewFacts Facts(PendingView view)`, read from the view:
  - `Turn` from `View.TurnNumber`, `Viewer` from `Viewer`, `Observing` from `Board.IsObserving`, `Phase` from `View.Phase`.
  - `HasPlayback`: `Playback is not null`.
  - `HasMarks`: `!Sights.IsDefaultOrEmpty || !LostHexes.IsDefaultOrEmpty`.
  - `IsResult`: `View.Result is not null`.
- In `Process`, inside the dequeue loop, before `Begin(pending)`: if `_waiting.TryPeek(out PendingView? next)` and `WaitingViews.CanSkip(Facts(pending), Facts(next))`, raise `Skipped` and `continue`. After the loop, if this frame skipped any, log one Debug line, "Skipped {0} waiting views of turn {1}".
- Update the class comment: a waiting view that a newer one of the same turn, viewer and phase replaces is not shown, and `BattleHolds` keeps its own rule. The views that `BattleHolds` releases at the end of a battle reach this queue like any other and meet the same rule, which loses nothing that the hold's own merge would keep.

### The Numbers After the Client Fix

Run the trial three times as in Phase 2. Write the medians and the shown and skipped counts into **Measurements** as "after the client skips views". Edits that reach the client over several frames aren't all merged, so expect some views to still be shown. Report what you see, not what you hoped for.

### Documents

- `doc/ux/resolution-playback.md` and `doc/architecture-v1.md`: find where they say each view is shown in order (search `queue`, `waits`, `PlaybackRunner`), and add the skip rule in one sentence each.
- `doc/ux/modes-and-transitions.md`: check it. Change it only if it says every view is shown.

**Tests:** `WaitingViewsTests`, `HeldViewsTests` (unchanged, must pass), build, `python tools/check_scene.py`, Guardrails, and the three trial runs.

---

## Phase 4: Send Each Hex Only the Entries It Can Build

### Presentation

In `MultiBuildChange`:

1. Add `public static ImmutableArray<QueueEntry> ForHex(GameMap map, MatchState state, HexCell hex, ImmutableArray<QueueEntry> template)`:
   - It keeps, in order, the entries whose item is in `BuildRules.AvailableItems(map, state, hex)`.
   - At a hex where `BuildRules.NavalBlockedBySeaAccess(map, state, hex)` holds and whose current queue (`state.Production`) has a `QueueItem.Naval` entry, it also keeps the template's naval entries where they stand. The host needs them there to keep the ships already queued (`BuildQueueEdits.SetQueue`). The orienting comment says that this one case still brings the host's "no sea access" refusal.
   - A hex that can build none of the entries gets an empty template, as the reference's `executeApplyBuildQueueTemplateToHexes` gives it.
2. Change `Apply` to `Apply(GameMap map, MatchState state, IEnumerable<HexCell> hexes, ImmutableArray<QueueEntry> template)`. It makes one `SetQueueEdit(hex, ForHex(map, state, hex, template))` for each hex, in order. Update its comment: each hex gets the entries it can build, and the host still checks every one.
3. Update the class comment (the sentence "The host skips the types that a hex cannot build").
4. `BuildHost`: its three calls of `Apply` pass `_map` and `_context.State`. `SeedTemplate` already checks both for null. `Change` must return early when `_map` or `_context` is null, in the same `if` it has, so the file gains no line.

Tests, a new `AgentWars.Presentation.Tests/Build/MultiBuildChangeTests.cs`, using the `MapFixture` and the start that `MultiBuildModelTests` uses:

- Find a controlled hex that can build armor and one that can't. A template `[Infantry 1, Armor 2]` gives the first both entries and the second only infantry.
- The order and the counts are kept.
- A hex that can build nothing gets an empty template.
- At a hex where naval is blocked by sea access and ships are queued, the naval rows stay. Without queued ships they go. If Western Europe has no such hex, build the state by setting `Infrastructure` and `Production` on a coastal hex, and say in the test comment how the hex was made.
- `Apply` gives one edit for each hex, in order.
- `MultiBuildModelTests` calls `Apply` with its old two arguments. Update that call in the same change.

### Documents

`doc/ux/multi-hex-build-popup.md`: the template written to each hex holds only the entries that hex can build, as the reference's filter does. A hex that can build none gets an empty queue. The host still checks every entry. Remove any sentence that says the host skips the unavailable types. Check `doc/ux/build-tab.md` for the same sentence.

**Tests:** `MultiBuildChangeTests`, `MultiBuildModelTests`, build, `python tools/check_scene.py`.

---

## Phase 5: The Host Takes a Batch of Build Edits

### The Message

1. Add `AgentWars.Host/Protocol/EditBatchRequest.cs`: `public sealed record EditBatchRequest(int TurnNumber, ImmutableArray<SeatEdit> Edits) : ClientMessage`, with:
   - `public const int MaxEdits = 4096;`
   - `public static bool Holds(SeatEdit? edit) => edit is SetQueueEdit or KeepBuildingEdit;`
   - A comment that says what a batch is for (the build queue and Keep building edits of many hexes at once), how the host answers it, and that it holds only those two kinds.
2. Register it in `ClientMessage`: `[JsonDerivedType(typeof(EditBatchRequest), "editBatch")]`.
3. Raise `SignInProtocol.Number` to 3, and add the batch to the sentence in its comment. Search the tests and `doc/` for the old number 2 (`SignInProtocol.Number`) and fix any place that states it.

### The Checks and the Answer

Each check is answered once for the whole batch, and refuses all of it with no change:

| Check | Refusal |
|---|---|
| The client observes | `ObserveRefused`, "An observer gives no orders." (the case that `EditRequest` has; extend it to `EditRequest or EditBatchRequest`) |
| A battle is busy | `BattleInProgress`, as for an edit (extend that case the same way) |
| No seat | `NoSeat`, by the existing `(_, null)` case |
| Stale turn | `StaleTurn`, "That is not the current turn." |
| The seat is Ready | `SeatReady`, "Withdraw your Ready before you edit." |
| No edits (a missing list too: test `IsDefaultOrEmpty` before `Length`), or more than `MaxEdits` | `InvalidEdit`, "A batch holds 1 to 4096 edits." |
| An edit that `EditBatchRequest.Holds` refuses | `InvalidEdit`, "A batch holds only build queue and Keep building edits." |
| An edit that `EditLimits.Refusal` refuses | `InvalidEdit`, with that text |

After the checks, the edits apply one by one, in order, best-effort, as the reference writes each hex separately:

- Each edit applies exactly as a single edit does. Move the two lines of `SeatRequests.Edit` that apply an edit and tell the keeper (`match.ApplyEdit` and `keeper.Changed`) into a private `ApplyOne(SeatId seat, SeatEdit edit)` that returns the refusal. `Edit` and the new `EditBatch` both call it.
- `EditBatch(SeatId seat, EditBatchRequest batch, TurnCommitments commitments)` returns null when every edit applied in full. Otherwise it returns one `RequestRejected(InvalidEdit, <the first refusal's text>)`.
- It logs one Debug line when it starts ("Answering a batch of {0} edits of {1}"), and one when some edits were refused ("{0} of {1} edits of the batch of {2} were refused").
- `SessionRequests.Handle`: add the case `(EditBatchRequest batch, { } seat) => _seats.EditBatch(seat, batch, commitments)` next to the `EditRequest` case. Treat an accepted batch like an accepted edit that is not a dismissal: one `SeatView` to its own seat (the `if` after the rejection block). A partly applied batch already gets the rejection and one view through the existing `!ReferenceEquals(before, _match.State)` branch. Update the comments of `Handle` and of the class.
- The session writes the match once for the request, as it does for every request (`KeepIfChanged`). Check that this holds, and change nothing there.

### Tests

- `AgentWars.Host.Tests/Protocol/MessageCodecTests.cs`: a round trip of a batch with one `SetQueueEdit` and one `KeepBuildingEdit`. If the file would pass 600 lines, put the test in a new `EditBatchCodecTests.cs`.
- A new `AgentWars.Host.Tests/Sessions/HostSessionEditBatchTests.cs`, built like `HostSessionEditTests`:
  - A batch of queue edits on three controlled hexes answers with exactly one seat view and no rejection, and the three queues are set.
  - A batch with a stale turn, from a Ready seat, empty, with no list at all (`default`), over the limit, with a null edit, with an assign-order edit, or with a queue over `EditLimits.MaxQueueEntries` is refused whole and changes nothing.
  - A batch of one `KeepBuildingEdit` answers with one view and sets Keep building, as the scripted players will send it every turn.
  - A batch whose second edit names a hex the seat doesn't control applies the first and third, and answers with one rejection (the second's text) and one view.
  - A batch from an observer is refused as `ObserveRefused`.
- A new `EditBatchLimitTests.cs`: `EditBatchRequest.MaxEdits` is at least the global map's hex count (load the map with `GameMapLoader.Load(PackFolder.Root(), "global")`). A regional map at resolution 3 can have more hexes than that, so the comment of `MaxEdits` must not claim that it covers every map. It says that a client splits a longer run into several batches (Phase 6).
- `SessionKeeperTests` or `PlanningBaseTests`: a batch accepted while the planning base exists reaches the base, as a single edit does (copy the closest existing test for `EditRequest`).

### Documents

- `doc/architecture-v1.md`:
  - The message table (around line 279): an `editBatch` row.
  - The protocol number (the `greeting` row, around line 274): 3, and why.
  - **Views** (around line 342): an accepted `editBatch` answers its own seat only.
  - The checks (around lines 349 and 350): `editBatch` with `edit`, and the batch rules above.
- `doc/multiplayer-v1.md`: the protocol number in The versions and the map (around line 196) becomes 3, with the batch as the reason. Search `edit` near the rules for what a seat may send, and add the batch where those are listed.

**Tests:** the new and changed Host tests, with `Category!=TwoProcess`; build; Guardrails.

---

## Phase 6: The Client and the Scripted Players Send Batches

### One Grouping Rule

Add `AgentWars.Host/Protocol/EditRequests.cs`, a static class with `public static ImmutableArray<ClientMessage> Group(int turnNumber, IEnumerable<SeatEdit> edits)`:

- It keeps the edits' order.
- Each run of one or more consecutive edits that `EditBatchRequest.Holds` becomes `EditBatchRequest`s. A run of one is a batch of one, so that the scripted players, which make at most one Keep building edit a turn, send batches in every session test and two-process test.
- A run is split so that each batch holds at most `EditBatchRequest.MaxEdits` edits and its weight stays at most `EditRequests.MaxBatchWeight` (8192), where an edit weighs 1 plus the entries of its queue. This keeps every batch well under the transport's line limit (`SocketLimits.MaxLineBytes`, 1 MiB), which a long template on many hexes would otherwise pass. An edit that weighs more than the budget on its own goes alone.
- Every other edit becomes an `EditRequest`.
- Only the multi-hex sends (`IMatchSession.Edits`) and the scripted players use it. A single edit of the single-hex popup, an order or the Build tab's Keep box still goes through `Edit` as an `EditRequest`.

Tests, `AgentWars.Host.Tests/Protocol/EditRequestsTests.cs`:

- A mixed list keeps its order, with the other kinds as `EditRequest`s between the batches.
- A single queue edit becomes a batch of one.
- 4097 queue edits become two batches.
- Queue edits whose entries pass the weight budget split there.
- The heaviest batch that `Group` can make (`MaxEdits` edits, or the weight budget filled with 100-entry queues of the longest item name, on 15-character hexes) encodes with `MessageCodec` to fewer than `SocketLimits.MaxLineBytes` bytes.
- An empty list gives nothing.

### The Client

1. `SeatClient`: add `public Task EditsAsync(int turnNumber, IReadOnlyList<SeatEdit> edits)`, which sends each message of `EditRequests.Group` in order. Keep the file under 600 lines.
2. `IMatchSession`: add `void Edits(int turnNumber, ImmutableArray<SeatEdit> edits);`, with an orienting comment. `SeatRequestSession` implements it as `Edit` does (`Act(client => client.EditsAsync(...))`).
3. `ChromeEvents`: add `event Action<ImmutableArray<SeatEdit>, int>? EditsChosen` and `RaiseEdits`, which raises `EditsRaised` by the count and `RequestsRaised` by the number of messages that `EditRequests.Group` makes of them. Use the same grouping, so the trial counts what is really sent.
4. `BuildHost`: add `public event Action<ImmutableArray<SeatEdit>, int>? EditsChosen;`. `SendAll` and `Change` raise it once with the whole list, in place of their loops. With the new event and its comment the file grows by a few lines. It must stay under 600, so count it, and if it would pass that, move `SeedTemplate`'s template rule into a small type. `MatchChrome` forwards it to `Events.RaiseEdits` in the line beside the `_builds.EditChosen` forward. `PlayedMatch` sends it with `_session?.Edits(turn, edits)` in the line beside the `EditChosen` one. A Keep building change for many hexes (`MultiBuildChange.Keep`) goes as one batch the same way.

### The Scripted Players

Change both scripted players:

- `ScriptedPlayer`: send the messages of `EditRequests.Group(lastPlannedTurn, plan.Edits)` in place of the loop of `EditRequest`s.
- `ScriptedClientPlayer.PlanAsync`: call `client.EditsAsync(view.TurnNumber, plan.Edits)` in place of the loop of `EditAsync`. This is the player that `join` runs.

The order of the edits stays the same, so the host's state after the plan is unchanged. Both players already ignore an `InvalidEdit` refusal and handle `BattleInProgress`, which a batch answers as an edit does. Check that `ResumablePlayer` in the test support still compiles, and leave it on single edits.

The scripted players' Keep building edit now goes as a batch of one every turn, so every session test that plays them through `SessionTestHarness`, `ScriptedClientPlayerTests` (over a real socket in one process), and the two-process tests (`TwoProcessMatchTests`, `TwoProcessJoinTests`) send batches. The two-process tests run only in the final review. Don't run them here. If one of them reads the host's log at Debug, add an assertion that a line "Answering a batch" appears; otherwise the match that finishes is the coverage, and say so in your report.

### The Numbers After the Batch

Run the trial three times. Write the medians into **Measurements** as "after the batch". Expect 40 edits, 1 request and 1 view in each run.

### Documents

- `doc/ux/multi-hex-build-popup.md`: a change to the template goes to the host as one request for all the selected hexes, and the host answers with one view. A refusal shows one toast.
- `doc/architecture-v1.md`: one sentence where the client's edits are described (search `EditChosen` or "sends each change"), and the scripted players' batches if their edits are described.

**Tests:** `EditRequestsTests`, the Phase 5 tests again, `HostSessionEditTests`, the tests that play scripted players (`AgentWars.Host.Tests --filter "FullyQualifiedName~HostSession&Category!=TwoProcess"`, which includes `HostSessionDropTests`), `ScriptedClientPlayerTests` and `LoggedPlayerTests`, build, `python tools/check_scene.py`, Guardrails, and the three trial runs.

---

## Phase 7: The Build Tab's Buttons in Two Equal Columns

### Presentation

Add `AgentWars.Presentation/Build/BuildTabFooter.cs` with `public static double SharedWidth(double first, double second)`. It gives the larger of the two natural widths, and never less than `ChromeMetrics.ButtonSide`. A NaN or negative input counts as 0. Phase 8 adds the labels to the same file.

Test, `AgentWars.Presentation.Tests/Build/BuildTabFooterTests.cs`: the wider of two; equal inputs; a small or NaN input gives the floor.

### Godot

In `BuildTab._Ready`, replace the footer:

- The footer is an `HBoxContainer` with separation 10.
- It has two `CenterContainer` columns, each `SizeFlagsHorizontal = SizeFlags.ExpandFill` with stretch ratio 1. The first holds Edit Selected and the second holds Select All. No spacer.
- Add `private void EqualizeButtons()`, called at the end of `Show` after the labels and the disabled states are set:
  1. Read each button's own natural width with `GetMinimumSize().X`. That leaves out `CustomMinimumSize`.
  2. Set both buttons' `CustomMinimumSize` to `new Vector2((float)BuildTabFooter.SharedWidth(a, b), button.CustomMinimumSize.Y)`, keeping the height that `ButtonFloor` gave.
- Update the class comment and the two buttons' comments (nothing stands "at its right edge" any more).

If the two columns aren't equal in the picture, because `HBoxContainer` doesn't split the room equally between two children of equal minimum width, set each column's `CustomMinimumSize.X` to half the footer's width in a `Resized` handler instead, and log the change as a decision.

### Check

Make the trial's picture of the footer with Phase 2's command plus `screenshot=$SCRATCH\footer.png`. The two buttons have the same width, and each is centered in its half of the tab.

### Documents

`doc/ux/build-tab.md`:

- **Footer** (line 24): two equal columns across the footer, Edit Selected centered in the left one and Select All in the right one, both as wide as the wider label.
- **Known Deviations**: the footer already has its entry, "The footer has Edit Selected and Select All", the owner's decision of December 24, 2026. Extend that entry: the two equal columns are the owner's request of December 25, 2026. Don't add a second entry.

**Tests:** `BuildTabFooterTests`, build, `python tools/check_scene.py`, Guardrails, and the picture.

---

## Phase 8: The Counts on the Build Tab's Buttons

### Presentation

1. `BuildTabState`:
   - Add `public int SelectAllCount(BuildTabModel model)`, the number of build-hex rows that the filter lists: the hexes that `SelectAll` would select.
   - Make `CanSelectAll` return `SelectAllCount(model) > 0`, so the label and the enabled state come from one count.
   - Add `public int EditSelectedCount => Selected.Length;`, the hexes that `TakeSelected` would hand over.
2. In `BuildTabFooter`, add `public sealed record BuildTabFooterLabels(string EditSelected, bool EditEnabled, string SelectAll, bool SelectAllEnabled)` and `public static BuildTabFooterLabels Of(BuildTabState state, BuildTabModel model, bool playing)`:
   - Edit Selected is enabled when `state.CanEditSelected(model) && !playing`, as `BuildTab.Show` decides it today, and Select All when `state.CanSelectAll(model)`.
   - An enabled button reads "Edit Selected (10)" or "Select All (30)", with the counts above.
   - A disabled button keeps its plain label, "Edit Selected" or "Select All".
   - Put the two plain words in constants on `BuildTabFooter`.
3. Tests in `BuildTabStateTests` and `BuildTabFooterTests`:
   - The count is the listed build hexes, not the hire-only ones.
   - The count follows the filter.
   - Both labels with counts.
   - Plain labels when disabled, during playback for Edit Selected, and when nothing is listed.
   - The label's count and the enabled state never disagree. Check it in a `[Theory]` over several states: the label has a count exactly when its button is enabled.

### Godot

`BuildTab.Show` takes the labels and the enabled states from `BuildTabFooter.Of` in place of its two `Disabled` lines, then calls `EqualizeButtons`. `BuildTabHost` keeps calling `CanSelectAll` and `CanEditSelected` as it does.

### Check

Make the footer picture again. Both buttons show their counts at the same width.

### Documents

`doc/ux/build-tab.md`:

- **Edit Selected** and **Select All**: the count in parentheses while enabled, and the plain label while disabled.
- **States**: the labels in each state.
- **Known Deviations**: the counts are the owner's request of December 25, 2026, in the same footer entry.

`doc/ux-specification.md`: the sentence about the footer's Select All (search `Select All`) says that each enabled button ends with its count of hexes.

**Tests:** `BuildTabStateTests`, `BuildTabFooterTests`, `BuildTabModelTests`, build, `python tools/check_scene.py`, and the picture.

---

## Phase 9: The Settings Match Tab and Game Options Without the Right Margin

The goals:

- The space between the rightmost control and the frame's inner edge equals the space at the left, within 2 px.
- Long check labels wrap, so that the form gets taller and not wider.
- Every control's top is level with the top of its label.

### Before

Take four pictures before you change anything, each with fresh folders:

- `panel=settings-match`, with `match=western_europe sides=3 battles=off`
- `panel=game-options`
- `panel=lobby-options`, with `host=on network=this-computer`
- `panel=settings-computer`

Open each picture and measure the left and right margins in pixels. Write the numbers in your report. Find which of the three causes below makes each margin, before you change any code.

### The Three Causes and Their Fixes

1. **The scroll's room.** `FormScroll` reserves its gap and the bar's width even when the form fits.
   - Add `AgentWars.Presentation/Forms/FormScrollRoom.cs` with `public static float RightRoom(float formHeight, float room, float barWidth, float gap)`. It gives `gap + barWidth` when the form is taller than the room, and 0 otherwise.
   - In `FormScroll.FitHeight`, set the pad's `margin_right` to the gap or 0 by that rule, and compute the needed width from the form's minimum width plus `RightRoom`, so that the bar's width counts only when the form scrolls.
   - This applies to the sized scrolls: the Match tab and This computer. Check the This computer picture again after the change.
   - A scroll made with `fillsParent: true` (`NetworkSetupColumn`) keeps its room as today. Its form takes the scroll's width, so its height depends on that room, and a rule that drops the room when the form fits could make it fit, widen, shorten and flip back.
   - Tests: `FormScrollRoomTests`.
2. **Long check labels.** Add `public bool WrapChecks { get; init; }` to `FormColumns`, off by default. Set it on in `MatchOptionsPage.Rebuild` and in `GameOptionsPopover`. When it is on:
   - The wrap widths come from a new Presentation rule. Add `public static (float First, float Second) WrapWidths(float boundary, float pairsWidth, float boxOverhead)` to `FormCheckColumns`. For the first column it gives `boundary - MinimumGap - boxOverhead`, and for the second `pairsWidth - boundary - boxOverhead`, each at least 60. `boundary` is the value `CheckColumnsOf` already computes, `pairsWidth` is `FormLayout.Width`, and `boxOverhead` is the check's width minus the width of its text.
   - Add `AgentWars.Godot/Chrome/Forms/CheckWrap.cs`, which keeps each `CheckBox`'s full text (in a field on its `FormPair`) and gives:
     - the broken text, from `TextLines.Break` with the check's own font and font size (`GetThemeFont("font")`, `GetThemeFontSize("font_size")`);
     - the box width at that text: the overhead plus the widest line.
   - `CheckColumnsOf` measures the boxes at their broken text, without changing the controls, so the pair layout alone decides the width.
   - `FormPlan` takes each check row's height from the broken text too: the check's height plus one line height for each line that the broken text has beyond its current `Text`. So the form's first minimum size is already right. This matters because `MatchOptionsPage` calls `FitHeight` only once after `Rebuild`, and the popover places itself once when it opens. A height that grew only after `Sort` would leave a scroll bar over the form, or a popover placed for a shorter size.
   - Both measures count the overhead from the check's current `Text`, which is already broken on a later pass.
   - `Sort` sets each check's `Text` to its broken text when it differs. That changes no column width or row height.
   - Keep a wrapped check's box level with its first line. Godot's `CheckBox` may draw its box centred on the button's height whatever `VerticalIconAlignment` says, and move it only by the theme constant `check_v_offset`. Try `VerticalIconAlignment = VerticalAlignment.Top` first and look at the picture. If the box stays centred, set a `check_v_offset` override from a Presentation rule (minus half of the height that the lines after the first add), with a test, and log what you chose as a decision.
   - A row that holds a check and a tag (as in `NetworkSetupColumn`) is not a `CheckBox` and is left alone.
   - Tests: `FormCheckColumnsTests`, for the new method's widths and its floor.
3. **The fixed floors.** The Settings dialog's 440 px and the popover's 400 px.
   - If a picture shows that the floor, and not the content, sets the width, remove the floor on that screen.
   - The Settings dialog keeps its 440 px floor for This computer and About, and not for Match. Give the panel a field and set its `CustomMinimumSize` in `Choose(SettingsPage)`. The 440 goes into a named constant.
   - For the popover, drop `PopoverWidth` if the form is narrower than it with the header row. Keep it as a floor only if the header row (title and close) needs it.
   - Log what you found and chose as a decision.

### Top Alignment

In the after pictures, check that every list, field and check box starts level with the top of its label or text. `FormColumns` already places a pair's label at `place.LabelTop`. If a wrapped label's top isn't level with its control, fix it there, in `FormColumnLayout`, with a test in `FormColumnLayoutTests`.

### After

Take the four pictures again. The margins match within 2 px on Settings Match, Game Options and the lobby's Game Options. "Reveal direct messages after the match" and "Knocked-out players can message" wrap when their column is narrower than they are, and the dialog is no wider than its lists need. Write the before and after margins in your report.

### Documents

- `doc/ux/settings.md`, The Match Tab: long check labels wrap, and the dialog is as wide as the Match tab's lists need, with equal margins. Under Known Deviations, note anything that now differs from the reference, with the owner's request of December 25, 2026 as the reason.
- `doc/ux/new-game-dialog.md`: the same for the Game Options popover, and the lobby's use of it.
- `doc/ui-style-guide.md`: if it describes form scrolls or check rows, the new rules.

**Tests:** `FormScrollRoomTests`, `FormCheckColumnsTests`, `FormColumnLayoutTests`, `TextLinesTests`, build, `python tools/check_scene.py`, Guardrails, and the pictures.

---

## Measurements

The trial's medians of three runs each, from `buildtime=` on `build-forty.sqlite` (the global map, 40 hexes, five runs a trial). Times are in milliseconds.

| Stage | Press to last view | First edit to last view | Edits | Requests | Views shown | Views skipped |
|---|---|---|---|---|---|---|
| Before any fix | 6984 | 6496 | 40 | 40 | 40 | 0 |
| After the client skips views | 822 | 352 | 40 | 40 | 1 or 2 | 38 or 39 |
| After the batch | 739 | 262 | 40 | 1 | 1 | 0 |
