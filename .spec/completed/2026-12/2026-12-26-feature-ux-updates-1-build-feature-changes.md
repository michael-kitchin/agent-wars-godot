# UI Fixes to Build With Build-Feature

The owner builds these items in one build-feature run, in the order listed. Give the skill a branch name and the capability "The items in the list." Each item has a capability, the reason for it and notes for the plan. Items are added as they come up.

## Show the AI Commanders' Planning Time on Ready

**Capability:** While an AI commander plans a turn, Ready shows how long the planning has taken, as the reference's Ready does, so that the player can see that the commanders are working and for how long.

**Why:** The owner played a match with a model-led commander and saw Ready read only "Ready", with no planning time, while the reference counts the wait on the button.

**Notes for the plan:**

- The reference, at `v3.10.3`, writes the label in `updateReadyButtonState` (`src/renderer/openRouter/openRouterUiHelpers.ts`) and `setReadyButtonLabelAiWait` (`src/renderer/openRouter/readyButtonLabel.ts`). While it waits on the commanders' orders, Ready is disabled and reads "AI: MM:SS (xN)", where MM:SS is the longest current consult (`longestPlanningElapsedMs`, from each pool row's `planningElapsedMs`) and N counts the commanders still planning. It goes back to the check mark and "Ready" once no commander plans. It does not keep a total after planning ends.
- The port already has that label and rule: `ReadyState.AiWait` and `ReadyState.Of` in `AgentWars.Presentation/Panels/ReadyState.cs`, fed by `MatchReadiness.StateOf` in `AgentWars.Godot/Play/MatchReadiness.cs`, and described in `doc/ux/console-command-bar.md` and `doc/ux/modes-and-transitions.md`. Its clock counts "the whole seconds since the view arrived", not the commander's own planning time.
- The owner's picture was taken after the commander had finished ("Commanders planning · 1 of 1 ready", with the log line "AI planning complete in 4157 ms"), when both games read "Ready". So reproduce first: play a model-led seat against a loopback model server (`models=`) that answers slowly, and check whether Ready shows the clock while the commander plans. Likely causes to check: the seat not counting as one that plans itself (`SeatReadiness.PlansItself`) while a model leads it, the readiness arriving only once planning is over, or a planning time too short to see.
- The owner chose the reference's behavior: the clock shows only while a commander plans, and Ready goes back to "Ready" when none does. No total stays after planning ends. If the port's clock should count the commander's own planning time rather than the time since the view arrived, as the reference's does, make that change too.
- Never call a real model or use a key. Trials use a scratch `APPDATA` and `LOCALAPPDATA` and `matches=` a scratch folder.

## Widen the Ranged, Air Strike and Missile Lines by a Quarter

**Capability:** Draw the planning lines and the attack playback lines of ranged attacks, air strikes and missile strikes 25% wider than they are now, on the strategic map and on a battle's map, while the movement lines keep their present width.

**Why:** The last build halved every order and attack line. With the owner's picture of the strategic map, the attack lines now read too thin, so the owner partly reverts that change for these three kinds.

**Notes for the plan:**

- The widths are in `AgentWars.Godot/Terrain/OrderLineLook.cs`: `CoreHalfWidth = 0.225`, `CasingHalfWidth = 0.4`, `ArrowHalfWidth = 0.9` and `ArrowLength = 1.65`. `OrderLayer` (planning) and `PlaybackLayer` (attack playback) both use them, and so do the movement lines. Give the attack lines widths of their own, 25% wider (core 0.28125, casing 0.5), rather than widening the shared constants. Decide whether the arrowhead grows with them, and keep the dash pattern and the flow unchanged.
- Find how each layer tells a ranged attack, an air strike or a missile strike from a march, and whether the flights' and missiles' arcs use these constants or widths of their own. The sight lines got constants of their own in the last build and stay as they are.
- Check a battle's map too, which draws the same kinds of order.
- Update the width table and the Known Deviations in `doc/ux/map-overlays.md`, where the last build recorded the halved widths and their share of a coin against the reference's (about 0.14 of the coin's width against 0.07).
- Compare before and after with `tools.doc_shots` for `ranged-attack-2`, `missile-launch` and an air strike picture, and update those documentation pictures.

## Open the Command Tab When a Saved Match Resumes

**Capability:** When a saved match opens and plays on, the console opens on its Command tab, as the reference's does, so that the player sees at once that the commanders' planning is off and where Start is.

**Why:** A loaded match starts with planning off until the player presses Start (`load=` in AGENTS.md, and [doc/save-files.md](../doc/save-files.md)). The port opens it on its usual tab, so nothing tells the player that the commanders are waiting.

**Notes for the plan:**

- The reference, at `v3.10.3`, opens the Commanders tab when the app opens onto a live match: `initCore.ts` calls `showConsoleTab(consoleTabIdForLiveMatchLaunch(...))` once the first snapshot is applied, and `consoleTabIdForLiveMatchLaunch` in `src/shared/consoleTabState.ts` returns the Commanders tab unless the match has no hexes or is over. `showConsoleTab` in `src/renderer/chrome/consoleFrame.ts` expands the console on that tab, which a click on the selected tab could not do because it would fold it.
- The port's Command tab holds Start or Stop and the commanders' cards ([doc/ux/opponent-tab-commander.md](../doc/ux/opponent-tab-commander.md)). It already opens there while observing, because Orders is off. Pressing Start folds the console and keeps the tab selected ([doc/ux/console.md](../doc/ux/console.md)).
- Cover every way a saved match resumes: Continue on the title screen, Load game… on the game menu and the new-game screen, `load=`, and a saved match that the multiplayer lobby starts. Decide whether a match that is already over, or one opened only to replay it, opens there too; the reference leaves a finished match alone.
- Put the rule for which tab opens in `AgentWars.Presentation`, with unit tests, and update `doc/ux/console.md`, `doc/ux/opponent-tab-commander.md` and `doc/save-files.md`.

## Give Terrain Models Three Levels That Grow With Their Neighbors

**Capability:** Give every kind of terrain model on the map except rubble (trees, dunes, rocks, grass tufts, ice floes, reeds and urban blocks) three levels of height and density: low, medium and high. A cell shows the medium level when at least three of its neighbors hold the low level of the same kind, and the high level when at least three of its neighbors hold the medium level of the same kind, so that the middle of a large forest, desert or city stands taller and denser than its edges. Rubble keeps one level everywhere, and is made denser than it is now.

**Why:** Every cell of a kind looks the same today, so a city of one cell and the middle of a city of fifty read alike, and large forests and deserts look flat. Growing the models toward the middle of a region gives the map depth and shows the size of a place at a glance.

**Notes for the plan:**

- The models are the map's terrain hints: `HintKind` and `HintKinds` in `AgentWars.Presentation/Surface/`, drawn by `AgentWars.Godot/Terrain/HintLayer.cs` with the meshes of `HintMeshes.cs`, and described in the hint table of [doc/ux/map-surface.md](../doc/ux/map-surface.md). `HintKinds.For` gives each terrain class its kinds and how many stand in a hex (forest 40 trees, desert 6 dunes and 5 rocks, plains 30 grass tufts, arctic 10 ice floes, wetlands 24 reeds), and `SizeOf` and `HeightShare` give their sizes. Blocks and rubble stand on a match's urban cells (`ShowBlocks`, with `UrbanBlocks.Standing` and `Fallen`), which are finer than a strategic hex, at most 24 to a hex.
- Decide on which grid "a cell and its neighbors" is counted for each kind: the strategic hex for the hints that a hex's terrain class gives, and the urban cell for blocks, unless the reading of the request says otherwise. Ask if it is unclear.
- Rubble is exempt from the levels: the owner wants it to suggest the uniform devastation of war. Make it denser than today's heaps, the same on every lost cell, under the same rules for where a heap may lie.
- The low level may be lower and sparser than today's look, to spread the three levels well, and each kind may set its own steps (the owner's decision). Choose the low, medium and high heights and counts so that the tallest model of the high level still stays under a unit, as every hint must (`HintKinds` and the coin's hover less its radius). The hovering pieces item below lowers a unit to 1.6 coin radii (about 2.6 units) above the ground at the hex center, so check the levels against that height, and the high level stays sparse enough to keep the hint rule that hints are low and muted. On a battle's map, decide whether `BattleCityCluster` and its block scale follow the same levels.
- The rule is two passes over a fixed set, not a search: every cell of a kind starts low; a cell becomes medium when three or more neighbors of the same kind are low (which, after the first pass, every cell of that kind is); and a cell becomes high when three or more neighbors are medium after that pass. Write it as a pure function in `AgentWars.Presentation`, with unit tests for edges, holes, lone cells and the map's edge, and settle whether a neighbor already at a higher level counts toward "at least three low".
- Label the levels in the terrain pipeline only if computing them when the map loads costs too much: the rule is cheap, and the hint kinds of a hex follow from data the client already reads. A block's level counts its urban neighbors whether they stand or have become rubble, so destroying a city cell during a match never changes the levels of the cells around it (the owner's decision). If the pipeline does change, follow `tools/terrain_pipeline/README.md` and [doc/terrain-pipeline.md](../doc/terrain-pipeline.md), and update `SHA256SUMS` with `python -m tools.generated_packs zip`.
- More and taller models cost frame time on the global map. Measure the four views with `measure=` and `python -m tools.measure_busy_map` before and after, and keep every frame under its limit.
- Update the hint table and the urban paragraphs of `doc/ux/map-surface.md`, and the documentation pictures that show forests, deserts or cities.

## Give the Program the Reference's AW Icon

**Capability:** Give the program the same icon as the reference's: yellow "AW" letters on a dark square. It shows in the window's title bar, the taskbar and the exported program on Windows, Linux and macOS, in place of Godot's own icon.

**Why:** The port still shows Godot's default icon, the blue robot head, as the owner's picture of the Windows taskbar shows, so the program doesn't look like Agent Wars on the taskbar or in a file list.

**Notes for the plan:**

- The reference, at `v3.10.3`, has one icon file, `build/icon.ico`: a single 256 by 256 PNG image inside an ICO, with bold yellow "AW" letters on a near-black square. `scripts/electronBuilderBaseConfig.cjs` gives it to the Windows build, and would take `build/icon.png` for Linux and `build/icon.icns` for macOS, which the tag doesn't have. Read the file with `git -C ../agent-wars-public show v3.10.3:build/icon.ico` and never change the reference.
- The port sets no icon: `AgentWars.Godot/project.godot` has no `config/icon` or `config/windows_native_icon`, and `export_presets.cfg` names none. Godot takes a PNG or SVG for `application/config/icon`, an ICO for `config/windows_native_icon` and the Windows export's icon, and makes the macOS icon from the project icon unless the preset names an ICNS.
- Bring the picture in as an asset of the port, with the PNG taken from the ICO. Prefer an SVG redrawn to match it if that stays sharp at 16 and 32 pixels, and check the small sizes by eye. Check whether the Windows export needs `rcedit` for its icon, and say so in `doc/release-checklist.md` if it does.
- The reference and the port are both the owner's work under the MIT license. Check whether `THIRD-PARTY-NOTICES.md` or the notices check needs an entry, and note the icon's source in the documents that list the program's assets.
- Check the icon in the running window, in `python -m tools.export_client --clean` for Windows, and in the Linux and macOS exports. Update the README or `doc/` where they describe the program's look.
- This is the program's icon only. The splash screen's 3D logo stays as it is.

## Turn Unit Coins Into Hovering Pieces and Build Markers Into Signboards

**Capability:** Build everything that [2026-12-26-strategic-map-hovering-pieces-visual-spec.md](2026-12-26-strategic-map-hovering-pieces-visual-spec.md) describes, with the owner's answers below. Unit coins become solid, lit pieces: a stack of level discs, one for each unit up to 20, hovering on a short vertical stalk over a soft ground shadow, with the count and the mercenary sign on small lit tabs. Build markers, hire markers and production labels become small signboards on two posts that stand in the hex at every zoom. The six unit symbols are replaced with the simpler set in the spec's media folder.

**Why:** The owner wants the units to read as solid game pieces on the lit 3D map, and the build markers and labels to belong to the map rather than float over it. The pictures in the spec's media folder show the target.

**Notes for the plan:**

- Read the whole spec and look at every picture in `2026-12-26-strategic-map-hovering-pieces-media/` before planning. The text wins over a picture, and its rules on what must not change, its acceptance checks and its dimension table bind the work. Its mockup source, `reference/three-js-study-main.js`, gives shapes and numbers only.
- The spec and its media folder are the owner's files. Name them in every run's "Never stage" line until the last run. The run that commits, pushes and opens the pull request then moves both, with this list, into the same `.spec/completed/<YYYY-MM>/` folder as the plan and decisions log, and commits them (the owner's decision of December 26, 2026). Keep their names, so the spec's links to `2026-12-26-strategic-map-hovering-pieces-media/` still work, and keep the folder's files as they are. Run the history scan's rules on them first, since the mockup source and the pictures were not written in this repository. Copy the six symbol files into `AgentWars.Godot/Assets/Units/` under the names the port already uses (`infantry`, `armor`, `naval`, `air`, `missile`, `mixed`.svg), and reimport them.
- The spec was written without the Godot build, so check each of its guesses against the code. The port's coins are `UnitCoinKit`, `CoinStack`, `CoinLook`, `CoinLooks` and `CoinNodes` in `AgentWars.Godot/Terrain/`, placed by `TokenPlacement` and `TokenStem` in `AgentWars.Presentation/Surface/`. Its radius of 1.6 units is already the spec's `R = 0.4 E`. The build and hire markers are `BuildMarkers` in `AgentWars.Presentation/Build/` with `BuildMarkerLayer`, `BuildMarkerButton` and `CoinMask` in `AgentWars.Godot/Chrome/`, and the production labels are `ProductionLabels` and `HexOverlays` in `AgentWars.Presentation/Board/`. [doc/ux/map-surface.md](../doc/ux/map-surface.md) (Units, Hex Codes, Production Labels and Status Icons, and the Known Deviations on coins) and [doc/ux/build-popup.md](../doc/ux/build-popup.md) describe today's look and rules.
- The owner's answers (December 26, 2026):
  - **Lift:** the spec's `1.6 R`, about 2.6 units, measured from the ground at the hex center, in place of today's 6.6 units over the highest ground under the coin. Blocks, hints and the terrain-levels item above must stay under it, and so must `BattleCityCluster` in a battle.
  - **Symbols are printed flat** on the lit top face. The raised symbol (`SymbolRelief`) goes, and the plan decides what the Settings "unit symbols" and "coin rims" effect switches mean now, or removes them, and updates [doc/ux/settings.md](../doc/ux/settings.md).
  - **The mixed symbol is the same size as the other five,** fitted into the same `1.45 R` square, replacing the owner's earlier two-thirds sizing. The `¤` moves from the middle of the symbol to its marker tab, as the spec says.
  - **A battle's map uses the pieces too,** although the spec covers only the strategic map. A battle has no build panels. Use a battle hex's own edge for `E` there, and check the pieces against the battle's sample coins, markers, beat playback and the tactical entry markers.
  - **The spec's Assumptions to Confirm are accepted as written:** the marker tab sits at the bottom center on the near rim; build panels show and stay clickable at every zoom, which drops the rule that build markers appear only at half the opening distance (`BuildMarkers.ZoomShown`); a hire-only panel is filled with the side color like a build panel; selection adds gold rings on the piece while today's pulsing ground ring and small lift stay; pieces and tabs have no minimum size on screen; and where a panel overlaps an airport or seaport glyph, the glyph moves.
- Keep every state today's coins show, with its trigger: Neutral's `#141414` and `#D9D9D9`, the gray mixed-owner pile, last-seen pieces at 50% and 30%, the mirroring of AI and Neutral symbols, units aboard, the hover outline, flights and strikes that arc, and lost coins that fall. The spec drops today's light sun shadow of the coins (the owner's request of December 24) for the soft ground shadow. List each state the plan keeps or changes in the documents.
- A press tests the pieces before the ground, as coins are tested today, and a press on a panel acts like one on today's marker, Shift included. `CoinMask` cuts coins out of the markers today; pieces and panels are solid objects with depth, so decide what replaces it.
- Panels on every held hex at every zoom, and on every explored hex while T or the Production tab is on, can number in the hundreds on the global map, and stacks of up to 20 discs add more. Draw them so the frame time holds: measure the four views with `measure=` and `python -m tools.measure_busy_map` before and after.
- Place names move off today's labels and markers by their screen boxes. Decide how they keep clear of panels that now stand in the world and shrink with the zoom.
- The interface rule says the map matches the reference's, whose coin is a flat circle. This is the owner's decision, so record it under Known Deviations, The User's Decisions, in `map-surface.md`, and replace the coin entries that it makes wrong. Update `build-popup.md`, `map-overlays.md`, `resolution-playback.md`, `selection-model.md`, `stack-callout.md` and `tactical-battle-controls.md` where they describe coins, markers or labels, and the documentation pictures, `doc/media/token-*.png` included.
- The new symbols show everywhere the old ones did: the selection panel, the build popup, reports, dice chips, the lobby's forces, tips and the new-game screen (`DiceChipLayer`, `LobbyForces`, `ReportBody`, `SelectionDetails`, `TipPictures`). Keep their colors there, and list any place where a new symbol looks clipped or off center.
- Check `THIRD-PARTY-NOTICES.md` and the notices check for the new symbol files: they replace the reference's `static/units/*.svg`, and their `<metadata>` block says where they came from.

## Open the Window at Its Starting Size

**Capability:** When Agent Wars starts, its window first appears at its starting size, centered, with the splash screen in it. It no longer shows at a smaller size and then grows. The window may stay hidden for a moment while it gets its size (the owner allows that).

**Why:** Today the window appears at Godot's default size and then jumps to its starting size, which looks unfinished on every start.

**Notes for the plan:**

- `AgentWars.Godot/project.godot` has no `display/window` settings, so the engine opens the window at its default size of 1152 by 648. `Main.PlaceWindow` in `AgentWars.Godot/Main.cs` then gives it three quarters of the primary screen's work area, centered (`OpeningWindow.For`), and `Main.ApplySavedMode` applies a saved Borderless or Full screen choice. A frame is drawn at the new size before the screens are added. [doc/ux/title-screen.md](../doc/ux/title-screen.md) describes this ("The window opens at Godot's default size and grows to its starting size").
- The reference creates its `BrowserWindow` at three quarters of the work area, centered, at least 800 by 600 (`createWindow` in `src/main/main.ts` at `v3.10.3`), so its window never grows. The port's starting size already matches that, and only the first appearance changes.
- The size depends on the screen, so no fixed number in `project.godot` fits every machine. Find a way that works with Godot 4.7.2, such as starting the window hidden, minimized or off screen through the project's window settings and showing it once `PlaceWindow` and `ApplySavedMode` have run, or another way the engine offers. Check it on Windows, and check that the Linux and macOS exports still start, since the release builds both. A start that flashes a taskbar button or steals focus twice is worse than today.
- A saved Borderless or Full screen mode should also come up without a visible change of size. Runs with `screenshot=`, `measure=`, `buildtime=` or `docshot=`, a headless run, and a size given by the engine's own options keep their fixed sizes as today, and the map proof opens the same way.
- Keep Godot's boot splash plain, as it is, and keep the first frame at the window's own size drawn before slow work starts, so no part of the window is black.
- Update `title-screen.md`, and [doc/ux/settings.md](../doc/ux/settings.md) if the Window setting's description changes.

## Round Every Panel's Corners Like the Selection Panel's, and Restyle the Minimap's Buttons

**Capability:** Every panel, popup and dialog in the client has corners rounded to 6 px, like the selection panel: the minimap, the messages window, the turn summary, the hex and unit tips, the build, hire and multi-hex build popups, the stack callout, the game menu, the legend, the charts dialog, the battle list, every modal dialog, and the panels of the title, new-game and lobby screens and of the console's tabs. On the minimap, the collapse button and the map layer button are each rounded on the one corner they share with the minimap's own corner, have the minimap's border as their border, and are filled with the selection panel's dark slate blue.

**Why:** The owner's picture shows square or nearly square corners on most panels next to the rounder selection panel, and the minimap's bright teal buttons stand out from the panels around them. One corner and one set of colors makes the client read as one piece.

**Notes for the plan:**

- The owner's answers (December 26, 2026): the shared radius is **6 px**, the selection panel's (`SelectionPanel.PanelBox`, the reference's 6 px in `static/selectionChrome.css` at `v3.10.3`), and the change covers **every panel in the client**, the screens and the console included.
- Small parts keep their own corners: buttons, chips, badges, cards, pills, tabs, fields, swatches, dice chips, build markers and the replay seek bar.
- Today most panels get their frame from `ChromeTheme.PanelBox(radius, ...)` in `AgentWars.Godot/Chrome/ChromeTheme.cs`, called with 2, 3, 4 or 6 by each panel (`MessageWindow`, `MapToast`, `BuildPopupParts`, `StackCallout`, `LegendPanel`, `GameMenu`, `ModalDialog`, `ProblemNotice`, `ChartsDialog`, `ReplayResultPanel` and more), and some build their own box, such as `TooltipLayer` (2 px) and `BattleListDialog`. Put the radius in one named constant that every panel uses, and search for every `StyleBoxFlat` that frames a panel, so none is missed.
- A panel's content must not paint over its rounded corners: a picture, a header strip or a scroll area that fills the panel to its edge needs clipping or its own matching corners. Panels that join each other or the window's edge, such as a panel docked to the console, round only their free corners.
- **The minimap** (`MinimapPanel`) draws its frame itself, with `DrawRect` in `ChromeColors.Panel` (`#1B2838`) and a border in `ChromeColors.Border` (`#5A7090`), and clips its children, so its corners need rounding in that drawing, and the map picture must be clipped to the rounded frame.
- **The minimap's buttons:** the collapse button (`_toggle`, the chevron at the top left in the owner's picture) and the map layer button (`_tabsToggle`, at the bottom left) use the theme's teal button face today (`ChromeColors.ButtonFace`, `#115E59`). Each becomes filled with `ChromeColors.Panel`, bordered with `ChromeColors.Border` (the minimap's border), and rounded only on the corner that lies on the minimap's own corner, wherever the layout puts it, with its other corners square. Choose hover, pressed and focus looks from the existing chrome colors so the buttons still show that they can be pressed, and keep the chevrons and icons readable on the dark fill. The layer row's tabs and the legend are not part of this button change.
- **The layer and legend popups** (the owner's addition, December 26, 2026) take the same 6 px corners, and each stands 6 px from the minimap:
  - The map layer row (`MinimapTabRow`) is drawn today as part of the minimap's panel, joined to its bottom edge at `PanelHeight`, and the panel grows by `MinimapTabRow.RowHeight` while the row shows (`MinimapPanel.Layout`). It becomes a popup of its own, with its own panel frame and border, 6 px below the minimap's bottom edge. Its tabs and dividers keep their look inside the rounded frame. Keep its slide with the minimap's collapse, its show and hide by the layer button, and the space the map and the other panels leave for it.
  - The legend (`LegendPanel`, placed by `LegendPlacement` in `AgentWars.Presentation/Panels/`) opens 8 px to the right of the minimap today, level with its top, or under it on a narrow map, as the reference does. Both gaps become 6 px, and the legend's own corners go from 2 px to 6 px. Update `LegendPlacement`'s tests and the minimap's obstacle edges (`ObstacleRight`) that other panels and the place names read.
- The interface rule says the look follows the reference's; this is the owner's decision, so record it under Known Deviations in [doc/ux/minimap.md](../doc/ux/minimap.md) and in [doc/ux-specification.md](../doc/ux-specification.md) or the element documents whose panels change, and update the corner sizes those documents give. Update the documentation pictures that show panels.

## Draw Hairlines on the Corners of the Terrain Models

**Capability:** Every urban block, heap of rubble, rock, dune and ice floe has a fine dark line, about 1 px on the screen, along each corner where two of its faces meet and along its outline, so its shape reads against the landscape. A line is half as bright as the face it borders, and where the faces on either side differ, half as bright as the darker one. The models keep their dark sides.

**Why:** The owner asked for darker edges a few milestones ago and meant hairline borders on each face's corners. The port built dark side faces instead (`hint.gdshader`, the Known Deviation "3D models have dark sides" in [doc/ux/map-surface.md](../doc/ux/map-surface.md)), and tried and dropped a dark shell outline. The dark faces stay; the lines are what was asked for.

**Notes for the plan:**

- The owner's answers (December 26, 2026):
  - **Models:** the terrain models that have dark sides today: urban blocks, rubble, rocks, dunes and ice floes, on the world map and in a battle. Trees, grass and reeds get no lines (`HintKinds.ShadesSides` already marks the kinds). The hovering pieces and signboards of the item above get none.
  - **Brightness:** a line is half as bright as the face it outlines. On an edge between two faces of different brightness, such as a lit top and a dark side, it is half as bright as the darker face. A silhouette edge, where a face meets the ground or the sky, is half as bright as the model's own face there and doesn't depend on what lies behind it.
  - **Width:** about 1 px on the screen at every zoom, like the hex edges.
- Settle what "bright" means and say it in the documents: the simplest reading uses the model's own color before the sun lights it, which `hint.gdshader` already sets to 100% on tops and 50% on sides, so a top's silhouette line is 50% of the model's color, and a top-to-side edge or a side-to-side corner 25%. Check the lit result by eye, since the sun and the shadows act on lines and faces alike.
- The shell outline was dropped because it read as an offset shadow, so draw the lines on the models' own edges: for example, mark each corner in the mesh (`HintMeshes`) and draw it in the shader by its distance on screen, or another way that keeps the line about 1 px wide at any distance and on many thousands of instances. A screen-space pass over the whole map would also outline terrain and units, so it fits only if it can tell the models apart.
- At the far views a model is a few pixels wide and its lines could turn it into a dark speck. Fade or drop them where a model gets too small on screen, and check the four views of the global map and a battle's map.
- The models are drawn as many instances (`HintLayer`, and `UrbanBlocks` with `BattleCityCluster` in a battle), and the terrain-levels item above makes them taller and more numerous. Measure the frame time with `measure=` and `python -m tools.measure_busy_map` before and after.
- The Settings "terrain hints" and "urban blocks and rubble" switches hide the lines with their models. Decide whether the lines need a switch of their own in MAP EFFECTS and `effects-off=`, and update [doc/ux/settings.md](../doc/ux/settings.md) if so.
- Update the Known Deviation on dark sides in `map-surface.md` to describe the lines and the owner's rule, and the documentation pictures that show cities, deserts or the arctic close up.

## Light the Selected Units' Layers in a Stack

**Capability:** Each layer of a hovering piece stands for one unit, in the order of the stack callout's rows, the first row on top. A selected unit's layer shows a thin band of the selection gold around its rim, so the player sees which units of a stack are selected.

**Why:** Now that a stack has one layer for each unit, the piece can show exactly which of them are selected, not only that the stack holds a selection.

**Notes for the plan (the owner's answers, December 26, 2026):**

- The gold is today's selection gold, as a thin band on the layer's rim, so the side color still shows and neighboring layers stay apart.
- The top layer is the callout's first row, and the layers follow the callout's order (side, then type, then name) downward. The top face's symbol doesn't change: a stack of one type shows that type's symbol, and a stack of two or more types still shows the mixed symbol (the owner's reminder).
- A stack shows at most 20 layers, for the first 20 rows. When a unit past the 20th is selected, the bottom layer turns gold too.
- The top face's ring and the tabs' rings still turn gold when the stack holds any selected unit; the bands show which ones.
- The bands follow the selection at once, including Shift toggles from the callout, "+ All" and "- All", and the selection panel. Last-seen pieces and other sides' units never show a band.

## Show Each Unit's Bonus Icons in the Stack Callout

**Capability:** In the stack callout, each unit's row shows its bonus icons after its name, in the order tech, terrain, weather. The origin flag before the name already shows the home area.

**Why:** The player can compare the units of a stack at a glance, without hovering each flag for its Bonuses tip.

**Notes for the plan (the owner's answers, December 26, 2026):**

- The icons follow the Bonuses tip's rules (`BonusesTip`, `UnitBonusTips`, [doc/ux/stack-callout.md](../doc/ux/stack-callout.md)): an icon only for a bonus the match has on and the unit's birth has a fact for, one weather icon for each weather tag of its birth hex, and the same icons the tip uses. Rows of every side show them, since the host sends the birth records of the units a seat sees. A unit with no record shows none.
- Hovering an icon shows the unit's Bonuses tip, as its flag does.
- Keep the callout's width rules; a long name gives way to the icons, and the plan checks a three-seat match's "{side} · {unit}" rows and the battle callout's rows.


## Keep the Rubble Chip's Hatching Inside Its Box

**Capability:** The rubble chip in the minimap's legend draws its hatching only inside the chip's box.

**Why:** The hatch lines run from `-ChipHeight` to `ChipWidth` (`AgentWars.Godot/Chrome/LegendChip.cs`) and draw up to about 11 px outside the chip, over the legend's other rows and its text.

**Notes for the plan (found while trying the branch, December 26, 2026):**

- Clip each hatch line to the chip's rectangle, keeping its spacing and angle, so the chip looks the same inside its box.
- The chip's code predates this branch. Add a test of the clipped line ends if the drawing can be split from the control.

## Draw Evergreen Trees Outside the Tropics and Deciduous Trees Inside

**Capability:** Forests north of the Tropic of Cancer and south of the Tropic of Capricorn keep today's conical evergreen models. All other forests draw a new deciduous model: a round low-poly crown, about the cone's height, on a short dark trunk.

**Why:** Every forest on the map is one kind of tree today. The two models tell temperate and boreal forests apart from tropical ones at a glance.

**Notes for the plan (the owner's answers, December 26, 2026):**

- Each forest cell's center latitude decides, against the tropics at ±23.44°. A strategic hex whose forest cells fall on both sides of a tropic draws all of its trees deciduous.
- The rule holds on the world map and on battle maps.
- Keep the forest's terrain levels, tree counts and placement; only the model changes. The crown takes the forest hint colors, and the trunk is darker.
- Measure the frame time with `measure=` before and after, since the crown has more faces than a cone.
- Update the forest hint's description in [doc/ux/map-surface.md](../doc/ux/map-surface.md) and any documentation picture that shows tropical forest close up.
