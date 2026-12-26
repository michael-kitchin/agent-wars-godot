# Changes to Build With Build-Feature

The owner builds each item with the build-feature skill, one branch and one pull request each, in the order listed. Give the skill a branch name and the item's capability text. Items are added as they come up.

## Bevel the Front Edges of the Splash Logo

**Capability:** Give the splash screen's 3D logo a narrow chamfer on the front edges of its hexagon ring and its letters, so that the side light catches a bevel as it does in the owner's shaded logo picture, and the mark no longer looks like a flat-cut prism.

**Why:** The ring and the letters are plain extrusions with sharp, flat-shaded edges. The splash plan kept a chamfer in reserve, as the first thing to try if the mark looked flat beside the owner's picture, and the picture from the try-out showed that it does.

**Notes for the plan:**

- The ring is built by `HexRingGeometry.Build(OuterRadius, BandWidth, RingDepth)` in `AgentWars.Presentation/Splash/HexRingGeometry.cs`, with clockwise winding, and drawn by `AgentWars.Godot/Chrome/SplashLogo.cs`. The splash plan suggested two more quads on each side of the ring's front face, with `HexRingGeometryTests` updated to the new counts.
- The letters are a Godot text mesh (`Depth = 0.14f` in `SplashLogo`), which has no bevel of its own. Decide whether the letters get a chamfer, stay as they are, or become geometry of their own in `AgentWars.Presentation`. Keep every rule that can be tested in `AgentWars.Presentation`, with unit tests.
- Keep the letters inside the ring, the colors, the lights and the #14141C ground that the splash decisions settled. The picture of the owner's logo stays outside the repository: never copy it in, and never write its path in a committed file.
- Compare the result with `docshot=splash-screen`, and update that documentation picture.

## Open the Lobby Options Picture at 1920 by 1080

**Capability:** Make `panel=lobby-options` with `host=on network=this-computer` open the lobby's Game Options and save its picture at 1920 by 1080, as the other panels do, so that the documentation pictures and the before-and-after picture checks can include it.

**Why:** The run waits 1800 frames and ends with "Panel not open" (`MapScreenshot.cs`, "The panel {0} could not be opened, so no screenshot was saved"). It failed in the same way on the merge base and on the branch of an earlier change, so the lobby's setup form never showed in that environment, and no picture of that dialog has been compared since.

**Notes for the plan:**

- Find out why first. `LaunchPanelOpener.CanTry` waits for the network lobby (`NetworkLobby`), and `TryOpen` looks for its nodes by name with `FindChild(name, true, false)`. Check whether the lobby opens at all at that size, whether the node it looks for still has that name, and whether the button is placed off the window or disabled.
- Fix the cause, in the opener or in the lobby. Never lengthen the wait or skip the panel to make it pass.
- Run it with a scratch `APPDATA` and `LOCALAPPDATA`, and add the picture to the `tools.doc_shots` catalog if that is where it belongs.

## Keep the Splash Bar Moving and the Opening Window Free of Black Strips

**Capability:** Keep the splash screen's progress bar moving through the end of the global map's terrain build, where it now stops for about 2.5 seconds, and open the window at its starting size without the black strips that show for about 0.6 seconds while it grows.

**Why:** Both were seen in the splash screen's try-out and left for later, because they come from code that the splash did not change: the map load's work on the main thread, and the placement of the window.

**Notes for the plan:**

- **The bar.** `StartupSplash` moves the bar by `SplashProgress.StageOf(...)` and `SplashProgress.Fraction(stage, elapsed)`, and holds at `HeldFraction = 0.6` in one case. `MapLoader.Load` reports only `LoadSteps.ReadingMapData` and `LoadSteps.BuildingTerrain`. After the surface is built, `TerrainImages.Create(surface, gate, cancellation)` makes the images through the engine gate, and the scene is then built on the main thread. Measure where the 2.5 seconds go before changing anything, with the timings that `MapLoader` already logs.
- Either let the bar keep easing through work that reports no step, or add a step for that work in `LoadSteps`, which the regional loading screen (`LoadingScreen`) reads too. A main thread that is blocked can't draw the bar, so the fix may have to split that work across frames.
- **The window.** `Main.PlaceWindow` opens the window at the project's 1152 by 648, then sets it to three quarters of the work area (`OpeningWindow.For`), so the first frames show the smaller window. Godot's boot splash is the plain #14141C ground with no image (`boot_splash/show_image=false`). Look at starting the window at its final size, or hidden until it is placed, and keep the fixed sizes of pictures, measurements and `buildtime=`.

## Keep the Title Screen's Version Line Clear of Quit

**Capability:** Lay out the title screen so that its version line never overlaps the Quit button or any other entry, at every window size down to the 800 by 600 minimum, as it does now in a 1152 by 648 picture.

**Why:** The entries stand in a column at a fixed place, 96 pixels from the top left, and the footer with the version is anchored 44 pixels above the bottom. With all the entries showing, a short window puts Quit under the footer.

**Notes for the plan:**

- The column and the footer are made in the `TitleScreen` constructor (`AgentWars.Godot/Chrome/TitleScreen.cs`): a `VBoxContainer` at `Position = new Vector2(96f, 96f)`, and `footerLine` with `LayoutPreset.BottomLeft`, `OffsetLeft = 96f` and `OffsetTop = -44f`. The minimum window is `OpeningWindow.MinimumWidth` by `OpeningWindow.MinimumHeight`.
- Compare the layout with the reference's title screen, and record any difference in `doc/ux/title-screen.md`.
- Decide between a column that shrinks or scrolls, a footer that moves down or aside, and a smaller top margin in short windows. Keep the rule that decides it in `AgentWars.Presentation` with unit tests, if it is more than plain layout.
- Check pictures at 800 by 600, 1152 by 648 and 1920 by 1080, with Continue shown and hidden.

## Compress the Game Options Popover Like the Settings Match Tab

**Capability:** Compress the Game Options popover that opens from the new-game screen in the same way as the Settings dialog's Match tab: the same row gap, the same section rules and titles, and the same height for its rows of checks, so that the two forms of the same options look alike and the popover is shorter.

**Why:** The owner's pictures show the two side by side. The Match tab's rows of lists are 37 pixels apart, and the popover's are 39. The Match tab's check rows are 25 pixels apart, and the popover's are 27. The popover's sections are built differently too. The popover is now so tall that it reaches the new-game screen's Game Options button below it.

**Notes for the plan:**

- The Match tab's form is `new FormColumns { PairsPerRow = 2, RowGap = 6f, Rules = FormLayoutRules.NarrowLists, WrapChecks = true }` (`MatchOptionsPage.Rebuild`). The popover's is the same without `RowGap`, so it takes the default of 8 (`AgentWars.Godot/Chrome/Forms/FormColumns.cs`).
- The Match tab's `Part` adds a 1 px divider, a 4 px gap and the title. The popover's `Part` adds an empty row, so that the row gap shows above the rule, then `Rule()` and the title. Make the popover's sections match the Match tab's, and move any shared section builder to one place rather than keeping two copies (rule 06).
- Measure the check rows of both forms, and find what makes the popover's taller.
- The lobby reuses the popover (`panel=lobby-options`), so check it too. Keep `PopoverChrome.Place`, the 400 px floor (`PopoverWidth`) and the equal margins and wrapped checks of the last change.
- Compare pictures with `panel=game-options` and `panel=settings-match`, and update `doc/ux/new-game-dialog.md` if it names the spacing.

## Start New Games With AI-Only Battles on Default

**Capability:** Make Default, the AI-only battles choice that means `balanced`, the value that a new game starts with on the new-game screen's Game Options and the Settings dialog's Match tab, instead of None, as the reference does.

**Why:** The list labels `balanced` as Default, as the reference does, but a new game starts on None (`LobbyOptions.AiOnlyBattles = AiOnlyBattles.None`), so the choice called Default is not the default. The reference starts a new game on `balanced` (`DEFAULT_AI_ONLY_BATTLES` in `src/shared/aiOnlyBattles.ts` at `v3.10.3`), and keeps `none` only for a stored match that has no value (`STORED_AI_ONLY_BATTLES_WHEN_MISSING`).

**Notes for the plan:**

- The None start came with the change that first let an observer watch AI-only battles (`ffaf95c3`). `AGENTS.md`, `README.md` and `doc/README.md` say "an observed match starts with AI-only battles off", and a match started with `match=` and `observe=on` turns them on only with `ai-only-battles=`. Decide whether those starts keep None, and update every one of those status lines that the change makes wrong.
- `AiOnlyBattleModes.ForRequest` already reads a missing request as `Balanced`, and `FromStored` reads a missing stored value as `None`. Keep the stored rule, so that older match files load as they do today.
- `LobbyOptions.ToSettings` (around line 207) gives AI-only battles only to an observed match, so the new default changes nothing for a match with a human seat. Check that the Beat limit list is enabled when the mode is Default, and that the lobby (`host=on`) gets the same default.
- A match with AI-only battles on can stop at a battle, so check the launch options and tools that observe unattended (`measure=`, `screenshot=`, `tools.play_matrix`, `tools.doc_shots`) and the tests that build `LobbyOptions` with its defaults.
- Update `doc/ux/new-game-dialog.md` and `doc/ux/settings.md` where they name the default.

## Rename the Settings Dialog's This Computer Tab to Settings

**Capability:** Rename the Settings dialog's "This computer" tab to "Settings", so that its tabs read Match, Settings and About.

**Why:** The owner asked for it.

**Notes for the plan:**

- The label is set once, in `SettingsDialog` (`_computerTab = TabButton("This computer")`, `AgentWars.Godot/Chrome/SettingsDialog.cs`). Check whether any test or picture tool finds the tab by its text.
- The words "This computer" also stand in code comments (`AboutPage`, `MotionSetting`, `SettingsRows`, `ThisComputerPage`, `LoadGameFlow`, `MatchChrome`, `MatchFileMenu`, `MatchMapSettings`, `SaveGameFlow`), and in `doc/README.md`, `doc/how-to-play.md`, `doc/ux-specification.md` and `doc/ux/` (`settings.md`, `map-surface.md`, `network-lobby.md`, `terrain-legend.md`, `top-bar.md`). Change the places that name the tab. Leave the ones that mean this machine, such as `network=this-computer`, the host's `"listen": "this-computer"` and "kept on this computer".
- Decide whether the class `ThisComputerPage` and the `panel=settings-computer` picture name follow the tab. A rename of the class follows rule 14, and a rename of the panel name changes `AGENTS.md`, `tools.doc_shots` and their tests.
- The dialog's title is also "Settings", so check that the doc says which one it means wherever it names either.
- Record the tab's name in `doc/ux/settings.md`, as a difference from the reference where the reference names it otherwise, and update the pictures that show the tab.

## Line Up the Flag With the Arrow in the AI Message Lines

**Capability:** In the AI message window's lines to other sides, center the side's flag badge vertically on the arrow in front of it, and draw the arrow in bold.

**Why:** The owner's picture shows the badge sitting lower than the arrow, at the foot of the first line of text, and the arrow drawn thin beside the bold section titles.

**Notes for the plan:**

- `MessageWindow.AddSection` (`AgentWars.Godot/Chrome/MessageWindow.cs`) builds each line as an `HBoxContainer` with a `Label` for `MessageSections.Arrow` (`→`), a `SeatBadge` and the words from `SpeechText.Words`, each with `SizeFlags.ShrinkBegin`. The arrow and the badge have different heights, so both sit at the top of the row and their middles differ.
- Center the badge and the arrow on each other and on the first line of the text, and keep both at the top when the text wraps to more lines. The broadcast row's loudspeaker icon (`MessageSections.BroadcastIcon`) is built the same way, so line it up with its first line too.
- Bold the arrow with `ChromeTheme.Bold`. Check the reference's message window at `v3.10.3` for the arrow's weight and the badge's place, and record any difference in the message window's document in `doc/ux/`.
- Check the Reports tab and any other place that shows the same lines with an arrow and a badge, and line them up the same way.

## Halve the Width of the Order and Attack Lines

**Capability:** Halve the width of every planned order line, for moves and for every kind of attack (ranged fire, air strikes, missile strikes and the rest), and of every line that a turn's playback draws for an attack, on the world map and on a tactical battle's map.

**Why:** The owner's picture shows the lines as wide as a unit coin's stem is long, so that they hide the hexes, borders and coins under them on a busy map.

**Notes for the plan:**

- The widths are constants in `OrderLineLook` (`AgentWars.Godot/Terrain/OrderLineLook.cs`): `CoreHalfWidth = 0.45`, `CasingHalfWidth = 0.8`, and `ArrowHalfWidth = 1.2` with `ArrowLength = 2.2` for the arrowhead. `OrderLayer` draws the planned lines and `PlaybackLayer` the playback's lines, both with `RibbonMeshes.Ribbon(part.Points, ...)`. `MatchMap` and `BattleMap` each make their own `OrderLayer` and `PlaybackLayer`, so one change covers both maps.
- Halve the core and the casing together, so the white edge keeps its share of the line. Decide whether the arrowhead shrinks with them, so that it still reads as an arrow at the far zoom, and whether the dashes and the flow (`LineMotion`, `OrderLineLook.FlowSpeed`, the dash and gap lengths) keep their lengths.
- The observer's sight cue lines share the same constants (`SightLayer`, `SightMesh.Build(lines, ground, OrderLineLook.CoreHalfWidth, OrderLineLook.CasingHalfWidth, ...)`). The owner named order and attack lines only, so either give the sight lines their own constants at today's widths, or raise it as a question.
- Check the raised flight arcs (`FlightArc.Raise`) and the lines at every zoom, from wide to closest, on both maps, where a thinner ribbon can flicker or break up on steep ground. Compare with the reference's line widths at `v3.10.3`, and record the difference in the map surface's document in `doc/ux/` with the owner's reason.
- Update the pictures of the README and the guide that show order lines.

## Give the Turn Toast the Message Window's Type and Spacing

**Capability:** In the turn's toast at the lower right (Your Losses, each side's losses and Updates), use the same font sizes and weights for the section titles and the lines as the AI message window at the upper right, and the same vertical space between sections.

**Why:** The owner's picture shows the two side by side. The message window's titles ("Messages:", "Strategy:") are larger and bolder than the toast's ("Your Losses:", "Updates:"), and the toast leaves a whole blank line between its sections where the message window leaves a small gap.

**Notes for the plan:**

- **The message window** (`MessageWindow.AddSection`, `AgentWars.Godot/Chrome/MessageWindow.cs`) makes each title a `Label` in `ChromeTheme.Bold` at the theme's 13 px (`ChromeTheme.FontSize`), and each line a `ReportBody` from `SpeechText.Words`, in a `VBoxContainer` with a separation of 8.
- **The toast** (`MapToast`) draws every section in one `ReportBody` with `ShowReport(report, atlas, bulleted: true)`. `ReportBody` sets `normal_font_size` and `bold_font_size` to 12 and `line_separation` to 3, so a title is bold at 12 px, and `ShowReport` adds a blank line before every section but the first, as the reference's `appendMapToastMessageBody` does.
- Measure both in pictures before changing anything, and keep the toast's bullets, indents, flags and colons.
- `ReportBody` also draws the Reports tab (`ReportsTab`) and the AI's words (`SpeechText`, `SpeechBody`). The owner named the toast only, so change its layout through the `bulleted` path or an option of its own, and leave the Reports tab as it is unless the plan asks.
- Check that `MapToast`'s height and scroll (`_scroll.CustomMinimumSize`) still fit the taller titles, and record the difference from the reference's toast in the toast's document in `doc/ux/` (`notifications-and-feedback.md`) with the owner's reason.

## Play an Air Unit's Loss Where Return Fire Destroyed It

**Capability:** When return fire destroys an air unit during a strike, play its loss (the wreck and its burst of sparks) on the hex where the unit was destroyed, at the end of its flight, and not on the hex it took off from. Play it once, on that hex only.

**Why:** In the owner's playtests the loss of an air unit shot down by return fire plays on its takeoff hex. It may also play on the target hex, but that can't be told apart from the losses of the units that the air unit destroyed there.

**Notes for the plan:**

- Find out first which of the two happens, with a sample match or a test of the playback's tracks: whether the loss plays on the takeoff hex only, or on both.
- A loss plays as a wreck (`PlaybackWreck`, drawn by `AgentWars.Godot/Terrain/WreckLayer.cs`) at "the cell where it stood just before" (`UnitTrack.WreckAt`, `AgentWars.Presentation/Playback/UnitTrack.cs`): the cell of its last position along its path, before its stage's loss time ends (`_phase.LossEnd(loss.Stage)`). A strike's flight is an arc drawn apart from the unit's track (`FlightArc.Raise`, `PlaybackLayer`), so the unit's own path likely never reaches the target hex, and its wreck plays where it took off.
- Decide what "destroyed in" means for each kind of air loss: return fire and anti-air fire at the target, a loss on the way, a fighter's interception, and an air drop or a ferry. Read the reference's playback at `v3.10.3` for where it shows these losses, and follow it unless it is wrong, in which case report it as **AGENTS.md** says.
- Keep the rule in `AgentWars.Presentation` with unit tests, and cover the same strike on a tactical battle's map, which plays through the same layers.
- An air unit that survives its strike still flies home as it does today.
