# Execution Plan: Console, Panels and Dialogs

## Goal

Deliver Milestone G4.2 of `doc/devleopment-plan-godot-v2.md`. After it, a player can set up a match with chosen options, names, models and keys, play it with every panel, tooltip and report that the Electron game has, and change commanders and options while it runs.

Read the decisions log (`.spec/2026-12-14-feature-vg4-2-console-panels-dialogs-decisions.md`) first. Its `User` rows are binding, and a later one replaces an earlier one that it names.

The work has three parts:

- **Part A (Phases 1 to 24):** client and presentation work, plus place names and one read-only query in the core. It doesn't touch `AgentWars.Host`.
- **Part B (Phases 25 to 38):** the host work for options, keys, models and commanders, and the screens that use it.
- **Part C (Phases 39 to 48):** everything that needs milestone G3.6 (commander messages and agreements). It starts with a gate.

**State on December 14, 2026:** Phases 1 to 8 are committed, and `main` with G3.6 is merged into this branch. The gate of Part C is open, and every note that says what changes with G3.6 applies.

**Order from here:** the numbers stay. Do Phase 39 right after Phase 32, before Phase 33. It finishes what a Stop or a changed model means during a round of talks, and every later screen of the commanders relies on that. Everything else stays in the order of the numbers. The message and agreement options stay in Phase 41 and don't move up to Phase 26, because they do nothing on the new-game screen until Phase 29 gives AI sides their models.

| Phase | Result | Depends on |
|---|---|---|
| 1 | `GameClient.cs` split in two, with no change on screen | Nothing |
| 2 | Room in `MatchChrome.cs`, `LobbyScreen.cs` and `MapInput.cs`, with no change on screen | 1 |
| 3 | Settings that keep every key, and most of This computer | 1 |
| 4 | The two chimes | 3 |
| 5 | Control tips, and the tips of the controls that exist | 2 |
| 6 | Place names and continents in the loaded map | Nothing |
| 7 | The text of a hex tooltip | 6 |
| 8 | Hex tooltips on the map | 5, 7 |
| 9 | Tooltips while ordering: blocked, slowed, odds and effects | 8 |
| 10 | Weather and tech icons, production labels and the T key | 2 |
| 11 | The minimap's tabs and the legend | 10 |
| 12 | The rest of the selection panel, and the Bonuses tooltip | 8 |
| 13 | The Transport tab of the stack callout | 5 |
| 14 | The rules and text of the build popup | Nothing |
| 15 | Build markers, build selection and the build popup | 5, 14 |
| 16 | The popup for several build hexes | 15 |
| 17 | The hire marker and the hire panel | 15 |
| 18 | Loss lines of a turn summary | Nothing |
| 19 | The whole turn summary and the knockout notices | 18 |
| 20 | Informational toasts and the Reports tab | 19 |
| 21 | The top bar's game menu, readout tips and unit counts, and Leave match | 5 |
| 22 | The title screen | 3, 21 |
| 23 | New game over a running match | 22 |
| 24 | The map preview of the new-game screen | 10, 23 |
| 25 | The host starts a match with chosen options, names and doctrines | Nothing |
| 26 | Forces, Game Options and nicknames on the new-game screen | 24, 25 |
| 27 | The key store | Nothing |
| 28 | Commander settings: model list, choices and copy rules | 26, 27 |
| 29 | The commander popover, and a match led by models | 28 |
| 30 | One commander can be cancelled without touching the others | 25 |
| 31 | Start, Stop, and changing a commander during a match | 29, 30 |
| 32 | Each commander's status, cost, tool counts and activity | 31 |
| 33 | Unseen battles and an observer's turn summary | 6, 19, 20 |
| 34 | The birthplace of other sides' units, for humans | 12, 33 |
| 35 | The Command tab's cards, and the footer's status line | 32 |
| 36 | Commander settings during a match, and the deferred consultation | 35 |
| 37 | Tool groups and the activity log | 35 |
| 38 | The Match tab of Settings, read-only | 26 |
| 39 | Gate, and cancelling a commander's talk. **Done right after 32** | G3.6 (merged), 30, 31, 32 |
| 40 | The host changes victory, turn limit and bonuses during a match | 39 |
| 41 | The Match tab and Game Options with every option | 38, 40 |
| 42 | Commanders' broadcasts and strategy notes sent to every human | 39 |
| 43 | Messages between AI sides, for every human | 42 |
| 44 | The history of agreements, stances and postures in the match and its file | 39 |
| 45 | Agreements, stances and postures sent to every human | 42, 44 |
| 46 | The message window | 20, 32, 43 |
| 47 | Commanders' messages in Reports | 46 |
| 48 | Frame times, unfinished documents and the milestone's record | All above |

Every phase leaves a client that builds and starts. G3.6 is merged, so the phases of Part B may use its code where their notes say so.

## Working Rules for Every Phase

1. Run `git branch --show-current` first. It must print `feature/vG4.2-console-panels-dialogs`. Stop and report if it doesn't.
2. Follow every rule in `.cursor/rules/`. Rule 4 needs an orienting comment on every type and member, except overrides. Copy the layout of `AgentWars.Presentation/Map/WebMercator.cs`. The names in this plan come without comments only to save space.
3. Do the phases in order, unless the table shows that one doesn't depend on those before it. Commit only if your run's instructions permit it: one commit per phase after **Verify** passes, staged by file name. **Never stage this plan.**
4. Never put phase numbers, part letters or other labels of this plan in commits, code, `doc/` or the decisions log.
5. `AgentWars.Core`, `AgentWars.Host` and `AgentWars.Presentation` never reference Godot. The Godot project holds no rules: anything that could be wrong, texts included, goes in `AgentWars.Presentation` with a test.
6. Keep files at 600 lines or fewer, and methods, constructors and positional records at six parameters or fewer. **Put new work in new files.** Check with `wc -l` before you add to `CameraRig.cs` (577 lines), `ReplayPlayer.cs` (567), `MapView.cs` (542), `SelectionPanel.cs` (509) `MapInput.cs` (552), `MatchChrome.cs` (528), `HostedMatch.cs` (534) or `HostSession.cs` (586 after the merge of G3.6, so 14 lines are left).
7. No type name ends in `Controller`, `Manager`, `Service`, `Processor`, `Utils` or `Impl`. Names of files, folders and records follow rule 14 and `doc/naming-conventions.md`.
8. Godot's main thread does no work over a few milliseconds. A worker never touches the scene tree and never posts through `CallDeferred`: `_Process` polls finished work, as `BackgroundLoad` does. Create no node, mesh or material per frame.
9. Never assume a single human seat. Use the seat that the session holds, never seat 1.
10. Use `CultureInfo.InvariantCulture` for numbers and `StringComparison.Ordinal` for texts. Group thousands with `N0` where Electron uses `toLocaleString`. Where Electron sorts with `localeCompare`, sort with `StringComparer.InvariantCultureIgnoreCase`, then ordinal.
11. **The interface matches Electron's.** Read the whole Electron document that **Scope and Sources** names before you build its phase: where a phase of this plan is shorter than that document, the document decides. Copy its sentences letter for letter from the files named in **Scope and Sources**, and its sizes and colors from its style sheets. Where a detail doesn't read well on the lit 3D map, change it without asking and write the difference with its reason under Known Deviations. Don't change features, rules or the user's earlier choices.
12. Keep the map's palette as it is, and keep new marks quiet. The user finds the map busy and may rebalance it later.
13. When a phase makes a sentence in `AGENTS.md`, `README.md` or `doc/` wrong, correct it in the same phase. Each phase names the documents that it must change. In `doc/devleopment-plan-godot-v2.md` edit only the parts about G4.2. There are two exceptions, each one sentence: the note at G8.5 about leaving a match, which the game menu's phase adds, and the note at G3.8 about the history of agreements, which its phase in Part C adds after the merge.
14. A new element document goes in `doc/ux/` with the heading set that `doc/ux-specification.md` describes, a row in that file's routing table and a row in the index of `doc/README.md`. Start from Electron's document of the same name, and write what the port does.
15. Count the events that `doc/agent-effectiveness.md` defines, and add a row to a table `G4.2 Console, Panels and Dialogs` in the layout of the latest one. Name the rows by what they build.
16. When the code must differ from this plan, make the change and log it as a decision.
17. After you add a script, picture or sound, build, run the import command once, and commit each `.uid` and `.import` file beside its source.

### Testing

- Run only the tests that a phase names, the build, `AgentWars.Guardrails.Tests` when you added C# types, and `python tools/check_scene.py` when you changed `AgentWars.Godot`. Don't run a baseline, a full suite, the `TwoProcess` tests or a smoke test. A later stage does.
- Confirm that the build succeeded before you trust a test command.
- A test never depends on a short time limit, a fixed wait, the order of tests, a fixed port or another test's files. Wait for a condition. A limit that only catches a hang is minutes long. Pass time in as a number or a `TimeProvider`.
- Port Electron's own test cases when the source file has a `.test.ts` beside it. They are the quickest way to catch a wrong text.

### Commands

```powershell
$env:GODOT_PATH = [Environment]::GetEnvironmentVariable('GODOT_PATH', 'User')
$SCRATCH = '<your scratchpad folder>'
dotnet build
dotnet test AgentWars.Guardrails.Tests
& $env:GODOT_PATH --headless --path AgentWars.Godot --import
python tools/check_scene.py
& $env:GODOT_PATH --path AgentWars.Godot -- match=western_europe sides=3 seed=1 matches=$SCRATCH/matches screenshot=$SCRATCH/start.png
```

**The usual checks** in a Verify section means the build without warnings, the guardrail tests, the import when files were added, and `check_scene.py`.

**Look at it** means: start the client, open the part you built, save a picture to the scratchpad, open the picture and describe what you saw in your report. Use the `godot-scene` MCP server to click and type when your run has it. When it doesn't, list what you couldn't try. A runnable Electron copy may exist for comparison: use it only when your prompt names its folder, and delete nothing in it.

### Private Data and Isolation

- **Model keys.** A key that a player types lives only in memory (`ApiKey`) and, encrypted, in the key file. It never goes into a log, an error text, a match file, the settings file, a recording, a screenshot, the protocol to another process or a test file. Tests use made-up keys such as `test-key-not-real` and a model server on this machine (`ScriptedModelServer`). Never use a paid model service, and never use a key that you find.
- Never log what a commander wrote or was told, what a player wrote, or a nickname. Log counts and seat numbers.
- **Recordings** of real matches are the user's private data. No phase needs one. Use the committed extract and the sample recordings that `SampleRecordingTests` writes.
- Put temporary files in your scratchpad. Give every client you start `matches=` with a folder there. A match that you start by clicking can still write to the default folder: delete only files that you can name as your own.
- Before you change a saved setting on this machine, note its value, and set it back afterward.
- Stop only processes that you started, by process id. Never use `git stash`. Don't open, build in or write to `../agent-wars-godot` or `../agent-wars-public`.

## Scope and Sources

Read reference files at the tag: `git -C ../agent-wars-public show v3.10.3:<path>`. Most texts have a test file beside them (`*.test.ts`). `R/` below means `src/renderer/` and `S/` means `src/shared/`.

| Scope item | Phases | Electron document | Electron code |
|---|---|---|---|
| Control tips | 5, 21 | `doc/ux/control-tooltips.md` | `R/chrome/controlTooltip.ts`, `controlTooltipText.ts`, `frameTooltipText.ts`, `sideUnitCountsTooltip.ts`, `S/popupControlTooltipText.ts` |
| Hex tooltips | 6 to 9 | `doc/ux/hex-tooltips.md` | `R/map/terrainTooltipStrategicState.ts`, `terrainTooltipHtml.ts`, `terrainTooltipTypes.ts`, `createTransientPointerTooltip.ts`, `orderBlockHexTooltip.ts`, `orderSlowerHexTooltip.ts`, `R/gameplay/rangedTargetTooltipBody.ts`, `orderPreviewEffectsContext.ts`, `S/rangedTargetTooltip.ts`, `orderPreviewEffectsTooltip.ts`, `orderPreviewSlowTerrainTooltip.ts`, `terrainEffectsForTooltip.ts`, `tooltipSectionGap.ts`, `src/main/terrainNamingCaption.ts`, `src/main/tools/rangedTargetOdds.ts` |
| Weather and tech icons, production labels, T key | 10 | `doc/ux/map-surface.md` | `R/rendering/inspectionStatusIcons.ts`, `R/gameplay/productionOverlayHelpers.ts`, `S/weatherIcons.ts`, `S/inspectionStatusIconLine.ts`, `R/map/initCore.ts` (lines 480 to 600) |
| Minimap tabs, legend | 11 | `doc/ux/minimap.md`, `terrain-legend.md` | `R/map/mapModeTabs.ts`, `R/rendering/terrainLegend*.ts` |
| Selection panel, Bonuses tooltip | 12, 34 | `doc/ux/selection-panel.md` | `S/selectionPanelSummary.ts`, `R/core/unitOriginTooltip.ts`, `S/unitOriginTooltipText.ts` |
| Transport tab | 13 | `doc/ux/stack-callout.md` | `R/map/stackCalloutSealift.ts`, `stackCalloutTabs.ts`, `stackCalloutHost.ts` |
| Build popups and markers | 14 to 16 | `doc/ux/build-popup.md`, `multi-hex-build-popup.md` | `R/gameplay/buildQueuePopup.ts`, `buildQueuePopupFormatting.ts`, `buildQueueKeepBuilding.ts`, `buildQueueMultiPopup.ts`, `buildQueueMultiSelect.ts`, `S/queueItemTooltipText.ts`, `queuePauseReasons.ts`, `economySymbols.ts`, `static/overlayChrome.css` |
| Hiring | 17 | `doc/ux/build-popup.md` | `R/gameplay/buildHirePopup.ts`, `hirePanel.ts`, `hireEntryMarkers.ts`, `R/chrome/hireTooltipText.ts`, `S/mercenaryRules.ts` |
| Turn summaries, notices, toasts, Reports | 18 to 20, 33 | `doc/ux/reports-tab.md`, `notifications-and-feedback.md` | `R/chrome/consoleReports.ts`, `mapToasts.ts`, `toastInlineMarks.ts`, `R/gameplay/readyResolutionAnnouncements.ts`, `fortificationUpdateLines.ts`, `queuePauseUpdateLines.ts`, `knockoutNotices.ts`, `S/consoleReportLog.ts`, `turnLossSections.ts`, `lossSummary.ts`, `lossSummaryFromResolution.ts`, `lossToastUnitSegments.ts`, `missileStrikeReport.ts`, `fortificationReport.ts`, `turnReportLines.ts`, `turnReportHexCodes.ts`, `consolidatedTurnUpdateToast.ts`, `unknownBattleAnnouncement.ts`, `unknownBattleContinentNames.ts`, `knockoutNotice.ts`, `sideCodeDisplayText.ts` |
| Game menu, top bar | 21 | `doc/ux/game-menu.md`, `top-bar.md` | `R/chrome/gameMenu.ts`, `gameMenuActions.ts`, `topBar.ts` |
| Title screen | 22 | None. Board 1, `.spec/mockups/01-title-and-join.png` | None |
| New-game screen | 23, 24, 26 | `doc/ux/new-game-dialog.md` | `R/gameplay/newGame*.ts`, `humanNicknameField.ts`, `startConfirmDialog.ts`, `S/newGameSides.ts`, `sideNicknames.ts`, `victoryRules.ts`, `matchTurnLimitRules.ts`, `gameSize.ts`, `R/map/newGameMapPreviewRendering.ts`, `static/newGameChrome.css` |
| Commander settings and keys | 27 to 29, 36 | `doc/ux/opponent-tab-commander.md` | `R/openRouter/commanderPopover.ts`, `commanderPopoverChoices.ts`, `commanderPopoverLabels.ts`, `openRouterModelCatalog.ts`, `openRouterModelRefresh.ts`, `modelDescriptionTooltip.ts`, `reasoningEffortSelect.ts`, `S/commanderSetupCopy.ts`, `commanderSummary.ts`, `openRouterProviderSort.ts`, `startMatchAiChoice.ts`, `src/main/openRouter/secretConfig.ts`, `commanderKeyMemory.ts` |
| Command tab | 30 to 37 | `doc/ux/opponent-tab-commander.md`, `opponent-tab-tool-groups.md`, `ai-activity-log.md` | `R/openRouter/commanderCardsUi.ts`, `commanderPoolClient.ts`, `openRouterRunToggle.ts`, `openRouterRuntime.ts`, `openRouterToolCountLabels.ts`, `resolutionPlaybackDeferral.ts`, `readyButtonLabel.ts`, `S/commanderPlanningStatus.ts`, `commanderCardState.ts`, `commanderStatus.ts`, `commanderToolCounts.ts` |
| Match tab | 38, 40, 41 | `doc/ux/new-game-dialog.md`, During a Match | `R/gameplay/matchOptionsDialog.ts`, `S/matchTurnLimitRules.ts` |
| Message window, messages in Reports | 42, 43, 46, 47 | `doc/ux/notifications-and-feedback.md`, `reports-tab.md` | `R/openRouter/commanderMessageTabsUi.ts`, `mapToastBody.ts`, `S/commanderMessageTabs.ts`, `commanderPropaganda.ts` |
| Data for the charts milestone | 44, 45 | `doc/ux/` charts documents | `S/agreementStrip.ts`, `agreementStripText.ts`, `postureStrip.ts`, `src/main/matchStatistics/postureReportsRead.ts`, `src/main/matchStatistics/agreementHistoryRead.ts`, `S/matchChartSeries.ts` |
| This computer, chimes | 3, 4 | None. `doc/ux-specification.md`, Settings and Audio, and board 13 | None |

### Not Here

Don't build any of these. Where Electron has a control for one, it shows **disabled** with the tip "{Name} is not available in this version.", unless the table says otherwise.

| Left out | Where it goes | What shows |
|---|---|---|
| Continue, Load game, Host and Join on the title screen | Loading needs G3.8 (the core's work) and G4.3 (the screens). Host and Join need G6 | Hidden |
| Save game, Load game, Playback, Charts, and the P and C keys in a match | G3.8 and G4.3 | Disabled menu items. The keys do nothing |
| How to play (Help) | The public release | Disabled menu item |
| Chat panel and the simple results screen | G4.6 | Nothing |
| Build and Forces tabs, and the N key | G4.4 | Tabs stay disabled |
| Players tab, turn timer, "End match for everyone" | G6 | Tab stays disabled |
| Offer tactical battles, AI-only battles, Beat limit | G3.7 and G5 | Disabled controls. AI-only battles shows None |
| Sight cues | G3.8 brings them to live matches, and the row of G3.8 in the development plan says so | Disabled, unticked. The documents name G3.8 |
| Replay button of a report | G4.3 | Disabled, as in Electron |
| Any chart, and the sides' hex, unit, production and credit statistics. Postures, agreements and stances are sent, but nothing draws them | G3.8 and G4.3 | Nothing |
| Place and city names on the map | G7.4 | Nothing |
| The legend's theme list (Standard, Topographic, Nautical, Night) | The user's possible later palette work | Left out, listed under Known Deviations |
| Camera tilt | The user's decision | No setting |

## Where the Port Keeps Things

- `GameClient` (Godot, `Play/`) owns the screens and the running match. `MatchSession` wraps `LocalMatch` and `SeatClient`: it sends on the thread pool, and `TryRead` is polled.
- `MatchChrome` owns the top bar, console, toast, selection panel, popups, Settings and minimap. `PopupLayer.Open(Control, at, byShift)` places and closes popups. `ModalDialog` is the base of every dialog with a dark backdrop. `MapToast.Show(message, error)` already draws the informational border.
- `PlanningState.From(map, view)` (Presentation) gives a `MatchState` that the core's rules can read. `OrderPlanner` checks orders, and `OrderDrafts` keeps only drafts of ranged, air strike, ferry, air drop and missile orders. A `SeatEdit` doesn't go through it: `OrderInput` and `MatchSession.Edit` send it to the host at once.
- Edits that the host already takes: `SetQueueEdit`, `KeepBuildingEdit`, `PlaceHireEdit`, `RemoveHireEdit`, `DismissMercenaryEdit`, `SetCargoSlotEdit`.
- Rules that exist in the core: `BuildRules`, `BuildQueueEdits`, `QueuePauseText`, `ProductionCaps`, `HireRules` with `HexHire`, `WeatherRules`, `TechRules`, `GameCalendar`, `TerrainCoverRules`, `TerrainKindNames`, `HexCodes`, and `BestOptionsOdds.Preview` with `RangedTargetOdds`.
- `LocalMatch.StartAsync` starts a `HostSession` with `HostedMatch`. `AiConsultations` starts one consultation for each AI seat and posts `ConsultationSettled` to the session loop. `ModelSeat(ModelCommander, ConsultMode)` names a seat led by a model, and `ModelWiring` builds them for the console program.
- `MatchView` goes to human clients **and to scripted commanders**. Nothing that an AI side may not know can ever be put in it.

### What a Human May See

The user settled this on December 14, 2026: what one human sees of the AI sides matches Electron, and no AI side gets anything new from it.

| Fact | Every human during the match | AI sides |
|---|---|---|
| Commanders' broadcasts, strategy notes, agreements (with terms, intent and reasons), stances and postures | All of them | Only their own, and what `CommanderDiplomacy` gives a counterpart today |
| Messages between two AI sides | All of them | Only the two sides |
| Messages between a human and an AI side | That human and an observer. Everyone once the match ends | Only the side that takes part |
| Messages between two humans, and Public | As G3.6 built it | As G3.6 built it |
| Birthplace, formation date and hired state of another side's unit | For a unit in sight, and for a casualty that the turn report names | Nothing new |
| Charts' numbers (hexes, units, production, credits) | Not sent in this milestone. With one human, everything. With several, the AI sides' numbers, and another human's only after the match. G4.3 builds it | Never |

---

# Part A: The Client


## Phase 1: Split the Client's Root

`GameClient.cs` has 599 lines of 600, so nothing can change it until it is smaller. This phase moves code and changes no behavior.

### Files

| File in `AgentWars.Godot/Play` | Job |
|---|---|
| `PlayedMatch.cs` (new) | A `Node` that owns one running match: `_map`, `_loaded`, `_session`, `_chrome`, `_orders`, `_runner`, `_queuedSeats`, `_framedTurn`, `_matchEnded` and `_look`, with `ReadUpdates`, `ShowView`, `OnReadyChosen` and the part of `LeaveMatch` that closes them |
| `MatchStart.cs` (new) | The record `Started(LoadedMap, MatchSession)`, and the worker that loads a map and starts a session |
| `GameClient.cs` | What is left: options, engine gate, packs, new-game and loading screens, `RecordingHost`, starting and cancelling, and going back |

- `FinishStart` makes the `PlayedMatch` and gives it what it needs as `required init` properties. It raises `event Action? LeaveChosen` and `event Action<string>? Failed`. It never reaches up to `GameClient`.
- `PlayedMatch._ExitTree` closes the session, disposes the elevation pack and stops the runner in the same order as `LeaveMatch` today. Closing twice does nothing.
- `GameClient` keeps the launch options `screenshot`, `measure` and `busy` working. When `MeasuredMatch` or `MapScreenshot` reads a field that moved, give it the `PlayedMatch`.
- Both files end below 400 lines.

### Verify

The usual checks. Then start a match, press Ready once, leave it and start another, once by clicking and once with `match=`. Run one `measure=` on `western_europe` and one screenshot. No error line may appear in the output.

### Documents

`doc/architecture-v1.md` (the parts of the client), and Code Entry Points of `doc/ux/modes-and-transitions.md`.

### Commit

`Split the running match out of the client's root`

## Phase 2: Room in Three Crowded Files

Again no change on screen. Move code out until each file has at most 450 lines:

| File | Moves to |
|---|---|
| `Play/MatchChrome.cs` (579) | `Play/PanelHost.cs`: `RefreshPanel`, `OnDismissPressed`, `RefreshOrderSelection` and the wiring of `SelectionPanel` |
| `Chrome/LobbyScreen.cs` (589) | `Chrome/LobbyParts.cs`: the static builders (`Header`, `Section`, `Padded`, `Rule`, `Muted`, `Tab`, `Action`, `IconAndText`). `Chrome/LobbySideRow.cs`: one side's row |
| `Play/MapInput.cs` (563) | `Play/MapHover.cs`: `UpdateHover` and its state, with `event Action<HexCell?, Vector2>? Changed`, which later tooltips listen to |

`PopupLayer.IsOpen` exists. Add the same for an open dialog where `MatchChrome` opens one, because later phases hide tooltips while a popup or a dialog is open.

**Verify:** the usual checks, and the clicks of Phase 1 plus: select a stack, aim, open the callout, and add and remove a side on the new-game screen.

**Commit:** `Give the match's chrome, the new-game screen and the map input room to grow`

## Phase 3: Settings That Last, and This Computer

### Files

| File | Job |
|---|---|
| `AgentWars.Presentation/Settings/ClientPreferences.cs` | Immutable record: `Relief`, `RotationOn` (true), `RotationSpeed` (`Slow`, `Normal`, `Fast`; Normal), `ReadyChime` (true), `EndChime` (true), `Volume` (0 to 100, 70), `Window` (`Windowed`, `Borderless`, `FullScreen`; Windowed) |
| `AgentWars.Presentation/Settings/PreferenceTexts.cs` | Turns each value into its text and back. An unknown text gives the default and is reported to the caller |
| `AgentWars.Presentation/Settings/RotationSteps.cs` | Degrees per second for each speed. Normal is what `CameraRig` does now, Slow is half and Fast is double |
| `AgentWars.Godot/Play/ClientSettings.cs` | Loads and saves the record |
| `AgentWars.Godot/Chrome/ThisComputerPage.cs` | The tab's controls |
| `AgentWars.Godot/Play/WindowModes.cs` | Applies the window mode |

### Behavior

- `ClientSettings.Save` **loads the file first** and then sets its own keys, so keys of other sections and of later versions stay. Today it writes a file with one key. Each control saves when it changes, and the volume slider when it is let go.
- Sections and keys: `[display] relief, window`, `[camera] rotation, rotation_speed`, `[sound] ready_chime, end_chime, volume`.
- The page follows board 13 (`.spec/mockups/13-game-menu-settings.png`): headings CAMERA, SOUND and DISPLAY, and rows "Rotation (Q / E)" On, "Rotation speed", "Chime when Ready is available", "Double chime when the match ends", "Volume", "Window", "Relief exaggeration". It has no tilt and no row about hex codes. The sound rows appear and save in this phase, and the next one plays them.
- With rotation off, Q and E do nothing, and Home still resets.
- `Borderless` is Godot's `Fullscreen`, and `FullScreen` is `ExclusiveFullscreen`. Read the mode back, and log when the system refuses it. A launch with `measure=` or `screenshot=` ignores the saved window mode, because both set their own size.

### Tests

`ClientPreferencesTests` in `AgentWars.Presentation.Tests/Settings`: every value survives text and back, an unknown text gives the default, volume is clamped, and each speed gives its step.

### Verify

`dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Settings"` and the usual checks. Copy the current `settings.cfg` first. Add a made-up section `[other]` by hand, change each control, restart, and check that every value and `[other]` survived. Put the copy back.

### Documents

`doc/ux-specification.md` (Settings, and close the Open Question on tilt: it is fixed), `doc/ux/input-map.md`, a new `doc/ux/settings.md`.

### Commit

`Keep every setting in the file, and add rotation, window and sound to This computer`

## Phase 4: The Two Chimes

- `tools/chimes/build.py` (with an empty `__init__.py` beside it, as `tools/flag_atlas` has, so that `python -m tools.chimes.build` and the test's import work) writes two 16-bit mono WAV files at 44,100 Hz with the standard library alone (`wave`, `math`, `struct`): a soft sine tone with one quieter overtone and an exponential fade. The single chime lasts about 0.6 s. The double one is the same tone twice, the second a fourth higher. `--check` compares the committed files with a fresh build and exits with 1 on a difference. Round every sample to an integer, and allow a difference of one step per sample in `--check`, because `math.sin` can differ in its last bit between systems. Give the folder a short `README.md`, as `tools/flag_atlas` has.
- Output: `AgentWars.Godot/Assets/Sounds/ready.wav` and `match_over.wav`.
- `tools/tests/test_chimes.py` proves that a build matches the committed files under that rule, that they aren't silent and that no sample is clipped.
- `AgentWars.Presentation/Panels/ReadyChime.cs` decides when to play. Give it the ready state after every change: it says "play" only when Ready goes from not usable to usable for this seat. It stays quiet for the first view after connecting, while observing, while playback runs until it ends, and when the player takes Ready back. The double chime plays once when the match ends, also for an observer, and never in a replay.
- `AgentWars.Godot/Play/ChimePlayer.cs` holds one `AudioStreamPlayer` and sets its volume with `Mathf.LinearToDb(volume / 100f)`. Volume 0 plays nothing.

**Tests:** `ReadyChimeTests` for each rule above, and the Python test.

**Verify:** `python -m unittest tools.tests.test_chimes`, `python -m tools.chimes.build --check`, the filtered presentation tests and the usual checks. Play two turns, and say whether the player started without an error line. An agent can't hear it, so list that for the user.

**Documents:** `AGENTS.md` (Commands: add `python -m tools.chimes.build --check` and the test), `doc/ux-specification.md` (Audio), `doc/ux/notifications-and-feedback.md`, `doc/licensing-and-data-v1.md` (the sounds are self-made and need no notice).

**Commit:** `Play a chime when Ready becomes usable and two when the match ends`

## Phase 5: Control Tips

### Files

| File | Job |
|---|---|
| `AgentWars.Presentation/Tooltips/TipTiming.cs` | When a tip shows, with Electron's two rules. **Control tip:** 1 s after the pointer arrives on the control. Moving on the same control doesn't start the wait again, and the open tip follows the pointer. **Hex tip:** 1 s at rest. Moving more than 6 px before it opens starts the wait again, the open tip follows the pointer, and another hex starts it again. Both hide on a press, a key, the wheel, loss of focus and when the control goes away. A press, or opening or choosing in a dropdown, keeps that control's tip away until the pointer leaves it. It is fed elapsed milliseconds, so tests need no clock |
| `AgentWars.Presentation/Tooltips/TipPlacement.cs` | 12 px right of and below the pointer, or at the control for keyboard focus. At the right or bottom edge it flips to the other side |
| `AgentWars.Presentation/Tooltips/TipText.cs` | A tip as lines of runs: plain, bold or muted, with an optional flag or picture. Hex tooltips use it too |
| `AgentWars.Presentation/Tooltips/ControlTips.cs` | The sentences of the controls, from `controlTooltipText.ts` and `frameTooltipText.ts`, and `Unavailable(name)`: "{name} is not available in this version." |
| `AgentWars.Godot/Chrome/TooltipLayer.cs` | One panel above everything, made once and reused, in Electron's style (look for the tooltip class in `static/*.css`) |
| `AgentWars.Godot/Chrome/ControlTip.cs` | Extension `SetTip(this Control, Func<TipText?>)` |

- Don't use Godot's own `TooltipText`: it differs in delay, look and wrapping. A **disabled** button must show its tip, so `TooltipLayer` finds the hovered control by its rectangle and not by `MouseEntered`.
- Keyboard focus shows a tip as Electron's does. A tip never takes the mouse (`MouseFilter.Ignore`).
- Only one tip shows at a time. A control tip hides a hex tip, and it stays away while a tip about a blocked or risky order shows.

Give every control that exists its Electron tip: Ready and Un-ready, the auto-advance box, console tabs (disabled ones included), fold button, aim buttons, dismiss, callout buttons, minimap, zoom, View as, Settings, the new-game screen's buttons and the replay panel (move its tips here if it has its own). Later phases add tips with the controls that they build.

These have **no** tip, as in Electron: a toast's close button, the rows of the Orders tab and their cancel buttons, the cancel button of an order in the selection panel, and the greyed reticle when it has no reason. The model list shows its model description instead (in the commander popover).

**Tests:** `TipTimingTests` (both rules, and each way to hide), `TipPlacementTests` (each edge and corner), and `ControlTipsTests` with Electron's cases. `ControlTips` has one enum, `ControlTipKind`, with a value for each control that has a tip. One test walks every value of it and checks that none gives an empty text.

**Verify:** `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Tooltips"` and the usual checks. Look at it: the tip of an enabled and of a disabled button, at the window's right and bottom edge.

**Documents:** new `doc/ux/control-tooltips.md`, and the lines about tips in `console.md` and `selection-panel.md`.

**Commit:** `Show a tip on every control after a short rest`

## Phase 6: Place Names in the Map

The hex tooltip, the selection panel and the sentence about unseen battles need a hex's caption. `GameMapLoader` already reads both naming packs for homes and birth countries.

- New `AgentWars.Core/Maps/HexPlace.cs`: `HexPlace(ImmutableArray<CaptionPart> Caption, ImmutableArray<string> Continents)` and `CaptionPart(string Text, string? FlagCode)`.
- New `AgentWars.Core/Maps/HexPlaces.cs`: ports `src/main/terrainNamingCaption.ts` (strategic captions), with its choice between states and countries, its order and its separators. `terrainNamingLoad.ts` shows the fields. Add named features (seas, for example) to `HexPlace` only if `terrainTooltipStrategicState.ts` prints them.
- `GameMap` gets `FrozenDictionary<HexCell, HexPlace> Places { get; init; }`, empty by default, so test maps need no change. Build it from the parsed pack that the loader already holds. Don't read a pack twice.
- Prompts, briefings, tools and views don't change.

**Tests:** `HexPlacesTests` in `AgentWars.Core.Tests/Maps`, with Electron's caption cases, and a test on the real `western_europe` and `global` packs that every hex with a country row has a caption and a continent. Measure the load time before and after, and write both in your report: the global map may take at most half a second longer.

**Verify:** `dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Maps"`, build, guardrails.

**Documents:** `doc/terrain-pipeline.md` (what the loader reads).

**Commit:** `Load the place names and continents of each hex`

## Phase 7: The Text of a Hex Tooltip

`AgentWars.Presentation/Tooltips/HexTooltip.cs` gives a `TipText?` for a hex, a `GameMap`, a `MatchState` from `PlanningState`, and the viewer (a seat, or all sides). Split it by section, for example `HexTooltipTerrain.cs` and `HexTooltipProduction.cs`, with one job each.

Follow `terrainTooltipStrategicState.ts` for the sections, their order and gaps: the caption with its flags and hex code, then Control, Production, Fortified, Tech, Features, Terrain, Weather, Effects. Copy its rules for what is left out.

**Fog.** The tooltip reads only the seat's view. An unexplored hex shows what Electron shows there, and a hex that was seen before shows its last known state. A production queue shows only for the viewer's own hexes. An observer of all sides sees no queue, because a view doesn't hold them: list that as a known deviation.

**Tests:** Electron's cases, one for each section, plus: unexplored, remembered, own queue paused and running, another side's hex, each weather at each bonus level, and numbers under the culture `de-DE`.

**Verify:** the filtered presentation tests (`~Tooltips`), build, guardrails.

**Commit:** `Describe a hex in Electron's words`

## Phase 8: Hex Tooltips on the Map

- `AgentWars.Godot/Play/HexTips.cs` listens to `MapHover.Changed` and uses `TipTiming` and `TooltipLayer`. It asks for the text once per hex and board, when the dwell ends, and not on every frame.
- It shows nothing over a panel, while the stack callout, the build popup or a dialog is open, or while the map is dragged or turned. While an order is aimed it shows only with Shift held. **It does show during a turn's playback,** as in Electron.
- A coin of one unit under the pointer shows the Bonuses tip when the unit has an origin. That tip comes with the selection panel's phase, and until then the hex tip shows. A coin of a stack shows the hex tip.
- The replay uses the same class with the rules for all sides. The map proof keeps its own cell text.

**Verify:** the usual checks. Look at it on land, sea, a home hex, a hex with a queue and an unexplored hex, with the camera turned. Compare the texts with Electron's when a copy is available.

**Documents:** new `doc/ux/hex-tooltips.md`, `map-surface.md`, `input-map.md`.

**Commit:** `Show a hex's facts when the pointer rests on it`

## Phase 9: Tooltips While Ordering

Three new files in `AgentWars.Presentation/Tooltips`. `HexTips` picks between them and the plain tooltip:

| File | Electron source | Shows |
|---|---|---|
| `OrderBlockTip.cs` | `orderBlockHexTooltip.ts` | Why the selected units can't reach or hit this hex |
| `OrderSlowTip.cs` | `orderSlowerHexTooltip.ts`, `orderPreviewSlowTerrainTooltip.ts` | Which units arrive later, and why |
| `OrderEffectsTip.cs` | `orderPreviewEffectsContext.ts`, `orderPreviewEffectsTooltip.ts`, `rangedTargetTooltipBody.ts` | Odds against a target, and the bonuses that apply |

- Take the reasons from the same core rules that `OrderPlanner` uses. Don't write a second set.
- The core already ports `rangedTargetOdds.ts` as `BestOptionsOdds.Preview(ConsultWorkspace, attackerIds, defenderIds, target)`, which gives `RangedTargetOdds` and counts only defenders that the seat can see. Read how the commander tools and their tests build a `ConsultWorkspace`, and build one from the `PlanningState` for the viewer. Don't compute odds a second way. `EngagementOdds` is internal and stays so.
- Odds (Kill, Hurt, Loss) show only for a legal ranged target. A missile launch and an air strike show none. `hex-tooltips.md` says what each aim shows and which opponents it lists.
- The tip about a blocked order appears without the wait. It goes away shortly after the pointer stops (`ORDER_BLOCK_HEX_TOOLTIP_TTL_MS`) and on a press.
- Work out the other tips when the dwell ends. If one takes over 5 ms on the global map, compute it on a worker and poll it.

**Tests:** each reason, a mixed selection, an unseen enemy on the target hex (the text must equal the text of an empty hex), and odds equal to two results from the reference's own tests.

**Verify:** the filtered presentation tests and the usual checks. Look at it with a land unit aimed at sea, a slow route, a ranged attack on a visible stack, and an aimed missile, which shows no odds.

**Documents:** `hex-tooltips.md`, `order-lifecycle.md`.

**Commit:** `Explain blocked, slowed and risky orders at the pointer`

## Phase 10: Icons, Production Labels and the T Key

- `AgentWars.Presentation/Board/InspectionLayers.cs`: the record of what is on (`Weather`, `Tech`, `Control`, `Production`), and what T adds while it is held, as in `mapModeTabs.ts` and `initCore.ts`. Letting go of T and losing focus end it. T typed in a text field does nothing.
- `AgentWars.Presentation/Board/HexIconLines.cs`: the weather and tech icons of a hex (`inspectionStatusIconLine.ts`), and the production label's text (`productionOverlayHelpers.ts`).
- `AgentWars.Godot/Terrain/InspectionLayer.cs`: draws icons with a `MultiMesh` and labels as pooled text that faces the camera, at a fixed size on the screen. Build only what the camera sees, and reuse it. Never make a node for each hex of the global map.
- `Assets/Weather/*.svg`: draw the symbols from Electron's own shapes in `weatherIcons.ts`.
- T works only while it is held. It hides the terrain's fill, shows the grid, the hex codes and the tech icons, and shows every production label that the view knows. Where a hidden fill doesn't read on raised terrain, adapt it and list the difference. Text that would be under 8 px isn't drawn.

**Tests:** the layer rules, the icon line of each weather at each bonus level, and labels for own, other and unexplored hexes.

**Verify:** the filtered presentation tests and the usual checks. Look at each layer wide, middle and close, over sea, forest, snow and a side's land. Run `measure=` on the global map with six sides and the layers off, and compare with `doc/architecture-v1.md`.

**Documents:** `map-surface.md`, `input-map.md`, and `map-overlays.md`: its line about city, transport and infrastructure place labels must say that they come with the short visual pass (G7.4).

**Commit:** `Show weather, tech and production on the map, and hold T to inspect`

## Phase 11: The Minimap's Tabs and the Legend

- `AgentWars.Presentation/Panels/MinimapTabs.cs`: Weather (off at start), Tech (off), Control (on), Production (off), Legend, and the button that shows and hides them. They change `InspectionLayers`.
- `AgentWars.Presentation/Panels/TerrainLegend.cs`: the rows Water, Coastal, Wetlands, Plains, Forest, Mountain, Desert, Arctic, Urban, Rubble and Fortified, with the colors of `TerrainPalette`, so the legend always matches the map.
- `AgentWars.Godot/Chrome/MinimapTabRow.cs` and `LegendPanel.cs`.
- **Control** off hides the territory color on the map and minimap as in Electron. If the looks of a cell can't leave the tint out yet, do that in `MapBoard` and not in the shader.
- Electron's theme list isn't built. List the difference: the user may rebalance the palette later.
- The tab row is hidden when the client opens. Which tabs are on, the row and the legend last until the client closes, also from one match to the next, and aren't saved. Hiding the row closes the legend.
- Production off leaves the labels of the viewer's own hexes. On shows those of every hex that the view knows.
- The legend opens 8 px to the right of the minimap, or under it where there is no room.

**Tests:** tab rules, and one legend row for each terrain color. **Verify:** the filtered presentation tests and the usual checks. Look at each tab and at the hidden row, also in a replay.

**Documents:** `minimap.md`, new `terrain-legend.md`.

**Commit:** `Give the minimap its tabs and the map a legend`

## Phase 12: The Selection Panel and the Bonuses Tooltip

- The panel gets the line that names the place, the weather, tech and production chips, and the round mark with a 1 px `#7dcec8` edge behind the type's picture. `SelectionPanel.cs` has 509 lines, so the header is a new file `Chrome/SelectionHeader.cs`. Texts come from `AgentWars.Presentation/Panels/SelectionPlace.cs`.
- `AgentWars.Presentation/Tooltips/BonusesTip.cs` ports `unitOriginTooltipText.ts`. It shows on an origin flag in the callout and the panel, and on a single coin on the map.
- In this phase the tip shows for the viewer's **own** units, from `OwnUnit`. The view has no birthplace for a unit of another side, and `PlanningState` fills in its current hex, so **don't** read one from there. A later phase makes the host send it, and the tip then shows for every unit in sight. So give `BonusesTip` a small record of birth facts as its input and not a unit.
- A marker of a unit that was last seen earlier and is out of sight has no Bonuses tip, in Electron too. The hex tip shows there.

**Tests:** Electron's cases, own unit, hired unit, unit without a birth area, each bonus option off and on, a unit of another side (no tip yet), and a last-seen marker. **Verify:** the filtered presentation tests and the usual checks. Look at it.

**Documents:** `selection-panel.md`, `stack-callout.md`, `selection-model.md`.

**Commit:** `Name the place of a selection and the bonuses of a unit`

## Phase 13: The Transport Tab

### Model

`AgentWars.Presentation/Panels/TransportTabModel.cs` ports `stackCalloutSealift.ts` and `stackCalloutTabs.ts`: which carriers of a pile have rows, their slots (ships 4, air units 2, armor takes two), what may go in each, the texts, and why a choice is off. Read the port's own rules first (cargo slots, boarding and landing in `doc/combat-rules-v4.md`, and `SetCargoSlotEdit` in the core). Slots count from 1.

### View

- `StackCallout` gets the tab row Select and Transport. Transport shows only where Electron shows it. `Godot/Chrome/TransportTab.cs` draws it.
- A change sends `SetCargoSlotEdit(Carrier, Slot, Unit)` to the host at once, the way `OrderInput` sends other edits, and takes effect at once. It never goes through `OrderDrafts`. A refusal shows as the toast of other edits. A null unit empties the slot, and each filled slot has its own button for that.
- The callout is up to 280 px wide with the tabs, and remembers the chosen tab for each hex. Armor shows in its second slot too, disabled. Where a port has no sea access, the lists are disabled with Electron's reason.
- A human can now board, land and drop infantry from the air. Check that `OrderLines`, `OrderRows` and the aim buttons show a loaded carrier's order as Electron does, and add what is missing.

**Tests:** ship, air unit, armor in the last slot, a unit that is already in another carrier's slot, a unit with another order, an enemy pile, an observer. **Verify:** the filtered presentation tests and the usual checks. Look at it: load infantry on a ship, move it, and land it, with Ready between.

**Documents:** `stack-callout.md`, `order-lifecycle.md`, and `AGENTS.md` and `README.md` where they say that a human can't load or board.

**Commit:** `Load and land units from the stack callout`

## Phase 14: The Rules and Text of the Build Popup

`AgentWars.Presentation/Build`:

| File | Job |
|---|---|
| `BuildPopupModel.cs` | Everything one popup shows for one hex: title, production and stored points, queue rows with cost, progress and turns left, the items that can be added, counts, Keep building, the pause reason, and which buttons work |
| `BuildPopupTexts.cs` | Labels and tips, from `buildQueuePopup.ts`, `buildQueuePopupFormatting.ts`, `queueItemTooltipText.ts`, `popupControlTooltipText.ts` and `economySymbols.ts` |
| `BuildQueueChange.cs` | Add, remove, move up and down, change a count, and Keep building, as an edit (`SetQueueEdit` or `KeepBuildingEdit`) |

Costs and limits come only from the core: `BuildRules.AvailableItems`, `UnitCost`, `ItemCost`, `NavalBlockedBySeaAccess`, `BuildQueueEdits`, `QueuePauseText`, `ProductionCaps`.

**Tests:** Electron's cases for the formatting and tips, each disabled reason, the cap reached, a paused queue, a port without sea access, the longest allowed queue, and a regional map whose costs differ from the global one's.

**Verify:** `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Build"`, build, guardrails.

**Commit:** `Work out what a build popup shows and changes`

## Phase 15: Build Markers, Build Selection and the Build Popup

- Markers show on the viewer's own build hexes that they have explored, from the zoom of Electron's `shouldShowBuildEntryZoom`. Say in `BuildMarkers.cs` which camera distance stands for it. They hide while a fight's dice chips show. Their tips are "Build Units", "Build/Hire Units" and "Hire Units". `AgentWars.Presentation/Build/BuildMarkers.cs` says where and which. `Godot/Chrome/BuildMarkerLayer.cs` draws them as pooled controls over the map, so they read and click well at every angle.
- `Godot/Chrome/BuildPopup.cs` (200 px wide) opens through `PopupLayer`. It closes the callout. Escape, a click outside, another popup or a second click on the same marker closes it. It never opens for an observer or a knocked-out seat. While playback runs it can't be opened, and an open one stays and ignores edits.
- A build hex opens it by the same gesture as in Electron. Read `doc/ux/build-popup.md` in the reference and `selection-model.md` here, and don't break the click on a coin.
- An edit goes to the host at once, and the next view draws the result. Until then the popup shows the change as a draft, as orders do. It stays open with its scroll and focus.
- A new view, a lost hex or the end of planning updates or closes the popup.

**Tests:** marker rules by zoom, seat and fog, and the click rules in a new `Selection/BuildSelection.cs`. **Verify:** the filtered presentation tests and the usual checks. Look at it on a turned map and near each window edge. Queue, reorder, pause, resolve a turn, and check the new unit.

**Documents:** new `build-popup.md`, `selection-model.md`, `map-surface.md`, `order-lifecycle.md`.

**Commit:** `Set build queues on the map`

## Phase 16: Several Build Hexes at Once

Shift-click selects build hexes as `buildQueueMultiSelect.ts` does. `AgentWars.Presentation/Build/MultiBuildModel.cs` ports `buildQueueMultiPopup.ts`. It isn't a list of shared and mixed values:

- It holds **one template queue,** taken from the hex whose popup was already open. A change is written to every selected hex, as one edit for each. A hex that joins the selection gets the template.
- A hex skips the types that it can't build. Naval rows that a port without sea access already has stay.
- A type is labeled "(all hexes)" or "({n} hexes)". Keep building is ticked only when every hex has it.

`Godot/Chrome/MultiBuildPopup.cs` draws it, 200 px wide. Share the row controls with the single popup instead of copying them.

When the host refuses one hex's edit, the others stay, and a toast shows the refusal once.

**Tests:** Electron's cases, a template from an open hex, a hex that joins later, hexes with different queues, a hex that can't build an item, one refusal of three, and a hex that is lost while the popup is open. **Verify** and look at it as in Phase 15.

**Documents:** new `multi-hex-build-popup.md`, `selection-model.md`.

**Commit:** `Edit several build queues together`

## Phase 17: Hiring

- `AgentWars.Presentation/Build/HirePanelModel.cs` ports `hirePanel.ts`, `buildHirePopup.ts` and `hireTooltipText.ts`. `HireRules.Evaluate` gives `HexHire` (blocked reason, capacity, raise options, rehires). The edits are `PlaceHireEdit` and `RemoveHireEdit`. The credits shown are those left after the orders already placed.
- The Hire marker joins the build markers. `Godot/Chrome/HirePanel.cs` draws the panel. A hex that can build and hire has one popup with the tabs Build and Hire, and the choice is remembered for that hex. A hex that can only hire has the panel without tabs. Both are up to 280 px wide. Shift on a Hire marker acts as a plain click.
- Pass the viewer's `SeatPerspective` to `HireRules.Evaluate`, so that nothing unseen changes an answer.

**Tests:** each blocked reason, not enough credits, full capacity, a rehire, removing an order, and a hidden enemy that doesn't change the panel. **Verify** as in Phase 15. Look at it: hire, remove, hire again, resolve, and dismiss the unit from the selection panel.

**Documents:** `build-popup.md`, `order-lifecycle.md`, `selection-model.md`.

**Commit:** `Hire mercenaries from the map`

## Phase 18: Loss Lines of a Turn Summary

`AgentWars.Presentation/Reports` holds everything that turns a `TurnReport` into text. Nothing in it keeps state.

| File | Electron source |
|---|---|
| `ReportText.cs` | A report as sections of lines, and lines as runs (plain, flag of a side, unit type, hex code). The toast and the Reports tab draw the same object. Unlike Electron, don't build marked-up strings and parse them again |
| `LossLines.cs` | `lossSummary.ts`, `lossSummaryFromResolution.ts`, `lossToastUnitSegments.ts`, `turnLossSections.ts` |
| `StrikeLines.cs` | `missileStrikeReport.ts`, `fortificationReport.ts`, `fortificationUpdateLines.ts` |

`TurnReport.Combat` has `OwnLosses`, `EnemyLosses`, `Infrastructure`, `MissileStrikes`, `Fortifications`, `Ferries`, `AirDrops` and `HeadOnHeld`, and `UnitLoss(Unit, Owner, Cell, Cause, By)` names the cause. Where Electron prints something that the report doesn't hold, leave that line out, list it under Known Deviations and name it in your report. Don't widen `TurnReport`.

**Tests:** Electron's cases from `lossSummary`, `lossToastUnitSegments`, `turnLossSections`, `missileStrikeReport` and `fortificationReport`, with one and many units, several causes, Neutral, and six sides.

**Verify:** `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Reports"`, build, guardrails.

**Commit:** `Put a turn's losses into Electron's sentences`

## Phase 19: The Whole Turn Summary and Knockout Notices

| File in `Reports` | Electron source |
|---|---|
| `HexChangeLines.cs` | `turnReportLines.ts`, `turnReportHexCodes.ts`: hexes gained and lost, and to whom |
| `UpdateLines.cs` | The "Updates" section of `consolidatedTurnUpdateToast.ts`: units deployed, fortifications, credits, hired, deserted, unfilled, caps, and paused queues (`queuePauseUpdateLines.ts`) |
| `TurnSummary.cs` | The order of `reports-tab.md`. One section for each side: cause lines, the destroyed-in-battle sentence, the missile sentence, the fortification sentence, and the hex sentences last. Then Updates, which ends with strikes on hexes that nobody holds and the sentence about unseen battles. Null when a turn changed nothing. An optional parameter takes the sentence about unseen battles, which a later phase fills |
| `KnockoutNotices.cs` | `knockoutNotice.ts`, `knockoutNotices.ts`: compares two views' `SeatSummary.Knockout`, so each notice comes once |

Show the cap line ("Maximum human … units deployed.") only for the viewer's own report.

**Tests:** Electron's cases, an empty turn, a turn with only updates, two seats out in one turn, and no second notice when the same view arrives again.

**Verify:** as in Phase 18.

**Commit:** `Sum up a turn, and announce sides that are out`

## Phase 20: Informational Toasts and the Reports Tab

- `AgentWars.Presentation/Reports/ReportLog.cs` ports `consoleReportLog.ts`: at most 200 entries, newest first, the kinds and their labels, the turn tag, the unread count, and the filter by side, which hides only Message entries of other sides. Entries last for the match.
- `Godot/Chrome/ReportsTab.cs`: the list in Electron's order, "No reports yet this match.", "Show reports from: Everyone/…", and the disabled Replay button. The rail shows the count and hides it at zero. Opening the tab clears it. A gold dot marks the entries filed since the player last left the tab.
- `ConsoleState.IsEnabled` now takes Reports too.
- `MapToast` gets a body of `ReportText`. It already has Electron's behavior: one toast that the next one replaces, 24 s, and a close button. Add no stacking. Put the body in `Godot/Chrome/ReportBody.cs`, which the tab shares.
- `Godot/Play/MatchReports.cs` makes the entries. A turn's summary comes **after** its playback ends, and once for each turn, also when a view is sent again.
- Nothing in the list reacts to a click, as in Electron.
- Every informational toast makes one entry, and **an error toast never does.** A replay makes no reports.

**Tests:** the log's limit, order, unread count, filter and tags, and an error that isn't filed. **Verify:** the filtered presentation tests and the usual checks. Look at it after two turns with fights, and with many entries.

**Documents:** new `reports-tab.md`, `notifications-and-feedback.md`, `console.md`, `resolution-playback.md`.

**Commit:** `Report each turn in a toast and in the Reports tab`

## Phase 21: The Game Menu and the Rest of the Top Bar

- `AgentWars.Presentation/Panels/GameMenuModel.cs`: New game…, Save game…, Load game…, a line, Playback…, Charts…, a line, Offer tactical battles, How to play, a line, Leave match, Quit. Playback and Charts (with their key on the right) and Offer tactical battles are checkbox items, as in Electron. Those three, Save, Load and How to play are disabled with their tips. New game… is disabled, with Electron's tips, while the new-game screen is open and while a turn resolves. "Leave match" is new in the port, so list it as a deviation.
- `Godot/Chrome/GameMenu.cs`, with its button in the top bar. Arrow keys, Enter and Escape work as in `gameMenu.ts`.
- **New game…** and **Leave match** both lead to the new-game screen for now. Both, and **Quit** while a match runs, ask first with a `ModalDialog`. Electron asks nothing at Quit, but its matches can be loaded again, so list the question as a deviation. A match in the port can't be opened again until the core's work of G3.8 **and** the screens of G4.3 exist, and the documents name both where they say that leaving is final. The question is "Leave this match?", "The match ends and cannot be opened again in this version.", with the buttons "Leave match" and "Cancel".
- Closing the window by its own button quits without a question, as now.
- Add the readouts' tips, and the tip with unit counts (`sideUnitCountsTooltip.ts`). A player has that tip only on their **own** chip, and an observer has it on every AI side's chip. The chip of another side shows a player no counts, not even of units in sight.

**Tests:** the menu's order and states, and who gets a tip with counts. **Verify:** the filtered presentation tests and the usual checks. Use the menu with the mouse and with keys only, leave a match, and start another.

**Documents:** new `game-menu.md`, `top-bar.md`, `modes-and-transitions.md`. In `doc/devleopment-plan-godot-v2.md`, add one sentence to Milestone G8.5, at the short README of the preview: the preview's notes say that a match that the player leaves, or that is open when the client closes, can't be opened again until saving and loading exist (G3.8 and G4.3).

**Commit:** `Add the game menu, the readouts' tips and Leave match`

## Phase 22: The Title Screen

- `Godot/Chrome/TitleScreen.cs` after board 1: "GRAND STRATEGY WITH LLM COMMANDERS", "Agent Wars", and the buttons New game ("Solo, against AI commanders"), Watch a recording ("Electron recordings"), Settings and Quit. Continue, Load, Host and Join are hidden. The footer shows the version, without board 1's hint at credits in Settings, because Settings has no such page.
- The version is the assembly's informational version without the part after `+`. When the project sets none, show "Development build" and not a made-up number.
- The background is a plain dark ground. Don't load a map for it.
- `GameClient` opens on it. `match=` and `recording=` still skip it. `screenshot=` with `sides=` or `observe=` and without a map still saves the **new-game** screen, because tools use it.
- "Watch a recording…" moves here from the new-game bar. Closing a recording, and Back on its refusal, return here.
- The new-game bar gets Back, Settings and a disabled Load game. Settings opens without a match on This computer, with the Match tab disabled.
- Leave match now leads here, and the game menu's New game… still to the new-game screen.
- Read `tools/export_client.py` and `tools/check_scene.py` first, and keep both working.

**Tests:** `AgentWars.Presentation/Panels/TitleModel.cs` with its entries and the version text. **Verify:** the usual checks, every button, `match=`, `recording=` with a sample recording, and `screenshot=` in each form that `AGENTS.md` lists.

**Documents:** new `title-screen.md`, `new-game-dialog.md`, `replay-panel.md`, `modes-and-transitions.md`, `AGENTS.md` and `README.md` (what the client opens on).

**Commit:** `Open the client on a title screen`

## Phase 23: New Game Over a Running Match

- The new-game screen becomes Electron's panel: 432 px wide, a 50 px header with chevron, message and close button, a 14 px grip at the top right, and the 150 ms slide when it folds. The geometry is in `AgentWars.Presentation/Lobby/LobbyPanelPlace.cs` (`newGameDialogCollapse.ts`, `newGameDialogMove.ts`), and `Godot/Chrome/LobbyFrame.cs` draws it.
- **New game…** in the menu opens it over the running match without a question. The match goes on: planning and views continue, and the map stays visible. The close button and Escape return to the match. Without a match there is no close button.
- The message reads "Start a new {global or regional} game when ready." over a match, as in `newGame.ts`.
- **Start** over a match asks as Electron does (`startConfirmDialog.ts`). It stops the old match, frees its map, and then loads the new one. Never hold two matches' maps: the global one alone takes about 1.9 GB.
- When the new start fails or is cancelled, the old match is already gone. Show the new-game screen with the sentence of the failure.
- Keys and clicks on the panel don't reach the map.

**Tests:** placing, folding and clamping, and the message. **Verify:** the filtered presentation tests and the usual checks. Open and close it in a match, resolve a turn while it is open, start over a match, and cancel a start.

**Documents:** `new-game-dialog.md`, `modes-and-transitions.md`.

**Commit:** `Set up a new game while the match goes on`

## Phase 24: The Map Preview

- When a map is chosen, wait 400 ms for the choice to settle, then load it on the worker that a start uses (`MatchStart`). Choosing another map cancels the load. A dark ground and the map's name show until it is there.
- The preview shows the terrain of the whole map, each home's outline and a quiet fill in its side's color, and weather icons for the starting month (January until the next part adds the month's control). T adds the grid and the tech icons. It shows no units, hex codes or labels. `AgentWars.Presentation/Lobby/PreviewBoard.cs` gives the cells' looks from the rows.
- Changing a home or a side changes only the looks, never the terrain. Two sides can't share a home in the port, so Electron's gray rings aren't needed.
- **Start reuses the loaded map.** `MatchStart` takes the finished or the still running load. One load runs at a time, and exactly one owner disposes the `ElevationPack`: the preview, or the match after the handover.
- Over a running match there is **no preview**, and the running match stays on the map. Two terrains would need too much memory. List it as a deviation.
- The random region button loads once, for the final choice.

**Tests:** `PreviewBoardTests`, and the settle and handover rules in a plain class `AgentWars.Presentation/Lobby/PreviewChoice.cs` that is fed milliseconds. **Verify:** the filtered presentation tests and the usual checks. Change maps quickly ten times, start before and after the preview is there, and check in the log that the map was loaded once. Note the client's memory before and after ten changes.

**Documents:** `new-game-dialog.md`, `map-surface.md`, `doc/architecture-v1.md` (who owns the loaded map).

**Commit:** `Preview the chosen map on its terrain, and start from it`

---

# Part B: The Host, Keys and Commanders

### Rules for This Part

- G3.6 is merged. It changed `HostSession.cs`, `HostedMatch.cs`, `AiConsultations.cs`, `LocalMatch.cs`, `MatchRunner.cs`, `SessionOptions.cs`, `ObserverRequests.cs` and `SessionBroadcast.cs`. **Put new code in new files and keep edits to these to a few lines.**
- **Every note "G3.6 is merged" in this part applies.** Where it differs from the text above it in the same phase, the note decides.
- `SessionOptions.Time` is the session's clock. Use it for everything in the host that measures time, so that a test moves one clock.
- **Commander settings never become protocol messages.** The key, model, cost and activity of a commander go through an object in this process, `CommanderControls`, that `LocalMatch` owns. Nothing reachable from `ClientMessage` or `HostMessage` may hold a key, and a test proves it. A network player can therefore never ask for them.
- The session loop stays the only place that changes the match. `CommanderControls` posts events to it.

## Phase 25: Start a Match With Chosen Options

Today `HostedMatch` has one fixed `Settings` value, and `LocalMatchRequest` has only seats, a seed and a folder.

- `LocalMatchRequest` gets `MatchSettings? Settings { get; init; }`. Null keeps today's values, so the console program and every test stay as they are.
- `HostedMatch` gets a constructor or a static `Create` that takes a small record `MatchOpening(ImmutableArray<SeatRequest> Seats, MatchSettings Settings, uint Seed)`. Keep the old constructors and let them call it. Put the new record and the checks in `AgentWars.Host/Runner/MatchOpening.cs`.
- Check the settings before anything is created: turn limit and rule through `VictorySettings.ForRequest`, the starting month from 1 to 12, defined enum values. A bad value throws `ArgumentException` whose message names the option and not its value.
- Nicknames go through `Nicknames` in the core, as `SeatRequest.Nickname` does already. A nickname is never logged.
- The same seed and settings must give the same match. With the default settings the opening state is **equal to today's**: the random numbers are drawn in the same order.

**Tests** in `AgentWars.Host.Tests/Runner/MatchOpeningTests.cs`: defaults equal today's opening, each option reaches the state and `MatchView.Settings`, a chosen size changes the opening units as the rules say, each bad value is refused, and the file written to a `TemporaryFolder` reads back with the same settings.

**Verify:** `dotnet test AgentWars.Host.Tests --filter "FullyQualifiedName~MatchOpening|FullyQualifiedName~LocalMatch"`, build, guardrails.

**G3.6 is merged:** `MatchSettings.Diplomacy` and `DiplomacyOptions.cs` exist. Pass the diplomacy part through unchanged with its defaults. The public constructor of `HostedMatch` already takes `doctrines` and `diplomacy`, and puts the second into the opening state through `WithDiplomacy`. `MatchOpening` carries both in its seats and settings, so let that constructor build one. `LocalMatch` sets `SessionOptions.HostSeat`. Keep that.

**Documents:** `doc/architecture-v1.md` (starting a match), and `doc/multiplayer-v1.md` ("Every hosted match has the same starting settings").

**Commit:** `Start a match with chosen size, victory, fog and bonuses`

## Phase 26: Forces, Game Options and Nicknames

### Model

`AgentWars.Presentation/Lobby`:

| File | Job |
|---|---|
| `LobbyOptions.cs` | Immutable record of the choices with Electron's defaults, and `ToMatchSettings()`. Opening the screen resets it, except the size, which lasts while the client is open |
| `LobbyOptionTexts.cs` | Labels, choices and tips (`newGameOptionsUi.ts`, `newGameVictoryUi.ts`, `newGameBeatLimitUi.ts`, `newGameSightCuesUi.ts`, `newGameAiMessagesUi.ts`, `victoryRules.ts`, `matchTurnLimitRules.ts`) |
| `ForcesSection.cs` | Title line "Advanced tech: ⚒N+ hexes", Game size Small, Default and Large, Starting month with Randomize, and for each unit type its cap and price. Read the costs and limits from the map's rules in the core, not from a copied table |

### What the Player Sees

- **Forces** is a section of the panel. The starting month is random each time the screen opens. The preview's weather icons follow it.
- **Game Options** is an outlined button that opens a 400 px popover with: Nickname (16 characters, "Human" when empty, saved as `[player] nickname` in the settings file), Victory (Rule "Deathmatch" or "Most city hexes at turn limit"; Turn limit 20, 30, 40, 50 or 100, 50 at first, and "Unlimited", disabled, under Deathmatch), Rules (Origin, Tech, Terrain and Weather: Off, Default, High), and Other (Fog of war, Sight cues, AI-to-AI messages, Auto-start AI).
- AI-only battles (None), Beat limit, and Sight cues (unticked) are disabled with the tip that they aren't available in this version. The documents name G3.8 as the milestone that brings sight cues.
- The five agreement lists and AI-to-AI messages are **left out until Part C**. Auto-start AI shows from the phase that gives Start and Stop a meaning. Until then nothing on the screen may promise something that does nothing.
- Each AI side can have a nickname only in its commander popover, which comes later.

**Tests:** defaults, each choice in `ToMatchSettings`, a turn limit only with the second rule, the reset on opening, the kept size, and prices of a regional map. **Verify:** `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Lobby"` and the usual checks. Start a match with every option off its default and read the result in the top bar, the weather and the tooltips.

**Documents:** `new-game-dialog.md`, `settings.md`.

**Commit:** `Choose size, month, victory, bonuses and fog for a new game`

## Phase 27: The Key Store

### Files

| File | Job |
|---|---|
| `AgentWars.Core/ModelCalls/ApiKey.cs` | Two small additions: `byte[] EncryptWith(Func<byte[], byte[]> cipher)` and `static ApiKey? DecryptWith(byte[] stored, Func<byte[], byte[]> cipher)`. The key's bytes are cleared with `CryptographicOperations.ZeroMemory` afterward, also when the cipher throws. Both are public, because the core shows its internals only to its tests, so they hand the key's bytes to whoever calls them. Say in the comment that **only `KeyFile` may call them,** and prove it with a test in `AgentWars.Guardrails.Tests` that searches the C# sources. `Value` stays internal |
| `AgentWars.Host/Keys/IKeyCipher.cs` | `bool CanStore`, `byte[] Encrypt(byte[])`, `byte[] Decrypt(byte[])` |
| `AgentWars.Host/Keys/WindowsKeyCipher.cs` | `ProtectedData` with `DataProtectionScope.CurrentUser` and a fixed entropy text of this program |
| `AgentWars.Host/Keys/MemoryOnlyCipher.cs` | `CanStore` is false. Linux and macOS get this one |
| `AgentWars.Host/Keys/KeyFile.cs` | `ApiKey? Load()`, `void Save(ApiKey)`, `void Forget()`, and the static choice of the cipher |

### Rules

- The file is `commander-key.bin` in the folder that the client gives it: the folder of `user://`, through `ProjectSettings.GlobalizePath`. It starts with a four-byte mark and a version byte, then the encrypted bytes. It is apart from `settings.cfg` and from every match file.
- **The key never reaches the disk unencrypted,** not for a moment and not in a temporary file. Write the encrypted bytes to a temporary file beside it, then replace the old one.
- When the file is missing, damaged or belongs to another Windows user, `Load` returns null and logs one line without content or path. When encrypting fails, the key stays in memory, and the log says only that it was not saved. Log the type of an exception and never its message. A temporary file that a crash left behind holds encrypted bytes only, and the next save replaces it.
- Nothing is saved on Linux and macOS. The popover says so (later phase).
- Package: `System.Security.Cryptography.ProtectedData`, the newest 10.0 version, in `AgentWars.Host` only. Add its section to `THIRD-PARTY-NOTICES.md`, and let the Notices tests pass on both systems. Guard the calls with `OperatingSystem.IsWindows()` so that the analyzer stays quiet.

### Tests

`AgentWars.Host.Tests/Keys`: save and load with a cipher made for the test (XOR is enough to prove that the key's bytes aren't in the file), a damaged file, a newer version byte, a cipher that throws, Forget, and memory only. On Windows only: the real cipher round trip, and the file's bytes don't contain the key in UTF-8 or UTF-16. Skip that one on Linux with `Assert.Skip`, not with an empty pass. A captured log of all these holds no key. `ApiKeyTests` in the core for the two new methods.

**Verify:** `dotnet test AgentWars.Host.Tests --filter "FullyQualifiedName~Keys"`, `dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~ApiKey|FullyQualifiedName~KeyStaysHidden"`, build, guardrails.

**Documents:** `doc/architecture-v1.md` (secrets), `doc/licensing-and-data-v1.md`.

**Commit:** `Remember a model key encrypted for the Windows user`

## Phase 28: Commander Settings

### Host

`AgentWars.Host/Commanders`:

| File | Job |
|---|---|
| `CommanderSetup.cs` | `CommanderSetup(ApiKey? Key, string? ModelId, string? Effort, ProviderSort Sort)`, with `bool CanPlan => Key is not null && ModelId is not null`. |
| `ModelShelf.cs` | Owns one `OpenRouterClient`. `Task<ModelListResult> RefreshAsync(ApiKey, CancellationToken)`, the last list, and the facts that the popover needs (name, efforts, price, description). The client is built for tests with the address of a server on this machine |

### Presentation

`AgentWars.Presentation/Commanders`. No type here has a member that can hold a key. Where a rule needs to know about one, it takes a `bool`.

| File | Electron source |
|---|---|
| `CommanderChoice.cs` | What a row holds without its key: model, effort, sort, doctrine, nickname |
| `CommanderTexts.cs` | Labels, tips and the button's text (`commanderPopoverLabels.ts`, `commanderSummary.ts`, `openRouterProviderSort.ts`, `sideNicknames.ts`) |
| `CommanderCopy.cs` | The copy rules and button texts of `commanderSetupCopy.ts`: "Copy from Last Game (Opponent 1)", "No previous game", "Copy from Opponent 2", the copied row keeps its own nickname, and a new side copies the row above it |
| `ModelChoices.cs` | The model list, its order and labels, "— Select model —", and the efforts with "Model default" first, disabled with fewer than two levels |
| `LastGameCommanders.cs` | The commanders of the last started game as text for the settings file `[commanders]`, and the model that was picked last in any popover, with which a new row starts (Electron's `setSelectedModel`). Each has a flag that says whether it used the remembered key. It has no key |

**Tests:** Electron's cases for copying, labels and summaries, and the text round trip. In the host: the shelf against `ScriptedModelServer`, with a good list, an error that repeats the key, and a cancelled refresh. A reflection test walks every type of `AgentWars.Presentation` and proves that none has a member of type `ApiKey`.

**Verify:** the filtered presentation (`~Commanders`) and host (`~Commanders`) tests, build, guardrails.

**Commit:** `Describe a commander's settings and the models it can use`

## Phase 29: The Commander Popover, and a Match Led by Models

### Host

- `LocalMatchRequest` gets `ImmutableArray<CommanderSetup?> Commanders { get; init; }`, one entry for each seat, null for a human. `LocalMatch` builds the `ModelSeat` of each setup that `CanPlan`, with the shelf's client, the way `ModelWiring` does. Put it in `AgentWars.Host/Commanders/SeatLeads.cs` and let `ModelWiring` use the same method.
- **An AI side without a model or a key is played by the built-in commander,** as today.
- Doctrine and nickname travel in `SeatRequest`, which has both.

### Client

- `Godot/Chrome/CommanderPopover.cs`: 380 px wide, 30 px fields, in Electron's order: Nickname, API key, Model with its refresh button, Reasoning, Provider, Doctrine with its description, and the copy button. The row's button shows "Select Model", or model, effort and doctrine.
- The key field is a `LineEdit` with `Secret = true`, its context menu and drag turned off, so the key can't be copied out. It shows dots for a key that is there. The typed text becomes an `ApiKey` when the field is left or Enter is pressed, and the field then holds only a placeholder. Say in one line where the key is kept: "Saved encrypted for your Windows account." or "Kept in memory only." Trim the text. A text that `ApiKey` refuses (it throws an `ArgumentException`) shows "That is not a usable key.", and neither the text nor the exception is logged. Clear the field's undo after each entry, so that the typed text can't come back.
- Keys of the rows live in `Godot/Play/CommanderKeys.cs`, by row, in memory. Only the **first AI row's** key is remembered, as in Electron, and prefilled from `KeyFile`. Rebuilding the rows (another map, the Observe box) fills it in again.
- **When `KeyFile` is written:** at a successful start, with the first AI row's key, or with `Forget()` when that row has none. Typing or clearing a key on the new-game screen and leaving without a start changes nothing on disk. `LastGameCommanders` is saved at the same moment. This is what `commanderKeyMemory.ts` does, and a later phase adds changes during a match.
- The model list loads on a worker when a row first has a key, and again with the refresh button. Electron's sentences cover loading, failure and an empty list.
- **A launch option for tests.** Add `models=<address>` to `AgentWars.Presentation/Map/MapLaunchOptions.cs`, read as `busy=` is: only a loopback `http` address counts, and any other value is a problem and is ignored. `GameClient` hands it to `ModelShelf` and `SeatLeads` as the model service address (the console program's `ModelServiceAddress` does the same). Without it the real address is used. Add the option to the table in `AGENTS.md` and to a test of `MapLaunchOptions`. Phases 29 and 35 use it to look at a match led by models without a real key.
- **Start:** when at least one AI side has no model or key, it asks first, with Electron's question from `newGameAiStart.ts` and `startMatchAiChoice.ts` reworded for the built-in commander, title "No models set". For example: "{n} of {m} AI sides have no model or key. The built-in commander plays them. Start anyway?"
- A match whose every AI side is built-in looks and plays as before.

### Tests

- Host: a match with one model-led seat and one built-in seat against `ScriptedModelServer`, in `AgentWars.Host.Tests/Commanders/LedLocalMatchTests.cs`. Wait for a condition the way `ModelSessionHarness` does, with no short limit.
- **Key path:** `KeyNeverLeaksTests` in `AgentWars.Host.Tests/Commanders`. It plays a turn with a made-up key while the server refuses with a text that repeats the key, and then proves that the key is in no log line, no error text, no byte of the match file and no encoded `HostMessage` that the client got. A reflection test walks the types reachable from `ClientMessage` and `HostMessage` and finds no `ApiKey` and no `CommanderSetup`.
- Presentation: the question's text and when it is asked, and when the key is saved or forgotten (a plain class in `AgentWars.Presentation/Commanders` decides that from a `bool`).

**Verify:** the filtered host and presentation tests and the usual checks. Start a small model server on this machine (read `tools/measure_busy_map.py` for how it makes one), start the client with `models=` naming it and a `matches=` folder in the scratchpad, type a made-up key, and start a match. Search the settings folder, the matches folder and the client's output for the made-up key: it must be in none of them.

**Documents:** new `doc/ux/opponent-tab-commander.md` (the popover part; `doc/ux-specification.md` already routes to this name), `new-game-dialog.md`, `settings.md`, `doc/architecture-v1.md` (commander settings stay in this process), `AGENTS.md` and `README.md` (models can be chosen in the client).

**Commit:** `Give AI sides their models and keys on the new-game screen`

## Phase 30: Cancel One Commander

Every consultation of a turn runs under one token of the whole session, and `CommanderPool.ConsultModelAsync` throws without a plan when that token is cancelled. A cancelled seat would then never commit, and the match would wait for it forever.

- New `AgentWars.Host/Sessions/SeatAttempts.cs`: for each AI seat an attempt number and a `CancellationTokenSource` linked to the session's token. `Begin(seat)` starts a new attempt and cancels the one before it.
- `AiConsultations` gets a method for **one** seat, which `Start` calls for each, and passes the seat's token. `ConsultationSettled` gets `int Attempt { get; init; }`.
- `AiConsultations.Cancel(SeatId)` runs on the session loop. It cancels the seat's attempt and at once commits the plan of a seat with nothing new: `new ModelPlan(null, SeatPlanning.Of(match.State, match.State, seat))`, so its standing orders run.
- The loop drops a settlement whose attempt isn't the seat's current one, so a late answer changes nothing: no orders, no memory, no notes.
- A cancel of one seat never touches another seat's call.

**Tests** in `AgentWars.Host.Tests/Sessions/SeatAttemptsTests.cs` with `ModelSessionHarness` and `FakeModelCalls`: one of three seats is cancelled while all three wait, and the turn resolves when the others settle; the cancelled seat's answer comes later and changes nothing; two cancels in a row; a cancel after the plan was committed does nothing; a cancel on the turn's last waiting seat resolves the turn; a seat that is out; and ending the match still stops all.

**Verify:** `dotnet test AgentWars.Host.Tests --filter "FullyQualifiedName~Sessions&Category!=TwoProcess"`, build, guardrails.

**G3.6 is merged:** each seat's `TalkJob` runs before its orders. `AiConsultations.Start` evaluates all led seats (`Evaluate`), opens one talk round (`TalkRounds.OpenAsync`), and `Settle` opens the orders in `OpenAll` when the round is stored. So a cancel has two moments:

- **While the seat's orders run:** as the bullets above say.
- **While the round is open:** take the seat out of `_waiting` and cancel its talk, but **commit its empty plan only when the round has settled.** If it were committed at once and it was the last seat that the turn waits for, the turn could resolve before `TalkRoundSettled` arrives, and `TalkRounds.Store` would then drop the talks that had finished. Waiting costs nothing, because the other talking seats hold the turn anyway.
- **The job must end at once when its seat is cancelled,** also when the call ignores its token. Otherwise the round stays open for up to 75 seconds. `TalkRound.RunOneAsync` reads a cancelled token as `TimedOut` unless the host stops, so let the job itself return `TalkResult.Silent(TalkSilence.Cancelled)`.

Link the seat's token into the function of its `TalkJob`, which gets the round's token, and do the first two bullets of Phase 39 here (the token and the round's results). Leave the rest of Phase 39 for Phase 39, because it needs the status phase's watcher and the Stop and Change rules, which don't exist yet. Phase 39 then skips what was done.

**Documents:** `doc/architecture-v1.md`.

**Commit:** `Cancel one commander without stopping the others`

## Phase 31: Start, Stop and Changing a Commander

### The Rules

| Seat | Planning on | Planning off |
|---|---|---|
| AI side with model and key | Its model plans | Its standing orders run |
| AI side without one of them | The built-in commander plans | The built-in commander plans |

- **Stop** cancels every running model consultation. **Start** lets the seats plan again in the turn in progress: a seat that got standing orders from Stop in this turn takes that plan back and consults. If the turn has been resolved meanwhile, it plans the new one.
- A change of model, key, effort or provider cancels that seat's consultation and starts it again when planning is on. A change of nickname or doctrine doesn't, and a doctrine takes effect from the next consultation. This is Electron's rule in `commanderPoolClient.ts`.
- A seat whose model or key is taken away goes to the built-in commander.
- **When a change counts.** While the seat still plans, or holds only the standing-order plan that Stop gave it, a change counts in the turn in progress: its plan is withdrawn and it plans again. Once its commander's own plan is committed, that plan stays, and the change counts from the next turn.
- Planning can be on only while an active AI side has a model and a key. When the last one loses them or goes out, planning turns itself off as Stop does, with Stop's sentence.
- A changed key also ends the client's wait after "insufficient credits" (`OpenRouterClient.ForgetLimits`).
- A seat that is out can't change.
- A match starts with planning on when **Auto-start AI** is ticked, which is Electron's default, and at least one AI side has a model and a key. Otherwise it starts off. The checkbox joins Game Options now.
- **An observer's automatic next turn waits while planning is off** and a side has a model. Otherwise turns would run through on standing orders alone.

### Files

| File | Job |
|---|---|
| `AgentWars.Host/Commanders/CommanderRoster.cs` | On the session loop: the setup of each AI seat, whether planning is on, and from both how a seat plans. Gives `match.SetLedSeats` its list |
| `AgentWars.Host/Commanders/CommanderControls.cs` | Public. What the client calls from its own thread: `Start()`, `Stop()`, `Change(SeatId, CommanderSetup)`, `Cancel(SeatId)`. Each posts an event. They never block and never throw for a match that has ended |
| `AgentWars.Host/Sessions/CommanderEvents.cs` | The session events, and one handler that `HostSession.HandleAsync` calls with one line |

- `AiConsultations` asks the roster how a seat plans when it starts it, instead of reading a fixed dictionary. `SessionOptions.ModelSeats` fills the roster's first state, so the console program keeps working.
- **A seat's lead and its plan change together.** `HostedMatch.Resolve` gathers the orders of the seats in `_ledSeats` from `_modelPlans` and the standing orders, and ignores what those seats committed. A built-in seat's orders are in its commitment. A seat that changed sides with a plan in place would lose its orders or run the wrong ones. So change a seat's lead only through one new method of `HostedMatch`. It runs only while the seat has no commitment (withdrawn first, or at the start of a turn), and it removes the seat's entry from `_modelPlans`.
- Doctrine and nickname live in the match state. Change them through one new method of `HostedMatch` on the loop, with the same rules as at the start (`Nicknames.ForAiSeat`), and send the views again.
- Consulting a seat twice in one turn must start from the same state as the first time. `HostedMatch.EvaluateConsultation` writes to the state (callbacks and events of the seat), and `HostedMatch.BeginConsultation` only reads it. So keep the `ConsultDecision` of the turn for each led seat and begin again from it, without a second evaluation. A seat that gets its first model during the turn has no decision yet and is evaluated once. Test it with the Events mode.
- `HostSession.cs` must stay at 600 lines or fewer, and it has 586. Move one self-contained part out first, such as `PostAsync` with `TryPostAsync` and the event queue.
- **If one run can't finish this phase,** commit at a point where the build and its tests pass, with the host half first (roster, controls, events, the two `HostedMatch` methods and their tests), and the Auto-start checkbox and the observer's wait second. Say so in the report, and list the rest as a handoff.

**Tests** in `AgentWars.Host.Tests/Commanders/CommanderControlsTests.cs`: each row of the table, Stop while three seats wait, Stop and Start in one turn, Start after the turn went on, each kind of change, taking the model away while the seat plans, after Stop, and after its plan was committed (that plan runs once, and the built-in commander leads from the next turn), giving a model to a built-in seat in the same three moments, the last capable side losing its key, a human who was Ready when Start reopened a seat, and calls after the match ended.

**Verify:** the filtered host tests (`~Commanders|~Sessions`), build, guardrails, and the usual checks for the checkbox.

**G3.6 is merged:** Stop and Change also end a seat's talk. Use the cancel of the phase before for it, which handles an open round. What a changed model does to a seat that waits for the round, and the tests of the round, are Phase 39, which follows the next phase. `SessionOptions` has more members (`Time`, `HostSeat`), so add yours as an init property. A seat talks only when `ConsultSettings.Messages` is on, which is the default.

**Documents:** `doc/architecture-v1.md`, `doc/hybrid-ai.md` (built-in commander, Stop), `modes-and-transitions.md`.

**Commit:** `Start and stop planning, and change a commander during a match`

## Phase 32: Status, Cost and Activity

`ModelPlan` drops the result of a consultation, and `ConsultTelemetry.LineWritten` only logs. The Command tab needs both.

- `ConsultTelemetry` gets an optional `IConsultWatcher` (new, in `AgentWars.Core/Consultations`): `LineWritten(string line, bool isError)`, `CallFinished(double? cost)` (the type of `ChatUsage.Cost`) and `ToolUsed(string groupId)`. `ModelCommander` passes it on. It is null in every present use. Costs must also arrive for a consultation that is cancelled or fails later.
- `ModelPlan` gets `ConsultOutcomeKind? Outcome { get; init; }`, so that the host can tell a plan from a time-out or a failure. The pool's own deadline counts as a time-out too.
- Compare the lines with Electron's activity log (`doc/ux/ai-activity-log.md`): the summary "AI planning complete in {ms} ms: …", retries, time-outs, the tool-round limit, a model without tool support, credits, "API error: …" and a missing key. Add those that the core doesn't write. They describe calls, rounds, tools and times. **They may not hold a prompt, a reply, a message or a key.** Run each line through `ApiKey.Redact` at the source, as the transport does.
- `AgentWars.Host/Commanders/CommanderStatus.cs`: the record for one seat: kind of planning, state (`Planning` with its start time, `Ready`, `TimedOut` with the turn and waited time, `Out`, `StandingOrders`, `BuiltIn`), cost of this match, and tool counts by group. They count the present round of consultations, and go to zero when the first commander of a round starts, as in Electron.
- `AgentWars.Host/Commanders/CommanderNews.cs`: a thread-safe queue that `CommanderControls` exposes: `bool TryRead(out CommanderNewsItem item)`. Items are a status, an activity line (seat, time, text, error) or a stop reason. The client polls it in `_Process`, like the views. If the client doesn't read, keep at most 10,000 activity lines waiting, drop the oldest, and add one line that says so.
- **G3.6 is merged:** a seat counts as `Planning` from the start of its talk, and its clock runs from there. The orders deadline is what the round leaves of the 675 seconds (`TalkRounds.Elapsed`).
- Time comes from a `TimeProvider`. Costs are in memory only: they start again at zero for a new match, and the save milestones (G3.8 and G4.3) can store them.
- The stop sentences are Electron's: "Opponent planning stopped: Stop was turned off.", "Opponent planning stopped: the model changed." (also for the effort, the provider and the key), "Opponent planning stopped for a new game." and "Opponent planning stopped." A stop writes its line only when it ended a call.

**Tests:** costs of a finished, a cancelled and a timed-out consultation, two seats whose costs don't mix, the timed-out state with a `SettableTimeProvider`, tool counts by group, the dropped lines, and a server error that repeats the key: the key is in no item. One test proves that a prompt's marker text is in no activity line.

**Verify:** `dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Consultations"`, the filtered host tests (`~Commanders`), build, guardrails.

**Documents:** `doc/architecture-v1.md`, `doc/hybrid-ai.md`.

**Commit:** `Report each commander's status, cost and activity to the client`

## Phase 33: Unseen Battles, and an Observer's Turn Summary

Two facts that only the host knows:

- **Unseen battles.** Electron tells a player the continents where fights happened that they didn't see: "Unknown battle observed in Africa, Europe." `SeatPlayback` gets `ImmutableArray<string> UnseenBattles { get; init; }`, worked out in a new file `AgentWars.Core/Turns/UnseenBattles.cs` after `deriveCombatVisibilityClassification` in `readyResolutionAnnouncements.ts` and `unknownBattleContinentNames.ts`, with the continents of `GameMap.Places`. `TurnPlayed` carries the list to the seat's client, also as an init property. It holds only continent names: never a hex, a side or a count. Entries are sorted, so their order tells nothing. Electron sends the sentence "Unknown battle observed in an unidentified continent." when a hex has no continent, so the list may hold one empty text for that.
- **An observer of all sides** gets no `LastTurn`, because it belongs to a seat. `ObserverViewUpdate` gets `ImmutableArray<TurnReport> Reports { get; init; }`, filled with every seat's last report only when the observer sees all sides.
- `TurnSummary` gets the sentence, and a summary of several reports in Electron's form for an all-AI match. A loss that is in two seats' reports counts once.

**Tests:** core: a fight in sight, one out of sight, one that this seat took part in, fog off (none), and a list that stays the same when the unseen fight moves within its continent. Host: an observer who views as one seat gets no other seat's report, a player never gets `Reports`, and `MessageSizeTests` for six sides. Presentation: the merged summary.

**Verify:** the filtered tests of the three projects, the usual checks, and a look at the toast in an all-AI match.

**Documents:** `resolution-playback.md`, `notifications-and-feedback.md`, `doc/multiplayer-v1.md` (what a seat is told about fights it did not see).

**Commit:** `Tell players where unseen battles were fought, and sum up turns for observers`

## Phase 34: The Birthplace of Other Sides' Units

Electron's Bonuses tooltip is the same for every unit on the map, so a player reads an enemy's formation date, hired state and birth bonuses. The user decided that the port's shows the same. The host must send those facts, and no AI side may get them.

- New `AgentWars.Core/Views/UnitBirth.cs`: `UnitBirth(UnitId Unit, HexCell Cell, TerrainKind Terrain, OriginArea? Area, int FormedTurn)` with the init properties `bool IsMercenary` and the unit's tech tier as the core computes it from its birth hex. A client can't compute the tier, because it may not know the cities there.
- New `AgentWars.Core/Views/UnitBirths.cs` gives the records of every unit in a `MatchView` (own and others), and of every casualty that its `LastTurn` names. Electron shows a casualty's flag and tooltip in the turn summary even when the unit was never in sight. A casualty is gone from the state, so `HostedMatch.Resolve` keeps the births of the units that the turn removed until the next turn.
- **Never in `MatchView`:** scripted commanders get a `MatchView`. The records go in an init property `Births` of `SeatViewUpdate`, `ObserverViewUpdate` and `MatchEnded`, which only clients get, and in `ViewArrived` and `MatchFinished`.
- A unit that isn't in the view gets no record. A last-seen marker therefore has no Bonuses tip, as in Electron, and the client drops a record when a new view comes without it.
- `BonusesTip` now takes its facts from `Births` for every unit: Unit, DOB, the Mercenary line (`mercenaryTooltipValue` in `mercenaryRules.ts`, with upkeep and "for hire" as Electron words them), Origin, Terrain, Weather and Tech. The flag of a casualty in a turn summary and in Reports gets the same tip. `HireRules` says which Neutral units can be hired again.
- `TopBarReadouts` already takes a list of other sides' hired units. Give it those in `Births`, and draw the mark of a hired unit as a replay does. An observer's Forces number then matches Electron's.
- A replay fills `Births` where the recording holds a unit's origin. Where it doesn't, the tip leaves the line out.

**Tests.** Core: a unit in sight, out of sight and last seen, fog off, a hired unit, a Neutral unit, a casualty in sight and one that the report names without sight, and a unit that the report doesn't name. Host: each update type carries the records to a human and to an observer, an observer who views as a seat gets only that seat's, and `MessageSizeTests` with six sides and fog off. **AI sides:** a `MatchView` as JSON holds no birth of another side's unit, the built-in commander's plan is the same with and without this change, and no prompt, briefing or tool result of a model-led side changes (the parity tests of `reference/ai-rules` and `reference/talk-rules` must pass without an edit). Presentation: the tip of an enemy in Electron's cases.

**Verify:** the filtered tests of the three projects (`~UnitBirth|~Views`, `~Births|~MessageSize`, `~Tooltips|~TopBar`), build, guardrails, and the usual checks. Look at the tip of an enemy coin, of an enemy in the callout and of a casualty in a toast.

**Documents:** `doc/multiplayer-v1.md` (the sentences that a seat never learns a birth hex, birth terrain or area name, and From its perspective), `stack-callout.md` (the same sentence), `selection-panel.md`, `hex-tooltips.md`, `top-bar.md` (its deviation about Forces goes), `doc/architecture-v1.md` (protocol, and the sentence that other units come "never" with their birth hex). Search `doc/` for "birth" and correct what is left.

**Commit:** `Tell human players the birthplace of the units they see`

## Phase 35: The Command Tab's Cards and the Status Line

- `AgentWars.Presentation/Commanders/CommanderCard.cs` ports `commanderCardState.ts`, `commanderStatus.ts` and `commanderPlanningStatus.ts`: the chips "Planning {m:ss}", "Ready", "Standing orders", "Timed out" and "Out, turn {N}", the detail "No reply in {m:ss} of {m:ss} on turn {N}. Its standing orders ran instead.", and the sentences "Planning is on for all {n} commanders." and "Planning is off." The built-in commander is new, so its chip reads "Built-in", and its card has no cost. {n} counts the commanders with a model.
- `Godot/Chrome/CommandersTab.cs` and `CommanderCardRow.cs`: the Start or Stop button, one card for each AI side with its flag and name, chip, cost and summary button, and "cost this match".
- **Start** is disabled, with Electron's tip, until an active AI side has a model and a key. Clicking Start folds the console and keeps the chosen tab, as in Electron, and so does every successful start of a match. Stop doesn't fold it.
- The console opens on this tab while observing, and Orders is disabled then. `ConsoleState` takes `bool isObserving`.
- `Godot/Chrome/ConsoleStatusLine.cs`: the footer's dot, sentence ("Commanders off", "Commanders ready", "Commanders planning · {a} of {b} ready", "Planning · …" while observing), model name and cost.
- The client keeps the state in `AgentWars.Presentation/Commanders/CommandersModel.cs`, fed by `CommanderNews`. The clock of a planning card moves once a second without new nodes.
- In a network match a client that isn't the host has no `CommanderControls`. The tab then shows the cards from the seats' public state, without cost, buttons or log. No screen can join one yet, so only a test of the model covers it.

**Tests:** Electron's cases, the built-in chip, all states, and the line while observing. **Verify:** the filtered presentation tests and the usual checks. Look at it with built-in commanders, and with two model-led sides against a model server on this machine (`models=`, Phase 29).

**Documents:** `opponent-tab-commander.md`, `console.md`, `console-command-bar.md` (its line that a Stop button is still to come: Electron has Stop only on this tab), `top-bar.md`.

**Commit:** `Show the commanders' state and cost, and start and stop them`

## Phase 36: Commander Settings During a Match

- The card's button opens `CommanderPopover`, the same control as on the new-game screen, titled "{name} commander" and without the copy button. The card's button is disabled for a side that is out.
- A change also updates what is remembered: `LastGameCommanders`, and for the first AI side `KeyFile`. There an emptied key field calls `Forget()`.
- Each field applies when it is left, through `CommanderControls.Change` or the nickname and doctrine change. Typing a key or picking a model in the last missing field makes the seat plan when planning is on.
- **The footer has no Stop.** In Electron, Start and Stop are only on the Commanders tab, and Ready reads "AI: {m:ss} (x{n})", disabled, while {n} commanders plan (`readyButtonLabel.ts`). The port lets a player be ready before the commanders, and take it back. Keep that, and use Electron's time and count wherever `ReadyState` says that the turn waits for commanders.
- **Deferred consultation.** Electron starts planning after the player's playback ends. The port's host starts it at once, because a host with several players can't wait for one client's animation. The cards therefore show "Planning" only after the playback, but their clock counts from the true start. List this as a deviation: the turn is the same and shorter.

**Tests:** which fields show and apply, and the button's states in `ReadyStateTests`. **Verify:** the filtered presentation and host tests and the usual checks. Change a model while it plans, and watch that the other seat goes on.

**Documents:** `opponent-tab-commander.md`, `console-command-bar.md`, `order-lifecycle.md`.

**Commit:** `Change a commander while the match runs`

## Phase 37: Tool Groups and the Activity Log

- **Tool groups.** The heading "Tool groups" with "uses this consult, all" beside it, and two columns with one cell for each group of `ToolGroups.Registry`: **one count** (the uses by all commanders in the present consult) and the label. Pressing the count switches the group, and it looks pressed while the group is on. All groups start on, and none is locked. The last cell is Events, which is `ConsultMode.Events` when ticked and `EveryTurn` otherwise. `CommanderControls.ChangeTools(ImmutableArray<string> groups, bool events)` sets them for **all** model-led seats, from each one's next consultation. A model without tool support leaves the cells as they are. A change while a commander plans doesn't cancel it. Change `ConsultSettings` through `with`, so that its `Messages` switch stays on.
- **Activity log.** `AgentWars.Presentation/Commanders/ActivityLog.cs`: the filter by commander (lines without a side are hidden while one is chosen), the local time before each line, the tag "T7 name", the stop sentences, and a one-line copy of each turn summary. Electron never removes a line during a match. The port keeps the newest 10,000, so that a long match of six models can't slow the client: list that as a deviation. A new match clears the log. `Godot/Chrome/ActivityLogView.cs` draws it with a `RichTextLabel` whose text isn't parsed as markup, goes to the newest line when the tab opens, and follows new lines unless the reader has scrolled up (Electron always follows, so list that). Lines can be selected and copied.
- The log is for this screen only. It isn't written to a file.

**Tests:** the counts, the limit, the filter, tags across turns, a line that looks like markup, and a change of groups that reaches the next consultation's tool list (host). **Verify:** the filtered presentation and host tests, and the usual checks. Look at it with 10,000 lines: no frame may take over 33 ms while lines arrive.

**Documents:** new `opponent-tab-tool-groups.md` and `ai-activity-log.md`. `doc/ux-specification.md` already routes to these names.

**Commit:** `Switch tool groups and read the commanders' activity`

## Phase 38: The Match Tab, Read-Only

- `AgentWars.Presentation/Settings/MatchTabModel.cs`: every option of the match from `MatchView.Settings`, with the labels of `LobbyOptionTexts`, so both places say the same.
- `Godot/Chrome/MatchOptionsPage.cs` draws it as in Electron's dialog during a match, with all fields locked and Close. Until options can change, the note reads "These are the settings in force."
- Settings opens on this tab in a match, and on This computer without one.
- **In a replay** the tab shows only what `SnapshotViews` reads from the recording. Every other value in that view is a default and not the recorded match's, so leave its row out. That holds for the message and agreement options too, when they join the tab.

**Tests:** each option's label and value, an observer's view, and a replay without the rows that a recording doesn't fill. **Verify:** the filtered presentation tests and the usual checks.

**Documents:** `settings.md`, `doc/ux-specification.md` (Settings, Built so far), `top-bar.md`.

**Commit:** `Show the match's options in Settings`

---

# Part C: After Commander Messages

## The Gate

**The gate is open:** `origin/main` with G3.6 was merged into this branch on December 14, 2026, and each name below was compared with the merged code. **No coding agent merges.** Run this before each phase of this part:

```powershell
git fetch origin
git cat-file -e origin/main:AgentWars.Host/Sessions/OptionRequests.cs; $LASTEXITCODE
git cat-file -e HEAD:AgentWars.Host/Sessions/OptionRequests.cs; $LASTEXITCODE
git cat-file -e HEAD:AgentWars.Core/Views/MessageVisibility.cs; $LASTEXITCODE
```

Each must print 0. If one doesn't, **stop before the phase**. Change nothing, and report that the phases of this part are left and why.

The names below are those of the merged code. Where a later phase names something else, the code decides.

| Merged code | Meaning |
|---|---|
| `MatchSettings.Diplomacy` (`DiplomacySettings`) | AI-to-AI messages, the five agreement allowances, `KnockedOutMayMessage`, `RevealDirectMessages` |
| `ChangeOptionsRequest`, `OptionRequests`, `CanChangeOptions`, `NotHostSeat`, `InvalidOptions` | The host seat changes message and agreement options during a match. **Don't widen this request:** it sets both at once |
| `MessageAudience` (`AgentWars.Core/Diplomacy`), `MessageVisibility` and `MessageReader` (`AgentWars.Core/Views`), `MessageFeed` (`AgentWars.Host/Sessions`), `MessagesUpdate` with `MessageLine` (`AgentWars.Host/Protocol`) | Who may write, who may read, and what a client is sent. The client gets them as a `MessagesArrived` update, which `PlayedMatch.ReadUpdates` ignores today |
| `MatchState.Diplomacy` (`MatchDiplomacy`) | Messages, stances and agreements, **only their latest state** |
| `SeatDiplomacy` in `MatchView.Diplomacy` | A human seat's recipients, drafts and agreements with itself (`AgreementWithYou` with `AgreementState`). `None` for an AI seat and for an observer |
| `CommanderDiplomacy.For(state, seat)` | What an AI side may read: its own rows. Prompts read agreements and stances only through it, and that must stay so |
| `ViewArrived.CanChangeOptions`, from `SeatViewUpdate` and `ObserverViewUpdate` | Whether this client may change options. `OptionRequests.MayChange(SeatId?)` decides it from the seat that the connection holds |
| `AgreementDecision` (an enum: Keep, Break), `AgreementRecorded`, `AgreementRecords`, `SideAgreement`, `SideStance`, `AgreementView`, `AgreementStanding`, `AgreementClosure`, `AgreementEvidence`, `AgreementLedger` | Types of `AgentWars.Core/Diplomacy`. Don't give a new type one of these names |
| `TalkRounds` and `TalkRoundSettled` (`AgentWars.Host/Sessions`), `TalkRound`, `TalkJob`, `TalkRequest`, `TalkResult` and `TalkResults` (`AgentWars.Core/Talk`) | The talk that runs before the orders of a turn. `TalkResult.CostUsd` holds the cost of the call |

**Names to keep apart.** "Public" is a channel where humans write. A commander's **broadcast** is its one-line propaganda, and a **strategy note** is its plan in words. Neither is a message. Never put one in `MessagesUpdate`.

## Phase 39: Cancelling a Commander's Talk

**Do this phase right after Phase 32.** Phase 30 has built the first two bullets. Check them and go on.

- The seat's token from `SeatAttempts` goes into its `TalkJob` as well as into its orders. Cancelling a seat during the talk round ends only that seat's talk and its consultation of this turn. The round closes when the other seats have finished.
- The round's results are stored once, when it closes. A talk that had finished before the cancel stays in them, and a cancelled talk counts as silent.
- A talk is a paid call. `ModelCommander.TalkAsync` and `TalkRequest` report its cost and its errors to the `IConsultWatcher` of the status phase, also when it is cancelled.
- Stop, a changed model, and a model or key taken away during the talk round follow the same rule. Each also changes the seat's entry in `AiConsultations._waiting`: Stop and a removal take it out, and a changed model replaces its `ModelSeat`, so that the new model writes the orders when the round closes. A seat that Start brings back after the talk round has closed plans its orders without a new talk, so the order of talk and orders stays the same for all.
- Built-in commanders don't talk. A seat that changes from the built-in commander to a model joins the next turn's talk.
- `HostSession.cs` must stay at 600 lines or fewer.

**Tests** in `AgentWars.Host.Tests/Commanders/TalkCancelTests.cs`: cancel one of three seats in the round, cancel the last seat that the round waits for, Stop in the round, Start after it, a cancelled talk that writes no message, stance or agreement, a talk that had finished before the cancel and stays, the cost of a cancelled talk, and the same match without a cancel giving the same messages as before this change.

**Verify:** `dotnet test AgentWars.Host.Tests --filter "FullyQualifiedName~Talk|FullyQualifiedName~Commanders|FullyQualifiedName~AiConsultations"`, build, guardrails.

**Documents:** `doc/architecture-v1.md`, `doc/commander-messages.md`.

**Commit:** `End a commander's talk when it is cancelled`

## Phase 40: Change Victory, Turn Limit and Bonuses During a Match

- A **new** request beside the existing one: `ChangeRulesRequest(VictoryRule Rule, int? TurnLimit, MatchBonusLevels Bonuses)` in `AgentWars.Host/Protocol`, where the third is a new record of the four levels without the starting month. `AgentWars.Host/Sessions/RuleRequests.cs` handles it. It uses the host-seat check, the rejections and the codec of `OptionRequests`.
- Electron's limits (`matchTurnLimitRules.ts`, `matchOptionsDialog.ts`): a turn limit not earlier than the current turn, and everything takes effect from the resolution of the turn in progress, "from the next turn" for the player. Size, starting month, fog and seats can't change.
- A change that arrives while the turn resolves counts for the turn after. Every client gets new views, so all players read the same options.
- **Who may change:** the host seat. In a match without a human seat there is none, while Electron's watcher can change options. So the **local observer of an all-AI match counts as the host**, for both requests. Mark the connection that `LocalMatch` makes itself, never one from a socket. `CanChangeOptions` is true for that observer. Today `OptionRequests.MayChange` takes only a seat, and an observer of an all-AI match holds none, so both callers must pass the connection's mark too: `SessionBroadcast.ObserverViewFor` and the `ChangeOptionsRequest` line of `HostSession.HandleRequest`.
- Prompts that quote the turn limit or bonuses must read the new values: check with one exported prompt test or a new one.

**Tests** in `AgentWars.Host.Tests/Sessions/RuleRequestsTests.cs`: each option, a limit in the past, the rule changed on the last turn, a bad enum, a second human, a knocked-out host seat (follow what `OptionRequests` does), the local observer, a socket observer who is refused, and codec round trips.

**Verify:** the filtered host tests (`~RuleRequests|~Options|~Protocol`), build, guardrails.

**Documents:** `doc/multiplayer-v1.md`, `doc/combat-rules-v4.md` if it says that options are fixed, `doc/architecture-v1.md` (protocol).

**Commit:** `Let the host change victory, turn limit and bonuses during a match`

## Phase 41: Every Option on the Match Tab and in Game Options

- **Match tab.** With `CanChangeOptions`, the fields that can change are open, **without** a note, and with Apply and Cancel. Apply sends only what changed: `ChangeRulesRequest`, `ChangeOptionsRequest`, both, or nothing. The dialog closes when the host has accepted. A refusal shows in the dialog's note line and not as a toast ("The settings could not be saved." when there is no better reason), and the fields go back to the view's values.
- While playback runs or a turn resolves, the fields are locked, with Electron's note "These are the settings in force. They can be changed while you plan a turn on the world map." Everyone else sees everything locked, with Close.
- Nickname, size, month, fog and Auto-start AI are always locked. The tip of Auto-start is "Use the Commanders Start/Stop button to turn planning on or off during a match."
- The turn limits offered are those of 20, 30, 40, 50 and 100 that aren't before the current turn. With none left, the rule "Most city hexes at turn limit" is disabled.
- While AI-to-AI messages are off, the agreement lists are disabled with Electron's sentence. A replay shows no row of the message and agreement options.
- AI-to-AI messages and the five agreement lists (Off, Exclusive, Default, Unlimited) join both the tab and Game Options on the new-game screen. `AgreementAllowance.Limited` is the label "Default". `LobbyOptions.ToMatchSettings` fills `Diplomacy`.
- The options about messages of knocked-out humans and about revealing direct messages are on the tab **read-only for everyone**, with the labels and sentences of `doc/multiplayer-v1.md`. Nothing on the new-game screen changes them yet.
- A view that arrives while the player edits keeps their edits, and marks a field whose value in force changed meanwhile.

**Tests:** which fields are open for whom, what Apply sends, a refusal, an edit that a new view meets, and every label. **Verify:** the filtered presentation (`~Settings|~Lobby`) tests and the usual checks. Change every option in a match, resolve a turn, and read it again. Do it in an all-AI match too.

**Documents:** `settings.md`, `new-game-dialog.md`, `doc/ux-specification.md` (Settings, and the lobby's sentence that the console sets the options for messages and agreements until the lobby exists), `doc/commander-messages.md` (where the options are), `doc/multiplayer-v1.md` (Match Options and Commanders).

**Commit:** `Set every match option before and during a match`

## Phase 42: Broadcasts and Strategy Notes for Every Human

The user's rule: during a match every human client gets every commander's strategy notes and broadcasts, whether its player is still in, is out or only watches. **No AI side ever gets another side's strategy note,** not in a prompt, a briefing, a tool result, a talk or a view.

### The Message

`AgentWars.Host/Protocol/CommanderWordsUpdate.cs`: `CommanderWordsUpdate(bool IsRestart, ImmutableArray<CommanderWords> Lines) : HostMessage` and `CommanderWords(SeatId From, int TurnNumber, string? Broadcast, string? Strategy)`.

- A line replaces an earlier one of the same side and turn. `IsRestart` empties the client's list first.
- `AgentWars.Host/Sessions/WordsFeed.cs` works like `MessageFeed`: it keeps each client's position, sends only what is new after each settled commander, and sends all on the first view after a connection, in parts of at most 100 lines. With a strategy note of a few thousand characters, a part stays far under the 1 MB limit of a socket line. Cap a part at 250,000 characters as well.
- Source: `Memory.TurnNotes` and `Memory.Broadcasts` of every AI seat. Both keep every turn, also after the side is out, so a client that joins late gets the whole match. A `TurnNote` also holds a message text and summaries of losses: send only its `StrategyText`. A second consultation in one turn replaces that turn's text, so compare texts and not only counts.
- `SeatClient` gets a `ClientUpdate` for it. Scripted players of the console program ignore it.
- **Never put these in `MatchView`:** built-in commanders get a `MatchView`.

### Tests

- `WordsFeedTests`: new lines once, a late connection, a knocked-out human, an observer, several humans, and the parts.
- **Secrecy:** `AgentWars.Host.Tests/Sessions/CommanderSecretsTests.cs`. A match with three AI sides and two humans, where one side's note holds a marker text. The marker must be in **no** other side's situation prompt, briefing, talk prompt, or result of any tool in `ToolCatalog`, and in no `MatchView` as JSON, the own side's view included. Repeat after one human is knocked out, after one AI side is out, and in an all-AI match with an observer. The own side's next prompt may hold it. Every human client has it.
- Make the list of tools come from the catalog, so that a tool added later is covered.

**Verify:** the filtered host tests (`~WordsFeed|~CommanderSecrets|~Protocol`), build, guardrails.

**Documents:** correct the sentence that strategy is never sent in `doc/multiplayer-v1.md` ("No view or message holds a commander's memory, strategy, prompt or key" and the sections on what a human sees), `doc/hybrid-ai.md`, `doc/architecture-v1.md` and `doc/commander-messages.md` (What a Human Sees, and Differences From the Reference). Memory, prompts and keys are still never sent. Search `doc/` for "strategy", `doc/ux/` and the development plan included.

**Commit:** `Send every human the commanders' broadcasts and strategy notes`

## Phase 43: Messages Between AI Sides for Every Human

The user's rule: every human reads what AI sides write to each other during a match, also while playing, as in Electron. Today a player gets only Public and the lines to or from their own seat.

- In `AgentWars.Core/Views/MessageVisibility.cs`, `CanRead` also says yes to a `MessageReader.Player` when **both** the sender and the recipient are AI seats. Nothing else in it changes. With several humans, a line between one human and an AI side stays private to that human until the match ends, a line between two humans keeps its rule, and Public does too.
- `MessageFeed` asks `VisibleTo`, so players then get the new lines, also in the history after a new connection. Check that its parts stay under the size limit with six sides.
- What an AI side reads goes through `CommanderDiplomacy` and the talk and orders prompts, never through `MessageVisibility`. Don't touch those.
- Correct the orienting comments of `MessageVisibility` and `MessageReader`.

**Tests.** `MessageVisibilityTests`: the whole table of reader (player, player who is out, watcher, everyone) and line (AI to AI, own human to AI, other human to AI, human to human, Public), with one human and with two. Name these cases on their own: with two humans, a line between one human and an AI side is hidden from the other human while the match runs, also when that other human is out, is shown to an observer, and is shown to everyone once the match has ended. Correct the tests of G3.6 that expect a player not to see AI lines (`SeveralHumansTalkTests`, `ManySidesDiplomacyTests`, `ManySidesMessageTests`), and look at each change: only lines between two AI seats may be new. Extend `CommanderSecretsTests`: a message between two AI sides is in no prompt, briefing, tool result or `MatchView` of a third AI side.

**Verify:** `dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~MessageVisibility|FullyQualifiedName~Diplomacy|FullyQualifiedName~Talk"`, the filtered host tests (`~Message|~CommanderSecrets`), build, guardrails.

**Documents:** `doc/commander-messages.md` (the table of readers, and "What a human reads" under Differences From the Reference), `doc/multiplayer-v1.md` (Messages: "Each human sees only Public and their own direct messages" is no longer right, and any row of the decisions table that says it), `doc/ux-specification.md` (the **Messages** item under the decisions about several humans) and `doc/architecture-v1.md` (Messages).

**Commit:** `Let every human read what AI sides write to each other`

## Phase 44: The History of Agreements, Stances and Postures

The match keeps only the latest state of each, but Electron's charts draw them turn by turn. The host must keep the history, or the charts milestone would have nothing to draw for past turns. **Keep it small:** milestone G3.8 owns the recorder and the per-turn statistics, and will extend this.

### State

New folder `AgentWars.Core/Relations`, and one new member `MatchState.Relations` (`RelationsHistory`), **beside** `Diplomacy` and not in it, so that nothing that reads for an AI side comes across it. Its records must not repeat a name of `AgentWars.Core/Diplomacy`, where `AgreementDecision` is an enum:

| Record | Members | When |
|---|---|---|
| `StanceEntry` | Seat, Toward, TurnNumber, Stance, Trust, Threat, ReportedTurn | Each AI side's stance toward each other side, at each turn boundary. The turn in progress is read from `Diplomacy` |
| `AgreementEntry` | Id, Seat, Counterpart, Kind, Against, StartTurn | Once for each agreement |
| `AgreementVersion` | Id, TurnNumber, Status, EndTurn, Terms, Zone, and a nested record for Intent and Reason | The last state of each turn in which it changed |
| `AgreementVerdict` | Id, TurnNumber, Decision, Reason | One for each turn in which the keeper decided to keep or break |
| `AgreementAttack` | Id, TurnNumber, Units | Units of the counterpart that the keeper destroyed by fire, air strike or missile while the agreement was active |
| `PostureEntry` | Seat, TurnNumber, Posture, Declared, Acting | One for each AI side still in the match, at the end of each turn |

- `AgreementAttack` is what Electron marks as a breach (`agreementStrip.ts`, `readAttacks` in `agreementHistoryRead.ts`). Electron keeps the attack losses of every pair of sides. The port keeps only those that concern an active agreement, because the rest are statistics.
- **Posture** follows `readPostureReports` and `postureActing` in `postureReportsRead.ts`. `Posture` is `CommanderMemory.Posture?.Posture`, or `Postures.Default` when none is stored, and `Declared` says whether one is stored. `Acting` says whether the posture's lead activity ran, read after the turn's resolution. Overland: `Memory.Campaign` is in its assault phase by land. Maritime: one of `Memory.Operations` goes by sea and is in transit or assault. Blitz: one goes by air. Strangle: the side launched a missile in this turn, which `FullPlayback.Launches` of the turn's result lists for every owner. The port's state doesn't hold past postures or `Acting`, so both must be recorded here.
- A pure function `RelationsRecorder` gets the history and the states before and after a step, and gives the new history. A `SideAgreement` row is never removed from `Diplomacy`, and holds its `Status`, `UpdatedTurn`, `Decision` and `DecisionTurn`, so comparing the rows finds every change of an agreement, whatever caused it: a talk, a reply, a knockout, an option change or an agreement that another one replaced. `TalkStored.Recorded`, the lists of `AgreementRecorded` and `AgreementEnforcementResult.Closed` hold the same changes, and nothing stores them. Don't collect those lists as well, and leave `KnockoutConsequences.Apply` as it is. The merged code removes no row. `Lapsed` and `Expired` are worked out on read (`AgreementRules.Standing`) and never stored, so an agreement of a side that goes out, or one whose end turn passes, has no new version. The reader of the history works them out from `EndTurn` and the turn each side went out.
- The attacks can't be read from the rows. Take them from the losses that the turn's resolution gives, with the owners responsible. `AgreementEvidence` already counts losses between the parties of an agreement for the prompts: use the same source, which is `TurnNoteHistory.CombatRecordTurns` on the keeper's `Memory.TurnNotes` and `SideCombatRecords`. The losses that count are those of `CombatRecordCategory.ResponsibleAttacked` (ranged fire, air strike, missile), as in Electron's `attackUnitsByAttacker`.
- Call the recorder where the talk round and each consultation settle, after a change of options, and after a turn resolves. It draws no random number, and the game's results don't change.
- The reason of a **stance** isn't kept here, because no chart of Electron shows it.

### File

**One** new table, `relations_history`, with its own class in `AgentWars.Core/Storage/Tables` in the pattern of `SideStancesTable.cs`: the kind of record, the turn, two key columns and the record as JSON through `StoredJson`, with a primary key over the first four. It writes nothing else and nothing else writes it. Raise `MatchFileSettings.FormatVersion` from 4 to 5. Nothing reads older files, and the raise to 4 wrote no migration, so write none.

**Tests:** the recorder for each record, each posture acting and idle, a side that declared nothing, an agreement that changes twice in one turn, one that a knockout closes, one that a changed option closes, one that another replaces, a side that goes out, storage round trip with `StoredStates` and `StoredStateCoverageTests`, and the parity tests of a turn that still pass without change.

**Verify:** `dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Relations|FullyQualifiedName~Storage|FullyQualifiedName~Turns"`, build, guardrails.

**Documents:** `doc/architecture-v1.md` (state, file format number), `doc/commander-messages.md`. In `doc/devleopment-plan-godot-v2.md`, add one short sentence at milestone G3.8: the history of agreements, stances and postures exists in the match and its file, and the recorder extends it instead of building it again. Change nothing else there.

**Commit:** `Keep the history of agreements, stances and postures in the match`

## Phase 45: Agreements, Stances and Postures for Every Human

The user's rule: during a match every human client gets every commander's agreements with their terms, intent, reasons and decisions, every commander's stances, also between two AI sides, and every commander's posture. **No AI side gets another side's.** No screen shows them yet, and no chart is built: they are for the charts milestone.

### The Message

`RelationsUpdate(bool IsRestart) : HostMessage` with the init properties `Stances`, `Agreements`, `Versions`, `Verdicts`, `Attacks` and `Postures`, which hold the records of Phase 44.

- A record replaces an earlier one with the same key: Seat, Toward and TurnNumber for a stance, Id for an agreement, Seat and TurnNumber for a posture, and Id and TurnNumber for the others. The order of updates then doesn't matter.
- `AgentWars.Host/Sessions/RelationsFeed.cs` sends what changed since the client's last update: after the talk round, after each settled commander, and after each turn. A new connection gets the whole history.
- **Size.** Six AI sides have 30 stances and 6 postures, about 4 KB for each turn. With the default allowances a side has a few open agreements, and the usual turn is under 8 KB, so a hundred turns are under 1 MB. At worst, with unlimited allowances, a side may hold five open agreements with **each** other side (`AgreementLimits.MaxOpenPerSide`): 150 versions of at most about 700 bytes, or 105 KB in one turn, and about 10 MB in a hundred. So send the history in parts of at most 200 records of all kinds together, about 140 KB, far under the 1 MB limit of a socket line. Measure the true sizes in a test and write them in `doc/architecture-v1.md`.
- `SeatDiplomacy` stays as it is: it holds what a seat needs to write messages, and this feed holds the whole record. The client never merges them.
- The client keeps the records in `AgentWars.Presentation/Relations/RelationsRecord.cs`, an immutable store with `Apply(update)`. It answers what Electron's `AgreementHistory` and `RelationshipReport` hold, so the charts milestone needs no further change in the host.
- **Not sent:** hexes taken and the sides' statistics. The written reason of a **stance** isn't sent either, because Electron never shows it to the player: its `RelationshipReport` holds only the two sides, the stance, trust and threat, and the charts document names no reason.
- The replay of Electron recordings isn't changed.

### Tests

- `RelationsFeedTests`: changes only, a late connection that ends with the same store as one that was there from the start, a lost and renewed connection, parts, knocked-out humans, observers and several humans.
- `MessageSizeTests`: the largest part with six sides and the longest terms.
- **Secrecy:** extend `CommanderSecretsTests`: marker texts in the terms, reason and decision of an agreement between two AI sides, a stance that only one side has, and a posture that only one side declared. A third AI side sees none of them in a prompt, briefing, talk prompt, tool result or view, with several humans and after a knockout. The counterpart sees only what `CommanderDiplomacy` gives it, so never the intent or the decision's reason. Every human client has them.

**Verify:** the filtered host (`~Relations|~CommanderSecrets|~MessageSize`) and presentation (`~Relations`) tests, build, guardrails.

**Documents:** `doc/commander-messages.md` (What a Stance Is, What a Human Sees, and Differences From the Reference: the sentences that terms, intent, reasons, decisions and stances are never sent are now wrong for human clients and stay right for AI sides), `doc/architecture-v1.md` (protocol, sizes), `doc/hybrid-ai.md`. In `doc/multiplayer-v1.md`, replace "What a human sees of agreements", and correct **Charts, Relationship Graph and Replay** and its row in the decisions table: during a match, charts show everything with one human. With several, every human gets all the AI sides' numbers and relations, and another human's units, production and credits only once the match ends. This was decided on December 14, 2026 and replaces the rule of December 11. Say that G4.3 builds it. Correct the same in `doc/ux-specification.md` (the items **Charts, the relationship graph and replay** and **Messages**, which says that a human never gets terms or reasons), and change the paragraph of `doc/architecture-v1.md` about agreements in a view to say that `SeatDiplomacy` holds no terms but the new feed does. Replay of a live match keeps its rule of December 11. Then search `doc/`, `doc/ux/` and the development plan for "terms", "stance", "posture" and "only what their", and correct what is left. In the G4.2 part of `doc/devleopment-plan-godot-v2.md`, say that the charts milestone finds this data in the client.

**Commit:** `Send every human the commanders' agreements, stances and postures`

## Phase 46: The Message Window

- `AgentWars.Presentation/Messages/MessageTabs.cs` ports `commanderMessageTabs.ts`, `mapToastBody.ts` and `commanderPropaganda.ts`: one tab for **each** AI opponent in side order. A tab is disabled until its commander said something, or until the reason for its silence is known: "No commander model is set.", no reply in time, "Knocked out on turn {N}.", no new consult was required, or "The consult failed." (`formatCommanderAbsenceMessage`). It shows its broadcast in italics after Electron's icon (`PROPAGANDA_ICON`), one line for each message in side order, and "Strategy: …". The host's commander news give the reason. A client without them (not the host) shows no reason. The built-in commander never speaks, so its tab says nothing and stays disabled: list that.
- **What a player sees:** every broadcast and every strategy note, the messages to their seat, the messages between two AI sides, and what else `MessagesUpdate` holds for them. The host decides what a client gets, so the client filters nothing by itself.
- The window is a toast with tabs, as in Electron (`commanderMessageTabsUi.ts`): when it opens, 24 s from the newest words, its close button, and a commander's new words that choose its tab.
- `Godot/Chrome/MessageWindow.cs` draws it. Texts of commanders are untrusted: show them as plain text, never as markup, and take side codes out of them only through `sideCodeDisplayText.ts`'s rules, in `AgentWars.Presentation/Messages/SideCodeText.cs`.
- It has no field to write in. Writing is the chat panel (G4.6).
- It doesn't open during playback, and waits until it ends. A replay has none.

**Tests:** Electron's cases, each reason for silence, several humans, an all-AI match, a text that looks like markup, a very long word, and a side without a word. **Verify:** `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Messages"` and the usual checks. Look at it with commanders that answer from a model server on this machine.

**Documents:** `notifications-and-feedback.md`, `doc/commander-messages.md`.

**Commit:** `Show what the commanders say in a window`

## Phase 47: Commanders' Messages in Reports

- A commander's words of a turn make one Reports entry, as `messageReportBody` in `consoleReports.ts` draws it: sender with flag, broadcast, "To {name}: …" lines in side order, and "Strategy: …".
- The entry also shows the model's label at the right, the strategy line is muted, and side codes in it are replaced by names as in the window. A reason for silence makes no entry.
- The entry is updated, and not added again, when its commander's later words arrive in the same turn. The filter "Show reports from" now finds entries by their sender.
- After a restart of a feed the log doesn't repeat entries that it has.
- Cut nothing: long notes wrap. The list keeps its 200 entries and its speed.

**Tests:** one entry for each side and turn, an update, a restart, the filter, and the unread count, which counts an updated entry once. **Verify:** the filtered presentation tests (`~Reports`) and the usual checks. Look at it.

**Documents:** `reports-tab.md`, `doc/commander-messages.md`.

**Commit:** `Keep the commanders' messages in Reports`

## Phase 48: Frame Times, Documents and the Record

- **Frame times.** Run `measure=` on the global map with six sides and `python -m tools.measure_busy_map`. Compare with **Measured Frame Times** in `doc/architecture-v1.md`, and add the numbers. If a view is over the target and wasn't before, find the cause and fix it. Measure once with Weather, Tech and Production on, too.
- **Search for what is stale.** Run `git grep -n "G4.2"` over `doc`, `AGENTS.md`, `README.md`, `.cursor` and the code. No line may say that something of this milestone is still to come.
- **Every element document** names its real code entry points and lists every remaining difference with its reason. Check each row of **Scope and Sources** against the client, and each row of **Not Here** against the screen.
- `doc/devleopment-plan-godot-v2.md`: mark G4.2 as built, with what was checked and what is left over, in the layout of G4.1 and G4.5. Name the leftovers: How to play, the legend's theme list, place names on the map (G7.4), and sight cues and loading (G3.8 and G4.3). The line "To G4.2" under G4.5 named two things, the Watch a recording button and the observer's Forces number: say that both are done.
- `AGENTS.md` and `README.md`: what the client can do now, and the commands that this work added.
- `doc/agent-effectiveness.md`: complete the table.

**Verify:** build, guardrails, `check_scene.py`, and the two measurements. Check every link that you added or changed.

**Commit:** `Record the finished console, panels and dialogs`

## What an Agent Can't Check

List these for the user at the end:

- Whether the two chimes sound pleasant and are loud enough.
- A real model with a real key. Tests and checks use only made-up keys.
- The key file after signing in as another Windows user, or after a password reset by an administrator.
- The system's file dialog behind Watch a recording.
- The look of every new panel beside the running Electron game, where no copy was available.
