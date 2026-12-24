# Execution Plan: Button Sizes, Dialog Space, Map Features and Rubble

This plan makes every button of the interface at least as large as the new-game screen's randomize button, gives dialogs and panels one consistent, small padding, lets dialogs use the room they have, centers the progress bars and spinners, shows roads, railways, cities, ports, airports and rubble where they belong on the world map and always in battles, adds 3D rubble, and makes the documents tell the truth about Ready while commanders plan.

Read the decisions log first: [2026-12-24-feature-ux-gaps-2-decisions.md](2026-12-24-feature-ux-gaps-2-decisions.md). Its **User** rows bind you. The **Agent** rows are the planner's calls, and the phases below follow them. When you make a call of your own, add a row as your run's prompt says.

The phases run in the order of the table. Each one ends at a state that builds, passes its targeted tests, updates its documents and can be committed on its own. Commit only when your run's prompt allows it (rule 11).

| Phase | What it delivers | Needs |
|---|---|---|
| 1 | The documents say what Ready does while commanders plan | None |
| 2 | A 30 by 30 px floor for every button | None |
| 3 | One padding for dialogs and panels, and dialog text that wraps only when it must | 2 |
| 4 | The Tactical Battles list laid out as in the reference | 3 |
| 5 | Other dialogs and popovers that use their width | 3 |
| 6 | Progress bars and spinners centered in their area | None |
| 7 | Roads, railways, city blocks and marks drawn in every battle (a bug fix) | None |
| 8 | The world map's feature switch pinned by tests, and the map documents corrected | 7 |
| 9 | 3D rubble on the world map and in battles | 7, 8 |
| 10 | The doc pictures made again | 1 to 9 |

## Before You Start

### Read These

1. `AGENTS.md` and every rule in `.cursor/rules/`. These rules bite in this plan:
   - **04:** orienting comments. Every new type and member gets Purpose, When to use, Expected outcome and Exceptions, as the code around it does.
   - **09:** 600 lines is desirable and 1000 is the limit. These files are at or near 600 lines, so add no net line to them. Move code out into a new small type instead:
     - `GameClient.cs`, `BuildHost.cs`, `CameraRig.cs` (600)
     - `BattleHost.cs`, `JoinFlow.cs` (599)
     - `MatchMap.cs`, `InspectionLayer.cs` (593), `PlayedMatch.cs` (591)
     - `LobbyScreen.cs` (587), `BattleMap.cs`, `MapInput.cs` (585), `ConsoleFrame.cs` (583), `TerrainView.cs` (582), `CoinStack.cs` (581)
   - **10:** at most 6 parameters. A positional record's parameters count.
   - **11:** no commits unless your run's prompt allows them.
   - **12:** no plan labels (phase numbers, run numbers, decision numbers) in code, `doc/`, the decisions log or commit messages.
   - **13, 14** and `doc/naming-conventions.md`; **16** for Markdown; **17** for Godot C#.
2. The design rules in `doc/architecture-v1.md`. The Godot project holds no rules: every number and decision that can live in `AgentWars.Presentation` lives there, with tests.
3. `doc/ux-specification.md`, The Interface Matches the Reference, and `doc/ui-style-guide.md`. Read the reference at tag `v3.10.3` only, with `git -C ../agent-wars-public show v3.10.3:<path>`. Never read its working tree, and never edit it.
4. The element document of each phase, named in the phase. Each phase updates the documents it makes wrong, in the same change: the requirement text, and a Known Deviations line where the port now differs from the reference on purpose (cite the user's request as the reason).

### Where the User's Words Win Over the Reference

The reference draws some buttons at 18 px (its `compact-square-btn` and close buttons) and pads its frames from 8 to 32 px. The user asked for a 30 px floor and for consistent, minimal padding, and the user's decisions come first. Each place where that now differs from the reference gets a Known Deviations line that names the user's request. `doc/ui-style-guide.md` holds the rule itself, and the element documents point to it.

### Commands

Run these from the repository root in PowerShell:

```powershell
$env:GODOT_PATH = [Environment]::GetEnvironmentVariable('GODOT_PATH', 'User')
Remove-Item Env:AGENT_WARS_OPENROUTER_KEY -ErrorAction SilentlyContinue
dotnet build
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~<name>"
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
- **Never stage** `.spec/2026-12-23-feature-doc-parity-1-shot-list.md`.

### Checking a Layout With Pictures

A layout cannot be judged from code. Phases 2 to 7 and 9 may save pictures of the screens they change, into a scratch folder outside the repository, as the decisions log allows. These are quick, targeted checks of the change, not smoke tests:

- Take only the pictures the phase names, with `--only` or one `panel=` run each, and never the whole manifest. Phase 10 is the only phase that runs it.
- Take a "before" picture only when `doc/media` has none for that screen, and an "after" picture once for each round of fixes.
- A shot that fails is reported with its output. Don't retry it in a loop, and don't add a wait or a retry to `tools/doc_shots` to make it pass.

- **Doc shots into scratch.** `python -m tools.doc_shots --scratch <scratch>\shots --only <file>[,<file>] --output <scratch>\pictures` makes the named pictures of `tools/doc_shots/shots.json` with the client and writes them to `<scratch>\pictures`, never to `doc/media`. It sets fresh `APPDATA` and `LOCALAPPDATA` for each shot by itself. `--list` lists the names.
- **Dialogs.** For a dialog that no doc shot shows, use the `panel=` launch option (CLAUDE.md, Running the Map), with `APPDATA` and `LOCALAPPDATA` set to fresh scratch folders and a window size given by `--resolution 1920x1080` before `--`:

  ```powershell
  $env:APPDATA = "$SCRATCH\appdata-1"; $env:LOCALAPPDATA = "$SCRATCH\local-1"
  & $env:GODOT_PATH --resolution 1920x1080 --path AgentWars.Godot -- panel=settings-computer screenshot=$SCRATCH\settings.png
  ```

  Use a new pair of folders for each run. Never use a model, a key or the user's own match files, and never use the godot-run or godot-scene MCP servers, which run on the user's real profile.
- **The "before" pictures** are the ones in `doc/media` now, and the reference's are at `doc/media/<name>.png` in the reference at the tag.
- Stop only programs you started, by their ID, and wait for each run to end before you report.

### How to Test Godot Code

Godot types cannot be unit tested here. Put every number and decision in a Presentation type (a size, a padding, a rectangle, whether a feature shows, which cells get a piece) and test that. The Godot class only applies what the Presentation type says.

### Do Not Touch

- The rules of the game and the host's behavior. No phase changes `AgentWars.Core` or `AgentWars.Host`.
- The network protocol and the match file format.
- `SeatPalettes`, the coin looks and the chrome colors.
- The reference clone, `reference/`, `F:\Data`, and anything in the user's Documents folder.

---

## Phase 1: Ready While Commanders Plan

Only documents change. The code is right and matches the reference.

What the code does, checked by the planner (check each claim again before you edit):

- **The host** accepts a human's edits and Ready at any time in planning, while AI consultations run. `SessionRequests` (around line 179) sends `Edit`, `Ready` and `Unready` to `SeatRequests.Commit` with no check for consultations, and `TurnCycle.CanResolve` waits for every AI commit. `HostSessionModelTests.HumansReadyWhileTheModelThinksAndTheTurnWaitsForIt` covers it.
- **The client** keeps Ready disabled while any AI seat or stand-in has not committed: `ReadyState.Of` gives `ReadyMode.AiThinking`, the label "AI: {mm:ss} (x{n})", not enabled (`ReadyStateTests.ThinkingAiDisablesReady`). Orders stay editable: `MatchChrome` enables the map input in `AiThinking` (around line 496). An observer's Ready is disabled the same way (`ObserversSeeTheAiWait`).
- **The reference** disables Ready while the AI thinks and keeps the map usable (`openRouterUiHelpers.ts`, its `doc/ux/modes-and-transitions.md`).
- **Battles.** `BattleReady.Of` disables the beat Ready as `AiThinking` while a battle party's commander card shows Planning. Read `BattleReady.cs` and `BeatPress.cs` and confirm whether a human party can press beat Ready while the AI sides plan their turn in a battle that opens the turn, before you rewrite that sentence.

Edit these, and nothing else unless your search finds another sentence that says a person can press Ready while a model thinks:

1. `doc/multiplayer-v1.md`, the bullet "A model thinks while the humans plan…" (around line 457): humans edit meanwhile; the client keeps Ready disabled and shows "AI: {mm:ss} (x{n})" until every commander has committed, as the reference does; the host itself would accept an earlier Ready and hold it, and the turn waits for the consultation to settle or time out (675 seconds).
2. `doc/multiplayer-v1.md`, "Each human marks Ready and may take it back until the turn resolves" (around line 47): add that the client offers Ready once the commanders have committed.
3. `doc/hybrid-ai.md` around line 58, "while the humans plan, edit and press Ready": the same correction.
4. `doc/hybrid-ai.md` around line 63, "A human party may look, edit cargo and press Ready meanwhile": make it say what `BattleReady` does.
5. `doc/ux/modes-and-transitions.md` around line 25, "This seat can … press Ready": qualify it with the wait that line 27 already describes.

Search `doc/`, `README.md` and `doc/how-to-play.md` for "meanwhile", "while the model", "press Ready" and "Ready while" to find any other sentence. `doc/how-to-play.md`, `doc/ux/console-command-bar.md` and `doc/ux/control-tooltips.md` already agree with the code.

**Tests:** none (no code). **Check:** the `no-ai-slop` scans on the changed paragraphs (see your run's prompt for the skill's place).

---

## Phase 2: A Floor for Every Button

Every `Button` and `OptionButton` of the interface is at least 30 px wide and 30 px high, the size of the new-game screen's randomize button (`LobbySideRow`, `new Vector2(30f, 30f)`). A text button with the theme's 13 px type and 6 px padding is already about 30 px high, so the floor mostly grows icon buttons and the buttons that set a smaller size. Check that height in the first picture: if a plain text button is a pixel or two short, the floor grows every one of them a little, which is expected and makes the Phase 10 pictures differ slightly.

Left out, as the decisions log says: `CheckBox` and `CheckButton` (check boxes and radios), and the markers drawn on the map: the build and hire entry badges (`BuildMarkerLayer`) and the battle magnifier markers (`BattleMarkerButton`).

### Presentation

Add `AgentWars.Presentation/Style/ChromeMetrics.cs`, a static class that holds the interface's shared sizes. This phase adds:

- `public const double ButtonSide = 30;` — the least width and height of a button.
- `public static (double Width, double Height) ButtonFloor(double width, double height)` — each value raised to `ButtonSide`, never lowered. A negative or NaN input counts as 0.

Phase 3 adds the frame paddings to the same class.

Test: `AgentWars.Presentation.Tests/Style/ChromeMetricsTests.cs`: a small size is raised to 30 by 30; a larger size is kept; one side small and one large raises only the small one; 0, a negative value and NaN give 30.

### Godot

1. Add `AgentWars.Godot/Chrome/ButtonFloor.cs`, an internal static class:
   - `public const string FreeGroup = "ButtonFloorFree";` — a button in this group keeps its own size.
   - `public static void Install(SceneTree tree)` subscribes to `tree.NodeAdded`.
   - On each added node: when it is a `Button` (which covers `OptionButton`), and not a `CheckBox` or `CheckButton`, and not in `FreeGroup`, raise its `CustomMinimumSize` with `ChromeMetrics.ButtonFloor`. Then subscribe once to its `MinimumSizeChanged`, so a size that code sets later is raised again. Mark the button with a meta key (for example `button_floor`) when you subscribe, and skip a button that has it, because `NodeAdded` fires again when a node is moved to another parent. Only write `CustomMinimumSize` when the floor changes it, so the signal it raises ends at once.
   - `NodeAdded` fires for every node that enters the tree, the thousands of 3D nodes of a map included. The handler's first statement is the `is Button` test, so it returns at once for every other node, and it allocates nothing on that path.
   - Put the test of which buttons the floor applies to in one small method (`static bool Applies(Button button)`), next to `FreeGroup`, so the rule is read in one place. A `Button` that Godot builds inside its own controls (a non-native `FileDialog`, for example, which the Linux client can fall back to) takes the floor too: that is harmless, and no check is added for it.
   - Why a hook and not a call at each site: about 70 places make buttons, a new one would be missed, and a theme cannot hold a least size for a `Button`. The hook only raises a least size. It never sets a size flag or a stretch, so it cannot change how a container shares its room; it can only make a row longer or taller, which the pictures of step 5 check.
2. Call `ButtonFloor.Install(GetTree())` in `Main._Ready` before the screen is added. `Main` holds the client and the map proof, so both are covered.
3. Put the map markers in `ButtonFloor.FreeGroup` **before** they enter the tree: the button made in `BuildMarkerLayer` (around line 240) and `BattleMarkerButton` (in its constructor).
4. Remove the sizes below the floor, so that the code says what the screen shows. Each becomes `ChromeMetrics.ButtonSide` (cast to `float`) or is dropped:
   - `LobbySideRow`: the remove button's `PaddedButtonBox(fill, 0, 0)` overrides and `new Vector2(18f, 18f)` and `ShrinkCenter` go; it becomes a square like the randomize button beside it, with the same `LobbyParts.Action` face. The spacer for a row with no remove button grows from 18 to the same width, so the columns stay aligned. The randomize button uses the constant too.
   - `StackCallout.SquareButton` (18 by 18), which the stack callout's close, "+" and "−" and the build popup's close and Remove buttons use (`BuildPopupParts`).
   - `OrdersTab` cancel (24 by 24), `ChatStagedList` buttons (24 by 22), `MessageWindow` tabs (26 high), `ToolGroupsView` cells (32 by 26), `ReplayPanel.ButtonSide` (28).
   - `BattleHeader`'s Exit Battle (`PaddedButtonBox(…, 12, 0)`), `BuildQueueCard`'s Keep pill (1 px padding), and the flat close crosses of `PopoverChrome`, `SettingsDialog`, `JoinScreen` and `LobbyParts`, whose height comes from the icon: the hook raises them, so only remove a size that is below 30, and keep each one's look otherwise.
   - Search for others: `grep -rn "CustomMinimumSize = new Vector2(" AgentWars.Godot --include=*.cs` and read each that belongs to a `Button` or `OptionButton`. Fix any value below 30. Known ones besides the above: `ChartTimelines` (an `OptionButton` of 150 by 26) and `TransportTab` (an `OptionButton` 98 wide with no height).
   - Code that does arithmetic with a button's old size, such as `ReplayPanel.ButtonSide` used to size its panel, must use the new value, or the panel's sums and the buttons' real size drift apart. Search each class you change for the constant's other uses.
5. **Click targets that are not `Button` nodes.** The hook does not see them. `ChatTabButton` (a `PanelContainer`, about 23 px high with its 3 px margins) is the chat panel's tab, the same thing as the message window's tabs, which the hook raises to 30. Give it a least height of `ChromeMetrics.ButtonSide` explicitly (decisions log). Search `AgentWars.Godot/Chrome` for other controls that handle a click in `_GuiInput` or `GuiInput` and look like a button (`BuildQueueCard`, `ForcesUnitRow`, `OrdersTab`, `ChatPanel`, `SettingsDialog`, `LobbyFrame`): a list row or a resize grip is not a button and stays as it is; anything else that a player would call a button gets the same least size, and you name it in your report.
6. Rows that grow may now push their panel wider or taller. Check the stack callout, the build and hire popups, the Orders tab rows, the message window's tabs and the chat panel's staged list in pictures (`stack-select-1.png`, `stack-select-2.png`, `unit-building.png`, `hire-panel.png`, `messages-whole-screen.png`, `messages-typing.png`, `global-preview.png`, `model-popover.png`, `playback-expanded.png`, `command-tab.png`). A row that no longer fits its panel is a fault of this phase: let the panel grow, or wrap the row, as the element document allows.

### Documents

- `doc/ui-style-guide.md`, the **Buttons** line: every button is at least 30 by 30 px, the size of the randomize button; check boxes, radios and map markers are not buttons here; `ChromeMetrics.ButtonSide` holds the value and `ButtonFloor` keeps it. Add a Known Deviations line (or the guide's equivalent) that the reference's 18 px square buttons are 30 px here at the user's request.
- Each element document that names a button size below 30 px: `doc/ux/new-game-dialog.md` (the remove button), `doc/ux/stack-callout.md`, `doc/ux/build-popup.md`, `doc/ux/orders-tab.md`, `doc/ux/chat-panel.md`, `doc/ux/notifications-and-feedback.md` (the message window's tabs), `doc/ux/opponent-tab-tool-groups.md`, `doc/ux/replay-panel.md`, `doc/ux/tactical-battle-controls.md`. Search each for "px" and for the button's name.
- `doc/architecture-v1.md`, where it lists the chrome's shared parts: one line for `ButtonFloor`.

**Tests:** `ChromeMetricsTests`, the guardrails, `python tools/check_scene.py`.

---

## Phase 3: One Padding for Frames, and Text That Uses the Width

The padding inside every frame becomes one of two values, and the text of a centered dialog wraps only when it must.

### The values

Add to `ChromeMetrics`:

| Constant | Value | Used by |
|---|---|---|
| `FrameInset` | 12 | The padding inside every dialog, popover and panel frame, on all four sides |
| `FrameGap` | 12 | The space between the blocks of such a frame (title, text, table, button row) |
| `CompactInset` | 8 | The padding inside a compact map popup |
| `CompactGap` | 8 | The space between the blocks of a compact map popup |
| `DialogTextLeast` | 300 | The least width of a centered dialog's text |
| `DialogTextMost` | 640 | The width past which a centered dialog's text wraps |

and `public static double DialogTextWidth(double textWidth, double areaWidth)`: the text's own width, at least `DialogTextLeast`, at most `DialogTextMost`, and at most `areaWidth − 2 × (FrameInset + 12)` (the 12 is the room the reference keeps around a panel), but never below 0. Test each bound in `ChromeMetricsTests`.

### Which frames take which value

Change each `PanelBox(…, margins: …)` and each `MarginContainer` margin of a frame to the constants. Inside a frame, a block's own spacing (a form's rows, a table's cells) stays as it is.

- **`FrameInset` and `FrameGap`:**
  - `ModalDialog` (now 32 at the sides, 24 above and below, 16 between blocks), so every dialog built on it: `BattleListDialog`, `BattleResultDialog`, `ConfirmDialog`, `KnockedOutDialog`, `LoadGamePanel`, `LoadSavedDialog`, `MatchStoppedDialog`, `OpenToPlayersDialog`.
  - `DropDialog` (22 and 18), `SettingsDialog` (18, 14 and 18), `ChartsDialog` (20 and 14), `PopoverChrome.Frame` (10), `BannerStrip` (14 and 10), `NetworkResultStrip` (16 and 10), `ReplayResultPanel` (14), `ProblemNotice` (12 and 10), `LoadingScreen` (24, with 14 between blocks).
  - The new-game panel's sections (`LobbyParts`, 18, 14 and 16) and its header's left margin, `NetworkCard` (16 and 12), and the console body (`ConsoleFrame`, 16).
- **`CompactInset` and `CompactGap`:** `StackCallout` and `BuildPopupParts` (8 and 5.6), `LegendPanel` (8, 6 and 4), `MapToast` and `MessageWindow` (12, 6 and 8), `SelectionPanel` (10, 6 and 8), and the chat panel's inner pads (`ChatPanel`, `ChatStagedList`, `ChatHistoryView`).
- A frame that is not in this list: read it, choose the value by the same rule (a map popup that the reference draws small is compact; anything else is a frame), and say which you chose in your report.

A frame whose border was drawn by its `PanelBox` keeps its border and corner radius. Only the padding changes.

### Dialog text

`ModalDialog.Copy()` makes a label with `CustomMinimumSize.X = 300` and word wrap, so a sentence of 400 px wraps into two lines (`doc/media/load-confirm.png`, where the reference shows one line). Make the width follow `ChromeMetrics.DialogTextWidth`: measure the text with the label's font (`Font.GetStringSize` at the label's font size), take the area's width from `ModalDialog.Area` (or the dialog's own width when `Area` is null), and set `CustomMinimumSize.X` when the text or the area changes. A text with line breaks takes its widest line. Keep word wrap, so a text wider than the most still wraps.

`ModalDialog`'s panel keeps its least width of 300.

### Documents

- `doc/ui-style-guide.md`, the **Dialogs** line: the padding and gaps above, and the text width rule. Fix its numbers, which today have the margins the wrong way round. Add one line to its frame rules for the compact popups.
- Each element document that names a frame's padding: search `doc/ux/` for "px of margin", "padding" and "inset" (for example `doc/ux/new-game-dialog.md`, `doc/ux/settings.md`, `doc/ux/charts-dialog.md`, `doc/ux/console.md`). Where the reference's value now differs, a Known Deviations line names the user's request.

**Tests:** `ChromeMetricsTests`, `python tools/check_scene.py`. **Pictures:** `load-confirm.png`, `global-preview.png`, `network-lobby.png`, `model-popover.png`, `status-popup.png`, `charts-whole-screen.png`, `first-end-game.png`, and `panel=settings-computer`, `panel=game-options`, `panel=load-seats`.

---

## Phase 4: The Tactical Battles List as in the Reference

The reference's list (`meleeInterceptModal.ts` and the `.melee-intercept-*` rules of `static/overlayChrome.css` at the tag, and its picture `doc/media/tactical-battle-dialog.png`) is a wide panel with a left-aligned title, a muted intro line, the rows in a bordered table, and Fight and Ignore at the right. The port's (`doc/media/tactical-battle-dialog.png`) is a 455 px column with a centered 18 px title and a 180 px hex column, which the user called too compressed.

### Presentation

Add `AgentWars.Presentation/Battles/Entry/BattleListLayout.cs`, a record with the panel's width and the four column widths, and `public static BattleListLayout Of(double areaWidth)`:

- Panel width: the smaller of 655 and `areaWidth − 24` (the reference's `.melee-intercept-frame` padding of 12 on each side), never below 0.
- The table is the panel width less `2 × FrameInset` and the table's 1 px border on each side.
- Columns, as the reference's `colgroup`: 44 px for the radio (2.75 rem), 20% of the table for each of the two parties, and the rest for the hex. A width that leaves the hex column below 0 gives it 0.

Test it in `AgentWars.Presentation.Tests/Battles/BattleListLayoutTests.cs`: a 1,920 px area gives 655; a 500 px area gives 476; the columns add up to the table width; a tiny area gives no negative width.

### Godot

Rework `BattleListDialog` (378 lines; keep it under 600, and move the row building into a new `BattleListRows` class if it grows past that):

1. `ModalDialog` gets a way for a subclass to choose a left-aligned title in the body font size and weight 600, as the reference's (13 px, `font-weight: 600`, 8 px below it). Keep the centered 18 px heading for every other dialog.
2. The intro is muted, 12 px and left-aligned, with 8 px below it (`.melee-intercept-intro`).
3. The rows' table stands in a raised, bordered box (`--chrome-bg-raised`, a 1 px `--chrome-border`, radius 2): use the chrome colors that `ChromeColors` already maps for them, and add none.
4. The headers are muted, weight 600, left-aligned, with a 1 px line under them, and the cells have 6 px of padding (`.melee-intercept-table`).
5. Column widths come from `BattleListLayout.Of(area width)`. The hex tip's width (`HexTipWidth`, now 180) becomes the hex column's width. Set them when the list opens and when the area changes (`_Process` already calls `PlaceInArea` and `FitRows`).
6. Fight and Ignore stand at the right with 8 px between them, after 4 px of space, as now.
7. The panel's padding is the reference's 10 px above and below and 12 px at the sides. Use `ChromeMetrics.FrameInset` for both, as the decisions log sets one value, and note it under Known Deviations.
8. Keep every behavior: the radio focus outline, Escape, a click on the dimmed area, the clock line, `FitRows`, the first row's focus.

### Documents

`doc/ux/tactical-battles-list.md`: the layout (width, title, intro, table, columns, buttons). Remove or reword "The list is drawn with the client's own dialog parts" in Known Deviations to what still differs (the world-map lines scroll with the rows).

**Tests:** `BattleListLayoutTests`, `python tools/check_scene.py`. **Pictures:** `tactical-battle-dialog.png`, compared with the reference's.

---

## Phase 5: Dialogs That Use Their Width

A dialog's fields fill the width it has, and no dialog leaves an empty band that the reference fills. Work from the pictures: take the "before" picture of each dialog below, fix what wastes room, and take the "after" picture.

1. **The commander popover** (`CommanderPopover`, `doc/media/model-popover.png` against the reference's). Today the Nickname and API key fields are about half the popover's width and leave the right half empty. In the reference every field fills its column, and Reasoning and Provider share a row. Make the text fields and lists fill the field column of the form (`ExpandFill` on the control, or the form's own way of doing it in `AgentWars.Godot/Chrome/Forms`). Leave the paired row of Reasoning and Provider as a question in your report if the form's column rule (the decisions log of earlier work keeps labels and controls in aligned columns) makes it hard; do not break that rule.
2. **The game options popover** (`GameOptionsPopover`, `panel=game-options`) and **the lobby's options** (`panel=lobby-options`): the same check of field widths.
3. **Settings** (`panel=settings-computer`, `panel=settings-about`): fields fill their column, and the dialog is as wide as its widest row needs, up to the window.
4. **Load game** (`LoadGamePanel`) and **the seat picker of a saved match** (`panel=load-seats`): the list fills the dialog's width.
5. **Open to players** (`OpenToPlayersDialog`): the address line uses the width.
6. Any other dialog that a picture shows with a narrow column inside a wide frame: fix it the same way and list it in your report.

A size that this phase decides (a least or most width of a dialog) goes in `ChromeMetrics` or the dialog's model, with a test.

### Documents

The element document of each dialog you change: `doc/ux/opponent-tab-commander.md`, `doc/ux/new-game-dialog.md` (Game Options), `doc/ux/settings.md`, `doc/ux/save-and-load.md`, `doc/ux/network-lobby.md`.

**Tests:** any test this phase adds, `python tools/check_scene.py`.

---

## Phase 6: Progress Bars and Spinners in the Middle

A bar or spinner that stands for work in an area sits in the middle of that area, across and up and down. An inline spinner stays beside its control and is centered on that control's line.

### Presentation

Add `AgentWars.Presentation/Progress/WorkPlacement.cs` with `public static (double Left, double Top) Center(VisibleMapArea area, double width, double height)`: the top-left corner that centers a box of that size in the area, never left of or above the area's own corner. Test it in `AgentWars.Presentation.Tests/Progress/WorkPlacementTests.cs`, including an area smaller than the box.

`VisibleMapArea` (`AgentWars.Presentation/Surface`) is a rectangle with `Left`, `Top`, `Width` and `Height`. Build one with its constructor for an area that does not start at the window's left edge.

### Godot

1. **`MapAreaWork`** (the map-detail bar and the battle-opening spinner): add `public Func<Rect2>? Area { get; set; }`, as `ModalDialog` has. Each frame while the bar or the spinner shows, place it with `WorkPlacement.Center` in that area, or in the whole window when `Area` is null. The bar is no longer at the top (`BarTop` goes).
   - `MapDetails` has two callers, both through `MapDetails.AddTo`: `MatchMap` (the world map) and `BattleMap` (a battle's lines and names). On the world map its area is the visible map, from below the top bar to the console's left edge, as `BattleEntry` builds it for the battle list (`VisibleMapArea.Of(chrome width, chrome height, ConsoleLeft(), TopBar.BarHeight)`). In a battle it is the battle's visible map, below the battle header. Give `AddTo` the area function as an argument, or set it on the returned node, and pass it from each caller. `MatchMap` (593 lines) and `BattleMap` (585) gain no net line: take the function from a part that already knows the area (`BattleEntry` or the chrome), or move a few lines out.
   - `BattleLoading`: the same area as the battle's `MapDetails`.
   - **Two works at once.** `BattleLoading` and the battle's `MapDetails` each own a `MapAreaWork`, so the battle's spinner and the bar of its lines can show together for a moment after the scene appears. Centered in the same area, they would cover each other. Check in the code whether they can overlap. If they can, `WorkPlacement` gets a second method that stacks a bar below a spinner as one centered group, with a test, and the two works use it.
2. **The new-game preview** (`LobbyScreen`, the preview's map name and its bar, which now use fixed offsets of 160 to 460 px from the center): center the name and the bar under it, as one group, in the preview area to the right of the setup panel and below the bar. Take the panel's right edge from the panel itself, so the group stays centered when the panel is folded or the window changes. `LobbyScreen` is at 587 lines: move the placement into a new small class.
3. **The join screen** (`JoinScreen`, `_work` with `ShrinkBegin`): center the bar across the form column.
4. **The loading screen** (`LoadingScreen`): the bar fills the panel's width and the panel is centered in the window. Check it, and change nothing that is already right.
5. **Inline spinners:** the title screen's footer spinner (`TitleScreen`) and the commander popover's model spinner (`CommanderPopover`) stay where they are and get `SizeFlagsVertical = ShrinkCenter`, so they are centered on their line.

### Documents

`doc/ux/notifications-and-feedback.md`, the Inventory of Machine Work table: the map's lines and names now show their bar in the middle of the visible map; the battle spinner in the middle of the visible map; the preview's name and bar in the middle of the preview area; the join bar centered under the step text. `doc/ui-style-guide.md`, **Bars and spinners**: the centering rule. `doc/ux/tactical-battle-controls.md` (the spinner line) and `doc/ux/title-screen.md` if they name a place.

**Tests:** `WorkPlacementTests`, `python tools/check_scene.py`. **Pictures:** `global-preview.png` taken early enough to show the bar is hard to catch; when it is, say so in your report and do not add a wait to the tool.

---

## Phase 7: Map Features in Every Battle

### The fault

The documents and the code say that a battle draws roads, railways, city names and disks, airports, seaports, rubble and urban blocks for the whole battle, always. The doc pictures of a battle (`doc/media/tactical-road-movement.png` and `tactical-rail-movement.png`, in Vysočina) show none of the lines and no blocks, where the reference's pictures show the roads and railways and the urban cells.

Follow the `superpowers:systematic-debugging` skill. Reproduce first:

```powershell
python -m tools.doc_shots --scratch <scratch>\shots --only tactical-road-movement.png,tactical-rail-movement.png,terrain-bonus-movement.png --output <scratch>\before
```

### What to check, most likely first

1. **The line tiles' distance gate.** `LineTileScheduler.Plan` (`AgentWars.Presentation/Lines/LineTileScheduler.cs`) builds no tile when the camera's distance is above `RequestDistance` (36). A battle forces the detail level on (`BattleMap._Process`, `new MapDetailLevel(_detail.Level.Zoom, true)`), but its camera works in the battle scene's own units, and its opening view is "wide" (`BattleMap`, `_rig.Configure(…, "wide", …)`). Work out the battle's camera distances at "wide" and at its nearest, for the sample battle, from `BattleSurface` and `CameraLimits`, in a test. If the wide distance is above 36, this is the fault.
   - What the reviewer found in the code, for you to confirm and not to take on trust: a battle's frame uses `MapScale.UnitsPerKilometer(tactical)`, so one tactical cell is about 10 units across, and `BattleArea.CellsFor` takes the hex's tactical children and 3 rings around them, about 13 cells across. `CameraLimits.MaxDistance` for that is far above 36, and `CameraPose.MinDistance` is 20, so the lines would build only when a player zooms to within about four cells, and never at the opening view or in the doc pictures. Confirm it with the test and with the "before" pictures before you change the scheduler.
   - Without the gate, the scheduler asks for every tile in the footprint. A battle's line tiles are cut on its own 16-column grid (`TerrainColumns.Count`), so a battle has at most a few hundred tiles, and most are empty. The limit of 60 drops only tiles outside the footprint, so it never drops a tile in view; at the widest battle view more than 60 may be held, and that is expected.
   - The fix: the scheduler takes its reach as a constructor value (`RequestDistance` stays the world map's default), and the battle's `MapDetails` passes no limit (`double.PositiveInfinity`), because a battle's footprint is small and the tiles near it are few. Keep the limit of 60 tiles.
   - Test it in `LineTileSchedulerTests`: with no limit, a step at any distance builds the tiles in the footprint; with the default, the old behavior stays.
2. **The battle's line source.** `BattleLoader` (`AgentWars.Godot/Terrain/BattleLoader.cs`, around line 76) makes the battle's `MapDetailSource` from lines near the battle. Check that the lines are projected with the battle surface's frame and not the world map's, so they land on the battle's ground.
3. **Urban blocks.** `BattleMap.Show` calls `ShowBlocks(BattleGround.UrbanSpots(view, surface, named))`. Check, in a test of `BattleGround.UrbanSpots` with a view of urban cells, that it gives spots, and check in the picture whether blocks of 0.28 units are visible at the battle's scale. A block is sized for an urban cell of the world map, which is a small fraction of a 10-unit strategic hex; a battle's urban cell is itself about 10 units across, so a 0.28-unit block is likely too small to see there. If the picture shows that, scale the block by the ratio of the battle cell's span to a world-map cell's span, computed in Presentation (`BattleSurface` or `HintKinds`) and tested.
4. **The marks.** City disks, airports and seaports in a battle come from `BattleGround.Infrastructure` and `InfraLayer.ShowClose`. Check them the same way.

Fix only what the evidence shows. When a check finds nothing wrong, say so in your report. When the cause is none of these, report what you found before you change more than one thing.

### Documents

`doc/ux/map-surface.md`: line 30 says blocks never stand in a battle, which the code contradicts; it becomes the truth (blocks stand on a battle's urban cells, and the battle draws every feature at every distance). `doc/ux/tactical-battle-controls.md` if it says what a battle's ground shows. `doc/architecture-v1.md`, the line-tile note, if the reach changes.

**Tests:** the tests this phase adds (`LineTileSchedulerTests`, `BattleGround` tests in `AgentWars.Presentation.Tests/Battles`), `python tools/check_scene.py`. **Pictures:** the three above into `<scratch>\after`, compared with the reference's `tactical-road-movement.png` and `tactical-rail-movement.png`.

---

## Phase 8: The World Map's Feature Switch

The user chose that each feature shows on the world map at the reference's zoom, mapped onto the port's camera. The reference has one switch for all of them, not a zoom for each: its detail view turns on when the strategic hex in the middle fills 80% of the view, and off below 70% (`terrainView.ts`, `shouldRenderTacticalHexes`, `TACTICAL_SHOW_THRESHOLD_VIEW_FRACTION` and `TACTICAL_HIDE_THRESHOLD_VIEW_FRACTION` in `core/constants.ts`). While it is on, the reference draws roads and railways, city disks and names, the urban and rubble fill, and airports and seaports on their own cells; while it is off, one airport or seaport glyph per hex. In a battle it is always on.

The port copies that switch already: `CloseViewGate` (0.8 and 0.7, with 0.9 and 0.79 of the largest reachable fill where the camera cannot reach 80%), `DetailView`, and `MapDetailLevel` (`ShowsRoadsAndRailways`, `ShowsCities`, `ShowsStateBorders` on `IsDetail`, national borders from zoom 4). So this phase changes no threshold. It pins the mapping with tests and corrects the documents.

The reviewer checked the reference at the tag feature by feature, far views included. Read these yourself before you write the tests and the table:

| Feature | The reference outside its detail view | At its detail view and in a battle | Where, at `v3.10.3` |
|---|---|---|---|
| Roads and railways | Not drawn | Drawn | `src/renderer/map/tacticalTransportVectorLayer.ts`, the `shouldRenderTacticalHexes()` test near line 323 |
| City disks and city names | Not drawn | Drawn | `src/renderer/rendering/tacticalCityOverlays.ts`, the early return near line 218 |
| Urban and rubble cells | Not drawn: a strategic hex has no urban or rubble fill | The cell's fill | `src/renderer/rendering/terrainRendering.ts` (the strategic pass near line 136 never fills them; the tactical pass reads `isUrban` and `isRubble`) |
| Airports and seaports | One glyph for each strategic hex that has one | One glyph on each airport or seaport cell; a battle draws its footprint's cells | `terrainRendering.ts`, the infrastructure pass near lines 395 to 450 |
| Country, state and water names, and the borders that go with them | Continent names below zoom 4, and continent and country names from zoom 4 | Country and state names | `src/shared/mapLabelRules.ts`, `visibleLabelKinds` and `COUNTRY_LABEL_MIN_ZOOM = 4` |

So every feature that the user named follows the one detail switch in the reference, and the port's mapping matches it, except for the port's own 3D urban blocks, which steps 2 and 3 below list as deviations.

1. **A test of the whole table** in `AgentWars.Presentation.Tests/Map/MapDetailLevelTests.cs` (it exists; extend it): for a level below zoom 4, at zoom 4, and at the detail view, what `ShowsKind` gives for the coastline, national borders, state borders, roads and railways, and what `ShowsCities` gives. And for `InfraMarks`: the strategic glyphs outside the detail view, the per-cell marks inside it. Name each case after the reference's rule.
2. **Check the urban blocks.** They stand at every distance on the world map, where the reference shows its urban fill only at the detail view. That is the port's own look for the 3D map and stays. Check that `doc/ux/map-surface.md` lists it under Known Deviations with that reason, and add the line if it does not.
3. **Known Deviations to add** in `doc/ux/map-surface.md` where they are missing. Write each reason in the document's own words and name the user's request where it applies. Never cite the decisions log or a plan label there:
   - Urban cells are 3D blocks, at every distance, in place of the reference's hatched fill at the detail view.
   - Rubble is a mark of its own (a disk now; pieces after the next phase), in place of the reference's cross-hatched fill.
   - Fortification ticks stay on the hex edges at the close view, where the reference moves them to the fortified cells, because the world view does not say which cells are fortified (decisions log).
4. **The table "What Shows at Each Zoom"** in `doc/ux/map-surface.md`: check every row against the code and the reference, and add a row or a line for battles (everything, always).

**Tests:** `MapDetailLevelTests`, `InfraMarksTests`.

---

## Phase 9: 3D Rubble

Rubble is a few low, broken pieces of an urban block, in the rubble color, on each cell that lost its city: on the world map, and in battles. Battles already show the urban blocks (after Phase 7), so a battle's city cells and rubble read the same way as on the world map.

### Which cells

- **World map.** A view says how many urban cells of a hex were lost, not which, so rubble takes the first urban cells of the hex in cell order (`InfraMarks`, around lines 60 to 85, and `UrbanSpots.Standing(hex, lost)`, which skips them). Add `UrbanSpots.Fallen(HexCell hex, int lost)`: the spots of those first `lost` cells, with the same rules as a block's spot (no spot on a named cell, an airport or seaport cell, or in a coin's free circle; `UrbanSpots.Spot`). Like `Standing`, it gives at most `MostPerHex` spots. `Standing` skips the first `lost` entries of the hex's full list, null spots included, so `Fallen` takes exactly those first `lost` entries and then drops the nulls: the two must split the one list at the same place. A `HintSpot` has no cell, and the disk rule below needs the cells that carry a piece, so `UrbanSpots` keeps each entry's cell beside its spot (the list becomes pairs of a `HexCell` and a nullable spot), and `UrbanSpots.FallenCells(HexCell hex, int lost)` gives the cells of the entries `Fallen` turns into pieces. Test it in `UrbanSpotsTests`: `Fallen` and `Standing` never give the same spot, `Fallen(hex, 0)` is empty, a `lost` above the count gives every spot up to `MostPerHex`, and a named cell or a cell in the coin's free circle among the lost ones gives no spot.
- **Battle.** A battle cell says it is rubble (`BattleCellView.Rubble`). Add `BattleGround.RubbleSpots(view, surface, named)` beside `UrbanSpots`, with the same spot rules. Test it with a view that has rubble cells. Read how a battle view marks a lost airport or seaport cell: if it is `Rubble` too, leave it out of the spots, as the world map does, so it keeps its disk.
- **Scale in a battle.** The pieces take the same battle scale that Phase 7 found for the blocks, if it found one, so a battle's blocks and rubble stand in the same proportion as on the world map.

### The look

- Add `HintKind.Rubble`. In `HintLayer`, make `Allowed(HintKind.Rubble)` follow the same Urban blocks switch and launch word as `HintKind.Block`, and give `Rubble` its own `(cell, kind)` key in the spot table, so a lost city's piece and a standing block never share an entry. In `HintKinds`: its size is lower than a block's (a height of about 0.06 to 0.15 units against the block's 0.25 to 0.5; choose by picture and write the reason in a comment), it shows at every distance as blocks do (decisions log: the pieces go with the blocks, which already stand at every distance as a listed deviation, so a city's standing and lost cells read together at any zoom), and `ColorOf(palette, HintKind.Rubble)` is the rubble color on every palette (decisions log).
- Move the rubble brown that `InfraLayer` uses for its disk (`new Color(0.42f, 0.27f, 0.2f)`) into one Presentation constant (for example `MapColors.Rubble` or a constant beside `HintKinds`), and use it in both places. A test checks that `HintKinds.ColorOf(p, HintKind.Rubble)` gives it for every palette in `MapPalettes`.
- The mesh, in `HintMeshes`: three or four small boxes of different sizes, tilted a little and leaning on one another, joined in one mesh in the unit space the block uses, so that it reads as a broken block. Build it once, in code, as the block's box is built.
- Drawing: `HintLayer.ShowBlocks` draws the blocks of the hexes it is given. Widen it so that it takes both the standing blocks and the rubble pieces of each hex (for example a small record of the two arrays), and rebuild only the chunks of the hexes that changed, as now. `UrbanBlockChanges.Next` gives both for the hexes whose lost count changed; extend its tests (find them with `grep -rn UrbanBlockChanges AgentWars.Presentation.Tests`, and add a test class if there are none). `MapScene.ShowBlocks(board)` stays the one call that `MatchMap` makes, so `MatchMap` (593 lines) gains no line.
- Battle: `BattleMap.ShowBlocks` (around line 563) takes the rubble spots too. `BattleMap` is at 585 lines: move `ShowBlocks` and its state into a new small class (for example `BattleBlocks`) first, so the file shrinks.

### The disk and the map effect

- The rubble pieces belong to the **Urban blocks** effect, whose row becomes "Urban blocks and rubble", with a tip that says it draws the blocks of standing cities and the rubble of lost ones (`EffectRows`). The launch word stays `blocks`.
- **A disk is left out only where a piece stands.** A `Rubble` mark is not only a lost city: `InfraMarks.Close` also marks a lost airport or seaport cell as rubble, and a lost city on a named cell or inside a coin's free circle gets no spot, so no piece. Leaving out every rubble disk would hide those. So `InfraMarks.Close` and `BattleGround.Infrastructure` take the set of cells that carry a piece (empty while the effect is off, and on the world map also when `effects-off=blocks` left `SceneContent.Urban` null at launch) and leave out the `Rubble` mark of exactly those cells. Every other rubble cell keeps its disk. Test both in `InfraMarksTests` and the `BattleGround` tests: a lost urban cell with a piece has no disk, a lost airport, a lost named cell and a lost cell in a coin's free circle keep theirs, and an empty set keeps every disk.
- On the world map `InfraLayer` calls `InfraMarks.Close(_board)` itself and keeps the close marks it last drew, so it needs the set of piece cells handed to it (from `UrbanBlockChanges`, which knows each hex's `lost` count, through `UrbanSpots.FallenCells`). When the Urban blocks row is switched, the set changes between empty and full, so the layer must rebuild its close marks then. A battle does the same through `BattleGround.Infrastructure`.
- Both methods gain one parameter; keep each within rule 10's six.
- Switching the effect applies at once, as every effect does now (`LookSwitches`, `ApplySwitches`): check that the pieces and the disk swap without a reload.

### Documents

- `doc/ux/map-surface.md`: the hints table gets a row for rubble pieces; the close view's paragraph and the Known Deviations line of Phase 8 say what rubble looks like now; the note that rubble takes the first cells of its kind stays.
- `doc/ux/settings.md`: the MAP EFFECTS row's new name. `doc/ux/terrain-legend.md`: check the rubble line still matches the legend's swatch, and leave the swatch alone.
- `doc/architecture-v1.md`, the hints paragraph (around line 639): rubble pieces, `UrbanSpots.Fallen` and `BattleGround.RubbleSpots`.
- `CLAUDE.md` and `AGENTS.md`: the `effects-off` list's `blocks` keeps its word; only check that no sentence describes it as blocks alone.

**Tests:** `UrbanSpotsTests`, `UrbanBlockChanges` tests, `InfraMarksTests`, the `BattleGround` tests, the `HintKinds` tests, `EffectSetTests` (or wherever `EffectRows` is tested), the guardrails, `python tools/check_scene.py`. **Pictures:** `unit-building.png` and `fortification-map.png` do not show rubble; make a picture of a hex with lost cities on the world map and in a battle with the sample battles (`AGENT_WARS_SAMPLE_BATTLES`, CLAUDE.md) or a scripted match played on, into scratch only, and describe it in your report.

---

## Phase 10: The Doc Pictures

The buttons, paddings, the battle list, the battle's ground and rubble change many pictures of the README and the how-to-play guide. Make them again so they stay true. This phase makes the documents' pictures, which are a product of the feature; it is not a test run, and it changes no code.

1. `dotnet build`, then run the whole manifest into a scratch output first:

   ```powershell
   python -m tools.doc_shots --scratch <scratch>\shots --output <scratch>\new
   ```

   It takes a while; run it in the background and wait for it to end. A shot that fails is a fault to fix or report, not a picture to skip.
2. Compare each new picture with the one in `doc/media`. Copy into `doc/media` only the pictures that changed because of this feature. Leave a picture alone when it differs only by noise (a weather icon, a commander's random choice).
3. Open every picture you copy and check that it shows no path, profile, user folder, machine name or real person's name (`tools/doc_shots/README.md`, Before You Commit a Picture).
4. Run `python -m unittest tools.tests.test_doc_shots tools.tests.test_doc_media`.
5. Read the README and `doc/how-to-play.md` sentences next to each changed picture, and fix any sentence the picture no longer matches.

**Tests:** the two unittest modules above.

---

## After the Last Phase

The "Final review and full tests" stage runs every suite, and the "Try the feature" stage plays the client. Neither belongs to an implementation phase.
