# Execution Plan: A README and How-to-Play Guide Comparable to the Reference

## Goal

Give the port a top-level `README.md` and a `doc/how-to-play.md` that compare with the reference's (`v3.10.3:README.md` and `v3.10.3:doc/how-to-play.md`) in scope and kind: the same kinds of sections, tables and pictures, written for the port and showing the port.

In place of the reference's "How It Was Built" and "Time and Tokens", the README tells the story of the port with narrative text and charts: time and tokens by milestone, by stage and by domain, tokens by kind and model, and a timeline of the milestone windows.

Every picture is made by tools in this repository, from scratch profiles and scripted commanders, so anyone can make them again.

## Ground Rules for the Agent Who Runs This Plan

Read these before any phase. They are binding.

- **Read the decisions log first:** `.spec/2026-12-23-feature-doc-parity-1-decisions.md`. User rows are binding. Agent rows are earlier agents' calls: follow them unless they are wrong, and log a reversal as a new row.
- **Read the repository's rules:** `CLAUDE.md`, `AGENTS.md` and every file in `.cursor/rules/`. These matter most here:
  - Rule 09: files stay under 600 lines, never over 1000.
  - Rule 10: argument limits.
  - Rule 12: milestone names such as G3.7 may appear in `doc/` and `README.md` only. They never appear in code, comments, tests or configuration. Phase labels from this plan appear nowhere in version control.
  - Rule 14: naming.
  - Rule 15: secrets and personal data.
  - Rule 16: Markdown structure.
  - Rule 17: Godot C#.
  - Rule 04: orienting comments. Every new class and public method gets the Purpose / When to use / Expected outcome / Exceptions remarks that existing code uses. Copy the style of `AgentWars.Presentation/Map/LaunchPanels.cs`.
- **Privacy.** The README goes public.
  - Never commit or print a prompt, a reply, a message, a transcript path, a machine path, a key, an email, or a recorded match.
  - Never use the user's own match files or recordings, or the MCP Godot servers, which run on the real profile.
  - Every Godot run sets `APPDATA` and `LOCALAPPDATA` to fresh scratch folders. Never set a model key and never pass `models=`.
  - The only things that leave the transcripts are per-branch numbers.
- **Scratch.** Every temporary file goes in your scratchpad, or in a new folder under the system temp folder. Never put one in the repository.
- **Testing policy.** Run targeted tests only:
  - the tests of the code you changed;
  - `dotnet build` with no warnings;
  - the guardrail tests when you add files.

  No full suite, no smoke or end-to-end tests. Running the Godot client to make pictures is the work itself, not a test. A later stage runs every suite.
- **Godot files.** Every new `.cs` under `AgentWars.Godot` needs its `.cs.uid`. After adding files:
  - run `dotnet build`, then the import with scratch `APPDATA` and `LOCALAPPDATA`: `& $env:GODOT_PATH --headless --path AgentWars.Godot --import`;
  - keep the new `.cs.uid` files;
  - undo Godot's rewrites with `git checkout -- AgentWars.Godot/Assets`.
- **Host build lock.** If `AgentWars.Host.Tests` fails to build with MSB3021, build it with `-p:BaseOutputPath=bin/alt/`.
- **Line endings.** No tracked text file may be stored with CR line endings.
- **Commits.** Each phase ends at a committable state. Commit only when your run's permission allows it, and follow the commit and decisions instructions your run gives you.
- **Decisions.** When you read a requirement one way, choose between options this plan leaves open, or depart from it, append a row to the decisions log before you report.
- **When a phase can't be finished as written,** stop at a clean point and report. Never fake data or pictures.

## Facts Verified While Planning

Recheck any fact you rely on, and log a decision if one has changed.

- **The port's documents.**
  - `README.md` is 97 lines: Install, Models and Keys, How to Play, Preview, Play With Friends, Reporting and Building, and License.
  - Its links are absolute GitHub URLs because `tools/release_package.py` copies `README.md` into every download.
  - `doc/how-to-play.md` is 687 lines. It already follows the reference's guide section by section, but it has no pictures. Its **About This Guide** section lists every missing picture.
  - The link to the guide is fixed by `AgentWars.Presentation/Panels/HowToPlayGuide.cs` and its test. Keep the file's path and its existing headings, so in-game links keep working.
- **The reference's README** (362 lines) has these sections, in order:
  - the intro and nav line, and a video opener;
  - Why This Exists;
  - Why I'm Sharing This, with Where We Go From Here;
  - Play It, with Getting Started (four steps with pictures), Notes, and See the Prompts;
  - What's Inside, with a picture, a bullet list, and Hex Scales, Where the Data Comes From, How the Economy Works and The Opponent's Tools, each with a table;
  - How It Was Built, with Time and Tokens and three charts;
  - Architecture, with the turn-loop drawing;
  - Build from Source, with Terrain Data;
  - Status, with Releases After 2.5.0;
  - License.
- **Reference pictures.** They live in `doc/media/` (66 files, 12 MB at the tag). The README and guide use about 55 of them. Sizes are in the shot table below and come from the tag's files.
  - Most reference shots were taken by hand from a shot list (`v3.10.3:.spec/completed/2026-10/2026-10-15-ui-facelift-release-shot-list.md`).
  - Only the unit tokens came from a script (`v3.10.3:scripts/doc-shots/doc-shots-tokens.cjs`), as 48 by 48 PNGs with transparent backgrounds.
  - The three charts are 2000 px wide PNGs of horizontal paired bars, each bar a share of its own total, with a caption under each.
- **Transcripts.** The Claude Code transcripts live under the user's `.claude/projects` folder: two folders for this repository (the main checkout and the map worktree), and one for the reference clone.
  - Each line is JSON. A model call carries `message.usage` with `input_tokens`, `output_tokens`, `cache_creation_input_tokens` and `cache_read_input_tokens`, plus `message.model`, `message.id`, `requestId`, `timestamp` (UTC ISO) and `gitBranch`.
  - Streaming repeats a call, so dedupe on (`message.id`, `requestId`). Checked on December 23: no repeated key carries a different usage.
  - Sum only the four top-level integers. `usage.cache_creation` is an object that repeats the cache writes, and `usage.iterations` repeats the totals, so neither is added.
  - Only `assistant` lines carry `message.usage`. Other line kinds (`user`, `attachment`, `api-request` and more) still carry `timestamp` and `gitBranch`.
  - Subagent transcripts are `.jsonl` files in subfolders, so walk folders recursively.
  - The two port folders hold 53,362 deduplicated calls up to December 24 UTC, 10.21 billion tokens in all (about 95% cache reads). Models: Sonnet 5.5, Opus 5.5, a few Haiku 5.5, and seven `<synthetic>` calls with no tokens, which the by-model figures leave out.
  - Calls tagged `main`, `master`, `HEAD` or no branch come to about 13.3 million tokens.
  - The reference folder holds December work on its own releases (v3.9.0 to v3.10.2) before the port's first commit, and work after it (v3.10.3 playback enrichment for the port, and `main`): about 70 million tokens from December 12 00:47 to December 13 17:58 UTC, with idle gaps of 27.8 and 6.6 hours.
  - This feature's own branch, `feature/doc-parity-1`, already has calls and no merged PR.
- **Git.**
  - The first commit was on 2026-12-11 at 17:27:55 −07:00 (2026-12-12 00:27:55 UTC).
  - 46 PRs are merged, #1 to #47 without #37, which was closed unmerged. Only 41 of them show as "Merge pull request" commits on `main`, so take PR data from `gh`, not from merge commit subjects.
  - `gh pr list --json ...,commits` fails with GraphQL's node limit at a limit of 50 or more, so read each PR with `gh pr view`. It returns `authoredDate` for each commit. The largest PR, #36, lists 95 commits.
  - Two sessions often ran at once: for example, G3.3 (#9) and G2.3 (#10) overlapped by about 7 hours.
  - With the raw spans, planning came to 77 hours and build to 402 hours, 479 summed hours against a calendar span of 290. Overnight idle time inflated them: #45 had 10.7 hours of planning against 0.7 of build, and #36 had 79 hours of build. The gap rule in **How the Numbers Are Counted** removes that idle time.
- **Tooling.**
  - matplotlib isn't installed, and Pillow 11.3 is. Python is 3.13.
  - The PR checks install `tools/basemap_pipeline/requirements.txt` with the pipeline constraints before they run `tools/tests`, so Pillow is there for those tests.
  - The PR checks run `python -m unittest discover -s tools/tests -t . -p "test_*.py"`, so any new test in `tools/tests` must pass without matplotlib, `gh`, Godot or transcripts.
- **Client picture options that exist.**
  - `screenshot=`, `--resolution WxH` (before `--`), `match=` with `sides=`, `seed=` and `observe=`, and `ai-only-battles=`.
  - `load=` with `ai-seats=`, `recording=` with `recording-turn=`, `host=on`, `view=` and `look=`.
  - `panel=`, which opens the dialogs `settings-computer`, `settings-about`, `settings-match`, `game-options`, `commander`, `lobby-options` and `load-seats`.
  - `AgentWars.Presentation/Map/MapLaunchOptions.cs` is 558 lines and `MapLaunchOptionsTests.cs` is 552, so the new option's rules and tests go in files of their own.
  - The development screen is 1920×1080 at 100% scale with a work area 1040 px high, so a titled window can't have a 1036 px client area. `MapMeasurement` already sets a borderless window of an exact size.
  - The `panel=` code is the model for the new option: parsing and rules in `AgentWars.Presentation/Map/LaunchPanels.cs`, `LaunchPanel.cs` and `MapLaunchOptions.cs` (tests in `AgentWars.Presentation.Tests/Map/MapLaunchOptionsTests.cs`); the Godot side in `AgentWars.Godot/LaunchPanelOpener.cs` and `MapScreenshot.cs`. Only `AGENTS.md` documents `panel=`.
- **Sample inputs that need no user data.**
  - The host console's `local` mode with scripted players. They march, build, fire, strike, launch missiles, and write a Public line and a direct message every third turn.
  - `AGENT_WARS_SAMPLE_BATTLES` with `SampleBattleMatchTests` in `AgentWars.Host.Tests`, which writes battle-ready match files of Western Europe.
  - `AGENT_WARS_SAMPLE_RECORDINGS` with `SampleRecordingTests` in `AgentWars.Core.Tests`, which writes sample Electron recordings, among them a finished match. Write these into a new, empty folder each time (see `.spec/known-test-failures.md`).
- **Repository details.**
  - `.gitattributes` has no rule for `doc/media` pictures yet.
  - There is no `SECURITY.md` in the port.
  - The repository is private and has no release and no tag. The version is `0.1.0-preview.1` (`config/version` in `AgentWars.Godot/project.godot`).
  - The port asks a question before Load game… replaces a live match (`doc/ux/save-and-load.md`).
  - The host console's `local` mode has no victory-rule or turn-limit option. The new-game screen's Game Options has Most city hexes at turn limit, with a limit of 20 at the least.

## How the Numbers Are Counted

The user decided the method (decisions log). This section is the specification the tool implements.

- **Milestones.** One row per merged PR, plus one reference-support row for the transcripts of the reference clone. The file `doc/data/effort-categories.csv` maps each branch to its row's label, stage and domain (see **Categories**). Milestone labels such as `G3.7` live only in that file and in the outputs under `doc/`, never in tool code (rule 12).
- **Activity events.** Each row has a sorted list of moments:
  - every transcript entry of any kind, with a `timestamp`, whose `gitBranch` is the row's branch or one of its aliases;
  - the `authoredDate` of each of the PR's commits;
  - the PR's `mergedAt`.
- **The gap rule.** Time between two neighboring events counts only when the gap is 2 hours or less. A longer gap is idle time and counts as nothing. The limit is one named constant in the tool, `IDLE_GAP_HOURS = 2`. This departs from plain first-commit-to-merge, which counted overnight idle time as work.
- **Build time.** The counted time between the PR's first commit (its earliest `authoredDate`) and its `mergedAt`, using the events inside that window. Events before the first commit and after the merge are not used for build time.
- **Planning allowance.** The counted time between the row's earliest transcript entry and the first commit, using the events inside that window. It is zero when the first entry comes at or after the first commit.
- **Milestone hours.** Build time plus the planning allowance.
- **The reference-support row.** It has no PR. Its events are its counted transcript entries, and its time is the counted time from the first to the last of them, all as build time. Only reference-folder entries at or after the port's first commit count. Earlier December entries built the Electron game's own releases.
- **The raw spans are kept as well.** The CSV keeps `planning_span_hours` and `build_span_hours` (the plain spans with no gap rule) beside the counted hours, so a reader can compare them. The charts use only the counted hours.
- **Tokens.** Every model call, deduplicated, is summed by the branch it names.
  - The total is input + output + cache writes + cache reads, as the reference counted Cursor tokens.
  - Each kind is also kept by itself, and by model.
  - Calls on `main`, `master`, `HEAD` or no branch go to an **unattributed** row. It counts in the totals and is named in a caption, but it is not a milestone.
- **Summed hours and calendar span.** Summed hours add up every milestone's hours. The calendar span runs from the repository's first commit to the last merge in the data, with no gap rule.
  - Summed hours can still exceed the span because two sessions often worked at once, and the span holds idle nights that the hours leave out.
  - The README says what the comparison shows in one sentence, with the real numbers, and the timeline chart shows it.
- **Cut-off.** The figures cover the PRs merged when the tool runs. The cut-off is the last counted `mergedAt`: no model call or event after it counts.
- **Branches left out.** `--leave-out <branch>` (repeatable) names branches that have no merged PR yet, such as this feature's own `feature/doc-parity-1`. Their calls count in no row and in no total. The tool prints how many calls and tokens it left out, and the summary CSV records `left_out_calls` and `left_out_tokens`. The README's caption names the last PR counted and says that this documentation work is not in the figures.
- **Time zones.** The CSVs hold UTC. The README's narrative and captions give dates in the owner's local time, UTC−7, so the parity gate falls on December 19 as the documents say.

### Categories

`doc/data/effort-categories.csv` has the columns `branch,aliases,label,title,stage,domain`:

- `aliases` is a `;`-separated list of other branch names that count for the same row, such as `feaure/G4.2-console-panels-dialogs` for G4.2.
- `label` is the chart label, such as `G3.7` or `Fix`.
- `title` is a short name.

The reference-support row uses the branch value `@reference`. The tool assigns every counted entry from the reference folder to it, whatever that entry's branch says.

**Stages:**

| Stage | Rows |
|---|---|
| Groundwork | `@reference` (G0.1), #1 (G0.2), #2 (G1 UX scope), #3 (G2.1), #4 (three-step plan), #20 (plan read-through) |
| Core port | #5 (G2.2), #6 (G3.1), #7 (G3.2), #9 (G3.3), #10 (G2.3), #12 (G3.4), #14 (G3.5), #17 (G3.6), #29 (G3.7), #32 (G3.8), #35 (G3 parity gate) |
| Client and map | #8 (G2.4), #13 (G4.1), #15 (G4.5), #18 (G7.4), #19 (G4.2), #22 (G4.6), #24 (G7.1), #25 (G7.2), #26 (G4.3 charts), #27 (G4.4), #28 (G4.3 results), #31 (G5.1), #33 (G5.2), #39 (G4.3 save and load), #41 (G4.7) |
| Network play | #36 (G6.1), #42 (G6.3) |
| Release | #11 (preview plan fixes), #23 (G8.4), #30 (G8.1 client), #38 (G8.2), #40 (G8.1 host), #44 (G8.3) |
| Fixes and cleanup | #16 (map colors), #21 (selection ring), #34 (quit waits), #43 (column layout), #45 (lobby narrow window), #46 (UX gaps), #47 (reuse and sustainability) |

**Domains:**

| Domain | Rows |
|---|---|
| Foundation | `@reference`, #1, #3, #4, #5, #20 |
| Core rules | #6, #7, #9, #12, #32, #35, #38 |
| AI and messages | #10, #14, #17 |
| Map and visuals | #8, #18, #24, #25 |
| Interface | #2, #13, #15, #19, #22, #26, #27, #28, #39, #41 |
| Battles | #29, #31, #33 |
| Multiplayer | #36, #42 |
| Packaging | #11, #23, #30, #40, #44 |
| Fixes | #16, #21, #34, #43, #45, #46, #47 |

Check every number against `gh pr list --state merged`. A PR merged after this plan was written gets a row in the stage and domain that fit it best, and a decisions-log row.

## The Pictures

The user's decisions:

- Automate every picture.
- Save them as PNG at the reference's sizes, in `doc/media/`, about 30 to 40 MB in all.
- Put any shot that can't be reached on a shot list for the user: `.spec/2026-12-23-feature-doc-parity-1-shot-list.md`.

### How a Shot Is Made

1. **Inputs.** `tools/doc_shots` makes every input in a scratch folder.
   - Match files come from `dotnet run --project AgentWars.Host -- local ...` with scripted players and a fixed `--seed`. Always pass `--matches` and `--logs` with scratch folders.
   - Sample battle files and sample recordings come from the test writers named above.
   - Nothing is read from the user's folders.
2. **The client's state.** The driver starts the client once per shot:
   - with `--resolution WxH`, scratch `APPDATA` and `LOCALAPPDATA`, the launch options for that shot, `screenshot=<scratch png>` and `docshot=<name>`;
   - the new `docshot=` option puts the presentation into the named state, through the same methods that a player's input calls;
   - it waits until that state has settled for a few frames, as `LaunchPanelOpener` does;
   - it saves the full window, and writes `<screenshot>.json` beside it with the crop rectangle in window pixels.
3. **Cropping.** The driver crops the rectangle at 100% scale (no scaling), and writes `doc/media/<file>.png`.
   - A full-window shot keeps the window size, which is the reference's picture size.
   - It checks the saved size against the manifest, and fails loudly on a mismatch, as when a window is clamped by the screen.

The crop rectangle comes from the client's own controls (`GetGlobalRect()` of the named control, grown by a padding the shot names). The driver never guesses pixel coordinates, so a layout change doesn't silently cut a picture.

### What `docshot=` Is

`docshot=` is a picture tool like `panel=`:

- It only stages presentation state. It never changes a rule, and it never touches the user's real data.
- A name that clashes with the other options is a problem that is shown and ignored, as for `panel=`.
- Each name lists the context it needs (new-game screen, `match=`, `load=`, `recording=`, `host=on`, or an observed battle) in `AgentWars.Presentation`, with tests.
- `docshot=` needs `screenshot=`.
- Names are kebab-case and describe the state, such as `stack-callout-all` or `move-preview`, never a plan label.

The staging code lives in `AgentWars.Godot/DocShots/`, one file per group of shots, each under 600 lines. Each scene implements a small interface on the pattern of `LaunchPanelOpener`: `CanTry`, `TryStage`, then `CropRect`.

### The Shot Table

No picture may show a path, a profile or user folder, a machine name or a real person's name. Panels that show a path, such as the About tab's log folder or a Browse… field, stay out of the pictures or are cropped so the path doesn't show. Look for this in every picture.

File names keep the reference's names, so the documents compare one to one. A name that encodes a reference place gets a place-free name, which the table gives.

"Full" means a full window at that size; "crop" means a control crop about that size. The context column says what the driver starts. The phase agent fills in the `docshot` name and records any change in this table.

| File | Size | Kind | Used in | Context and state |
|---|---|---|---|---|
| `match-opener.png` (new, replaces the video) | 1426×773 | Full | README opener | Observed four-side Western Europe match after about 12 turns, with the camera on a front |
| `global-preview.png` | 1912×1036 | Full | README step 1, guide Map | New-game screen, Global tab, two homes picked |
| `regional-preview.png` | 1915×1037 | Full | Guide Map | New-game screen, Regional tab, Western Europe with two homes |
| `no-model-button.png` | 397×66 | Crop | README step 2 | A commander row with no model |
| `model-popover.png` | 393×346 | Crop | README step 2 | Commander dialog (`panel=commander` exists) |
| `start-game-button.png` | 412×83 | Crop | README step 3 | Start button on the new-game screen |
| `first-end-game.png` | 473×764 | Crop | README step 4 | Result panel on the new-game screen after an observed match with a 20-turn limit (see Phase 4) |
| `command-tab.png` | 393×783 | Crop | README Notes, guide Managing Commanders | Console on Command, after some turns of a loaded match |
| `ready-done-open.png` | 353×112 | Crop | README Notes | Ready control with every commander done |
| `global-fleet-crossing.png` (replaces `invading-asia-from-south-africa.png`) | 1341×773 | Full | README What's Inside | Global match, fog on, a fleet selected with a queued route across an ocean |
| `title-screen.png` (port only) | 1426×773 | Full | README Play It or guide | Title screen |
| `network-lobby.png` (port only) | 1426×773 | Full | Guide Playing With Friends | `host=on network=this-computer` lobby |
| `recording-replay.png` (port only) | 1426×773 | Full | Guide Recordings of the Electron Game | Sample recording at turn 5 |
| `stack-select-1.png` | 185×138 | Crop | Guide Selecting Units | Stack callout open, one unit picked |
| `stack-select-2.png` | 185×138 | Crop | Guide Selecting Units | Stack callout with several picked |
| `movement-planning-1.png` | 492×358 | Crop | Guide Planning a Move | Units selected, route preview to a hovered hex |
| `movement-planning-2.png` | 661×325 | Crop | Guide Planning a Move | Move ordered, with its order row in the Orders tab |
| `sealift.png` | 305×314 | Crop | Guide Sealift | Stack callout of a ship with ground units, load controls |
| `ranged-attack-1.png` | 787×294 | Crop | Guide Attacking | Unit selected, reticle on the selection panel |
| `ranged-attack-2.png` | 512×298 | Crop | Guide Attacking | Aiming at a visible target |
| `air-strike.png` | 492×332 | Crop | Guide Air Strikes | Air unit aiming, with the target-type list |
| `missile-launch.png` | 492×301 | Crop | Guide Ballistic Missiles | Missile aiming, with the launch line |
| `unit-building.png` | 254×339 | Crop | Guide Production | Build popup with a missile and Credits queued |
| `fortification-map.png` | 397×434 | Crop | Guide Fortifications | A fortified hex with its ticks |
| `hire-panel.png` | 242×305 | Crop | Guide Credits and Hiring | Build popup's Hire tab with a raise queued |
| `credits-topbar.png` | 201×51 | Crop | Guide Credits and Hiring | Credits on the top bar with upkeep |
| `token-infantry.png`, `token-armor.png`, `token-naval.png`, `token-air.png`, `token-missile.png`, `token-mercenary.png`, `token-fortification.png` | 48×48 | Transparent | Guide Units at a Glance | One coin (or the fortification mark) in a transparent viewport |
| `unit-bonuses-armored.png` (replaces `unit-bonuses-armored-mexico.png`) | 304×249 | Crop | Guide Bonuses and Weather | Hex tip of an armor unit with its bonuses |
| `unit-origin.png` (replaces `unit-origin-saskatchewan.png`) | 273×255 | Crop | Guide Bonuses and Weather | Hex tip of an infantry unit with its origin |
| `messages-whole-screen.png` | 1915×1036 | Full | Guide Talking to Commanders | Loaded match with the chat panel open and a strategy toast |
| `messages-typing.png` | 635×68 | Crop | Guide Sending a Message | Chat field with a side picked and fixed sample text |
| `messages-sent.png` | 634×96 | Crop | Guide Sending a Message | A draft waiting above the field |
| `messages-history.png` | 630×181 | Crop | Guide Sending a Message | History expanded, by turn |
| `message-popup.png` | 521×261 | Crop | Guide Reading Messages | Commander message toast |
| `status-popup.png` | 473×363 | Crop | Guide Reading Messages | End-of-turn update toast |
| `charts-whole-screen.png` | 1917×1030 | Full | Guide Charts | Charts dialog of an observed four-side match |
| `charts-relationship.png` | 349×326 | Crop | Guide Charts | A relationship card |
| `charts-stance-strip-w-popup.png` | 776×144 | Crop | Guide Charts | Stance strip with its hover popup |
| `charts-agreements-strip-w-popup.png` | 1055×230 | Crop | Guide Charts | Agreements strip with its hover popup |
| `charts-line-graphs-zoomed-out.png` | 1736×921 | Crop | Guide Charts | Line charts, one list open |
| `playback-whole-screen.png` | 1920×1036 | Full | Guide Replay | Playback of an earlier turn |
| `playback-expanded.png` | 454×112 | Crop | Guide Replay | Playback panel expanded |
| `playback-last-turn.png` | 452×65 | Crop | Guide Replay | Panel collapsed on the last turn |
| `save-load-menu.png` | 271×401 | Crop | Guide Saving and Loading | Game menu open |
| `load-confirm.png` | 682×194 | Crop | Guide Saving and Loading | The question that Load game… asks over a live match |
| `tactical-battle-dialog.png` | 661×282 | Crop | Guide Battles | Tactical Battles list after Ready (sample battle file) |
| `battle-beat.png` (replaces `front-page-battle-1-large.png`) | 1426×773 | Full | Guide Fighting or Ignoring | A beat of a battle with the header and force bar |
| `terrain-bonus-movement.png` | 457×474 | Crop | Guide How Battles Are Different | A battle unit's move preview through terrain it has a bonus in |
| `tactical-road-movement.png` | 256×296 | Crop | Guide Battle Terrain and Roads | Move preview along a road |
| `tactical-rail-movement.png` | 346×303 | Crop | Guide Battle Terrain and Roads | Move preview along a railway |

Reference pictures that neither reference document shows are not made: `colombia-battle-taunt`, `first-start-game`, `front-page-battle-1-small`, `front-page-battle-2-*`, `ready-done-closed` and `ready-planning-*`. The reference's `hybrid-ai-turn-loop.png` becomes a Mermaid diagram (Phase 10).

When the port lacks a state (for example, stances that scripted commanders never record), leave the picture out. Say so in the guide's **About This Guide**, and list it on the shot list with the reason. Never draw a fake.

## Phases

Each phase ends committable and verifiable, and later phases build only on earlier ones.

### Phase 1: The Effort Numbers Tool

**Build:**

- `tools/effort_stats/` as a package (`__init__.py`, `__main__.py`, and modules each under 600 lines), with a `README.md` that says what it reads, what it writes, and why it never prints text from a transcript.
- `doc/data/effort-categories.csv` with every row of **Categories** above.

**Command:**

```powershell
$numbers = gh pr list --state merged --limit 500 --json number --jq '.[].number'
$prs = foreach ($n in $numbers) { gh pr view $n --json number,title,headRefName,mergedAt,commits | ConvertFrom-Json }
ConvertTo-Json -InputObject @($prs) -Depth 6 | Out-File -Encoding utf8 <scratch>/prs.json
python -m tools.effort_stats --prs <scratch>/prs.json --transcripts <port folder> --transcripts <map worktree folder> --reference-transcripts <reference folder> --categories doc/data/effort-categories.csv --leave-out feature/doc-parity-1 --output doc/data
```

The bulk `gh pr list --json commits` query hits GraphQL's node limit, so each PR is read by itself. The tool reads `prs.json` with a UTF-8 BOM allowed. `--transcripts`, `--reference-transcripts` and `--leave-out` may be repeated. The folders are passed in, never written into code, docs or output. The `gh` calls run outside the tool, so the tool needs no network. The tool refuses a PR that lists 100 or more commits, because `gh` may have cut the list off. Give the error the PR number, and tell the user to read that PR's first commit from git.

**Outputs:**

- `doc/data/effort-by-milestone.csv`: one row per category row and one `unattributed` row. Columns: `label,title,stage,domain,pr,first_commit_utc,merged_utc,planning_start_utc,planning_span_hours,build_span_hours,planning_hours,build_hours,hours,calls,input_tokens,output_tokens,cache_write_tokens,cache_read_tokens,total_tokens`.
- `doc/data/effort-by-model.csv`: `label,model,calls,input_tokens,output_tokens,cache_write_tokens,cache_read_tokens,total_tokens`. Calls whose model is `<synthetic>` are left out of this file and counted in the totals.
- `doc/data/effort-activity.csv`: `label,start_utc,end_utc,kind`, with one row for each counted stretch of a row's time. A stretch is a run of events with no gap over the limit, and `kind` is `planning` or `build`. The timeline chart draws these stretches. The file holds times only.
- `doc/data/effort-summary.csv`: `name,value` rows such as `summed_hours`, `summed_span_hours`, `idle_gap_hours`, `calendar_start_utc`, `calendar_end_utc`, `calendar_hours`, `total_tokens`, `last_pr`, `calls`, `left_out_calls` and `left_out_tokens`.

Write numbers with `InvariantCulture`-style formatting (Python `format` with `.`), hours to two decimals, times as UTC ISO with `Z`, and `\n` line endings. Sort rows by merge time, with `@reference` first and `unattributed` last.

**Rules the code keeps:**

- Read each `.jsonl` line by line and skip bad lines. A line counts as a model call only when it has `message.usage`. Dedupe on (`message.id`, `requestId`). Sum only the four top-level integer kinds. Every line with a `timestamp` and `gitBranch` is an activity event (see **How the Numbers Are Counted**).
- A transcript folder can hold several GB, so stream each file and keep only per-branch sums, first times and the event times. Never keep line text.
- A branch that is in neither the categories, the unattributed names nor `--leave-out` is an error that names the branch and its token count, so no work is silently dropped.
- A `--leave-out` branch that has a merged PR is an error, so a finished milestone can't drop out by mistake.
- A category row with no PR and no transcript entries is an error.
- The tool prints counts only. It never prints a file path, message text or content. An error names a branch or a line number, never a path.

**Tests:** `tools/tests/test_effort_stats.py`, on made-up `.jsonl` files written to a temp folder and a made-up `prs.json`, with branch names such as `feature/alpha`, never milestone labels. Cover:

- deduplication;
- the four token kinds;
- by-model sums;
- the planning allowance, including zero when transcripts start after the first commit;
- the gap rule: a gap of exactly 2 hours counts and a longer one doesn't, in planning, in build time and in the reference row, with the raw spans kept beside them;
- the activity stretches that `effort-activity.csv` lists;
- the cut-off at the last merge, and `--leave-out` with its two errors;
- a PR with 100 commits refused;
- `<synthetic>` calls left out of the by-model file;
- nested `cache_creation` and `iterations` objects that aren't added again;
- aliases;
- the reference cut-off, and the reference row's span;
- unattributed branches;
- the unknown-branch error;
- calendar span against summed hours;
- the CSV format;
- that no output, on stdout or in a file, contains the temp folder's path or any message text from the fixtures (plant a sentinel string in the fixture content).

**Verify:**

- `python -m unittest tools.tests.test_effort_stats`.
- Run the tool for real. Check the totals against the figures above: about 10.2 billion tokens from the two port folders (a little less after the cut-off and the leave-out), about 13 million unattributed, and about 70 million in the reference row. Check that #45's planning is now small and #36's build is well under its 79-hour span. Note the counted summed hours against the 290-hour calendar span in your report.
- Search the CSVs for `Users`, `\`, `:/`, `@` (other than `@reference`) and `.jsonl`, and expect nothing.

**Documents:** add both commands to the **Commands** list in `AGENTS.md`.

### Phase 2: The Charts

**Build:**

- `tools/doc_charts/` with its own `requirements.txt` that pins `matplotlib` to an exact version.
- Install with `python -m pip install -r tools/doc_charts/requirements.txt -c tools/pipeline-constraints.txt`, so numpy and Pillow keep the versions that are pinned there. Pick a matplotlib version that works with those pins on Python 3.13, and add it to `tools/pipeline-constraints.txt` too. The PR checks never install it, so the constraint changes nothing there.
- Split the code into a pure-Python module that shapes the CSV rows into series, and a plotting module that imports matplotlib.

**Command:** `python -m tools.doc_charts --data doc/data --output doc/media`

**Charts:** 2000 px wide PNGs, `dpi` set so the type reads at README width. Copy the reference's look: horizontal paired bars (hours and tokens), each as a share of its own total, value labels at the bar ends, plain background, two colors, and no title inside the picture (the caption is in the README).

1. `hours-and-tokens-by-stage.png`.
2. `hours-and-tokens-by-domain.png`.
3. `hours-and-tokens-by-milestone.png`: absolute hours and billions of tokens per row, in merge order, labels as in `label`.
4. `tokens-by-kind-and-model.png`: for each stage, a stacked bar of the four token kinds, and beside it a stacked bar by model.
5. `milestone-timeline.png`: one lane per row on a shared time axis, drawn from `effort-activity.csv`. Each counted stretch is a segment, planning lighter and build darker, and idle gaps stay empty, so overlapping sessions and nights off both show. The axis is in the owner's local time, UTC−7. The summed hours and the calendar span go in the caption, not the picture.

**Tests:** `tools/tests/test_doc_charts.py`.

- Test the shaping module without matplotlib: shares sum to 100, rows keep the CSV order, unattributed is handled as Phase 1 says, and stretches become timeline segments in UTC−7.
- Put any plotting test under `unittest.skipUnless(matplotlib is importable)`, so the PR checks pass without it.

**Verify:**

- `python -m unittest tools.tests.test_doc_charts`.
- Install the pinned requirements into a scratch virtual environment, run the command, then open each PNG with the Read tool and check its labels and numbers against the CSVs.

**Documents:** add the commands to `AGENTS.md`, and add `doc/media/*.png binary` to `.gitattributes`.

### Phase 3: The `docshot=` Option, the Driver and the Image Check

**Presentation** (`AgentWars.Presentation/Map/`, beside `LaunchPanels.cs`):

- A `DocShot` enum and a `DocShots` catalog. For each name, the catalog holds the context it needs and whether it is transparent.
- Keep the rules out of `MapLaunchOptions.cs`, which is already 558 lines. It gains only the `DocShot` property, the `case "docshot"` lines and the call to `DocShots.Check`, as `panel=` uses `LaunchPanels`. The rules live in `AgentWars.Presentation/Map/DocShots.cs`.
- `docshot=` needs `screenshot=`. It clashes with `panel=`, `measure=`, `busy=`, `join=` and the map proof's own options `map=`, `select=` and `battle=`. `view=`, `look=`, `turn=` and `relief=` stay allowed, as they are with `match=`, because shots such as the opener aim the camera with them. Each shot also clashes with the contexts it doesn't support.
- A problem is shown and the option ignored, as for `panel=`.
- Start with three names, so the pipeline is proven end to end: `title-screen`, `new-game-global` and `start-button`.

**Godot** (`AgentWars.Godot/DocShots/`):

- An `IDocShotScene` interface and a `DocShotDirector`.
- Before staging, the director makes the window borderless at the size that `--resolution` gave, as `MapMeasurement` does, and checks that the viewport has that size. The screen's work area is 1040 px high, so a titled window can't fit the 1036 and 1037 px shots. A size that doesn't hold is a failure that names the shot.
- Hook `MapScreenshot` so that, when `DocShot` is set, it waits for `CanTry`, then `TryStage`, then a few settled frames, then saves the picture and writes the sidecar JSON. The JSON is `{"crop": [x, y, w, h], "window": [w, h]}`, or `"crop": null` for a full window.
- Write the JSON with invariant formatting.
- Keep `MapScreenshot.cs` under 600 lines: move code out rather than grow it.
- Transparent shots render their node in a `SubViewport` with `TransparentBg` and save that texture.

**Driver** (`tools/doc_shots/`):

- `shots.json`: one entry per output file, with the file, size, kind (`full`, `crop` or `transparent`), the docshot name, the inputs it needs (`western-europe-match`, `global-match`, `observed-match`, `sample-battles`, `sample-recordings` and so on), the launch options, and the padding.
- A Python package that:
  - makes the inputs once per run in `--scratch <folder>`, which is required and is refused if it is inside the repository;
  - runs `GODOT_PATH` with a new pair of `APPDATA` and `LOCALAPPDATA` folders for each shot;
  - reads the sidecar, crops with Pillow, checks the size, and writes `doc/media`;
  - checks sizes in two ways. A full-window or transparent shot must have the manifest's exact size. For a crop, the manifest's size is the reference's, a target only: the driver checks that the rectangle isn't empty and lies inside the window, and prints the size it got beside the target.
- `--only <file>[,<file>]` re-makes some shots, and `--list` prints the table.
- It exits with 1 and names the shot when Godot's output holds `ERROR` or `SCRIPT ERROR` (reuse the reading in `tools/check_scene.py` where you can), when no picture or sidecar appears, when a full or transparent size is wrong, or when a crop falls outside the window.
- A timeout of a few minutes per shot catches only a hang.
- It prints only file names, never paths under the user's profile.

**Image check:** `tools/tests/test_doc_media.py` finds every image that `README.md` and `doc/**/*.md` name:

- relative `media/...` links;
- absolute `https://github.com/michael-kitchin/agent-wars-godot/raw/main/doc/media/...` links.

It fails when one is missing. It also checks that every `shots.json` file name is unique and its size and kind are valid.

**Tests:**

- A new `AgentWars.Presentation.Tests/Map/DocShotsTests.cs` for parsing, clashes and contexts, because `MapLaunchOptionsTests.cs` is already 552 lines.
- `tools/tests/test_doc_shots.py` for manifest checks, crop math on a synthetic Pillow image, the scratch-inside-repository refusal, and the error reading of made-up Godot output. It needs no Godot.

**Verify:**

- `dotnet build` with no warnings.
- `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~MapLaunchOptions|FullyQualifiedName~DocShot"`.
- `dotnet test AgentWars.Guardrails.Tests`, after the import has written the `.cs.uid` files.
- `python -m unittest tools.tests.test_doc_shots tools.tests.test_doc_media`.
- Run the driver for the three shots, and look at them.

**Documents:**

- Add a `docshot` row to the **Running the Map** option table in `AGENTS.md`, beside `panel`.
- Add the driver and test commands to **Commands**.
- Write `tools/doc_shots/README.md`.

### Phase 4: Setup, Screen and Menu Shots

Shots: `global-preview`, `regional-preview`, `no-model-button`, `model-popover`, `start-game-button`, `ready-done-open`, `command-tab`, `match-opener`, `title-screen` (already proven), `network-lobby`, `first-end-game`, `save-load-menu` and `load-confirm`.

**Inputs:**

- The Western Europe match: `local --seats human,ai,ai,ai --map western_europe --turns 12 --seed <fixed>`, loaded with `load=`.
- The observed match for the opener: `match=western_europe sides=4 observe=on seed=<fixed>`, with the docshot letting turns pass until turn 12. Or load a four-AI `local` file, and log which.
- `first-end-game` needs a finished port match. `local` has no victory-rule or turn-limit option, so the shot starts on the new-game screen:
  1. The docshot picks Observe only, opens Game Options, and picks Most city hexes at turn limit with a limit of 20, through the controls' own handlers.
  2. It presses Start, and lets the turns pass by themselves until the match ends and the new-game screen shows its result.
  3. The crop is the result panel. If the match doesn't end within the driver's timeout, put the shot on the shot list with the reason.

**Rules for every phase from here:**

- Open each picture with the Read tool, and compare it with the reference's picture of the same name. Get that one with `git -C ../agent-wars-public show v3.10.3:doc/media/<file> > <scratch>/ref-<file>`, never into the repository. The two need not match, since the map is 3D, but they must show the same thing.
- Record in the shot table any shot whose state or size had to change.
- Put any shot you can't reach on the shot list, with the reason.

**Verify:** `dotnet build`, the Presentation tests for the new names, the guardrails when files were added, `python -m tools.doc_shots --only <this phase's files>`, and a look at each picture.

### Phase 5: Orders on the World Map

Shots: `stack-select-1`, `stack-select-2`, `movement-planning-1`, `movement-planning-2`, `sealift`, `ranged-attack-1`, `ranged-attack-2`, `air-strike`, `missile-launch` and `global-fleet-crossing`.

**How to stage them:**

- Use the Western Europe match file, or a global match file for the fleet shot, and pick units by type from the seat's view: the first coastal stack with a ship and ground units, the first air unit, the first missile.
- Never pick units by hard-coded cell IDs, unless a fixed seed makes that the only way. If so, log it.
- Drive selection, hover and aim through the methods the input handlers call: read `doc/ux/selection-model.md`, `stack-callout.md`, `order-lifecycle.md` and `selection-panel.md`, and the Godot classes they name.
- A missile needs the Advanced tech level. If the scripted match has none, use a longer match or a seed that has one, and log it.

**Verify:** as in Phase 4.

### Phase 6: Economy, Tokens and Tips

Shots: `unit-building`, `fortification-map`, `hire-panel`, `credits-topbar`, the seven `token-*`, `unit-bonuses-armored` and `unit-origin`.

- **Build popup.** Read `doc/ux/build-popup.md`.
  - To queue a missile and Credits in the build popup, the docshot may set the queue through the same request a player's click sends, since that changes only the scratch match.
- **Tokens.** Each one renders a single coin of the player's own color, with its raised symbol, from straight above, in a transparent 48×48 viewport. The mercenary coin carries its badge, and the fortification shows its edge ticks on a hex outline, as the reference's token script did.
- **Tips.** The two tips are hex tooltips (`doc/ux/hex-tooltips.md`) over an armor unit and an infantry unit whose tips show bonuses and origin.

**Verify:** as in Phase 4.

### Phase 7: Messages, Charts, Replay and Recordings

Shots: `messages-whole-screen`, `messages-typing`, `messages-sent`, `messages-history`, `message-popup`, `status-popup`, the five `charts-*`, the three `playback-*` and `recording-replay`.

- **Messages.** The scripted players' messages are fine to show, because code writes them. The draft text in `messages-typing` and `messages-sent` is a fixed, neutral sample string in the docshot code, such as `Hold the line at the river this turn.`
- **Charts.** Use an observed or loaded four-side match of at least 12 turns, so the stance and agreements strips have data. If scripted commanders record no stances or agreements, put those two shots on the shot list with that reason, and don't fake data.
- **Recordings.** Run `SampleRecordingTests` into a new, empty scratch folder.

**Verify:** as in Phase 4.

### Phase 8: Battles

Shots: `tactical-battle-dialog`, `battle-beat`, `terrain-bonus-movement`, `tactical-road-movement` and `tactical-rail-movement`.

- **Inputs.** Use the sample battle files (`AGENT_WARS_SAMPLE_BATTLES`), loaded with `load=`, with `ai-seats=` where a file has more human seats than one. Read `doc/ux/tactical-battles-list.md` and `tactical-battle-controls.md`.
- **Battle beat.** It may instead come from an observed AI-only battle (`ai-only-battles=balanced`), as the existing screenshot path does.
- **Road and rail previews.** Pick a unit and a destination cell along a road or a railway by reading the battle's cell data in the client.

**Verify:** as in Phase 4.

### Phase 9: The How-to-Play Guide's Pictures and Text

Put each picture into `doc/how-to-play.md` where the reference's guide has its own, with relative links (`media/<file>.png`) and the same table layout where the reference pairs two pictures.

- **Captions describe the port's picture,** in the guide's present voice. Keep the reference's caption pattern ("Step 1: …"), but name what this picture shows.
- **Port-only pictures.** Add the lobby picture to **Playing With Friends** and the recording picture to **Recordings of the Electron Game**.
- **Units at a Glance.** Put the token pictures in the first column.
- **About This Guide.** Rewrite it: drop "It has no pictures yet", and list only the pictures still missing, with their reasons.
- **Headings.** Keep every existing heading, so anchors and in-game links keep working.
- **Unused pictures.** Extend `test_doc_media.py` so it also fails on a file in `doc/media` that no document names. Charts count once the README uses them in Phase 10, so add the check in this phase with the chart files and `match-opener.png`, `global-fleet-crossing.png` and `title-screen.png` listed as expected for the README. Remove that list in Phase 10.
- **Voice.** Run the `no-ai-slop` scans (the user skill `no-ai-slop`: read `SKILL.md` and `references/authorVoice.md`) on the changed prose, and fix what they find.

**Verify:** `python -m unittest tools.tests.test_doc_media`, `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~HowToPlayGuide"`, the no-ai-slop scans, and Markdown headings in order (rule 16).

### Phase 10: The README

Rewrite `README.md` to match the reference's sections. Keep every fact of the current README (install steps, keys, network play, logs, saved matches, data terms), moved under the section where it fits. Keep its absolute GitHub links.

Images use absolute `https://github.com/michael-kitchin/agent-wars-godot/raw/main/doc/media/<file>.png` URLs, because the README ships in the download.

**Sections, in order:**

1. **Title, badges and intro.**
   - Badges: the `checks.yml` workflow and the license, in the reference's form with this repository's URLs. Leave the release badge out, because the port has no release yet. Put an HTML comment where it goes, saying to add it with the first release.
   - Two short intro paragraphs (what the game is, and that it is the Godot port, written by coding agents), and the nav line.
   - The opener `match-opener.png`, with an italic caption.
2. **Why This Exists** (owner's voice).
3. **Why I'm Sharing This**, with **Where We Go From Here** (owner's voice). The reference's plan, step 2, was to regenerate the game in C# and Godot, and this port is that step.
   - Draft these from repository facts only: the reference README, `doc/devleopment-plan-godot-v2.md`, `doc/parity-gate.md` and `doc/agent-effectiveness.md`.
   - Invent no feelings, events or plans that those don't support.
   - Put `<!-- Draft in the owner's voice: review before publishing. -->` above each of these sections.
4. **Play It.**
   - The current Install text, by platform.
   - **Getting Started**: four steps with `title-screen` or `global-preview`, `no-model-button`, `model-popover`, `start-game-button` and `first-end-game`.
   - **Notes**: `command-tab`, `ready-done-open`, the built-in commander, and keys.
   - **Play With Friends**: the current text.
   - **See the Prompts**: the port's prompt documents in `doc/ai-commander-prompts/` and full-detail match files. Check what the port really offers, and invent no environment variables.
5. **What's Inside.**
   - `global-fleet-crossing.png` and a bullet list.
   - **Hex Scales**, **Where the Data Comes From**, **How the Economy Works** and **The AI Commander's Tools**, each a table like the reference's.
   - Take every number, cost and source from the port: `doc/combat-rules-v4.md`, `doc/terrain-pipeline.md`, `doc/ai-tools.md`, `doc/licensing-and-data-v1.md`, `THIRD-PARTY-NOTICES.md`, and the port's code or packs where a document is silent. Never copy a reference number without checking it.
   - List in your report where each table's numbers came from.
6. **How It Was Built.**
   - Agents, rules and plans, as the reference has: `AGENTS.md`, `CLAUDE.md`, `.cursor/rules/` (count the files), `.spec/completed/`, `doc/`, and the build-feature skill.
   - A short narrative of the port, December 11 to 23 in local time: groundwork, the core port to the parity gate on December 19, the client, battles, network play, release, and the fixes after.
   - **A trail to follow**: one archived plan in `.spec/completed/` and the code it produced, as the reference has.
7. **Time and Tokens.**
   - One paragraph on the method:
     - There is no hour log.
     - Time runs from the first commit to the merge, plus the planning allowance measured from the branch's first transcript message.
     - One clause says that any gap of more than 2 hours between transcript entries, commits and the merge is left out as idle time, which departs from plain first-commit-to-merge.
     - Tokens are every Claude Code call on that branch, cache reads included.
     - The reference clone's work after the port began counts as one row.
     - Unattributed calls on `main` are named.
     - This documentation work isn't in the figures.
   - The five charts, each with an italic caption that states its main finding with numbers from the CSVs.
   - The summed hours against the calendar span, in one sentence on what the comparison shows: overlapping sessions push the hours up, and the idle nights in the span pull them down.
   - Give dates and times in the owner's local time, UTC−7, and say so once. The CSVs stay in UTC.
   - Name the last PR counted.
8. **Architecture.**
   - A Mermaid diagram of the host, the seats as peers (human client, AI commander, scripted commander), what each client is sent, and the model calls, from `doc/architecture-v1.md` and `doc/multiplayer-v1.md`.
   - A second Mermaid diagram of the AI turn loop, from `doc/hybrid-ai.md`, which replaces the reference's drawing.
   - One sentence for readers of the download, where Mermaid shows as text.
9. **Build from Source.** The `dotnet build`, test and Godot commands from `AGENTS.md`, short. Add **Map Data**: the packs, `python -m tools.generated_packs` and the pipelines' READMEs.
10. **Status.**
    - Version (read it from the project, `ClientVersion` or the release checklist), what is done, and the preview.
    - CI (what `checks.yml` runs).
    - Contributions.
    - Security: there is no `SECURITY.md`, so either point to GitHub issues for reports, or leave the item out. Don't create a policy file without the user, and log the choice.
    - **Reporting a Problem**: the current logs and saved-matches text.
11. **License.** The current text.

**Final checks:**

- Remove the README-only list from `test_doc_media.py`.
- Run the no-ai-slop scans on all new prose.
- Check that no machine path, email, key, recorded match or model text is in the README: search for `Users`, `F:`, `@` and `sk-`.

**Verify:**

- `python -m unittest tools.tests.test_doc_media`.
- `python -m unittest tools.tests.test_release_package` (the README is a required file of the download).
- Headings in order.
- Every link and anchor resolves: check the README's relative and same-file anchors with a short script in the scratchpad.

**Documents to check in the same change:**

- `doc/README.md`: add `doc/data/` and the new tools if its index lists tools or data.
- The status lines in `AGENTS.md` and `README.md`.
- `THIRD-PARTY-NOTICES.md` only if something ships, which matplotlib does not.

## Out of Scope

- A video.
- Rebalancing the map palette.
- Any rule or prompt change.
- A `SECURITY.md` policy.
- Changing the reference.
- Shipping `doc/media` in the download.
