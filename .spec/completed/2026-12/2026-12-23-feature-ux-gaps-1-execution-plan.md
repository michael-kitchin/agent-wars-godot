# Execution Plan: Close the Documented UX Gaps

This plan closes the gaps that the element documents in `doc/ux/` and a few other documents still list. A gap is a Known Deviation whose reason is that something is not built, that the host does not send something, or that a hook is missing, plus the lines that are no longer true. Deviations that rest on a user decision, the 3D map, Godot or several humans stay as they are.

Read the decisions log first: [2026-12-23-feature-ux-gaps-1-decisions.md](2026-12-23-feature-ux-gaps-1-decisions.md). Its **User** rows bind you. The **Agent** rows are the planner's calls, and the Design notes below follow them.

The phases are independent unless a phase says otherwise, and they run in the order below, except that Phase 22, the user's window bug, runs first, before Phase 1: it needs nothing and the user is waiting on it. Each one ends at a state that builds, passes its targeted tests, updates its documents and can be committed on its own. Commit only when your run's prompt allows it (rule 11).

| Phase | What it delivers | Needs |
|---|---|---|
| 1 | Out-of-date document lines corrected, no code | None |
| 2 | A numbered seat flag picture and unit type icons for rich text | None |
| 3 | Flags and icons on the hex tooltip's opponent lines | 2 |
| 4 | Flags in Reports, the charts legend, the top-bar chip tip and the result heading | 2 |
| 5 | Country flags in the build popup, the hire panel and the battle header | None |
| 6 | Human and AI icons on the top bar's seat chips | None |
| 7 | Battle hex tips: place name, single sub-unit Bonuses, observer tips | 3 |
| 8 | The message window closes on the reference's actions, and the "not in this battle" line | None |
| 9 | The host reports "No commander model is set" and "no units left in this battle" | 8 |
| 10 | The host names hexes lost without a fight, and sends the view after a battle's last beat | None |
| 11 | A player's messages written in a battle go out with the next beat | None |
| 12 | Replay over a running match: inert commander cards and Orders tab, restored selection, a scrolling result | None |
| 13 | Replay over a running match: the update toast and the message window on each turn step and beat | 12 |
| 14 | Reduced motion: the system's setting and a Settings row | None |
| 15 | The Tactical Battles list's tooltip column, centered on the visible map | None |
| 16 | The chat panel's keyboard order and its width beside the legend; place names clear of build markers | None |
| 17 | The Players tab's away time and last consultation time | None |
| 18 | Map data credits in About and on the title screen's footer | None |
| 19 | The faint map behind the title screen | 18 |
| 20 | The starting month's weather on the new-game preview | None |
| 21 | The reference's Topographic, Nautical and Night themes as map palettes | None |
| 22 | A visual setting never changes the window's size (the un-maximize bug) | None |
| 23 | The Settings dialog hides an empty Match tab | None |
| 24 | A shared progress bar and spinner, and real progress on the loading screen | 14 |
| 25 | Spinners and bars for the other machine work | 24 |
| 26 | Visual settings apply at any time, with a row for each map effect | 14, 21, 22, 24 |

## Before You Start

### Read These

1. `AGENTS.md` and every rule in `.cursor/rules/`. These rules bite in this plan:
   - **01 and 02:** `AgentWars.Presentation` does not log. The host logs through `GameLog` only, and never a key, a password, a path or a message text.
   - **04:** orienting comments. Every new type and member gets Purpose, When to use, Expected outcome and Exceptions, as the code around it does.
   - **09:** 600 lines is desirable and 1000 is the limit. These files are at or near 600 lines, so add no net line to them. Move code out into a new small type instead:
     - `HostSession.cs`, `BuildHost.cs`, `MatchMap.cs`, `CameraRig.cs` (600)
     - `BattleHost.cs`, `GameClient.cs`, `JoinFlow.cs` (599)
     - `TurnCycle.cs` (595), `BattleRunner.cs` (594)
     - `HostedMatch.cs`, `HostedGame.cs`, `InspectionLayer.cs` (593)
     - `ClientConnection.cs` (591), `PlayedMatch.cs` (589), `BattleConsultations.cs` (580), `LobbyScreen.cs` (579), `ControlTipKind.cs` (578), `SeatClient.cs` (572), `MapInput.cs` (571), `ConsoleFrame.cs` (568), `TerrainView.cs` (567), `LobbyModel.cs` (566)
   - **10:** at most 6 parameters. A positional record's parameters count. Add a new member to a record that already has 6 or more as an `init` property with a default, as `PlayerRowInput.PlayedBy` does. That holds for `CommanderStatusRow` (7 parameters), `PlayerRow` (6), `TopBarChip` (6) and `ClientPreferences` (7), so every field this plan adds to them is an `init` property.
   - **11:** no commits unless your run's prompt allows them.
   - **12:** no plan labels (phase numbers, run numbers, decision numbers) in code, `doc/`, the decisions log or commit messages.
   - **13, 14** and `doc/naming-conventions.md`; **16** for Markdown; **17** for Godot C#.
2. The design rules in `doc/architecture-v1.md`:
   - Core, Host and Presentation never reference Godot.
   - Only the host changes the state.
   - Every seat is a peer.
   - A client gets only what its seat may see.
   - The host validates every request.
3. `doc/ux-specification.md`, The Interface Matches the Reference, and `doc/ui-style-guide.md`. Every look comes from the reference at tag `v3.10.3`, read with `git -C ../agent-wars-public show v3.10.3:<path>`. Never read its working tree, and never edit it.
4. The element document of each phase, named in the phase. Each phase updates the documents it makes wrong, in the same change: the requirement text, and the Known Deviations line it closes (removed, or reworded to what still differs).

### Shared Work With Another Branch

PR #45 (`fix/lobby-narrow-window`) was merged into main as `fb411675` after this branch left main, and a later stage merges main into this branch. It folded the network lobby's side columns into panels on narrow windows and closed that gap. It changed these files:

- `AgentWars.Godot/Chrome/NetworkLobbyScreen.cs` and the new `NetworkLobbyFold.cs`
- `AgentWars.Presentation/Lobby/NetworkLobbyColumns.cs` and its tests
- `doc/ux/network-lobby.md`, where it removes the Open Question "How the lobby fits a narrow window" and the Layout fault

Do not touch those files and do not rebuild that gap, so the merge stays clean. No phase here needs them. If one turns out to, stop and report it as a question.

### The Network Protocol

The protocol number stays 2 (decisions log). Protocol 2 has not been released, because no `v*` tag exists yet. Every field a phase adds to a message is optional, and a missing field reads as "not known". Each new field gets:

- a line in `MessageCodec` (or the codec class of that message),
- a test in `MessageCodecTests` beside the existing ones,
- a row change in the protocol table of `doc/architecture-v1.md`.

### Do Not Touch

- The rules of the game, except the delivery time of a player's battle messages in its own phase.
- The match file format version. Older files must load, and no test may pin the version.
- `SeatPalettes`, the coin looks and the console chrome colors.
- The reference clone, `reference/`, `F:\Data`, and anything in the user's Documents folder.
- The godot-run and godot-scene MCP servers, which run on the user's real profile.

### Commands

Run these from the repository root in PowerShell:

```powershell
$env:GODOT_PATH = [Environment]::GetEnvironmentVariable('GODOT_PATH', 'User')
Remove-Item Env:AGENT_WARS_OPENROUTER_KEY -ErrorAction SilentlyContinue
dotnet build
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~<name>"
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~<name>"
dotnet test AgentWars.Host.Tests --filter "Category!=TwoProcess&FullyQualifiedName~<name>"
dotnet test AgentWars.Guardrails.Tests
python tools/check_scene.py
```

- **Build.** `dotnet build` builds the whole solution, the Godot project included. It must end with no warnings, because warnings are errors here. Confirm that it succeeded before you trust a test command.
- **A locked test program.** If `AgentWars.Host.Tests.exe` fails to copy with MSB3021, build and test that project with `-p:BaseOutputPath=bin/alt/` (or another free folder name).
- **Targeted tests only.** Each phase names its tests. Run no full suite, no `TwoProcess` test, no baseline and no smoke test. The final review stage runs everything.
- **Guardrails.** `AgentWars.Guardrails.Tests` checks names, comments, uid files, line endings and notices. It is fast. Run it in every phase that adds a file.
- **The scene check.** Run `python tools/check_scene.py` in every phase that changes `AgentWars.Godot`. It sets scratch user folders by itself.
- **A new `.cs` file under `AgentWars.Godot`** needs its `.cs.uid`:
  1. Build.
  2. Run `& $env:GODOT_PATH --headless --path AgentWars.Godot --import` with `APPDATA` and `LOCALAPPDATA` set to new folders under your scratch folder.
  3. Keep the new `.cs.uid`.
  4. Undo Godot's rewrites with `git checkout -- AgentWars.Godot/Assets`.
- **Known failures.** Tests that already fail on main are listed in `.spec/known-test-failures.md`.
- **Line endings.** Keep each file's line endings. No tracked text file may use CR line endings alone.
- **Client trials.** Any run of the client with a window, `screenshot=` or `panel=` sets `APPDATA` and `LOCALAPPDATA` to fresh scratch folders. No phase here runs one: pictures, `screenshot=` starts and timings on the development machine belong to the "Try the feature" stage, which the testing policy keeps them for. Where a phase below names a picture or a measurement, it is a note for that stage, and the phase itself works from estimates and the times the client's log already records (for example `MapLoader`'s load time).

### Tests That Last

A check machine can be much slower and can pause for seconds. No test may depend on:

- a short time limit or a fixed wait,
- the order tests run in,
- a fixed port,
- another test's leftovers.

Wait for a condition, with a limit that only catches a hang minutes long. Build paths with `Path.Combine`, and compare strings with `StringComparison.Ordinal`. A time shown to the player, such as an away time, is computed from a clock that the test passes in, never from the wall clock.

### How to Test Godot Code

Godot types cannot be unit tested here. Put every decision in a Presentation model (text, which flag, which icon, whether a control is enabled, a rectangle) and test that. The Godot class only draws what the model says. Every phase below is split this way.

---

## Phase 1: Out-of-Date Document Lines

The code already does these things, or the reference already behaves this way, so only the documents change. Check each claim in the code before you edit it.

1. **Leaving a battle stops its model calls.** `BattleConsultations.EndCalls`, `TurnCycle.Resume` and `EarlyBattleEndTests` show it.
   - Remove the line "Leaving a battle does not stop the model calls still running" from `doc/ux/tactical-battle-controls.md`, Known Deviations.
   - Say under Inputs and Responses (Exit Battle) that leaving cancels the battle's model calls.
2. **The seat handover screen is built.** Give to AI exists in the network lobby (`HostSeatKindChoices`), on the Players tab (`HandToAiText`) and in the solo load dialog (`LoadHandoverModel`).
   - In `doc/save-files.md`, What Is Not Built, replace the line with: "A screen that gives a seat back to a person. `human-seats=` and `--human-seats` do it."
3. **`doc/ui-style-guide.md`, "Not built yet".**
   - The chat, the charts and the stance colors are built. Remove them from the line.
   - Map themes: until Phase 21 lands, the line reads that the port keeps map palettes as a setting and that the reference's Topographic, Nautical and Night themes are not ported yet. Phase 21 removes the line.
4. **`doc/ux/notifications-and-feedback.md`.** The game menu is built. In the bullet "After an error ends the match", drop "and the game menu that would offer the way back is not built".
5. **`doc/ux/opponent-tab-commander.md`.** "Choosing Random during a match keeps the doctrine the seat drew" matches the reference (`src/renderer/.../seatRosterStore.ts`, `doctrineAfterChoice`: "Random keeps the draw already stored"). Move the sentence out of Known Deviations into Inputs and Responses as plain behavior.
6. **`doc/ux/hex-tooltips.md`.** The battle naming pack is loaded (`GameMapLoader` reads `terrain_res4_naming` as `MapSources.TacticalNaming`), but it is not turned into battle cell captions. Reword that clause. Phase 7 then removes the line.
7. **`doc/ux/notifications-and-feedback.md`.** "Not in this battle" and "No units left in this battle" are message-tab lines in the reference (`src/shared/commanderMessageTabs.ts`, `formatCommanderAbsenceMessage`, reasons `not_in_battle` and `no_units_in_battle`), not toasts. Reword the line. Phases 8 and 9 remove it.
8. **`doc/ux/map-surface.md`.** In Not Built Yet, drop the first bullet: it lists only things that are built.
9. **`doc/ux/replay-panel.md`.** Its recordings bullet "No battles beat by beat…" says "Recorded battles need a later milestone". Reword it to say that replaying an Electron recording's battles beat by beat is left for later work by the user's decision (December 23, 2026). Reword the matching line in `doc/devleopment-plan-godot-v2.md` (around line 747, "recorded battles in the replay need a later milestone") the same way, because that document is the current plan.

**Verify:** no build is needed. Search `doc/` for each old sentence to confirm that no copy is left.

---

## Phase 2: A Numbered Seat Flag Picture and Unit Type Icons in Rich Text

**Why.** Tooltips and Reports draw into a `RichTextLabel`, which takes pictures but not controls. The numbered seat flag exists only as a control (`AgentWars.Godot/Chrome/SeatBadge.cs`). The user accepted drawing it as a small cached picture for each seat (decisions log).

**Presentation:**

- **The seat on a tip run.** `TipRun` (`AgentWars.Presentation/Tooltips/TipRun.cs`) gets an optional `SeatId? Seat`, the seat whose numbered flag to draw before the words. `TipRun` is a positional record with four parameters, so add the fifth parameter with a default of null. Keep `FlagCode` (country or origin flag) as it is.
- **Unit type icons.** Add one `TipIcon` value for each unit type that has a picture in `AgentWars.Godot/Assets/Units/` (`air`, `armor`, `infantry`, `missile`, `naval`, `mixed`).
  - Add one helper, `TipIcons.ForType(UnitType)`, beside `TipIcon`, that maps a type to its value.
  - Read how `ReportBody` already draws a group's type picture, and use the same picture files.

**Godot:**

- **`SeatFlagPicture`.** A new static class in `AgentWars.Godot/Chrome/SeatFlagPicture.cs` with `Texture2D Of(SeatId seat)`. It draws the badge once per seat into an `Image`, makes an `ImageTexture`, and caches it in a dictionary.
  - Copy the look exactly from `SeatBadge`: 14.6 by 9.75 px at 1x, the seat's map color, corner radius 2, a white number at 8 px.
  - Make the picture at twice that size and draw it at the 1x size, so it stays sharp.
  - Draw the number from the theme's default font through an offscreen `SubViewport`, or with `Font.DrawString` onto a `CanvasItem` in a one-shot viewport. If both are awkward, draw the six digits as small baked images in `Assets/Icons/` — `SeatPalettes` has six seats.
  - Pick the simplest way that matches the badge, and log the choice.
- **`TipPictures`** draws the seat flag when a run has a `Seat`, before its `FlagCode` flag, and `TipPictures.Of` returns the new type icons. Change `TooltipLayer.AddRun` only as far as needed to draw both.

**Tests:**

- `TipIcons.ForType` maps every `UnitType` to a value other than `None`, in a new `AgentWars.Presentation.Tests/Tooltips/TipIconsTests.cs`.
- `TipRun` keeps equality with a null seat.

**Documents:** none yet. The phases that use the picture update theirs.

**Verify:** build, the two test classes, guardrails and `check_scene.py`.

---

## Phase 3: The Hex Tooltip's Opponent Lines

`doc/ux/hex-tooltips.md`, Known Deviations: "An opponent line starts with the bold side name and a colon and has no number flag. A collapsed type reads `4x Infantry` with no type icon. A named unit shows no origin flag yet."

**What the reference does.** Read `src/renderer/gameplay/rangedTargetTooltipBody.ts` and `src/shared/rangedTargetTooltip.ts` at the tag. An opponent line is the side's flag, then the bold nickname with its colon, then the groups and units. A group has its type token, and a named unit has its origin flag.

**Changes in `AgentWars.Presentation/Tooltips/RangedRoster.cs`, `Line()`:**

- The bold `name:` run gets `Seat` set to the line's seat.
- A group run gets `Icon = TipIcons.ForType(type)`.
- A named unit already passes `FlagCode: origin`. Fill the origin in the two callers that pass null today:
  - `AgentWars.Presentation/Tooltips/RangedOddsPreview.cs`, around line 57. Take a unit's origin as `AllSidesView` does (`SubdivisionCode ?? CountryCode`), or from `SeenUnit.OriginCode` for a seen enemy unit. Use what the units in that method carry.
  - `AgentWars.Presentation/Battles/Planning/BattleOrderTips.cs`, around line 222. A `SubUnit` names its parent with `SubUnit.Parent`. Map the parent to its origin through the same source that the strategic view uses. If the battle screen does not hold it, pass a lookup delegate in, as `BattleHexTooltip.Build` takes `identityOf`.
- **Group icons differ on purpose.** The reference's group token (`createLossTypeToken`) is a coin in the seat's colors. The port draws the type's picture, as in the chip tip below. List that under Known Deviations of `doc/ux/hex-tooltips.md` in the same words as the chip tip's.
- Neutral has no line, as in the reference (see Phase 7).

**Tests:** extend the existing tests of `RangedRoster` and `RangedOddsPreview` (find them under `AgentWars.Presentation.Tests/Tooltips`) and of `BattleOrderTips`:

- the side run carries the seat,
- a group carries its icon,
- a named unit carries its origin code.

**Documents:** `doc/ux/hex-tooltips.md`. Remove the clause on the missing flag, icon and origin flag, and keep the sentence that the list names every other seat.

**Verify:** build, those tests, guardrails, `check_scene.py`.

---

## Phase 4: Flags in Reports, the Charts Legend, the Chip Tip and the Result Heading

**4a. Reports.** `doc/ux/reports-tab.md`: "No side flags."

- **The reference.** `src/renderer/openRouter/mapToastBody.ts`, around lines 143 and 226, calls `createSideNumberFlag` before an opponent's name in a section title and in a hex sentence.
- **Section titles.** `ReportSection` already carries its `Owner`. `ReportBody.ShowReport` (`AgentWars.Godot/Chrome/ReportBody.cs`, around line 85) adds the seat's flag picture (`SeatFlagPicture.Of`) before the bold title when the owner is a seat. Neutral and no owner get none.
- **Hex sentences.** Add `ReportRunKind.Side` and an optional `SeatId? Seat` on `ReportRun`, a positional record with five parameters, so add the sixth with a default. `HexChangeLines` (`AgentWars.Presentation/Reports/HexChangeLines.cs`) emits the side's name as a `Side` run with its seat instead of folding it into plain text. `ReportBody.AddRun` draws the flag and then the name.
- **The toast.** The map toast (`MapToast`) draws report bodies through `ReportBody` too. Check that it shows the flags without further change.
- **Tests:** in `AgentWars.Presentation.Tests/Reports`, a hex sentence holds a `Side` run with the right seat, and Neutral gives a plain run.
- **Document:** remove the No side flags deviation, and say in Information Displayed that a seat's numbered flag stands before its name in titles and hex sentences.

**4b. The charts legend.** `doc/ux/charts-dialog.md`: "The legend has swatches, not flags."

- **The reference.** `src/renderer/charts/chartSeatLookups.ts`, `buildLegend`, draws each item as swatch, flag, then name.
- **The change.** `AgentWars.Godot/Charts/ChartLegend.cs`, `Fill`, adds a `SeatBadge` between the `ColorRect` and the `Label` for a seat with a number. Neutral and totals get none.
- **Document:** remove the deviation. This is Godot only, so verify with `check_scene.py`.

**4c. The top-bar chip tip.** `doc/ux/top-bar.md`: "The chip tip has no unit tokens."

- **The reference.** `src/renderer/chrome/sideUnitCountsTooltip.ts` draws a token before each count.
- **The change.** `SideUnitCounts` (`AgentWars.Presentation/Panels/SideUnitCounts.cs`, around line 51) gives each row's run `Icon = TipIcons.ForType(row.Type)`.
- **Readability note.** The reference's token is in the side's colors. A type icon on the tip's dark ground is the readable form here. List that in Known Deviations as "The token is the type's picture, not a coin in the side's colors."
- **Test:** extend the `SideUnitCounts` tests.

**4d. The result heading.** `doc/ux/new-game-dialog.md`, Not Built Yet: "The heading is plain text, so a winner's flag shows in the result line and not in the header."

- **Sources.** The reference's heading is plain text (`src/shared/standings.ts`, `headingFor`), and the flag comes from the port's rule that a flag goes with every name.
- **Presentation.** `MatchResultText` (`AgentWars.Presentation/Panels/MatchResults.cs`) keeps the winner's `SeatId?` from `MatchOverText`.
- **Godot.**
  - `LobbyParts.Header` gets an overload that takes a `Control`.
  - `LobbyScreen` (579 lines, so add no net line: put the building of the heading in a small new helper) shows the heading as a `FlagWords` flow with the winner's flag before the winner's name.
  - "You placed…" and "No side won." keep plain text.
- **Test:** `MatchResults` keeps the winner seat.
- **Document:** remove the Not Built Yet line.

**Verify:** build, the Reports, SideUnitCounts and MatchResults tests, guardrails, `check_scene.py`.

---

## Phase 5: Country Flags in the Build Popup, the Hire Panel and the Battle Header

`doc/ux/build-popup.md`: "The country flags of the hex name show as text without flags." `doc/ux/top-bar.md`: "The place name has no flags." The place name is the battle header's caption.

**The reference:**

- `src/renderer/gameplay/buildQueuePopup.ts` sets `formatHexNamingCaptionHtml(namingCaption)` as the description line.
- `src/renderer/chrome/battleHeader.ts`, `renderBattleHeaderCaption`, uses the same flagged caption.

**Presentation.** `SelectionPlace.Caption(context, cell)` (`AgentWars.Presentation/Panels/SelectionPlace.cs`) already returns `ImmutableArray<TipRun>` with `FlagCode`.

- `BuildPopupModel` and `HirePanelModel` (`AgentWars.Presentation/Build/`) take those runs instead of the flattened string from `SelectionPlace.Name`.
- `BattleHeaderFacts` (`AgentWars.Presentation/Battles/BattleHeaderFacts.cs`, around line 71) and `BattleHeaderModel` carry the caption's parts in the same way.
- Keep a plain-text form of each caption for width measuring and for tests.

**Godot:**

- **`BuildPopup.AddSummary` and `HirePanel.AddCaption`** draw the runs with `TipPictures.Flag(atlas, code)` and `AddImage`, as `SelectionHeader` does.
- **The atlas for the popup.** `BuildHost` is at 600 lines, so pass the flag atlas in through the existing context or parts object that the popup already receives, or load it once with `FlagAtlas.Load(map)` in a type that already holds the map. Do not add lines to `BuildHost`. If a line must go there, move another member out first.
- **`BattleHeader`.** The caption becomes an `HBoxContainer` of `OriginFlag`s and labels, or a `RichTextLabel`. Keep its width rule (`CaptionWidth`, the 430 px clip) by measuring the plain text plus each flag's width.

**Tests:** the models' caption runs carry the flag codes of `GameMap.Places[cell]`, in the existing tests of `BuildPopupModel`, `HirePanelModel` and `BattleHeaderFacts`.

**Documents:** remove both deviations, and state in Information Displayed of each document that the name shows its countries' flags.

**Verify:** build, those tests, guardrails, `check_scene.py`.

---

## Phase 6: Human and AI Icons on the Seat Chips

`doc/ux/match-banners.md`: "The chips have no human or AI icon." Board 07 (`.spec/mockups/07-turn-states-banners-dialogs.png`) draws a person outline before a human seat's name and a chip glyph before an AI seat's name, after the color dot. The reference's chip has neither, so the board decides. The user chose to build it (decisions log).

**Presentation.** `TopBarChip` (`AgentWars.Presentation/Panels/TopBarChip.cs`, built in `TopBarModel.cs`) gets `bool IsAi { get; init; }`, because the record already has six parameters. A seat counts as AI when it is an AI seat or a stand-in plays it, the same test that `TopBarModel.StatusOf` makes (`summary.Kind == SeatKind.Human && !readiness.IsStandIn` is a person). `TopBarModel.HasSameLook` compares it.

**Godot:**

- **The icons.** `ChromeIcons` gets two small icons through `Of(name, svgPath, size)`:
  - "seat-human", a one-person outline derived from the path of the Players tab's icon,
  - "seat-ai", the chip glyph of the Command tab's icon.
- **The chip.** `TopBar` (475 lines) draws the icon at about 12 px in the chip's muted text color, between the numbered flag and the name.
- **Width.** Keep the chip width rules of `doc/ux/top-bar.md` (220 px or 120 px names, then shrinking). Subtract the icon's width from the name's room.

**Tests:** `TopBarModel` tests for `IsAi` and `HasSameLook`.

**Documents:**

- `doc/ux/match-banners.md` and `doc/ux/top-bar.md`: Information Displayed says what the icon is. The deviation line keeps only what still differs ("none says 'Timed out: standing orders'"), and adds that the icons come from board 07 because the reference has none.

**Verify:** build, those tests, guardrails, `check_scene.py`.

---

## Phase 7: Battle Hex Tips

`doc/ux/hex-tooltips.md` lists four gaps. One of them, the Neutral garrison, is not a gap: the reference does not list it either, so three are built.

1. **The place name of a battle cell.**
   - The reference loads `terrain_res4_naming` as tactical naming (`src/main/terrainMetadataPaths.ts`, `namingCaptionsTacticalByH3` in `terrainClassificationCache.ts`) and puts the caption after the cell's code.
   - In the port, build captions from `MapSources.TacticalNaming` with `HexPlaces.Build` (`AgentWars.Core/Maps/HexPlaces.cs`), lazily, only for the cells of an open battle. Do not keep res4 captions for the whole map.
   - A small Core type, `TacticalPlaces`, holds a cache per battle and is reached from `GameMap` through a method, not a field filled at load.
   - `BattleHexTooltip.Build` (`AgentWars.Presentation/Battles/Planning/BattleHexTooltip.cs`, around line 44) adds the caption runs after the `(XX.YY)` code.
   - Test in `AgentWars.Core.Tests` that a known cell of Western Europe gets the same caption text that the reference extract shows. If no extract holds one, test that a cell's caption comes from the naming segments of its parent strategic hex.
2. **A Neutral garrison in the ranged list needs no code.** The reference does not list Neutral: `buildRangedTargetRosterLines` (`src/shared/rangedTargetRoster.ts`) keeps only seats, and Neutral is not one. The odds count Neutral units and the list does not name them. The port matches, so leave `RangedRoster`, `RangedOddsPreview` and `BattleOrderTips.RosterOf` as they are, and add a test that a Neutral defender gets no line.
3. **The Bonuses of a single sub-unit.**
   - `BattleTips` (`AgentWars.Godot/Battles/BattleTips.cs`, around line 114) calls `BattleHexTooltip.Build` without the identity and birth delegate.
   - Pass one that maps `SubUnit.Parent` to the match's `UnitBonusTips` birth facts. The battle screen reaches the match's tips through the links that `BattleWiring` already gets. Add one link if none fits.
   - Presentation test: a one-sub-unit cell with a birth record shows the Bonuses lines.
4. **Tips in a battle that an observer watches.**
   - `BattleWiring` creates `BattleTips` only with `BattleOrderInput`, which an observer lacks.
   - Create the tips for every battle the client shows, with `Ordering = false` for an observer, and a hover-only tip target that takes no clicks.
   - Add no lines to `BattleHost` (599). Put the hover target in a new small class.

**Documents:** remove the deviation lines for the place name, the Bonuses and the observer from `doc/ux/hex-tooltips.md`, and the Neutral line too, stating under Information Displayed that the opponent list names seats only and not Neutral, as the reference. Remove the line from `doc/ux/tactical-battle-controls.md` that points to it if nothing is left to list.

**Verify:** build, the Core and Presentation tests named above, guardrails, `check_scene.py`.

---

## Phase 8: The Message Window Closes on the Reference's Actions; "Not in This Battle"

1. **The closing hooks.** `doc/ux/notifications-and-feedback.md`: "The message window closes only by its button or its timer."
   - **The reference.** `hidePlanningChromeToasts()` in `src/renderer/chrome/mapToasts.ts` is called from:
     - selection (`core/selection.ts`),
     - the build popup (`gameplay/buildQueuePopup.ts`),
     - `map/initCore.ts` (read what it is),
     - entering a battle (`map/tacticalMapView.ts`).
   - **The port.** Add `MatchMessages.Dismiss()` (`AgentWars.Godot/Play/MatchMessages.cs`), which does what the window's `Dismissed` handler does today. Call it when:
     - a unit is selected: `MapInput.Changed`,
     - a target is armed: `MapInput.ToggleAim`,
     - the build popup or the hire panel opens,
     - a battle opens: `BattleOpener`, or where the battle scene starts.
   - **No lines in full files.** `MapInput` is at 571 and `BuildHost` at 600. Raise one existing event, or reuse one, and let a small new `MessageWindowCloser` class subscribe to those events and call `Dismiss`.
   - **Scope.** The reference's `hidePlanningChromeToasts` hides both the map toast and the commanders' message window together, and runs when the selected ids change, when the build popup opens, when ranged, air or missile aiming begins (`initCore.ts`), and on entering a battle's zoom. Hide the map toast with the window at each of these.
2. **"Not in this battle."**
   - Add `AbsenceReason.NotInBattle` and its text to `AbsenceText` (`AgentWars.Presentation/Messages/AbsenceText.cs`). Copy the sentence word for word from `formatCommanderAbsenceMessage` at the tag.
   - The client works it out: while the client shows a battle, an AI seat's tab that is not a party of it shows the line. The reference decides it from the host's status rows (`seatIsOutsideThisBattle` in `src/renderer/openRouter/commanderMessageTabsUi.ts`, which looks at the opposing party's latest consult), which the port does not send. The client's rule from the open battle's parties is a simpler form of it: note that under Known Deviations. `MatchMessages` already has the battle place and parties.
   - Test in `AgentWars.Presentation.Tests/Messages`.

**Documents:** `doc/ux/notifications-and-feedback.md`. Remove the message window deviation, and list the closing actions under Inputs and Responses. Reword the absence line to name only "no units left in this battle", which Phase 9 removes.

**Verify:** build, the Messages tests, guardrails, `check_scene.py`.

---

## Phase 9: The Host's Two Status Lines

1. **"No commander model is set."**
   - **The user's rule.** The line shows only for a seat whose setup names a model that is not running, for example because no key is set (decisions log). A seat that the user left to the built-in commander shows nothing new.
   - **Host.** `CommanderRoster.Entry` (`AgentWars.Host/Commanders/CommanderRoster.cs`) has `Wanted`/`Applied` (`CommanderSetup`) and `Seat` (`ModelSeat?`). A setup that names a model with no `ModelSeat` is the signal.
   - **Protocol.** `CommanderStatusRow` (`AgentWars.Host/Protocol/CommanderStatusUpdate.cs`) gets an optional `bool? NoModel { get; init; }` (the record has seven parameters already), filled in `CommanderStatusFeed` (around line 165).
   - **Client.** `MatchMessages` (around line 300) passes it into `SeatStanding`, and `AbsenceText` already has the NoModel line.
   - **Tests:** Host.Tests for the feed, with a seat that names a model and has no key, and a scripted seat that has none; the codec; a Presentation test.
2. **"No units left in this battle."**
   - **The reference.** `afterResolution.ts` (around line 333) and `commanderStatus.ts` (around line 49) set it for a tactical consultation whose party has no units of its own left.
   - **Host.** Where `BattleConsultations` starts a consultation, find out whether the party has units left. Report that party's status with an optional `bool? NoUnitsInBattle { get; init; }` on the same row. `BattleConsultations` is at 580 lines, so put the check in a small new class.
   - **Client.** `AbsenceReason.NoUnitsInBattle` and its text, word for word from the tag.
   - **Tests:** a Host test for the status, a codec test, a Presentation test.

**Documents:**

- `doc/ux/notifications-and-feedback.md`: remove "A built-in commander's tab stays off" except the failed-consult sentence, and remove the absence line from Phase 8.
- `doc/ux/opponent-tab-commander.md`, if it says the card never shows no model.
- `doc/architecture-v1.md`: the commander status row of the protocol table.

**Verify:** build, the targeted Host, Presentation and codec tests, guardrails, `check_scene.py`.

---

## Phase 10: Hexes Lost Without a Fight; the View After the Last Beat

1. **Hexes lost without a fight.** `doc/ux/resolution-playback.md`: "Hexes lost without a fight are not marked in live matches, because the host does not name them."
   - **The reference.** `meleeInterceptReadyFinalize.ts`, around lines 362 to 369: a seat's lost hexes where it has no unit at the end of the turn. They are marked in the melee combat stage.
   - **Host.** `TurnPlayed` (`AgentWars.Host/Protocol/TurnPlayed.cs`) gets an optional `ImmutableArray<HexCell> LostHexes`. `SessionBroadcast` (around lines 174 to 197) fills it for each seat from that seat's `TurnReport.Lost`, keeping only hexes where the seat has no unit after the turn.
     - An observer of every side gets the union over sides, as a replay of a recording does. Confirm with `ReplayFrameInput.LostHexes`.
     - The reference (`meleeInterceptReadyFinalize.ts`, around line 360) marks only hexes that the human seat lost to another controller (`toControllerPlayerId !== null`), so keep a `LostHex` only when `TakenBy` names a controller and not when it is null. Read what `TakenBy` holds for a hex that went to Neutral before you filter.
     - For an observer of every side, the union over seats goes beyond the reference, which had one human. List that under Known Deviations.
     - Put the computation in a small static class with a test.
   - **Client.** `PlaybackRunner` (around line 160) passes the field into `PlaybackExtras` in place of `[]`.
   - **Tests:** a Host test of the class (a hex lost with a unit still in it is left out), a codec test.
2. **The view after the last beat.** `doc/ux/resolution-playback.md`: "The units after the beat that ends a battle are worked out by the client (`BattleOutcome`), because the host sends no final view."
   - **The reference.** The commit reply returns the battle after the beat, also when it ended.
   - **Host.** `SessionBroadcast.SendEnd` (around line 131) sends `new BattleUpdate(null, notice, playback)`.
     - Build the view of the ended `Battle` for each recipient with an overload of `BattleViews.For`/`BattleView.For` that takes the battle (as `BattleContext.Of(map, state, battle)` does), and `BattleWatch.View` for a watcher that is not a party. Keep each viewer's fog.
     - Check that `passed` is the battle after the beat. `ResolveBeat` adopts `result.Battle` before `End`.
   - **Client.** `BattleHost` (599 lines, no net line) uses the sent view when present and keeps `BattleOutcome.After` for a missing one. Move the choice into `BattleOutcome` or a new small helper.
   - **Tests:** a Host test that the end update carries a view with the beat's rubble, and that a watcher's is cut to its fog.

**Documents:** remove both deviations from `doc/ux/resolution-playback.md`, and update the `turnPlayed` and `battle` rows of the protocol table in `doc/architecture-v1.md`.

**Verify:** build, the targeted Host and codec tests, guardrails, `check_scene.py`.

---

## Phase 11: A Player's Battle Messages Go Out With the Next Beat

`doc/ux/chat-panel.md` and `doc/ux/tactical-battle-controls.md`: "A message that the player writes during a battle has no mark and goes out when the turn resolves." The user chose to build it (decisions log). The match file already holds battle messages (`SideMessage.Battle` and `Beat`, `side_messages.battle_id`, `beat_number`, `scope='tactical'`), so the stated blocker is gone.

**What the reference does.** Read these at the tag:

- `src/main/.../tacticalCommitIpcHandler.ts`, which calls `sendStagedHumanSideMessages(beatStep)` after `recordTacticalBeat`,
- `src/main/.../humanSideMessages.ts`, around line 138.

The reference sends all of the one human's staged drafts at the beat. With several humans the port sends only a human who is a party of the battle (decisions log), and drafts to sides that have left are deleted. Follow the code exactly, including what happens to a draft whose recipient is not in the battle.

**Core.** `HumanDrafts.Send` (`AgentWars.Core/Diplomacy/HumanDrafts.cs`, line 121) gets an optional `(BattleId, int Beat)? battle` that it passes to `MessageRules.Send`, which passes it to `AddSent`. `MessageRules.AddSent` already takes it. Keep the default null, so the strategic path is unchanged.

**Host:**

- **`BeatDelivery`.** A new `AgentWars.Host/Sessions/Battles/BeatDelivery.cs`, beside `TurnDelivery`. It sends the drafts of each human party of the battle with the battle id and the beat that was just played, in seat order. It skips what `HumanDrafts.Send` already skips, such as stand-in seats.
- **The call.** Call it once in `TurnCycle` right after `battles.ResolveBeat()` (around line 385), before `TurnRecording.Beat`, with the battle id and beat captured before the resolve.
  - `TurnCycle` is at 595 lines. The call is one line. If it would pass 600, move the capture of `beat`, `beatKey` and `plans` into `BeatDelivery` or another helper.
  - Find how `TurnDelivery`'s result reaches `HostedMatch.State`, and do the same.
- **Parties only.** A human who is not a party keeps their drafts until the turn resolves, as today.

**Client:**

- The " (battle)" mark already shows for lines with `SideMessage.Battle`.
- Change the chat panel's caption and tips while this seat is a party of the open battle to the reference's sentence. Read `src/renderer/chat/chatPanel.ts` at the tag, and put the choice in the chat panel's Presentation model.

**Tests:**

- **Core.** `HumanDrafts.Send` with a battle stamps the battle and beat.
- **Host.** A human party's draft is delivered at the beat with the mark, and a non-party's draft waits for the turn.
- **Parity.** Run the battle parity tests: `dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Battle"` and `dotnet test AgentWars.Host.Tests --filter "Category!=TwoProcess&FullyQualifiedName~Battle"`.
  - If a parity test fails, read why. A failure that shows the port now matches the reference's beat delivery where the fixture expected the old behavior is the change working. Update the test only if its fixture comes from the reference, and log the reason.
  - A failure in a scripted AI fixture with no human messages means a bug. Fix it.

**Documents:**

- `doc/ux/chat-panel.md` and `doc/ux/tactical-battle-controls.md`: remove the deviation and say when the message goes out.
- `doc/ux/chat-panel.md`'s opening paragraph too, which says "A staged message goes out when the turn resolves".
- `doc/commander-messages.md`: the delivery time. The bullet "Delivery at the start of the resolution" (around line 206) is about the turn, so keep it and add that a battle message goes out with the next beat.
- `doc/multiplayer-v1.md`, if it states the delivery time.
- `doc/devleopment-plan-godot-v2.md` (around line 799), which says a battle message goes out when the turn resolves.

**Verify:** build, the targeted Core and Host tests above, guardrails, `check_scene.py`.

---

## Phase 12: Replay Over a Running Match — Inert Cards, Restored Selection, a Scrolling Result

`doc/ux/replay-panel.md`, Over a Running Match and Adapted for the Port.

1. **Inert commander cards and Orders tab.**
   - **The reference.**
     - `commanderCardsUi.ts` disables the card summaries while replay is on and guards their popovers.
     - `consoleFrame.ts` (around line 299) skips the Orders tab.
     - `replayMode.ts` moves the console from Orders to Command on entry and back on leave (`ordersTabWasSelected`).
   - **Presentation.** `ConsoleState.IsEnabled` gets the replay flag.
   - **Godot.**
     - `CommanderCardRow` gets an `Inert` flag apart from `ReadOnly`, which also hides controls.
     - `LiveReplay.Begin` and `Leave` set it through `MatchChrome.SetPlayback` or a new small link.
     - `ConsoleFrame` is at 568 lines, so keep its change to a line or two.
2. **The restored selection.** `replayMode.ts` keeps `savedSelection` and puts back the ids that still name a living unit of the player.
   - `LiveReplay.Begin` (around line 418) saves `MapInput.Selection` before `Clear()`.
   - `Leave` calls `MapInput.Select(saved.Keeping(present))` after `_parts.Live.Restore()`.
   - Put the rule of which ids stay in a Presentation function with a test.
3. **The scrolling result.**
   - `ReplayResultPanel` puts its standings in a `ScrollContainer` whose maximum height is the window height minus `TopBar.BarHeight` and the panel's margins, as `ReplayCorner` clamps the panel.
   - Put the height in a Presentation function with a test.

**Documents:** `doc/ux/replay-panel.md`. Remove the three deviations, and describe the inert controls and the restore under Inputs and Responses.

**Verify:** build, the new Presentation tests, guardrails, `check_scene.py`.

---

## Phase 13: Replay Over a Running Match — the Update Toast and the Message Window

The user chose to show both on each turn step and each beat when replaying a match of this game, and to keep Electron recordings to facts only (decisions log). This replaces the user's decision of December 21, 2026 that left the beat dialogs out.

**What the reference does.** `src/renderer/replay/replayDialogs.ts`, `showReplayStepDialogs`:

1. It hides the map toast and the AI strategy toast first.
2. On a turn step, `showReplayUpdateDialog` runs the turn update with `skipReport: true`. It shows the toast and files nothing.
3. On a beat, `showReplayBeatDialog` does the same for the beat.
4. Then it opens the message window with the step's dispatches (`fromReplay: true`).
5. The first recorded step shows neither.

**Presentation:**

- A show-only path for the update toast: a turn summary built from the step's report, as `MatchReports.OnView` builds it with `TurnSummary.Build` (or `ObserverTurnSummary.Build` for an observer), without filing it and without moving `_reportedTurn`.
- For a beat, the beat's losses toast that a live battle shows.

**Messages.** `ReplayStep` holds no dispatches. The client already holds every line the host sent this seat in `MatchMessages.Speech`, each with its turn.

- For a turn step, show the lines of that turn.
- For a beat, show the lines of that battle and beat.
- Never mark them read and never count them as unread.
- Put the filter in Presentation with a test, including that a step shows only what the seat already received.

**Godot:**

- `LiveReplay.Show(ReplayFrame)` and `AgentWars.Godot/Battles/BeatReplay.cs` call the two after each step lands, except on the first step.
- Leaving the replay closes both.

**Tests:** the summary does not file and the turn filter keeps only the step's lines, in `AgentWars.Presentation.Tests`.

**Documents:** `doc/ux/replay-panel.md`. Remove both "No update dialog and no message dialog" lines. The recordings bullet keeps "no turn reports and no messages" for Electron recordings, with the user's decision as its reason. Update `doc/ux/tactical-battle-controls.md`'s replay line too.

**Verify:** build, the targeted tests, guardrails, `check_scene.py`.

---

## Phase 14: Reduced Motion

The user chose the system's reduced-motion setting plus a toggle on Settings, This computer (decisions log).

**The setting:**

- `ClientPreferences` (`AgentWars.Presentation/Settings/ClientPreferences.cs`) gets `MotionChoice Motion { get; init; } = MotionChoice.System`, where `MotionChoice` is `System`, `Reduced` or `Full`.
- The row on This computer is a drop-down named "Reduce motion" with "As the system asks", "On" and "Off". It is a three-way list because a single checkbox cannot turn reduction off where the system asks for it (decisions log). Place it in the DISPLAY group, after Map palette, in the aligned label and control columns. Save it as `[display] motion` with the words `system`, `reduced` and `full`, and read an unknown word as `system`, as `ClientSettings.Load` treats other unknown values.
- **The rule.** `ReducedMotion.IsOn(MotionChoice choice, bool systemAsks)` in Presentation returns `systemAsks` for System, true for Reduced and false for Full.
- **The Godot side.** A small static `MotionSetting` reads `DisplayServer.AccessibilityShouldReduceAnimation()` (Godot 4.7, in GodotSharp) and the preference. It is read when a slide or a frame needs it, so a change applies at once.

**What reduced motion changes:**

- **As the reference does** (`src/renderer/chrome/panelSlideHelpers.ts`, `src/shared/sightCueDrawModel.ts`):
  - **Panel slides become instant:** `ChatPanel`, `MinimapPanel`, `SelectionPanel`, `ReplayPanel`, and the new-game panel's collapse if the port animates it.
  - **Sight lines.** `SightFrame.At(double stageMs, bool reducedMotion)` gets the reference's reduced branch: the lines are fully drawn with their rings during the hold and invisible outside it, and the stage keeps its length. Port it exactly and add the reference's cases to `SightFrameTests`. Update `SightLayer`'s call.
- **The port's own decorative motion,** which the reference does not have (decisions log). Under reduced motion:
  - the marks do not pop or pulse (as `effects-off=markmotion`),
  - lines do not flow (as `routeflow`),
  - the gold ring does not pulse,
  - a selected stack lifts at once,
  - the camera's glides jump at once. `CameraRig` is at 600 lines, so put the check in `CameraGlider` or a new small type and add no line to the rig.
- **Motion that stays:** coin flights, the lost-coin animation, and the waves and ripples. They are part of the playback's information or quiet ambient motion.

**Tests:**

- the `ReducedMotion.IsOn` table,
- the `SightFrame` reduced cases,
- the preference saved and read back, in its existing tests.

**Documents:**

- `doc/ux/settings.md`: the new row.
- `doc/ux/replay-panel.md`: remove "No reduced-motion form".
- `doc/ux/map-overlays.md`, `doc/ux/selection-model.md` and `doc/ux/map-surface.md`: a sentence each on what reduced motion stops.
- `doc/ux/resolution-playback.md`: the sight lines.

**Verify:** build, the targeted Presentation tests, guardrails, `check_scene.py`.

---

## Phase 15: The Tactical Battles List

`doc/ux/tactical-battles-list.md`: "The port shows the hex's code only. The panel also stands in the middle of the window and not of the visible map."

**What the reference does.** `src/renderer/gameplay/meleeInterceptModal.ts`:

- Each row's second column holds the hex tooltip of that strategic hex.
- `attachFrameToVisibleMap(frame)` centres the panel on the visible map and follows it on resize.

**Presentation.** `BattleListModel` rows carry the `TipText` from `HexTooltip.Describe(context, cell)`. The context is the one `HexTips` builds, so pass it in.

**Godot:**

- **A shared writer.** Move the code of `TooltipLayer.AddRun` that writes runs into a `RichTextLabel` into a new shared `TipTextWriter`. `TooltipLayer` and the list then both use it, and the tooltip's look does not change.
- **The cell.** `BattleListDialog` (around line 145) shows the writer's output in a fit-content `RichTextLabel` in place of the code `Label`.
- **Centring.** `ModalDialog` gets an optional rectangle to centre in. The list passes the visible map: x from 0 to `MatchChrome.ConsoleLeft()`, y below `TopBar.BarHeight`, as `ReplayCorner` and `MatchWaiting` compute it. It is recomputed on resize. Put the rectangle's computation in Presentation with a test.
- **Scrolling.** Keep the long-list scrolling as it is. The deviation on world-map lines scrolling with the rows stays.

**Tests:** the rectangle computation, and the rows carry a tip.

**Documents:** remove the deviation's first two sentences, and say what the second column shows.

**Verify:** build, the targeted tests, guardrails, `check_scene.py`.

---

## Phase 16: The Chat Panel; Place Names Clear of Build Markers

1. **The chat's keyboard order.** `doc/ux/chat-panel.md`: "Keyboard order is not built. The controls take no focus ring."
   - **The reference.** Read `src/renderer/chat/chatPanel.ts` at the tag for its tab order.
   - **Focus.** In `ChatPanel`, `ChatTabButton` and `ChatTabRow`, give the tab buttons, the recipient tabs, the text box, Expand and Send `FocusMode.All` with the existing focus `StyleBoxFlat` pattern (`BattleListDialog.cs`, around lines 125 to 133), and set their focus neighbours in the reference's order.
   - **The rule.** No mouse click in the chat may leave a button holding focus. After a click on a button, the focus returns to the text box if it had it, or is released. That way the arrow keys still pan the map, which is the user's rule for the top bar and the game menu. Escape releases the focus to the map.
2. **The chat width beside the legend.** "The default width ignores the terrain legend."
   - `MatchChat` (around line 172) passes the legend panel's right edge to `ChatPanelSize.BandWidth` while `LegendPanel` is visible, and the minimap's otherwise, as the reference starts the free space past the legend.
   - Recompute when the legend opens or closes. Check the reference for whether an already dragged width changes, and follow it.
   - Test `ChatPanelSize` with a legend edge.
3. **Place names clear of build markers.** `doc/ux/map-surface.md`, Not Built Yet: "Place names keep clear of … but not yet of the build markers."
   - **The reference.** It has no name avoidance at all, so this is the port's own rule carried one step further.
   - **The change.** `MapDetails.SetReserved` takes one list of boxes. Make a small new `ReservedBoxes` class that merges two sources, the inspection layer's boxes and the build markers' screen rectangles as `PlaceNameBox`, and calls `SetReserved` with the union.
   - **Throttling.** Call it only when the set of markers or their rounded positions changed, at most once in six frames while the camera moves, as names are placed.
   - **Wiring.** `MatchMap` is at 600 lines. Replace its one `Reserved = _details.SetReserved` line rather than adding to it.
   - Test the merge in Presentation if the box type lives there. Otherwise keep the class trivial and rely on `check_scene.py`.

**Documents:**

- `doc/ux/chat-panel.md`: remove both deviations, and describe the keys.
- `doc/ux/map-surface.md`: remove the Not Built Yet section if it is then empty, and add to "A place name moves off…" that names also keep clear of the build markers.

**Verify:** build, the targeted tests, guardrails, `check_scene.py`.

---

## Phase 17: The Players Tab's Away Time and Last Consultation Time

`doc/ux/players-tab.md`: "An away row does not say how long the player has been away, and an AI row … counts its consultations where the board shows the time of the last one." Board 05 shows "Dropped 0:41 ago" and "last consult 0:12 ago". The user chose these two and left home held, doctrine and Stop commander as deviations (decisions log).

**Host:**

- **Away time.**
  - Record when a player dropped, on the session's clock, in `PlayerRegister` and the drop event. `PlayerSnapshot` has no time today.
  - `PlayerRow` (`AgentWars.Host/Protocol/PlayersUpdate.cs`) gets an optional `long? AwayMs { get; init; }` (the record has six parameters): milliseconds since the drop at the moment the row is sent.
- **Last consultation time.** `CommanderStatusRow` gets an optional `long? LastConsultAgoMs { get; init; }`: milliseconds since the seat's last consultation ended, at the moment the row is sent. Record the end time where the consultation settles.
- **Why elapsed times.** Both are sent as elapsed milliseconds, never as clock times, because the host's and the client's clocks differ.

**Presentation.** `PlayersTabModel` takes each elapsed value plus the client's own elapsed time since the message arrived, from a clock passed in, and words them:

- **Away:** the right side reads "Away 0:41". The port keeps "Away" where the board says "Dropped", as the tab already does. Use m:ss, and h:mm:ss from one hour.
- **An AI row:** the detail line adds "last consult 0:12 ago" after the existing parts, and keeps the consultation count.
- **Refresh.** The tab refreshes the text once a second while a row shows a time. Use the tab's existing process tick or a one-second `Timer`.

**Tests:**

- **Host.** The feed fills `AwayMs` after a drop and clears it after a rejoin. The status feed fills the last consultation.
- **Codec.** Both fields.
- **Presentation.** The wording at 0:00, 0:41, 59:59 and 1:00:00, and the client's added elapsed time.

**Documents:**

- `doc/ux/players-tab.md`: Information Displayed, and a reworded deviation that keeps only "no home held percentage" and the AI row's doctrine, each with its reason.
- `doc/architecture-v1.md`: the protocol rows.

**Verify:** build, the targeted Host, codec and Presentation tests, guardrails, `check_scene.py`.

---

## Phase 18: Map Data Credits in About and on the Title Screen

`doc/ux/title-screen.md`: "The footer does not point to the map data credits, as board 1's does ('Map data credits in Settings · About')."

**About:**

- `AboutTexts` (`AgentWars.Presentation/Settings/AboutTexts.cs`) gets a Map data block. It names each dataset behind the shipped map packs with its credit line, taken word for word from the sections of `THIRD-PARTY-NOTICES.md` that cover data, such as Natural Earth and the elevation source. Read the file to list every dataset the packs use.
- `AboutPage` shows the block as a row group in the aligned columns.
- **Guard test.** Every dataset section of the notices file has a line in `AboutTexts`, so a new dataset cannot be forgotten. Put it in `AgentWars.Guardrails.Tests`, next to the notices check.

**The footer.** `TitleModel.Footer()` reads "Version X · Godot .NET · Map data credits in Settings › About", following board 1 as `doc/ux/title-screen.md` quotes it (a `›` between Settings and About, not a `·`). Check the board's picture and the footer's current separators before you change it.

**Tests:** `TitleModel` footer, and the guard.

**Documents:**

- `doc/ux/title-screen.md`: remove the deviation.
- `doc/ux/settings.md`: the About tab's rows.
- `doc/licensing-and-data-v1.md`: say where the credits show.

**Verify:** build, the targeted tests, guardrails, `check_scene.py`.

---

## Phase 19: The Faint Map Behind the Title Screen

`doc/ux/title-screen.md`: "Not built yet. The faint map behind the screen." Board 1 (`.spec/mockups/01-title-and-join.png`) shows it. The reference has no title screen.

**Design (decisions log):**

- **Which map.** The backdrop is the new-game screen's preview (`Play/LobbyPreview.cs`, `Play/PreviewMaps.cs`) of the map that the new-game screen would open first: the last game's map (`ClientPreferences.LastGame`), else the first installed map.
- **Loading.** It loads in the background after the title screen shows, so the buttons work at once, and it fades in under a dark scrim. Copy the board's look by eye from the picture: about 25 percent visible.
- **Failures.** A failed or missing load leaves the plain background, logs one line and shows no problem notice.
- **Reuse.** When the player presses New game and the new-game screen wants the same map, it reuses the loaded preview instead of loading again, if `LobbyPreview`'s ownership allows a hand-over. If it does not, free it and let the new-game screen load as today, and log the choice.
- **Launch options.** `screenshot=` with no option, which pictures the title screen, waits for the backdrop or its failure before the picture.
- **Feedback while it loads.** The backdrop is machine work that can pass 2 seconds on the global map, so the user's spinner rule covers it, and Phase 25 adds a 16 px spinner at the end of the footer while it loads past 2 seconds, gone on success or failure. This phase leaves a hook for it (a loading flag on `TitleBackdrop`) and draws nothing yet. The buttons never wait for it.
- **Visual settings.** The backdrop is a `LobbyPreview`, so it takes the saved relief and palette, and Phase 26's repaint reaches it through the preview.

**Code:**

- `TitleScreen` and `TitleRouter` get a small new `TitleBackdrop` class, which owns the load, the fade and the hand-over.
- The decision of which map comes from a Presentation function, `TitleBackdropChoice.MapFor(lastGame, installed)`, with a test.

**Documents:**

- `doc/ux/title-screen.md`: describe the backdrop, and remove the line.
- `doc/ux/modes-and-transitions.md`, if it describes the title screen's load.
- `AGENTS.md`, Running the Map, if `screenshot=` behaves differently.

**Verify:** build, the targeted test, guardrails, `check_scene.py`.

---

## Phase 20: The Starting Month's Weather on the New-Game Preview

`doc/ux/new-game-dialog.md`: "The preview does not follow the starting month, because it draws no weather yet."

**What the reference does.** `src/renderer/map/newGameMapPreviewRendering.ts` draws `previewWeatherIcon({weatherBonusLevel, startMonth, weatherByMonth, tacticalZoom})` for each hex, and `newGame.ts` repaints it when the month or the weather choice changes. Read both at the tag for which hexes get an icon, its size, and what "off" weather draws.

**Presentation.** A function that, for a map, a starting month and the weather option, returns the icon of each hex, built on `WeatherRules.StateAt(map, cell, turn, startMonth)` and `HexTooltipTerrain.WeatherIcon`, with a test against a known hex of Western Europe.

**Godot:**

- `LobbyPreview` (400 lines) gets a small new `PreviewWeatherLayer` that draws the icons as `InspectionLayer` draws its weather icons: the same pictures, scaled for the preview's camera.
- It is redrawn when the starting month or the weather option changes on the new-game screen.
- The weather data is `terrain_res1_weather.json.zip`. Confirm that the preview's map load reads it, and add it to that load if not.

**Documents:** `doc/ux/new-game-dialog.md`. Remove the line, and describe the icons under Information Displayed.

**Verify:** build, the targeted test, guardrails, `check_scene.py`.

---

## Phase 21: The Reference's Other Map Themes as Map Palettes

The user chose to port Topographic, Nautical and Night as palettes (decisions log). The port already has `Standard` as the model (`AgentWars.Presentation/Map/MapPalettes.cs`).

**The reference's values.** Read them at the tag:

- `src/shared/mapThemes.ts` (`MAP_THEMES`): water, land shadow and highlight, coastline, border inks, label and water-label inks and halos, transport line colors, and `hexPaletteId`.
- `src/renderer/rendering/terrainHexPalettes.ts`: the `default` and `wargame` hex fills. Night uses `wargame`, and the others use `default`.

**The three palettes.** Build each as `Classic with { … }`, as `Standard` is built:

- **Land hues.** From the theme's hex palette, softened as `Standard` softens `default`. Read its comment and copy the method.
- **Lines and names.** From the theme: coast, national and state borders, roads, railways, land and water name inks and halos.
- **The sea.**
  - Topographic and Nautical take their own sea hues, darkened as `Standard` darkens its sea, because the water names and the unexplored land need a dark sea.
  - Night's sea is already dark (`rgb(15, 26, 38)`) and stays.
- **Purpose.** Each palette's `Purpose` says what it takes from the reference and what it changes.
- **The serif font.** Topographic and Nautical use a serif label font in the reference. The port ships no serif font, and adding one means a new shipped dataset with its notices. Keep the port's font, and list the difference (decisions log).

**Wiring:**

- Add the three to `MapPalettes.All`, after `Standard`. The default stays Fewer.
- `palette=topographic|nautical|night` works through the existing lookup.
- The Map palette row of Settings lists them through `MapPaletteChoice`.

**Tests.** The existing relational palette tests run over `MapPalettes.All` through `PaletteTheory`, so the new palettes are tested automatically:

- terrain classes at least 10 CIE76 apart,
- land against sea,
- each line on each ground,
- each name on each ground.

**When a test fails:**

- Adjust the failing color in the smallest step that passes, staying in the theme's hue.
- Log each adjustment in the palette's comment.
- If a theme cannot pass without losing its character, keep it out of `All`, log it, and report it to the user.

**Documents:**

- `doc/ux/map-surface.md`: the palette list and table.
- `doc/ux/settings.md`: the Map palette row.
- `doc/ux/terrain-legend.md`: names the palettes, if it does.
- `doc/ui-style-guide.md`: remove the "Not built yet" line from Phase 1.
- `AGENTS.md`: the `palette` row of the Running the Map table lists the new names.

**Verify:** build, `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Palette"`, guardrails, `check_scene.py`.

---

## Phase 22: A Visual Setting Never Changes the Window's Size

**The bug the user saw.** On Windows, with the game window maximized, the user opened Settings and changed the relief exaggeration, and the window was no longer maximized. A visual setting must never change the window's size or state (decisions log).

**The cause.** `GameClient` (`AgentWars.Godot/Play/GameClient.cs`, around line 153) calls `WindowModes.Apply(GetWindow(), preferences.Window)` on every `ClientSettings.Changed`, whatever changed. `WindowModes.Apply` (`AgentWars.Godot/Play/WindowModes.cs`) maps the choice Windowed to `Window.ModeEnum.Windowed`. A maximized window's mode is `Maximized`, which differs, so the window is set to `Windowed` and comes out of its maximized state. Any preference change does this: relief, palette, camera or sound.

**The fix:**

- Apply the window mode only when the Window preference itself changed. Keep the last applied choice, and compare it in the `Changed` handler.
- Put the decision in Presentation so it can be tested: `WindowModeRule.Needs(WindowChoice choice, WindowState current)` returns the state to set, or none. `WindowState` mirrors the Godot modes that matter: Windowed, Minimized, Maximized, Fullscreen and ExclusiveFullscreen.
  - The choice Windowed is satisfied by Windowed, Maximized and Minimized, so a maximized window stays maximized.
  - Borderless needs Fullscreen, and Full screen needs ExclusiveFullscreen.
  - When the player picks Windowed while the window is in a full-screen mode, it becomes Windowed.
- `WindowModes.Apply` maps the Godot mode to `WindowState`, asks the rule, and sets the mode only when the rule says so. The start-up call in `GameClient._Ready` goes through the same rule.
- Picking the Window value that is already chosen is no change, so it does nothing.
- `GameClient.cs` is at the line limit, so the handler's logic lives in `WindowModes` or a small new type, and `GameClient` keeps one line.
- Look for any other code that sets the window's mode or size after a preference change, such as the dialog's own fit to the window, and check that none of it touches the window itself.

**Tests:**

- the `WindowModeRule.Needs` table, Maximized and Minimized under Windowed included;
- a preference change other than Window gives no window change. Test the comparison in Presentation, or as a pure helper.

**Documents:** `doc/ux/settings.md`: the Window row changes the window only when it is picked, and a maximized window stays maximized under Windowed.

**Verify:** build, the targeted Presentation tests, `check_scene.py`. A `screenshot=` run can't maximize the window, so the Try the feature stage checks it by hand: maximize, change the relief and the palette, and the window stays maximized.

---

## Phase 23: The Settings Dialog Hides an Empty Match Tab

The user decided that the Settings dialog hides its Match tab completely whenever the tab would be empty, such as when no match is in play (decisions log).

**Today.** `SettingsDialog` (`AgentWars.Godot/Chrome/SettingsDialog.cs`, about 300 lines) always shows three tab buttons. Without a match, the Match page shows `MatchTabModel.NoMatch` ("No match is in play."), and the dialog opens on This computer (`_hasMatch`, around line 212).

**The rule.** Put it in Presentation so that it can be tested. `SettingsTabs.Visible(bool hasMatch, int matchRowCount)` returns which tabs show. The Match tab shows only when a match or a replay supplies values and the model has at least one row. A replay of an Electron recording has values (the recording's own), so it keeps the tab.

**The Godot side:**

- Hide `_matchTab` and `_matchPage` when the rule says so, and show them again when a view with a match arrives. Opening the dialog without a match lands on This computer, as it does now.
- `OpenAt(SettingsPage.Match)` with the tab hidden opens This computer. The `panel=settings-match` launch option still needs `match=` or `load=`, so its picture is unchanged.
- When the tab is hidden while it is the page on screen (a match ends with the dialog open), switch to This computer.
- If two tabs are left, they keep their order and widths. The dialog's width rule (the visible tab's need) is unchanged.
- `MatchTabModel.NoMatch` becomes unused. Remove it and its use, and search for other readers first.

**Tests:** the `SettingsTabs.Visible` table (no match, a match, a replay, a model with no rows).

**Documents:** `doc/ux/settings.md`, Availability and The Match Tab: the tab is hidden when it would be empty. Reword the Availability sentence "This computer is the second of the three tabs, and About the third" and the Match Tab's "With no match it says that no match is in play".

**Verify:** build, the targeted Presentation tests, `check_scene.py`. For the "Try the feature" stage: pictures with `panel=settings-computer` (no match, the tab hidden) and `panel=settings-match` with `match=` (the tab shown).

---

## Phase 24: A Shared Progress Bar and Spinner, and Real Progress on the Loading Screen

The user decided (decisions log):

- Machine work that can reasonably take 10 seconds or more shows a progress bar where the work happens. The bar turns indeterminate, with a flowing animation, when progress can't be measured or stalls.
- Machine work that takes more than 2 seconds and has no bar shows a spinner where the work happens.
- Waits on AI commanders and on people keep what they show today. They are not machine work.
- The loading screen's moving indicator becomes a real bar driven by the load's steps and amounts.
- Under reduced motion, the indeterminate bar and the spinner pulse slowly in place instead of flowing or spinning.

**The model, in Presentation** (`AgentWars.Presentation/Progress/`):

- `WorkProgress`, a record: `WorkLength Length` (`Long` for a bar, `Short` for a spinner, set by the caller when the work starts), `double? Fraction` (null when it can't be measured), `string Step`, and `DateTimeOffset LastAdvance`.
- `ProgressLook.Of(WorkProgress progress, DateTimeOffset now, TimeSpan elapsed, TimeSpan showAfter)` returns `Hidden`, `Spinner`, `Bar(fraction)` or `Indeterminate`:
  - Hidden while `elapsed` is under `showAfter`, so quick work shows nothing. Callers pass 2 seconds, except the loading screen, which passes zero: it is a screen given over to the wait and shows its indicator at once today.
  - Short work shows `Spinner` and never a bar.
  - Long work shows `Bar` when a fraction is known and it advanced within the last 5 seconds.
  - Long work shows `Indeterminate` when no fraction is known, or the fraction has not advanced for 5 seconds (a stall).
- `LoadSteps`, the weights of a load's steps (map data, terrain, starting the match, and so on), so that the overall fraction moves through the steps. Take the steps that `LoadingScreen.SetStep` already gets. Weight them from the times the client's log already records (`MapLoader` logs its load time) and from the sizes of the packs each step reads, and write the basis in the comment. The "Try the feature" stage may correct the weights after it watches a load.
- The clock is passed in, so the tests need no waiting.

**The Godot controls** (`AgentWars.Godot/Chrome/Progress/`):

- `WorkBar`: a Godot `ProgressBar` for a known fraction, and a flowing stripe drawn in `_Draw` when indeterminate. The colours come from `doc/ui-style-guide.md`. Under reduced motion (the rule of the reduced-motion work), the stripe pulses its opacity slowly in place.
- `WorkSpinner`: a small ring drawn in `_Draw` that turns, or pulses slowly under reduced motion. Size 16 px for a button or a row and 32 px for a panel.
- Both take a `WorkProgress` each frame from their caller, and read `ProgressLook`. Both stop drawing when hidden.

**The loading screen.** `LoadingScreen` (`AgentWars.Godot/Chrome/LoadingScreen.cs`) has an indeterminate `ProgressBar` today (line 22). Replace it with `WorkBar`:

- Each load reports its step and, where it can, the amount done within the step. Map packs and elevation tiles can count files or bytes read. A step that can't count gives a null fraction, so the bar flows for that step and moves on at the next.
- Callers: Start from the new-game screen, Load game and Continue (`SoloLoadFlow`, `TitleContinue`, `SavedMatchStarter`), a joined match's map (`JoinedMapLoad`), a hosted lobby's start (`HostedLobbyOpener`), and a recording (`RecordingHost`). Read each before you change it. `GameClient.cs` and `JoinFlow.cs` are at the line limit, so put the reporting in a small new type.
- The step text and Cancel stay as they are.

**Tests:**

- the `ProgressLook` table: hidden under 2 s, spinner, bar, indeterminate with no fraction, indeterminate after a 5 s stall, and back to a bar when it advances;
- `LoadSteps`: the overall fraction never goes back and reaches 1 at the end.

**Documents:**

- `doc/ux/modes-and-transitions.md`: the loading screen's bar.
- `doc/ui-style-guide.md`: the bar and the spinner, their sizes, colours and reduced-motion forms.
- `doc/ux/notifications-and-feedback.md`: the 2-second and 10-second rule, as the user stated it.

**Verify:** build, the targeted Presentation tests, guardrails, `check_scene.py`. For the "Try the feature" stage: a `match=western_europe` start with `screenshot=`, to see that the screen still leads to the map, and a start of the global map to watch the bar move.

---

## Phase 25: Spinners and Bars for the Other Machine Work

This phase applies the rule of the previous phase to every other piece of machine work in the client. It needs Phase 24.

**First, take an inventory.** List every piece of background machine work in the client, estimate from the code how long it can take on a slow machine or a slow network (what it reads, how much, and whether it waits on a network), with the times the log already records where it does, and put the list in your report and in `doc/ux/notifications-and-feedback.md`. Work that touches the network, or whose size grows with the map or the match, counts as able to pass 2 seconds. The "Try the feature" stage times the pieces on the development machine and corrects the list. Start from these, found by a search for workers and `Task.Run`:

- the model list on the new-game screen and the commander popover (`ModelList`, `MatchCommanderSettings`, `LobbyCommanders`);
- signing in to a host (`JoinFlow`), and opening a hosted lobby (`HostedLobbyOpener`);
- Save game… (writing the copy) and Load game…'s list of saved matches;
- opening a battle (`BattleOpener`, `BattleLoading`);
- the map's lines and names, which load on a worker (`MapDetails`);
- the new-game preview's map, and the title screen's backdrop, which gets a 16 px spinner at the end of the footer through the hook that the faint map work left (it is decorative, so it never blocks a button and shows nothing on failure);
- the palette rebuild of the visual settings work, which comes later and must use the same rule.

**For each one:**

- Can it reasonably take 10 seconds or more on a slow machine or a slow network? Give it a `WorkBar` where the work happens: on the panel, the dialog or over the map area it fills.
- Otherwise, if it can take more than 2 seconds, give it a `WorkSpinner` beside the control that started it, or in the panel it fills.
- Otherwise, leave it, and write that it stays under 2 seconds in the inventory.
- Waits on AI commanders and on people are out of scope (decisions log). Leave the ready counts as they are.

Do not change what any of this work does, only what it shows. A control that already shows a step text keeps it.

**Tests:** the choice of bar, spinner or nothing per piece of work, if it is a rule in Presentation. The looks rest on `ProgressLook`'s tests.

**Documents:** each element document whose screen gains a bar or a spinner, and the inventory in `doc/ux/notifications-and-feedback.md`.

**Verify:** build, the targeted tests, `check_scene.py`. For the "Try the feature" stage: a picture of each screen that gained one, where a launch option can show it, and the timings.

---

## Phase 26: Visual Settings Apply at Any Time

The user decided (decisions log):

- The palette, the relief exaggeration and the window setting apply at once, everywhere: a match, a battle, a replay, and the new-game preview.
- This computer gains a row for each of the map's visual effects that the `effects-off` launch option names, each applied at once.

It needs Phases 14, 21, 22 and 24.

It is large, so it ends at two commit points: first the palette at once with the relief check, then the effect rows. Each part builds, passes its tests and updates its documents on its own.

**The palette at once.** Today `MapPaletteChoice` (`AgentWars.Presentation/Map/MapPaletteChoice.cs`) keeps a requested palette and `MapLoader` applies it only when a map loads (`MapLoader.cs` around line 50). Every terrain layer reads `MapPaletteChoice.Process.Palette` when it builds: `TerrainView` (around line 281), `GroundColorSet`, `GroundLineStyles`, `MapHaze`, `TerrainMaterials`, `TerrainPalette`, `PlaceNameColors`, `HintKinds` and `SeaLook`.

- `MapPaletteChoice` gets a `Changed` event, and applying a request raises it at once, not at the next load.
- Each Godot layer that colours itself from the palette gets a `Repaint()` that recolours what it has built without reloading the map's data: the terrain's vertex colours and shader parameters, the ground lines, the place names, the hints, the haze, the sea, and the battle view's terrain when a battle is open. A layer that can only rebuild does so from the data it holds.
- **A change during a load.** The map's statics read `MapPaletteChoice.Process.Palette` on the loader's worker. A pick that lands while a map, a battle or a preview loads must not leave that load half in the old colours and half in the new: hold the new palette until the load ends and then repaint, or let the load finish and repaint at once after it. Test the holding rule in Presentation.
- The map view, the battle view and the new-game preview (and with it the title screen's backdrop) each listen to `Changed`, and stop listening when they are freed. If the repaint can take more than 2 seconds (estimate it for the global map from what it rebuilds; the "Try the feature" stage times it), it shows the rule of Phase 24 over the map area, and the map stays usable or shows its old colours until the new ones are ready. Do the heavy part on a worker where Godot allows, and touch nodes only on the main thread.
- The row drops "(next match)" from its label, and its tip says the change is immediate.
- **The launch option.** `palette=` still picks the palette at start. A later pick in Settings applies and is saved, as any pick is.
  - Today `GameClient` calls `ClientSettings.FollowingPalette(!_options.PaletteGiven)`, and with `palette=` given nothing follows the setting. With `palette=` the settings must follow only a change of `PaletteName` itself, never the saved name at start and never another preference's change. Otherwise a relief or volume change would swap the launch option's palette for the saved one. Keep the last name and compare it, as the window fix keeps the last window choice.
  - Without `palette=`, `ClientSettings.Changed` re-requests the same palette on every preference change, so `MapPaletteChoice` must raise `Changed` only for a different palette (see the test below).
- **Tests:** `MapPaletteChoice` raises `Changed` once on a new request and not on the same palette; with `palette=` given, a change of another preference requests no palette and a change of the palette name does; the existing palette tests still pass. Put the follow rule in a pure helper so that it can be tested outside Godot.

**Relief and window.** Check that the relief change already reaches the battle view and the new-game preview, as `doc/ux/settings.md` says ("Relief applies to battles as well"), and fix any place that only reads it at load.

**The effect rows:**

- A new group on This computer, MAP EFFECTS, with an On box for each of: terrain hints, urban blocks, shallow water, sea glint, waves, shadows, ambient occlusion, ground materials, haze, coin rims, unit symbols, mark motion, lost coins and route flow. Use plain labels and a tip for each that says what it draws. Lay them out with the aligned form columns that the other groups use.
- **Height.** `ThisComputerPage` does not scroll today, and fourteen more rows will not fit in the 600 px minimum window. Put its rows in a `ScrollContainer` that scrolls when the dialog would be taller than the window, as `MatchOptionsPage` does (`MatchOptionsScroll`, `FitScroll`), and keep the scroll position when the page is rebuilt.
- `warmup` is a loading aid and not a look, so it gets no row.
- `ClientPreferences` keeps the set of effects switched off as an `init` property, saved under `[display] effects_off` as the launch option's words, comma-separated, in the order of `LookEffect`. Every effect is on by default. An unknown word is ignored and logged once, as other unknown values are. Compare the set by its members, not by reference, so an unchanged set raises no repaint.
- `LookSwitches.IsOn` (`AgentWars.Godot/Terrain/LookSwitches.cs`) reads the launch option today, once. It becomes: off when the launch option names it, otherwise the preference. The launch option wins for that run, so measurements stay reproducible, and its rows show Off, locked, with the tip "Switched off for this run by the effects-off launch option."
- **Applying at once.** Each layer that reads `LookSwitches` at build (`HintLayer`, `TerrainView`, `MapLighting`, `LookBands`, `CoinStack`, `UnitCoinKit`, `SymbolBand`, `CombatMarks`, `OrderLayer`, `WreckLayer` and others; search for `LookSwitches`) gets a way to apply a change without reloading: show or hide a node, change a shader parameter or an environment flag, or rebuild the layer from the data it holds. Use the spinner or bar of Phase 24 when a change takes more than 2 seconds.
- **Reduced motion.** Mark motion and route flow already stop under reduced motion. An effect draws its motion only when its row is on and reduced motion is off. Reduced motion does not change, lock or grey the rows: the two settings are separate, and each row's tip for mark motion and route flow says that reduced motion also stops it.
- **Tests:** the rule that combines the launch option and the preference, in Presentation; the preference saved and read back with an effect off.

**Documents:**

- `doc/ux/settings.md`: the palette row applies at once, and the MAP EFFECTS group, in Information Displayed and in the list of saved values. Rewrite the Known Deviations line on the palette, which today says that the port applies it at the next load.
- `doc/ux/map-surface.md`: each effect can be switched off on This computer.
- `AGENTS.md`: the `effects-off` and `palette` rows of the Running the Map table, which say the launch option wins for the run.

**Verify:** build, the targeted Presentation tests, guardrails, `check_scene.py`. A `screenshot=` run can't press a row, so the "Try the feature" stage checks the change at once by hand, in a match, a battle, a replay and on the new-game preview, with the window maximized so that it also confirms the window fix.

---

## Risks and Notes for the Implementer

- **Line counts.** Count the lines of every file before you edit it. The files at the limit are listed under Read These. Moving a method into a new small class is the normal answer, and the comments rule applies to the new class.
- **A claim that turns out wrong.** If a file, type or line number named here is wrong, find the right one by searching for the type. If the code shows a claim of this plan is wrong (for example, the reference does not list Neutral), follow the code and the reference, log the call as a new Agent row, and keep going.
- **Godot gaps cannot be proven by unit tests.** Keep the Godot part of each phase thin, and say in your report which screens only `check_scene.py` checked. The "Try the feature" stage looks at them.
- **The protocol additions are optional fields.** A client or host that lacks one must behave as before, and each codec test should also decode a message without the field.
- **Deviations that stay.** When a phase closes part of a deviation, rewrite the line to state exactly what still differs and why. Never leave a line that says "not built" for something now built.
