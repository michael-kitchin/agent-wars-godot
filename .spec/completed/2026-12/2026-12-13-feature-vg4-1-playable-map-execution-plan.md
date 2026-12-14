# Execution Plan: The Playable Map

## Goal

Deliver Milestone G4.1 of `doc/devleopment-plan-godot-v2.md`. The Godot client opens on a new-game screen, starts a solo or all-AI match in its own process, and plays it to the end on the 3D map: units, every order mode, Ready, turn playback with dice, the minimap and the relief setting.

Read the decisions log (`.spec/completed/2026-12/2026-12-13-feature-vg4-1-playable-map-decisions.md`) first. Its `User` rows are binding.

**The interface matches the reference's.** The user decided this after the phases below were written. The rule and the order of the sources are in `doc/ux-specification.md` (The Interface Matches the Reference). Where a phase asks for something else, such as a territory tint, Ready labels from board 7, a screen compared only with a board, or a code that is left out, the rule and the documents in `doc/` win. Before the reviews, compare every finished screen with the Electron build side by side, fix the differences, and list for the user what has to stay different.

| Phase | Result | Depends on |
|---|---|---|
| 1 | Style guide, the five shared UX documents, and the new scope in the development plan | Nothing |
| 2 | The UX documents of the elements built here | 1 |
| 3 | The flag pictures, their index and their notices | Nothing |
| 4 | A faster terrain build, within a fixed budget | Nothing. **Nothing depends on it** |
| 5 | Seat views carry birth hexes and flag codes | Nothing |
| 6 | The core describes a resolved turn for each seat | Nothing |
| 7 | The host sends that description | 6 |
| 8 | The observer role in the host | 7 |
| 9 | One call starts a local match, and one class talks to it | 8 |
| 10 | Names, colors, hex codes and the board, read from a view | 1, 5 |
| 11 | Order checks and drafts on the client side | 5 |
| 12 | Selection, gestures and the models behind the panels | 2, 9, 10, 11 |
| 13 | The playback timeline | 6, 10 |
| 14 | The client starts a match and draws it | 9, 12 |
| 15 | Top bar, console and Ready: turns can be played | 14 |
| 16 | Selection, stack callout and selection panel | 3, 15 |
| 17 | Every order mode, its lines and the Orders tab | 16 |
| 18 | Playback on the map | 13, 17 |
| 19 | Minimap and Settings | 15 |
| 20 | Observe, knocked out and the end of a match | 18 |
| 21 | Removal of the test panel, and the remaining documents | All above |

Phases 1 to 13 each leave finished documents or tested libraries, and the map proof keeps working. From Phase 14 on, each phase leaves a client that starts.

## Out of Scope

Don't build these, and don't leave empty versions of them:

- The interface for boarding and landing, and the Transport tab of the stack callout. The rules are in the core and the host since G3.4 was merged into this branch, but G4.2 builds their interface.
- The title screen, game menu, game options, AI settings and keys, the lobby's map preview, build popups, hex tooltips, control tooltips, the Bonuses tooltip, the Reports and Command tabs, turn summaries, production labels, weather and tech icons on the map, the legend, the minimap's tabs, and the two chimes.
- Place names, borders, roads and rails, and real token art.
- Battles, the charts, replay, the full results screen, saves, loading, and play over a network.
- Skip or pause controls for playback, and sight cue lines.

## Working Rules for Every Phase

1. Check `git branch --show-current` first. It must print `feature/vG4.1-playable-map`. Stop and report if it doesn't.
2. Follow every rule in `.cursor/rules/`. Rule 4 needs an orienting comment on every type and member, except overrides. Copy the layout of `AgentWars.Presentation/Map/WebMercator.cs`. **The code in this plan leaves comments out only to save space.**
3. Do the phases in order. Rule 11 forbids commits unless your run's instructions say otherwise. Commit only if they permit it: one commit per phase, or per part where a phase names parts, after its **Verify** section passes, staged by file name.
4. Never put phase numbers or other labels from this plan in commits, code, `doc/` or the decisions log.
5. `AgentWars.Core` and `AgentWars.Host` never reference Godot. `AgentWars.Presentation` references only the core, so it never sees a host message. A guardrail test checks this.
6. **The Godot project holds no rules.** A decision that could be wrong goes in `AgentWars.Presentation` with a test. A Godot class creates nodes, copies values from a model into them, and passes input on.
7. Never assume one human seat in the core, host or presentation. A viewer is always a `SeatId?` that was passed in, and null means every side.
8. Keep files at 600 lines or fewer and methods, constructors and positional records at six parameters or fewer (rules 9 and 10). A record with more members declares them as `required` `init` properties. `MapView.cs` is at 600 now, and `HostSession.cs` at 575. Put new work in new files.
9. `AgentWars.Presentation` doesn't log. Core, host and client log with `GameLog`, never `GD.Print`. Never log a whole view.
10. A worker thread never touches the scene tree. Host messages reach the screen only through a queue that `_Process` reads.
11. A mesh whose shader moves it, and every `MultiMesh`, needs its own `CustomAabb`. Everything that stands on the ground is a child of its terrain column (`TerrainView.ColumnAt`), so it scrolls across 180°.
12. Create no mesh, material or node per frame. Build them when a view arrives, and only move or recolor them in `_Process`. Use plain loops there, not LINQ.
13. Draw every random number of a match through `IRandomSources`. The lobby's randomize button and the seed of a new match come before a match exists. Use `System.Security.Cryptography.RandomNumberGenerator` for those two.
14. Commit each `.uid` and `.import` file beside its source. After you add a script or an asset, build, then run the import command once.
15. Godot exits with 0 after script errors. Read its output for `ERROR:`, `SCRIPT ERROR:` and `WARNING:`.
16. Run only the tests that a phase names. From Phase 3 on, every phase that adds or renames C# types also runs `dotnet test AgentWars.Guardrails.Tests`, which takes seconds and checks the naming contract. No type name may end in `Controller`, `Manager`, `Service`, `Processor`, `Utils` or `Impl` (rule 14). The final review runs the full suites and the load check.
17. Read reference documents and code at the tag: `git -C ../agent-wars-public show v3.10.3:<path>`. Never write to that clone.
18. Count the events defined in `doc/agent-effectiveness.md` as you work. The first phase that writes code adds a `G4.1 Playable Map` table in the layout of the latest one there. Name rows by what they build, and leave the hours blank.
19. When the code must differ from this plan, make the change and log it as a decision.
20. When a phase makes a sentence in `AGENTS.md`, `README.md` or `doc/` wrong, correct that sentence in the same phase. Phase 21 is the last check, not the only one.

### Isolation

Another session may work in `../agent-wars-godot`. Never open, build in or write to that folder, and never use `git stash`.

Every match you start yourself gets a match folder of your own in your scratchpad (`--matches` for the host, `matches=` for the client from Phase 14 on). Stop only processes you started. Never delete anything under `%APPDATA%\Godot`.

### Screenshots and Driving the Client

From Phase 14 on, the phases ask for screenshots. They are how you see your own work, not a test suite. Save them to your scratchpad, open each one, compare it with the board and document that the phase names, and describe what you saw in your report. Never commit one.

To click and type in the running client, use the `godot-scene` MCP server (`AGENTS.md`, MCP Servers). If your run doesn't have it, check what a screenshot can show, and list what you could not try. Don't add input scripts or cheats to the client for this.

Set these first in each new shell. `$SCRATCH` is your scratchpad folder:

```powershell
$env:GODOT_PATH = [Environment]::GetEnvironmentVariable('GODOT_PATH', 'User')
$SCRATCH = '<your scratchpad folder>'
```

## Working Beside G3.4

**G3.4 is merged into this branch.** The rest of this section describes the work before the merge. What the merge changed for the phases that are left:

- **Playback rows name cargo.** `PlaybackMove.Carrier` and `PlaybackFlight.Aboard` are set for the seat's own units and for an observer of every side, and never for another side's. `PlaybackScript` already reads them: own cargo has no mover of its own while it travels, and is drawn in its pile before and after.
- **Another side's cargo travels as a second mover** on exactly the same path as its carrier, because the seat is not told who is aboard. The layer that draws movers (Phase 18) must draw movers that share a path, such as a ship and its cargo, as one coin or pile, and not as two coins in one place.
- **Units aboard are real now.** Views, boards and panels can hold own units with a carrier, although this client cannot load any. They have no coin and no toggle.
- **An own seat's plan can only be refused for cargo reasons if the client sends such an order,** and it doesn't: `OrderDrafts.ToOrderSet` leaves `Boardings` empty.
- **An air drop still cannot be given in the running client,** because nothing in it loads an air unit. Tests cover it (Phase 17).
- **Neutral ships can appear, sail, unload and vanish** without an order or a loss row. Expect that when you watch a match, and don't report it as a fault of the playback.

G3.4 changes the rules, seat views and host protocol at the same time. This plan touches those in four small places and nowhere else:

| Place | What this plan adds | How to merge |
|---|---|---|
| `AgentWars.Core/Views/MatchView.cs` and `MatchViewProjection.cs` | Three optional `init` properties, set where the two records are created | Keep both sides' properties. If G3.4 adds a positional parameter, `init` properties don't conflict with it |
| `AgentWars.Core/Combat` and `Turns/StrategicTurn.cs` | Three lists and a stage marker on `CombatLedger`, lines that fill them, and a line that builds the playback | Keep both. A new way to move or lose a unit, such as boarding, then needs its own record line or stage marker |
| `AgentWars.Host/Protocol` | Three new message files, one attribute line for each, two optional `init` properties on `MatchEnded`, and one refusal reason | Keep both sides' lines. The order of the `JsonDerivedType` lines doesn't matter |
| `AgentWars.Host/Sessions/HostSession.cs` and `HostedMatch.cs` | About 30 lines | Keep both |

These habits keep the merge small:

- Add members as `init` properties with defaults, never as positional parameters of an existing record.
- Put new logic in new files. In an existing file, add lines, and don't move or reformat others.
- Don't change `TurnReport` or any storage table. Nothing in this plan is saved in a match file.
- Before Phases 5, 6 and 8, look at what G3.4 has committed in these files. If it already added something equal, such as a birth hex, use its name and log it.

After both branches are merged, run the tests that Phases 5 to 8 name. `TurnPlaybacksTests` and `HostSessionHiddenStateTests` matter most, because a merge can make a view or a playback show too much without failing to compile. This plan doesn't merge G3.4 itself.

## Facts Checked While Planning

These were tried in throwaway code outside the repository on the development machine.

**The terrain build is slow mostly because it runs unoptimized.** Running the client from the project uses a Debug build. Typical times for the same code, in milliseconds:

| Step | Global, Debug | Global, Release |
|---|---|---|
| Map data (`GameMapLoader.Load`) | 3,000 to 4,300 | 2,700 to 2,800 |
| Heights | 8,200 to 10,300 | 2,100 to 2,300 |
| Cell numbers | 700 to 1,100 | 300 to 400 |
| Border distances | 6,300 to 7,400 | 1,600 to 1,800 |
| Whole `SurfaceBuilder.Build` | 15,100 to 16,000 | 4,200 to 4,300 |

The whole build of Western Europe took about 1,300 in Debug and 900 in Release.

**Flags.** The reference has 251 country flags and about 1,828 subdivision flags as SVG files, about 80 MB in all. The map packs use 1,107 subdivision codes, and 395 of those have a flag. Godot's `Image.LoadSvgFromString` drew every file when run headless, in 33 seconds. Two files of very large nominal size print a warning that the canvas is scaled down, and still draw. All of them together at 60 by 40 pixels make a 3.5 MB PNG.

**A subdivision code doesn't always start with the code of the area's country.** `UA-40` and `UA-43` belong to areas whose country code is `RU` in the packs. Both have their own flag.

**The client can't work out a unit's flag from its birth hex.** The birth area is picked inside the hex with the match seed. So the host has to send a code for own units too.

**Hex codes.** These are the reference's two-character codes, computed with h3-js, for the test in Phase 10. The hash is SHA-256 over the lines `<cell> <code>` in code order, joined with `\n`, with no final newline:

| Map | Hexes | First | Second | 101st | Last | SHA-256 |
|---|---|---|---|---|---|---|
| global | 842 | `81033ffffffffff` AA | `8100fffffffffff` AB | `81213ffffffffff` C2 | `81f2bffffffffff` XN | `4a68a94f57bfc65b8893ab839faa78ad5034c9dd6944d2a3daa4719ddb9f7751` |
| western_europe | 272 | `831f25fffffffff` AA | `831f24fffffffff` AB | `83194bfffffffff` C2 | `83395cfffffffff` HT | `2d9f913e240f8c994b6354346aab531af6bec3148e7a2c76d5bb09383de6d1ee` |

**What the host does today.** An unsent view is replaced in place by a newer one, so a view can overtake a message that was queued after the older view. After every human seat is out, a match runs on as fast as its commanders answer. The origin of a foreign missile is never told to another seat (`doc/multiplayer-v1.md`).

---

## Phase 1: Style Guide, Shared Documents and Scope

These documents decide what later phases build. This phase changes no code.

### Steps

1. Read `doc/ux-specification.md` and, at the tag, `doc/ui-style-guide.md` and `doc/ux/modes-and-transitions.md`, `selection-model.md`, `input-map.md`, `order-lifecycle.md` and `notifications-and-feedback.md`. Look at the boards in `.spec/mockups`. The specification wins over the boards, and the reference decides what both leave open.
2. Write `doc/ui-style-guide.md`. Use the reference's headings that apply to the port, in Godot terms (`Theme`, `StyleBoxFlat`, `CanvasLayer`). It must hold:
   - The interface colors: panels `#1b2838`, bar and footer `#121b27`, text `#f4f6f8` and `#b7c4d4`, error text `#f0a8a8`, button `#115e59` with border `#7dcec8` and hover `#3a6a8f`, disabled `#3b5654`, fields `#d4efec`, selection gold `#f2c14e`, attack crimson `#B91C1C`.
   - The seat colors below, and Neutral (map `#141414`, hex outline `#1F1F1F`, bar `#9CA3AF`, text `#D9D9D9`):

     | Seat | Map | Bar | Text |
     |---|---|---|---|
     | 1 | `#115E59` | `#1B8A82` | `#7DCEC8` |
     | 2 | `#9D174D` | `#B02A62` | `#F0B4C8` |
     | 3 | `#C2410C` | `#EA580C` | `#FDBA74` |
     | 4 | `#2563EB` | `#3B82F6` | `#A9C1F5` |
     | 5 | `#6B21A8` | `#8B3FD1` | `#D3B4F0` |
     | 6 | `#CA8A04` | `#E0A416` | `#FDE08A` |

   - The **numbered seat flag**: a small block in the seat's map color with its number in white, beside every seat name. It is not an **origin flag**, which is the picture of a country or subdivision beside a unit. Say so plainly, because both are called flags.
   - That color never carries a meaning alone. Seat 3's orange is close to the attack crimson, so attack lines also differ by dash pattern and arrowhead. Seat 6's gold is close to the selection gold, so selection is also a ring.
3. Write the five shared documents in a new `doc/ux/` folder under the reference's file names. Use the heading set in `doc/ux-specification.md`. Write out every rule that G4.1 builds, instead of linking to the reference for it. Change these things:
   - "The human" becomes "this seat".
   - Modes are those of the specification's table. The ones that exist after this work are Lobby (this client's own matches only), Strategic planning, Waiting, Resolving, Playback, Knocked out, Observe and Match over.
   - Orders: a march goes to the host at once as a standing order. Ranged attacks, strikes, ferries, air drops and launches stay drafts in the client until Ready. Un-ready brings them back.
   - Input adds Q and E for turning, and Home.
   - Escape, from what this work builds: it closes Settings, or else the stack callout. It never closes the lobby, the knocked-out dialog or the match-over dialog. Take its effect on an aim or a selection from the reference's `input-map.md`.
   - Notifications: list every channel. Only the map toast, for refused orders and errors, exists after this work.
   - Under **Known Deviations**, name each part that isn't built yet and the milestone that builds it.
4. Update `doc/devleopment-plan-godot-v2.md`:
   - In the G4 table, move these from G4.2 to G4.1: the selection panel; the stack callout without its Transport tab; the console frame with its Orders tab and Ready; the top bar's side chips, date, View as and Settings button; the Settings dialog with the relief setting only; the map toast for errors; the new-game screen with the map, sides, homes and Observe; the short knocked-out and end-of-match dialogs; and origin flags.
   - G4.2 keeps the rest of each. It gains production labels, weather and tech icons, the minimap's tabs, the legend, and the two chimes.
   - The short visual pass gains place names, borders, roads and rails.
   - In the preview schedule, say that G4.2 adds the Transport tab, once G3.4 and G4.1 are both merged.
   - Don't write that G4.1 is done. Phase 21 does that.
5. Update `doc/README.md`: index rows for the six new documents with the status "Written for G4.1, being built", and the two rows in **Growing the Suite**. Update the routing table and the Cross-Cutting part of `doc/ux-specification.md`. Where that document says the colors of seats 5 and 6 are still open, link to the style guide instead.

### Verify

- Every relative link in the changed files points at a file that exists.
- `git diff --stat` and `git status --short` list only files under `doc/`.
- In your report, list every invariant of the five reference documents that you changed or left out, with the reason.

### Commit

`Write the style guide and the shared UX documents, and move scope between client milestones`

---

## Phase 2: Element Documents

### Steps

1. Write these in `doc/ux/`, each from its reference document of the same name where there is one: `map-surface.md`, `map-overlays.md`, `minimap.md`, `resolution-playback.md`, `stack-callout.md`, `selection-panel.md`, `console.md`, `console-command-bar.md`, `orders-tab.md`, `top-bar.md`, `new-game-dialog.md`.
2. Describe the final element. List what isn't built yet under **Known Deviations** with its milestone. Don't weaken a requirement because this work defers it.
3. Use these answers where the reference doesn't fit the port:

   | Subject | Rule |
   |---|---|
   | Ready | Four states, from board 7. Ready, with "{ready} of {humans} ready" when the match has more than one human. Un-ready, with "Waiting on {n}", where n counts every seat still in the match that isn't ready, or "AI: {m:ss} (x{n})" when only AI seats are left. While the turn resolves and plays back it reads "Ready" and is disabled, as in the reference (`doc/ux/console-command-bar.md`) |
   | Ready while observing | While observing, the button reads "Ready", as in the reference. It is enabled when every commander still in the match is ready and playback is over |
   | Console rail | Orders works. Reports, Command, Build, Players and Forces are disabled |
   | Console footer | The commander status line, then, while observing, the checkbox "Start the next turn when every commander is ready", then the button |
   | Top bar now | This seat's chip first, marked "You", then one chip per other seat with its status; View as while observing; the date and "Turn N · Planning"; Settings |
   | Unit rows | Origin flag, then the name. In a match of three or more seats, another seat's unit reads "{side} · {unit}" with the numbered seat flag before it |
   | Enemy moves | Both ends in sight: the whole move. One end in sight: the unit appears from the fog, or fades into it, at that hex. Neither: nothing. The host never sends the hidden hex |
   | Enemy fire from a hidden hex | Only the effect on the target hex shows. The host doesn't say who fired, or how many. A hex that was out of sight when the shot was fired counts as hidden, even if it is in sight after the turn |
   | Enemy launches | Only the impact shows, because the origin of a foreign missile is never told |
   | Playback controls | None. Playback can't be skipped or paused |
   | Selection panel caption | The line that names the place comes with hex tooltips in G4.2. Until then the panel shows the hex code and the chips |
   | Count badge on a coin | Counts the units that this seat can see in the hex |

4. Add one row per document to the routing table in `doc/ux-specification.md` and to the index in `doc/README.md`. Fix links that pointed at a reference copy you replaced.
5. Don't change `doc/multiplayer-v1.md` yet. It describes what the host does, so Phases 5, 7 and 8 update it with the code.

### Verify

As in Phase 1.

### Commit

`Write the UX documents for the map, order, console and new-game elements`

---

## Phase 3: Flag Pictures

One picture holds every flag that the maps can need. The SVG files are not copied into this repository.

### Steps

1. Create `tools/flag_atlas/` with `README.md`, `__init__.py`, `build.py` and `render_flags.gd`:
   - `build.py` is run by hand as `python -m tools.flag_atlas.build --reference <clone>`. It reads the codes in use (`iso_3166_2`, which can be null) from the `origin_units` rows of `data/generated/regions/*/region_manifest.json.zip`. It reads the SVG files with `git -C <clone> archive v3.10.3 static/flags static/flag-unknown.svg` into a new temporary folder, which it removes afterwards. It keeps all country flags, and only those subdivision flags whose code is in a pack.
   - It runs `render_flags.gd` with Godot (`--headless --script`) in a temporary project outside the repository, with file logging turned off.
   - The script draws each flag at four times its size, shrinks it with Lanczos to fit 60 by 40 pixels, keeps its proportions, and centers it in its box.
   - The outputs are `AgentWars.Godot/Assets/Flags/flags.png` and `AgentWars.Presentation/Style/flags.json`, which holds `{ "width": 60, "height": 40, "columns": N, "codes": ["", "AD", ..., "AD-02", ...] }`. Codes are uppercase, countries first, then subdivisions, each in ordinal order. The empty first code is the placeholder flag.
   - It fails, and writes nothing, if a flag can't be drawn or comes out blank.
2. Embed `flags.json` in `AgentWars.Presentation` as a resource and add `AgentWars.Presentation/Style/FlagAtlas.cs` and `FlagBox.cs`:

   ```csharp
   public sealed class FlagAtlas
   {
       public static FlagAtlas Load(GameMap map);
       public FlagBox BoxOf(string? originCode);
   }

   public readonly record struct FlagBox(int X, int Y, int Width, int Height);
   ```

   `BoxOf` uses the code's own flag when there is one. For a subdivision without a flag, it uses the `CountryCode` of the area in `map.OriginAreas` with that `SubdivisionCode`. `OriginAreas` has an entry per tactical cell, so `Load` builds the lookup from subdivision to country once, and `BoxOf` never scans it. **Don't cut the country out of the code** (see Facts). Otherwise it returns the placeholder.
3. Add two sections to `THIRD-PARTY-NOTICES.md`, following **What a Release Must Carry** in `doc/licensing-and-data-v1.md`. The wording in the reference's own notices file is the starting point:
   - `## country-flags`: the source, the pinned commit `c09927e63705529bbf59ca6684cd9b23225dddad`, and a plain statement that the upstream repository has no LICENSE file. Its README says that the flags came from Wikimedia Commons and are in the public domain, and that other restrictions on their use may apply.
   - `## iso3166-flags`: the source and the full MIT text with `Copyright (c) 2021 AJ McKenna`, copied from the `LICENSE` beside the subdivision flags at the tag.
   - Both say that the port ships smaller pictures drawn from those files.
4. Add both to `Credits` in `AgentWars.Guardrails.Tests/Notices/NoticesTests.cs`, and correct its comment that counts the headings. The required text is `no LICENSE file` and the commit for the first, and `Copyright (c) 2021 AJ McKenna` for the second.
5. In `doc/licensing-and-data-v1.md`, say that both sets now ship, as one picture. Keep its statement that the country set is a known weak spot.
6. Add `AgentWars.Presentation.Tests/Style/FlagAtlasTests.cs`. Check that a country, a subdivision with a flag, a subdivision without one, and an unknown code give the right boxes. Check that the size in the PNG's header matches the index, so the two files can't drift apart.
7. Add `tools/tests/test_flag_atlas.py` for the code selection in `build.py`, with a small made-up manifest. It must not need Godot or the clone, because the pull request checks have neither.
8. Add the build command to **Commands** in `AGENTS.md`, marked as needed only when the packs' codes or the reference tag change.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~FlagAtlasTests"
dotnet test AgentWars.Guardrails.Tests
python -m unittest tools.tests.test_flag_atlas
& $env:GODOT_PATH --headless --path AgentWars.Godot --import
```

Open `flags.png` and describe it. Expect about 650 flags and a file well under the 3.5 MB that all 2,079 took.

### Commit

`Add the unit origin flags as one picture, with their notices`

---

## Phase 4: A Faster Terrain Build

**This phase must not block anything.** No later phase uses its result. If a step fails its check, undo that step, record it, and go on.

The drawn result and picking must not change: `Heights`, `Cover` and `CellNumbers` of `MapSurface` must hold the same bytes as before.

### Steps

1. **Measure.** In your scratchpad, write a console program that references `AgentWars.Presentation`. For `global`, `western_europe` and `eastern_europe`, it prints the time of each step in the table under Facts, and the SHA-256 of the three arrays. Run it twice in Debug before any change, and keep the second run's numbers and the hashes.
2. **Optimize Debug builds.** Add `<Optimize>true</Optimize>`, with a short comment, to `AgentWars.Core.csproj` and `AgentWars.Presentation.csproj`. A developer who wants to step through the code builds with `-p:Optimize=false`. Measure again.
3. **Try at most two more changes,** in this order, each measured alone in Release:
   - **Heights:** longitude depends only on the column, and latitude only on the row. Work both out once per column and per row instead of once per texel. Use the same expressions as `SurfaceFrame.LatLngAt`, so the bytes stay equal.
   - **Border distances:** in `BorderDistanceGrid.DistanceTo`, work out what doesn't depend on the texel once per cell.
4. Keep a change only if all nine hashes equal those of the first run and the global build gets at least 10% faster. Otherwise undo it.
5. Stop there. Don't cache surfaces on disk, don't change the resolution, and don't touch `GameMapLoader`.
6. Record the times in `doc/architecture-v1.md` (The Loading Thread, and Measured Frame Times): before and after, in Debug and Release.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Surface"
```

Report the tables of times and the hashes before and after. If the hashes differ, say so and leave the code as it was.

### Commit

`Build the terrain faster without changing what is drawn`

---

## Phase 5: Birth Hexes and Flag Codes in Seat Views

G3.4 changes the same types. Keep this to the lines below.

### Steps

1. In `MatchView.cs`, give `OwnUnit` two `init` properties and `SeenUnit` one:

   ```csharp
   // OwnUnit
   public HexCell? BirthCell { get; init; }
   public string? OriginCode { get; init; }

   // SeenUnit
   public string? OriginCode { get; init; }
   ```

   - `BirthCell` is `unit.Origin.StrategicCell`. The range rules in bad weather need it.
   - `OriginCode` is `unit.Origin.SubdivisionCode ?? unit.Origin.CountryCode`, which is exactly what the flag shows. **An enemy unit's birth hex, birth terrain and area name are never sent.** Say why in the property's comment: a birth hex would tell a player more than the flag does.
2. Set them in `MatchViewProjection`, where the two records are created.
3. Extend the projection's tests in `AgentWars.Core.Tests/Views`. An own unit has both values. A seen enemy has only the code, and the JSON of its `SeenUnit` doesn't contain its birth hex. Use an enemy that has moved away from its birth hex, so that the test can fail.
4. Add the three properties to the description of views in `doc/architecture-v1.md`, and to **What a view holds** in `doc/multiplayer-v1.md`, with the rule that a seat that sees a unit learns the code of its country or subdivision and never its birth hex.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Views"
dotnet test AgentWars.Host.Tests --filter "FullyQualifiedName~MessageSizeTests|FullyQualifiedName~MessageCodecTests|FullyQualifiedName~HostSessionHiddenStateTests"
```

### Commit

`Tell a seat its units' birth hexes, and the flag code of every unit it sees`

---

## Phase 6: What a Seat May Watch of a Turn

### The Types

New files in `AgentWars.Core/Turns`, one type each, all public, sealed and immutable:

```csharp
public enum PlaybackStage { Missiles, Air, Ranged, Movement, Melee }

public sealed record TurnPlayback(int TurnNumber)
{
    public ImmutableArray<PlaybackLaunch> Launches { get; init; } = [];
    public ImmutableArray<PlaybackFlight> Flights { get; init; } = [];
    public ImmutableArray<PlaybackShot> Shots { get; init; } = [];
    public ImmutableArray<PlaybackMove> Moves { get; init; } = [];
    public ImmutableArray<PlaybackLoss> Losses { get; init; } = [];
    public ImmutableArray<DieRoll> AirDice { get; init; } = [];
    public ImmutableArray<DieRoll> RangedDice { get; init; } = [];
    public ImmutableArray<DieRoll> MeleeDice { get; init; } = [];
}

public sealed record PlaybackLaunch(Owner Owner, HexCell? From, HexCell Target);
public sealed record PlaybackFlight(UnitId? Unit, Owner? Owner, HexCell? From, HexCell To, bool Returns, ImmutableArray<UnitId> Landed);
public sealed record PlaybackShot(Owner? Owner, HexCell? From, HexCell To, bool FromAir);
public sealed record PlaybackMove(UnitId Unit, Owner Owner, HexCell? From, HexCell? To, ImmutableArray<HexCell> Path);
public sealed record PlaybackLoss(PlaybackStage Stage, UnitId Unit, Owner Owner, HexCell Cell);

public sealed record SeatPlayback(SeatId Seat, TurnPlayback Playback);
```

`TurnNumber` is the turn that was resolved, so the next planning view has the number after it. Null means "hidden from this viewer".

`TurnResult` gains two `init` properties: `ImmutableArray<SeatPlayback> Playbacks`, and `TurnPlayback? FullPlayback`, which hides nothing. **Nothing goes on `TurnReport` or `MatchSeat`,** because those are saved in match files.

### Steps

1. Record what is missing today, on `CombatLedger`:
   - `Flights`, filled at the end of `AirStrikes.Strike` and where `AirDrops` adds its `AirDropRecord`. `Returns` is whether the air unit is still alive. A strike's row also keeps the index of its own attack die in `AirDice`, because that die names the striker's owner but carries only the target's hex.
   - `Shots`, filled in `RangedFire`: one row for each pair of hexes and owner that fired, sieges included, and one for each pair of hexes over which a defender that rolled return fire could reach an attacker, as `returnFireShotLinesForEngagement` in the reference's `rangedResolutionShotLines.ts` draws them. The row says whether it is return fire, and whether only air units fired (`FromAir`), because that line is dashed.
   - `UnitMoves`, filled in `TurnMovement.Resolve` by comparing each unit's cell at its start and its end. This catches marches, ferries, and cargo that moved with its carrier. Only a ferry has a path, taken from `Ferries`.
   - `EndStage(PlaybackStage stage)`, which stores how many losses there are so far. `TurnCombat.Resolve` calls it after the missiles, after the air drops, after ranged fire, after movement, and at its end. `InvalidAirBase.Remove` runs after that, in `StrategicTurn`, so a loss past the last count belongs to `Melee`.
   - These lines only read results. They draw no random number and change no state.
2. Add `AgentWars.Core/Turns/TurnPlaybacks.cs` (internal static). One method builds the playback of a seat and one the full playback. A loss belongs to the first stage whose count covers its index.
3. Apply these rules for a seat. Use `SeatPerspective` for the state before and the state after, as `CombatReports.For` does, and reuse its test for "this seat fought here" instead of copying it. *Seen* means that the hex was visible before or after the turn, or that this seat fought there. *Seen before* means that it was visible in the perspective before the turn. *Own* is judged by the owner at the time of the event. This seat's own moves, flights, attacks, launches and losses are sent whole, and so are its own dice. Its own return fire is not, because the target is the attacker's hex.

   | Part | Sent when | What is hidden |
   |---|---|---|
   | Move | At least one end is known | `From` is known only if the unit was in `Units` of the perspective before. `To` is known only if the unit is in `Units` of the perspective after, or its loss is sent and it was lost at `To`. An unknown end is null. The path is sent only when both ends are known and every hex on it is seen |
   | Flight | `To` is seen | If `From` wasn't seen before, then `From`, `Unit` and `Owner` are null. `Landed` lists only units that are in `Units` of the perspective after, or whose loss is sent |
   | Shot | `To` is seen | If `From` wasn't seen before, then `From` and `Owner` are null and `FromAir` is false. All such shots at one hex are sent as one row, so their number isn't told |
   | Return fire | `To`, the attacker's hex, was seen before, this seat's own return fire included | As for a shot |
   | Launch | `CombatReport.MissileStrikes` has it | `From` is null for another owner's launch, always |
   | Loss | It is this seat's, or the combat report names it | Nothing. Reading it from the report keeps the two in agreement |
   | Die of an air strike's attack | It is this seat's, or its flight is sent with its `From` | Nothing. The die names the owner, so a hidden striker's die isn't sent |
   | Die of ranged or return fire | Its `Cell`, which is the shooter's hex, was seen before | Nothing |
   | Any other die | Its `Cell` is seen | Nothing |

   A move's ends use the two perspectives separately, because a hex that came into sight only after the turn must not reveal who had stood there before. Fire and flights start before anybody moves, so the same reason makes their origin depend on the perspective before. `doc/multiplayer-v1.md` promises a seat never learns the ID or hex of a hidden attacker.
4. Build both in `StrategicTurn.ResolveMerged`, after the reports.
5. Add `AgentWars.Core.Tests/Turns/TurnPlaybacksTests.cs`, with the state builders that `CombatReportsTests` uses:
   - An enemy march with both ends in sight, with only its start, with only its end, and with neither.
   - An enemy ferry whose path crosses a hidden hex has no path.
   - A hidden shooter that hits this seat: the shot has no origin and no owner, its die is missing, and this seat's loss is there.
   - An enemy launch has no origin, and this seat's own has one.
   - A hidden air strike on this seat that gets home: no origin, unit or owner, and no attack die, while this seat's anti-air die is there.
   - A shooter whose hex comes into sight only after the turn stays hidden, and so does its die.
   - This seat's return fire at a hidden attacker isn't sent.
   - Losses land in the right stage, an air unit that lost its base included.
   - **The leak test:** serialize each playback above that hides something, and check that neither the hidden hex's text nor the hidden unit's ID is in it. The exception is an attacker that was shot down over a hex this seat sees, because the combat report names that loss.
   - Play several turns of a three-sided match on `western_europe` with `ScriptedPlay`. In every seat's playback, each hex in a row of another owner is visible to that seat before or after the turn, or is a hex where it fought or that it struck with a missile.
   - The full playback hides nothing.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Guardrails.Tests
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Turns|FullyQualifiedName~Combat"
```

The recorded turns among these prove that no die and no result changed.

### Commit

Two commits: `Record the flights, shots and moves of a resolved turn`, then `Describe a resolved turn for each seat without showing what it cannot see`

---

## Phase 7: The Playback Message

### Steps

1. Add `AgentWars.Host/Protocol/TurnPlayed.cs`: `public sealed record TurnPlayed(TurnPlayback Playback) : HostMessage;`, with the kind `turnPlayed`.
2. Let `HostedMatch.Resolve` hand the `TurnResult` to the session. In `HostSession.ResolveTurn`, send each seated client its `TurnPlayed` before anything else is sent for that turn, on the last turn of a match too.
3. `TurnPlayed` is queued like any other message and never replaced. A new view can still reach the client **before** the playback, because it can take the queue place of an older unsent view. Don't change `ClientConnection` for this. The receiver pairs the two by turn number (Phase 9). Say so in the comment of `TurnPlayed`.
4. Tests:
   - `MessageCodecTests`: a round trip with every kind of row, with null hexes among them.
   - `MessageSizeTests`: the playback of a late, crowded turn takes less than half of `SocketLimits.MaxLineBytes`.
   - A new `Sessions/HostSessionPlaybackTests.cs`: two human seats each get their own playback for each turn; the last turn's playback comes before `MatchEnded`; and an enemy move that one seat can't see isn't in that seat's message.
   - `ScriptedPlayer` and `TestClient` ignore the new message. Check them, and change them only if they don't.
5. Update the protocol table in `doc/architecture-v1.md`. In `doc/multiplayer-v1.md`, under **Fog of War and Views**, add what a playback holds and hides, beside **What a combat report holds**: the table of Phase 6.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Guardrails.Tests
dotnet test AgentWars.Host.Tests --filter "Category!=TwoProcess&(FullyQualifiedName~Sessions|FullyQualifiedName~Protocol)"
```

### Commit

`Send each seat the playback of its resolved turn`

---

## Phase 8: The Observer Role

### The Behavior

- An observer is a client that watches and gives no orders. It sees every side, or one seat's view.
- Observing is refused while any human seat is still playing, vacant ones included.
- The client of a knocked-out human can observe. It then gets observer views instead of its seat's view.
- While no human is playing and somebody observes, a turn resolves only after every observer has asked for it. An observer asks with the existing `ReadyRequest`, for the current turn and with empty orders, and takes it back with `UnreadyRequest`.
- A match can be created to **wait for an observer**: while no human is playing, no turn resolves until an observer is there and asks. The client's own matches use this. The console runner doesn't, so its matches run as they do today.

### Steps

1. Protocol, in new files:

   ```csharp
   public sealed record ObserveRequest(SeatId? ViewAs) : ClientMessage;   // "observe"
   public sealed record ObserverViewUpdate(MatchView View, SeatId? ViewAs, ImmutableArray<SeatStatus> Seats) : HostMessage;   // "observerView"
   ```

   Add `ObserveRefused` to `RejectionReason`. A second `ObserveRequest` changes the view at once, and keeps what the observer already asked for this turn.
2. Core: `AgentWars.Core/Views/AllSidesView.cs`, with `public static MatchView For(GameMap map, MatchState state)`. It lists every unit in `OtherUnits` with its flag code, and every controller, fortification count and damage. It has no sightings and an empty `OwnView`. The record needs a `Seat`, so it holds the first seat's ID. Its comment, and that of `ObserverViewUpdate`, say that a null `ViewAs` means every side, and that nothing may read `Seat` then.
3. Host: `AgentWars.Host/Sessions/Observers.cs` (internal sealed). It holds the observing clients, what each looks at, and the last turn each asked for. It decides nothing about seats.
4. `HostSession`:
   - The constructor takes a sixth parameter, `bool waitsForObserver = false`.
   - `CanResolve` also needs this to be true:

     ```csharp
     private bool ObserversAllow() =>
         AnyHumanPlays() || (_observers.Count == 0 ? !_waitsForObserver : _observers.AllAskedFor(_match.State.TurnNumber));
     ```

   - An `ObserveRequest` is handled before the rule that a request needs a seat. A `ReadyRequest` from an observer goes to `Observers`, with the same check for a stale turn. Any edit from one is refused with `ObserveRefused`.
   - Views go to observers as `ObserverViewUpdate`, and their clients get no `SeatViewUpdate`. After a turn an observer gets the full playback, or that of the seat it looks at. At the end it gets one `MatchEnded`, with the view it looks at, also when its client still holds a seat. The host may have put it back to every side by then, so `MatchEnded` gains two `init` properties, `bool IsObserver` and `SeatId? ViewAs`, that say whose view it is.
   - The seat in `ViewAs` must exist and still be playing, or the request is refused. If that seat is knocked out later, the observer goes back to every side before that turn's playback and view are sent, so both are those of every side.
   - A dropped client is released from `Observers` too.
   - `ClientConnection` replaces only an unsent `SeatViewUpdate`, and that stays so. An observer's views can't pile up, because no turn resolves before it asks.
   - If the file passes 600 lines, move the sending of views and playbacks to a new `SessionBroadcast.cs`.
5. Tests, in a new `Sessions/HostSessionObserverTests.cs`:
   - Observing is refused while a human plays.
   - An all-AI match that waits for an observer stays on turn 1 without one, resolves one turn per request, and waits again.
   - The view of one seat equals that seat's own view. The view of every side holds every unit.
   - A knocked-out lone human observes, and stops getting seat views.
   - In a match with two humans, a knocked-out one is refused while the other plays.
   - A dropped observer doesn't set a waiting match running.
   - The seat that an observer looks at is knocked out: the next view and playback are those of every side. The final message says whose view it holds.
   - Without the option and without observers, an all-AI match finishes by itself, as before.
   - `MessageCodecTests` covers the two new messages, and `MessageSizeTests` a late view of every side and its full playback, under the same limits as a seat's.
6. Update `doc/architecture-v1.md` (the host session and the protocol as built) and `doc/multiplayer-v1.md` (the knocked-out and observing rules).

### Verify

```powershell
dotnet build
dotnet test AgentWars.Guardrails.Tests
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Views"
dotnet test AgentWars.Host.Tests --filter "Category!=TwoProcess&(FullyQualifiedName~Sessions|FullyQualifiedName~Protocol|FullyQualifiedName~MatchRunnerTests)"
```

### Commit

Two commits: `Project a view of every side`, then `Let a client observe once no human is playing`

---

## Phase 9: Starting and Talking to a Local Match

### Steps

1. Core: `AgentWars.Core/Maps/MapSummary.cs`, and a method `ReadSummary(string packFolder, string mapId)` on `GameMapLoader`:

   ```csharp
   public sealed record MapSummary(string Id, string DisplayName, int MaxSides, ImmutableArray<HomeSummary> Homes);
   public sealed record HomeSummary(string Id, string DisplayName);
   ```

   The lobby needs these before a map is loaded. The method reads only the region's manifest, or only the strategic naming pack for the global map. Test that the summaries of `global` and `western_europe` list the same homes in the same order as the loaded maps.
2. `HostedMatch` gets a constructor that takes `ImmutableArray<SeatRequest>`, so that a seat can ask for a home. The existing one calls it. The fixed match settings stay.
3. `AgentWars.Host/Runner/LocalMatch.cs`, public. It is the client's only door into the host:

   ```csharp
   public sealed record LocalMatchRequest(ImmutableArray<SeatRequest> Seats, uint Seed, string? MatchesFolder);

   public sealed class LocalMatch : IAsyncDisposable
   {
       public static Task<LocalMatch> StartAsync(LocalMatchRequest request, GameMap map, CancellationToken cancellationToken);
       public ITransport<ClientMessage, HostMessage> Client { get; }
       public Task Running { get; }
   }
   ```

   - It refuses more than one human seat with an `ArgumentException`. The client plays one until networked multiplayer.
   - It creates the match file, the scripted commanders that `MatchRunner` uses, and a session that waits for an observer. The turn limit is `int.MaxValue`, so the match plays until someone wins.
   - It shares the caller's `GameMap` and never loads one.
   - Disposing cancels the session, waits for it, and closes the file. A failure of the session is logged once and ends the transport.
   - Move what it shares with `MatchRunner` into one internal method instead of copying it.
4. `AgentWars.Host/Clients/SeatClient.cs`, public sealed. It turns messages into updates that a screen takes one at a time:

   ```csharp
   public abstract record ClientUpdate;
   public sealed record ViewArrived(MatchView View, SeatId? Viewer, bool IsObserving, ImmutableArray<SeatStatus> Seats, TurnPlayback? Playback) : ClientUpdate;
   public sealed record MatchFinished(MatchView View, SeatId? Viewer, bool IsObserving, TurnPlayback? Playback) : ClientUpdate;
   public sealed record RequestRefused(RejectionReason Reason, string Detail) : ClientUpdate;
   public sealed record ConnectionClosed : ClientUpdate;
   ```

   - It reads on the thread pool into a queue. `TryRead(out ClientUpdate?)` never blocks. `ClaimAsync`, `ObserveAsync`, `EditAsync`, `ReadyAsync` and `UnreadyAsync` send.
   - **Pairing:** a view of a later turn than the last one delivered waits until the playback of the turn before it has arrived, and both go out together. The first view has no playback. A view of the same turn goes out at once, without one. If a newer view arrives while one waits, the newer one takes its place. `MatchEnded` always comes after its playback, so it takes the playback that is waiting, if any. `Viewer` and `IsObserving` come from the message itself, never from the last request, because the host may have changed them.
5. Tests in `AgentWars.Host.Tests`:
   - `Clients/SeatClientTests.cs`: view before playback and playback before view give the same update; the first view isn't held back; a refusal isn't held back; and the last turn's playback comes with the result.
   - `Runner/LocalMatchTests.cs`: on `western_europe`, with a `TemporaryFolder`, a human match plays three turns with empty orders; an all-AI match waits for each request; chosen homes are used, and a repeated home fails; and disposing during a turn ends cleanly.
6. Add `LocalMatch` and `SeatClient` to `doc/architecture-v1.md` (the project contents and the threading model).

### Verify

```powershell
dotnet build
dotnet test AgentWars.Guardrails.Tests
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~MapSummary"
dotnet test AgentWars.Host.Tests --filter "Category!=TwoProcess&(FullyQualifiedName~Clients|FullyQualifiedName~Runner)"
```

### Commit

`Start a match inside the client's process and pair each view with its playback`

---

## Phase 10: The Board, Read From a View

Everything here goes in `AgentWars.Presentation`, except the hex codes. Port each reference module with its test cases, and name the reference file in the type's comment.

### Steps

1. `AgentWars.Core/Maps/HexCodes.cs`, from `src/shared/hexLlmCodeAssignment.ts`: `public static FrozenDictionary<HexCell, string> For(GameMap map)`. Sort the map's hexes by the latitude of their centers from north to south, then by longitude from west to east, then by the cell's text. The code of number i is the characters i / 36 and i % 36 of `ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789`. It belongs in the core because the prompts of G3.5 need the same codes. Test it against the table under Facts.
2. `Style/SeatPalettes.cs` (from `seatPalette.ts`, with six seats) and `Style/ChromeColors.cs`, with the style guide's values.
3. `Board/SideNames.cs`: the name and number of a seat in a view, from `ShortSideName` and `Nicknames`. Unit names come from `UnitLabels.Of`.
4. `Board/BoardUnit.cs` and `Board/MapBoard.cs`. The board is what the map draws for one view:

   ```csharp
   public sealed record BoardUnit(UnitId Id, Owner Owner, HexCell Cell, int DisplayOrder)
   {
       public string? OriginCode { get; init; }
       public bool IsMercenary { get; init; }
       public UnitId? Carrier { get; init; }
   }

   public sealed class MapBoard
   {
       public static MapBoard Create(GameMap map, MatchView view, SeatId? viewer);
       public ImmutableArray<UnitStack> Stacks { get; }
       public ImmutableArray<HexMarks> Marks { get; }
       public ImmutableArray<LastSeenStack> LastSeen { get; }
       public CellLook LookOf(HexCell cell, bool selected);
   }
   ```

   - With a null viewer, nothing reads `view.Seat` or `view.Own`, and nothing is fogged.
   - **Looks** carry the controller and whether it is a home, for the reference's borders and not a tint. A hex is fogged when fog is on and it isn't visible now.
   - **Stacks** group units by hex, in the order that `doc/ux/map-surface.md` gives. A stack holds its units, the type on top, the count for the badge, and whether owners are mixed. A unit aboard a carrier is in the hex's list but has no coin of its own.
   - **Marks** hold the city, airport and seaport counts now and at the start of the match, and the fortification ticks. The number of ticks and their shape come from `fortificationTickGeometry.ts`, in `Board/FortificationTicks.cs`.
   - **LastSeen** holds the unit sightings that are no longer current.
5. `Board/MapFraming.cs`: the opening camera position that `doc/ux/map-surface.md` gives, and `unitFrameBox.ts` for watching a match.
6. Test each, with the real opening of `western_europe` where a map is needed. One test projects a global match with six seats and checks that each seat has its own color and a correct board.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Guardrails.Tests
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~HexCodes"
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Board|FullyQualifiedName~Style"
```

### Commit

`Read what the map draws from a seat's view`

---

## Phase 11: Checking Orders in the Client

The host stays the judge. The client checks first only so that a double-click can answer at once.

### Steps

1. `Orders/PlanningState.cs`: `public static MatchState From(GameMap map, MatchView view)`. The core's order checks take a `MatchState`, so this builds one that holds only what the view knows:

   | Part | Source |
   |---|---|
   | Seats | `view.Seats`, with homes from `map.Homes`. This seat's `Intel` comes from the two lists of sightings. Other seats get none |
   | Units | Own units, with `BirthCell` as their birth hex and their carrier and mercenary mark, and the seen units |
   | Control | `view.Controllers` |
   | Infrastructure | The map's printed counts for every hex, as `MatchSetup` starts a match, with those of `view.Damage` in place of the damaged ones. The checks read a missing hex as having no airport |
   | Fortified cells | A view gives only counts, so take that many of the hex's tactical cells (`HexGrid.Children`). Only the count matters to a check, and a fortified cell needs no feature |
   | Standing orders, queues, credits, turn, phase and settings | The view |
   | Seed | 0. Nothing may roll a die on this state |

   Its comment says that this is a guess for previews, and that it must never be resolved or sent.
2. Test it against the truth, in `Orders/PlanningStateTests.cs`. Use the opening of `western_europe`, the opening of `global`, and a later state in which armies have met (play turns with `ScriptedPlay` and `StrategicTurn`). For every own unit and every hex up to five hexes away, `StandingOrderAssignment.Assign` for a march (its route included), `FireRules` and `AirRules` must give the same answer, with the same text, on the true state and on the one built from that seat's view. These are the checks that the client uses, and for a seat they read only what it knows. Leave out `MoveRules`: it reads the true counts of seaports in unexplored hexes, and the client never sends an explicit move. If an answer differs, find out which fact the view lacks and report it. Don't weaken the test.
3. `Orders/OrderDrafts.cs`: an immutable set of the drafts of one turn: ranged attacks, strikes, ferries, drops and launches. A new draft replaces the unit's earlier one as `doc/ux/order-lifecycle.md` says. An air unit has at most one of strike, ferry and drop, and the newest wins, because the host refuses the whole Ready when one unit has two of them. Write that rule into the document. It can remove one, drop those of units that are gone, and turn itself into an `OrderSet`. **`Moves` stays empty there,** because marches are standing orders on the host.
4. `Orders/OrderPlanner.cs`: from the selection, the mode and a target hex, it returns the drafts or edits to make, or one refusal text. It is all or nothing for the whole selection.
   - A march is one `AssignOrderEdit` per unit. Check each with `StandingOrderAssignment.Assign` on the planning state.
   - The other modes are ferry, ranged attack, strike with its target type, air drop and launch.
   - Texts come from the core's rules. Those for mixed selections come from `doc/ux/order-lifecycle.md`.
5. `Orders/OrderRows.cs`, from `orderRowDetail.ts` and `orderTargetHexCode.ts`: the rows of the Orders tab's four groups, and the count.
6. `Orders/RangePerimeter.cs`, from `rangePerimeterModel.ts` and `rangePerimeterGeometry.ts`: the hexes in reach, and the outline around them. Take the ranges from the core.
7. Test each, with the ported cases where the reference has them. Build an air unit with infantry aboard by hand for the air drop, because no match opens with one.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Guardrails.Tests
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Orders"
```

### Commit

`Check and draft orders from a seat's view`

---

## Phase 12: Selection and the Models Behind the Panels

These are pure classes that take values and return values. None holds a node, a clock or a timer. Time is a parameter.

### Steps

1. `Selection/UnitSelection.cs`: the selected units and the operations that `doc/ux/selection-model.md` lists. It drops units that are gone when a new view arrives.
2. `Selection/MapGesture.cs`, from `mapPlanningGesture.ts`, `soleSelectableHumanUnit.ts` and `selectionUnitIdSets.ts`, with their tests: what a click, double-click, Shift-click and right-click mean. Keep its limits of 500 ms and 6 pixels.
3. `Selection/AimButton.cs`, from `selectionSupportButtonMode.ts`, and the air-drop button's rule.
4. `Panels/SelectionPanelModel.cs`, from `selectionPanelSummary.ts` and `selectionBarText.ts`: both lines, the chips, the rows with their orders, the aim buttons, the strike's target types, the reason why aiming is off, and the confirm step of Dismiss. The place's name is left out (Phase 2).
5. `Panels/StackCalloutModel.cs`: the rows in their order, which of them have a toggle, and which All controls show with and without Shift.
6. `Panels/ReadyState.cs`: like `TopBarModel`, it can't see the host's `SeatStatus` or `SeatPhase`, so it takes the same small record of its own. The button's label, its second line, whether it can be pressed, and what pressing it means. `SeatPhase` has no value for a knocked-out seat and says Planning for it, so every count leaves out the seats that the view lists as knocked out.
7. `Panels/ConsoleState.cs`: the open tab, whether the console is folded, and which tabs are disabled.
8. `Panels/TopBarModel.cs`: the chips with their status (Knocked out comes from the view, not from `SeatPhase`), the choices of View as, and the date from `GameCalendar.DateFor`. This project can't see the host's `SeatStatus`, so it takes a small record of its own, and the Godot project converts.
9. `Panels/PopupPlacement.cs`, from `anchoredPopupPlacement.ts`, with its tests.
10. `Lobby/LobbyModel.cs`: the map, from the list of `MapSummary` that it is given, the rows from two sides to the map's maximum, a home per row with no repeats, adding and removing a side, randomize, Observe only, and the caption. A map with fewer sides drops the last rows. It takes the random picker as a `Func<int, int>`. Its result is the list of `SeatRequest` for `LocalMatch`, with the human first, or all AI.
11. Test the ported cases and, for each model, every state that its document lists.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Guardrails.Tests
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Selection|FullyQualifiedName~Panels|FullyQualifiedName~Lobby"
```

### Commit

Two commits: `Decide what map clicks select`, then `Describe the panels, the console and the new-game screen`

---

## Phase 13: The Playback Timeline

### Steps

1. `Playback/PlaybackPhase.cs`, from `resolutionPlaybackPhase.ts` and `resolutionPlaybackTiming.ts`: the stages in order, each 1,500 ms, with no time for a stage that has nothing to show. Leave out sight cues. The missiles come first; take what they show from the reference's `resolution-playback.md`.
2. `Playback/DiceChips.cs`, from `combatDiceChips.ts`, with its tests. Rows follow seat order, with the viewer's seat first and Neutral last.
3. `Playback/PlaybackScript.cs`: built once from the board before, the board after and the `TurnPlayback`. It gives the total time, dice included, and for a given time a `PlaybackMoment`: the units to draw with their position and opacity, the flights, shots and launches with their progress, the marked hexes, and the dice chips with their opacity.
4. Rules for units:
   - A unit that moves stands at its start until the movement stage.
   - A unit that is lost stands until the casualty time of its stage ends. One that isn't on the board before, such as an attacker from the fog, is never drawn. Only its hex is marked.
   - A unit on a flight is drawn by the flight until it is home again. Infantry that lands (`Landed`) stands on the target from the end of the air stage. Infantry lost with its carrier isn't drawn landing.
   - A unit that was built or hired this turn appears after the last stage. An own unit that is gone without a loss (it deserted) goes then too, and a unit whose owner changed (a knockout or a hire) keeps its old color until then.
   - A move with no known start: the unit fades in at its end during movement. A move with no known end: it fades out at its start. Neither glides, so nothing hints at a direction.
   - A shot or flight with no known origin draws no line. Only its target hex is marked.
   - Another side's unit that comes into or goes out of sight without a move or a loss, because the fog changed, switches when movement ends.
   - A row may name a unit or hex that neither board holds. Skip what can't be drawn, and never throw.
5. `Playback/HeldOrders.cs`, from `ordersHeldForPlayback.ts`: the orders of units that arrived this turn stay drawn until movement ends.
6. Test the ported cases, each rule above, and one script of a real turn on `western_europe`. At time 0 it shows the board before, and at its end the board after.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Guardrails.Tests
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Playback"
```

### Commit

`Lay out a resolved turn on a timeline`

---

## Phase 14: The Client Starts a Match

After this phase the program opens on the new-game screen, loads a map, and shows a real match's opening. Nothing can be ordered yet.

### Structure

| File in `AgentWars.Godot` | Job |
|---|---|
| `Main.cs` | Chooses between the map proof and the game from the launch options. `Main.tscn` holds a `MapView` today, so take it out and let `Main` add `MapView.tscn` or `GameClient`. Its line `Agent Wars client ready with AgentWars.Host` stays, because `tools/check_scene.py` reads it |
| `Play/GameClient.cs` | Switches between the new-game screen, loading and a match |
| `Play/MatchSession.cs` | Owns `LocalMatch` and `SeatClient`, reads updates in `_Process`, and sends requests. It knows no widgets |
| `Play/MatchMap.cs` | The terrain, the camera and the layers of a match |
| `Chrome/ChromeTheme.cs` | One Godot `Theme` from `ChromeColors` |
| `Chrome/LobbyScreen.cs`, `Chrome/LoadingScreen.cs` | The two screens |
| `Terrain/UnitLayer.cs`, `Terrain/MarkLayer.cs` | Coins and hex marks from a `MapBoard` |

### Steps

1. `MapLaunchOptions`: add `match=<map>`, `sides=<number>`, `observe=on|off`, `seed=<number>` and `matches=<folder>`, with tests.
   - With no options, or only `sides`, `observe`, `seed` or `matches`, the client opens on the new-game screen.
   - `match=` starts that match without a click and takes the first free homes. `sides` is 2 when it is left out, and a number that the map doesn't take is reported as a problem. It works with `screenshot`, `view`, `look`, `turn` and `relief`.
   - `map=` and the other older options open the map proof, as today. `match=` together with `map=`, `select=`, `battle=` or `busy=` is reported as a problem.
2. Split `MapScene` and `MapLoader` so that a match can share the terrain, picking, cell looks and trees. The sample coins and the sample route move to a class that only the map proof uses. Take a screenshot of the proof before and after. The two must look the same.
3. Let `CellLookLayer` update its colors as well as its flags, because territory changes during a match.
4. Build the loading screen: the map's name, the step (map data, terrain, starting the match), an indicator that keeps moving, and Cancel, which goes back to the new-game screen with its choices kept. The loader writes its step to a volatile field that `_Process` reads. Cancel must free what was loaded, the way `MapLoader` already does when its scene closes. An error shows one sentence and a Back button.
5. The order of a start: load the `GameMap` once, build the surface, start `LocalMatch` with that same `GameMap`, claim the seat or observe, and show the map when the first view arrives.
6. `UnitLayer`: coins in seat colors with a raised rim, two overlapping coins for a stack of two or more, the count badge, the type's symbol on top (mirrored for AI seats and Neutral and not for human seats, from `SeatSummary.Kind`; see `doc/ux/map-surface.md`), and the last-seen markers. Copy the six symbols from `static/units/` of the reference to `Assets/Units/`. They are the reference's own work, and its notices file lists no other source for them. Check that again, and say so in your report. Share one mesh per shape and one material per color, and reuse nodes between views.
7. `MarkLayer`: city, airport and seaport marks, rubble and fortification ticks, lying on the ground as `RouteLayer` does, in one mesh per kind and terrain column.
8. Units move, so a tree must never stand where a coin could be. Pass every forest hex to `TreeLayer` as occupied, so that each keeps its middle free.
9. Leaving a match or closing the window disposes `MatchSession` without freezing the window, and nothing writes to the engine's log after it has gone.
10. Build `LobbyScreen` from `LobbyModel`: board 2's layout, without its invitation and chat parts, and without controls for anything that isn't built yet. List only the maps whose packs are there, elevation included: `tools/export_client.py` copies two maps by default, and none with `--maps none`. A worker reads the summaries, because there can be 24 zips. With no map at all the screen says so in one sentence, and logs no error, because the export's start check fails on one.
11. With `match=`, `screenshot=` waits until the first view is drawn.
12. Add the new options and how to start a match to `AGENTS.md`.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Guardrails.Tests
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~MapLaunchOptionsTests|FullyQualifiedName~Lobby"
& $env:GODOT_PATH --headless --path AgentWars.Godot --import
& $env:GODOT_PATH --path AgentWars.Godot -- match=western_europe sides=3 seed=1 matches=$SCRATCH/matches screenshot=$SCRATCH/start.png
& $env:GODOT_PATH --path AgentWars.Godot -- match=global sides=6 seed=1 matches=$SCRATCH/matches screenshot=$SCRATCH/start6.png
& $env:GODOT_PATH --path AgentWars.Godot -- map=western_europe screenshot=$SCRATCH/proof.png
```

Also open the program with no options, start a match from the new-game screen, and cancel one load. Compare with boards 2 and 3. Report how long each map took from its start to its first view.

### Commit

Three commits: `Share the 3D terrain between the map proof and a match`, `Draw units and hex marks from a seat's view`, then `Open on the new-game screen and start a match`

---

## Phase 15: Top Bar, Console and Ready

After this phase a match can be played from turn to turn, without orders.

### Steps

1. Build `Chrome/TopBar.cs`, `Chrome/SeatBadge.cs` (the numbered seat flag) and `Chrome/ConsoleFrame.cs` from their models. The console docks on the right with its rail and starts folded. Check that clicks still pick the hex under the pointer with the console open and folded.
2. Build `Chrome/ReadyButton.cs` with its four states. Its time updates once a second.
3. Ready sends the drafts, which are empty for now. Un-ready takes it back. While this seat is Ready, nothing can be edited, because the host refuses it.
4. Build `Chrome/MapToast.cs` for errors, as `doc/ux/notifications-and-feedback.md` says. A `RequestRefused` shows its text there.
5. A new view updates the board at once. Its playback is ignored until Phase 18.
6. Interface clicks must not reach the map. Panels stop mouse input, and the camera rig must read only input that no panel took.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Guardrails.Tests
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Panels"
& $env:GODOT_PATH --headless --path AgentWars.Godot --import
```

Play ten turns on Western Europe with only Ready. Watch territory and units change, and fold the console. Scripted commanders answer within milliseconds, so a turn resolves as soon as you press Ready. Expect not to see Un-ready or the AI wait here: the tests of `ReadyState` and the host cover them, and your report says so. Compare with boards 3 and 7.

### Commit

`Play a match turn by turn from the console`

---

## Phase 16: Selection, Stack Callout and Selection Panel

### Steps

1. `CameraRig`: report presses, double-clicks and right-clicks with their time and modifier keys, and add the camera keys that `doc/ux/input-map.md` lists. It decides nothing about selection. If it passes 600 lines, move the key handling to its own file.
2. `Play/MapInput.cs` passes presses to `MapGesture` and applies the answer. A click on a coin counts as a click on the coin's hex: test the ray against the coins first, then the ground, because coins hover.
3. Draw the gold ring on the ground under selected stacks.
4. Build `Chrome/PopupLayer.cs`: one shared layer for popups, with the Escape order and closing on a press outside.
5. Build `Chrome/StackCallout.cs` and `Chrome/SelectionPanel.cs` from their models, and `Chrome/OriginFlag.cs`, which shows one `FlagBox` of the flag picture. Include the panel's two sizes, its slide, its resize grip, and Dismiss with Cancel and Confirm (`DismissMercenaryEdit`).

### Verify

```powershell
dotnet build
dotnet test AgentWars.Guardrails.Tests
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Selection|FullyQualifiedName~Panels"
& $env:GODOT_PATH --headless --path AgentWars.Godot --import
```

Then go through **Inputs and Responses** and **Invariants** of `selection-model.md`, `stack-callout.md` and `selection-panel.md` in the running client. Report one table row per requirement: works, not built yet and in which milestone, or not tried. Check the flags of own and enemy units on a regional map.

### Commit

Two commits: `Select units on the map and list a hex's units`, then `Show the selected units in their panel`

---

## Phase 17: Order Modes

### Steps

1. `Play/OrderInput.cs` joins the gestures, the aim buttons, `OrderPlanner`, `OrderDrafts` and `MatchSession`. It builds the planning state once per view, not per pointer move.
2. Connect every mode: march, ferry, ranged attack, strike with its list of target types, air drop and launch. A queued targeted order clears the selection. A refusal shows the toast, and keeps both the aim and the selection.
3. `Terrain/OrderLayer.cs`: the lines of a match, built with `RouteLine`. Share code with `RouteLayer` instead of copying it.

   | Line | Look |
   |---|---|
   | March | Seat color with a white casing. Solid to where this turn ends, dashed beyond (`StandingOrder.TurnEnds`) |
   | Ferry | Seat color with a white casing, along its airports |
   | Ranged attack, strike, launch | Crimson with an arrowhead. Solid, dashed, and dotted |
   | Reach while aiming | A crimson outline with moving dashes |

   A shader draws the dashes from the length along the line, so the moving outline never needs a new mesh. Take line widths from the reference's `map-overlays.md`. Lines take no clicks.
4. With units selected and no aim, hovering shows the route that a double-click would order. Work it out only when the pointer enters another hex.
5. Build `Chrome/OrdersTab.cs` from `OrderRows`: the four groups, a row that selects its unit, and a cancel button. Cancelling a march sends `CancelOrderEdit`.
6. Ready sends the `OrderSet` of the drafts. A resolved turn clears them. After Un-ready or a refusal they are still there.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Guardrails.Tests
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Orders|FullyQualifiedName~Selection"
& $env:GODOT_PATH --headless --path AgentWars.Godot --import
```

In the client, with a fixed seed on Western Europe: march a group for several turns, ferry an air unit, fire with armor, plan a strike, and try a mixed selection and a target out of reach. Check a march across 180° on a map that crosses it. An air drop needs infantry aboard, and this client has no control that loads a unit, so only tests cover it. If no missile is ready in a reasonable time, the same holds for a launch. Say so in your report. Go through `order-lifecycle.md` and `map-overlays.md` with the same table as in Phase 16.

### Commit

Two commits: `Draw orders and their reach on the map`, then `Give every kind of order from the map and list them in the console`

---

## Phase 18: Playback on the Map

### Steps

1. `Play/PlaybackRunner.cs`: when an update has a playback with something to show, build a `PlaybackScript`, advance it in `_Process`, and hand each moment to the layers. The new view is shown when it ends. Updates that arrive meanwhile wait in order. When the viewer of the new view differs from that of the board on the screen, such as after a watched seat's knockout, show the new view at once without playback.
2. `UnitLayer` draws moving and fading coins. A moving coin follows the ground at its usual height. The materials for fading are made once, before playback starts.
3. `Terrain/PlaybackLayer.cs`: flights, shots and launches, and the marks of combat (`#F5C400`) and loss (`#E53935`). Build its meshes at the start of a playback, and change only transforms and opacity while it runs.
4. `Chrome/DiceChipLayer.cs`: chips that follow their hex on the screen, stay inside the map, and take no input.
5. During playback the camera works, a right-click clears the selection, the selection panel can be closed, and no order can be given. Ready reads "Ready" and is disabled.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Guardrails.Tests
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Playback"
& $env:GODOT_PATH --headless --path AgentWars.Godot --import
```

Play until two sides fight. Take screenshots during movement, ranged fire, and melee with dice. Find an enemy that comes out of the fog and one that goes into it, and compare them with `resolution-playback.md`. Check that a turn in which nothing happens goes straight to planning.

### Commit

`Play back each resolved turn on the map`

---

## Phase 19: Minimap and Settings

### Steps

1. `AgentWars.Presentation/Board/MinimapPainter.cs`: the colors of a small picture of the whole map from straight above, from the surface's cell numbers and heights, with simple shading from the heights. It draws no territory, fog or units, as in the reference. Test it on a small surface. Repaint on the thread pool when a view changes territory or fog. The painter returns plain bytes and creates no `Image`, because an engine image made on a worker must go through the engine gate. The main thread makes the texture from them.
2. `Chrome/MinimapPanel.cs`, from `doc/ux/minimap.md`: at the map's top left, 280 by 200 px, the picture, the outline of what the camera shows (`CameraFootprint.Corners`), and the collapse button. Where the outline crosses the map's edge on the global map, cut it and draw both parts.
3. `Chrome/SettingsDialog.cs`: the content of the This computer tab, with only Relief exaggeration (Off, Default, High). The Match tab comes in G4.2 (`doc/ux-specification.md`, Settings). It applies at once to the terrain, coins, marks and lines. `Play/ClientSettings.cs` keeps the choice in `user://settings.cfg`. A missing or damaged file gives Default and one logged line.
4. `relief=` on the command line wins over the saved choice and isn't saved.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Guardrails.Tests
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Minimap"
& $env:GODOT_PATH --headless --path AgentWars.Godot --import
```

Turn and pan across 180° on the global map with the minimap open. Switch the relief three ways with orders drawn and units selected. Restart, and check that the choice stayed. Note the saved choice first, and set it back at the end through the dialog. Compare with the Electron build, and with the boards only for what it lacks.

### Commit

`Add the minimap and the relief setting`

---

## Phase 20: Observe, Knocked Out and the End

### Steps

1. Observe: View as in the top bar sends an `ObserveRequest`. The button reads "Ready" and asks for the turn. The footer's checkbox does the same by itself once every commander is ready and playback is over. It starts unticked. When it is ticked, the camera frames the visible units once per turn (`MapFraming`).
2. Selection, orders and the Orders tab are off while observing.
3. `Chrome/KnockedOutDialog.cs` opens after the turn's playback, with the text of `modes-and-transitions.md`. "Watch the rest" observes every side with the checkbox ticked. "Leave" ends the match and returns to the new-game screen. The host waits meanwhile, because the match waits for an observer.
4. `Chrome/MatchOverDialog.cs` opens after the last playback: the winner with its numbered seat flag, or that no side won, and New game. If this seat is knocked out in the turn that ends the match, only this dialog shows.
5. Every way back to the new-game screen frees the match and the terrain. Start three matches in one run, and check that memory doesn't grow with each one.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Guardrails.Tests
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Panels"
dotnet test AgentWars.Host.Tests --filter "FullyQualifiedName~HostSessionObserverTests"
& $env:GODOT_PATH --headless --path AgentWars.Godot --import
```

Watch an all-AI match (`match=western_europe sides=4 observe=on`), first turn by turn and then by itself, and switch View as during planning. For the two dialogs, let such a match run to its end, and as a human press Ready without orders until you are knocked out. Scripted commanders may take very long. If neither happens within 150 turns, say which dialog you could not see in a real match.

### Commit

`Watch matches, and finish them`

---

## Phase 21: Clean Up and Finish the Documents

### Steps

1. Delete `MapTestPanel.cs` and its `.uid`, `TestPlaces.cs` if nothing else uses it, and what only they used in `MapView.cs`. All launch options of the map proof keep working.
2. Let `measure=` work with `match=` too, so that a real match can be measured. Run it on the global map with six sides and on Western Europe. The targets are a 99th percentile of at most 16.7 ms, and no frame above 100 ms. If one is missed, hide the layers one at a time to find the most expensive, then fix it or report it.
3. Documents:
   - `README.md`, `AGENTS.md` (The Project, Running the Map, and a new section on playing a match, with its options) and `doc/README.md`: what works now.
   - `doc/architecture-v1.md`: the client's structure, its threads, its layers, and the new measurements.
   - `doc/devleopment-plan-godot-v2.md`: G4.1's outcome, and what is left over.
   - `doc/ux/`: check **Known Deviations** of each element against what was built, and fill in **Code Entry Points**.
   - `doc/agent-effectiveness.md`: every row of the table.
4. Search `doc/`, `README.md` and `AGENTS.md` for `test panel`, `temporary panel`, `made-up` and `does not use them yet`, and correct what is no longer true.

### Verify

```powershell
dotnet build
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Map"
dotnet test AgentWars.Guardrails.Tests
& $env:GODOT_PATH --headless --path AgentWars.Godot --import
```

Take one screenshot of the map proof and one of a match.

### Commit

Two commits: `Remove the map proof's test panel and measure a real match`, then `Describe the playable client in the documents`

### What to Tell the User

End the report with a short list of what to try: start a solo match and an Observe match, give each kind of order, watch a turn with fighting, switch the relief, and judge the new-game screen, the purple and gold seats, and the length of playback. Give the start command and the load times.

---

## Risks

| Risk | What to do |
|---|---|
| G3.4 changes the same views, combat code or protocol | Merged. See **Working Beside G3.4** |
| The playback shows something hidden | The leak tests in Phase 6 search the sent text for hidden hexes and units, and check every seat's playback of a scripted match. Add a case for each new kind of row |
| Recording the playback changes a result | It draws no random number, and the recorded turns in Phase 6 fail if it does |
| The client's check and the host's answer differ | Phase 11 compares them on real states. The host's answer always wins and shows in the toast |
| Many coins, lines or chips cost frames | Meshes and materials are shared and built once per view. Phase 21 measures a real match |
| The terrain build gets no faster | Optimized code was about three and a half times as fast in a trial. Anything more is optional, and nothing waits for it |
| The country flags have no license file upstream | The notices say so. `doc/licensing-and-data-v1.md` already lists it as a known weak spot that carries over from the reference |

## Done When

1. The client opens on the new-game screen and starts a solo or an all-AI match on any map whose packs are installed, which is all 24 in a clone.
2. A human can give every kind of order that the client offers, which leaves out loading and boarding, take Ready back, and play until someone wins.
3. Each turn plays back with every stage and its dice, and no message holds a hex that its seat could not see.
4. An all-AI match, and the rest of a match after a knockout, can be watched one turn at a time or by itself.
5. Every unit in the callout and the panel shows its origin flag, and the notices check covers both flag sets.
6. The terrain build's times before and after are recorded, and its output is unchanged.
7. The documents in `doc/` describe what was built, and the development plan shows what moved.
