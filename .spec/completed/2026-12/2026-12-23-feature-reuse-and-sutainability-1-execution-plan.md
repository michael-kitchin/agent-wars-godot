# Execution Plan: Consolidation and Reuse for Maintainability

This plan carries out ten refactors that a survey of the whole repository found and the user approved. Each one removes duplicated code or brings code back inside the repository's own rules, and none of them changes what the program does, what it writes, or what it shows.

Read the decisions log first: [2026-12-23-feature-reuse-and-sutainability-1-decisions.md](2026-12-23-feature-reuse-and-sutainability-1-decisions.md). Its **User** rows bind you. The **Agent** rows are the planner's calls, and the Design notes below follow them.

The phases run in the order of the table. Each one ends at a state that builds with no warnings, passes its targeted tests, and can be committed on its own. Commit only when your run's prompt allows it (rule 11).

| Phase | What it delivers | Needs |
|---|---|---|
| 1 | One set of repository paths and temporary folders for every C# test project | None |
| 2 | One text-difference helper, and shared waits, barriers and topologies in Host.Tests | 1 |
| 3 | `ProseList` and `OrdinalSuffix` in `AgentWars.Core/Text` | None |
| 4 | `Counted` in `AgentWars.Core/Text` | 3 |
| 5 | Shared option parsing in `AgentWars.Host/Runner`, and `TurnCycleParts` in its own file | None |
| 6 | Long records: the procedure, and the Presentation lobby and network records | None |
| 7 | Long records: Presentation battles, players, banners and playback | 6 |
| 8 | Long records: the rest of Presentation | 6 |
| 9 | Long records: Core prompt, briefing and campaign inputs | 6 |
| 10 | Long records: Core battle, combat, consultation and reply records | 6 |
| 11 | Long records: Host and Godot | 6 |
| 12 | Shared Python repository paths, data root, H3 cells and file hashing | None |
| 13 | Python files over 600 lines split | 12 |
| 14 | The "before" pictures, taken from the base of the branch | None |
| 15 | `FreeChildren()` for Godot nodes | 14 |
| 16 | Small Godot helpers: relief choice, task faults, console pan, coin position | 14 |
| 17 | Style factories: panel boxes, button state boxes, padded buttons | 14 |
| 18 | Label factory | 17 |
| 19 | Shared popover chrome for the commander and game options popovers | 17 |

## Before You Start

### Read These

1. `AGENTS.md` and every rule in `.cursor/rules/`. These rules bite in this plan:
   - **04:** orienting comments. Every new type and member gets a summary and Purpose, When to use, Expected outcome and Exceptions, as the code around it does. A record converted to properties gets that block on every property (see `AgentWars.Presentation/Charts/AgreementStripData.cs` for the form).
   - **06:** put a shared helper in the lowest project that needs it. Rules and text that Core and Presentation both use go in `AgentWars.Core`. Display code with no Godot types goes in `AgentWars.Presentation`. Godot code stays in `AgentWars.Godot`.
   - **09:** 600 lines is desirable and 1000 is the limit, and a class may not be spread over `partial` files to meet it. These files are at or near 600 lines, so add no net line to them: `HostSession.cs`, `CameraRig.cs`, `GameClient.cs`, `BuildHost.cs` (600), `JoinFlow.cs`, `BattleHost.cs` (599), `TurnCycle.cs` (597), `BattleMap.cs`, `BattleRunner.cs` (594), `HostedMatch.cs`, `HostedGame.cs`, `InspectionLayer.cs` (593), `MatchDatabase.cs` (592), `ClientConnection.cs`, `CoinStack.cs`, `PlayedMatch.cs`, `LobbyScreen.cs` (591), `MatchMap.cs` (588), `MapInput.cs` (585), `ConsoleFrame.cs` (583), `TerrainView.cs` (582).
   - **10:** at most 6 named parameters, never more than 10. The positional parameters of a record count. A record with more than 6 members uses `required` properties with `init` accessors.
   - **11:** no commits unless your run's prompt allows them.
   - **12:** no plan labels (phase numbers, run numbers, decision numbers) in code, `doc/`, the decisions log or commit messages.
   - **13, 14** and `doc/naming-conventions.md`; **16** for Markdown; **17** for Godot C#.
2. The design rules in `doc/architecture-v1.md`: Core, Host and Presentation never reference Godot, and every project reference stays as that document lists it.
3. `doc/parity-gate.md`. Core passed its parity gate, so every refactor of Core or Host keeps the parity, golden, prompt and replay tests green, draws no random number in a new order, and changes no iteration order.

### Rules for Every Phase

- **Behavior does not change.** A refactor that would change a string, a file, a message on the wire, a log line, a random draw, an order of iteration or a picture is wrong. When two copies of "the same" code differ in any way, keep the difference: pass it in as a parameter, or leave that copy alone and log it as a decision.
- **Verify each duplicate before you replace it.** The counts in this plan come from a survey. Read every site before you change it. A site that does something extra stays as it is, and you say so in your report.
- **Keep public names alive where tests or other projects use them**, or replace every caller in the same phase. Never leave a forwarder that nothing calls.
- **Targeted tests only.** Each phase names its checks. Build with `dotnet build` from the repository root, which builds every project including `AgentWars.Godot`, and it must report no warnings. Do not run a full test suite, end-to-end tests or smoke tests. The last stage of the build runs every suite.
- **Godot files.** Every new tracked `.cs` file under `AgentWars.Godot` needs a tracked `.cs.uid` beside it. After you add one, build, then run the Godot import with scratch `APPDATA` and `LOCALAPPDATA` to write the uid, keep the `.cs.uid`, and undo Godot's rewrites with `git checkout -- AgentWars.Godot/Assets`. When you move a Godot `.cs` file, `git mv` its `.cs.uid` with it. Check with `dotnet test AgentWars.Guardrails.Tests --filter "FullyQualifiedName~GodotScriptUid"`.
- **Every Godot run uses a scratch profile.** Set `APPDATA` and `LOCALAPPDATA` to new, empty folders under the system temp folder before any Godot run, including the import. Never use the godot-run or godot-scene MCP servers, a model, an API key or the user's own match files.
- **Line endings.** No tracked text file may hold CR line endings.
- **A locked Host.Tests executable** (MSB3021) means an outside process holds it. Build that project with `-p:BaseOutputPath=bin/alt/` and run its tests from there.
- **Log decisions.** Any judgment call that the plan leaves open goes in the decisions log as an `Agent (<model>)` row before you report.

### Documents

Only a few documents name the symbols this plan touches. Search `doc/` and `tools/*/README.md` for each symbol, file or path you move or rename, and update every hit in the same phase. Known hits:

- `tools/naming_pipeline/README.md` and `tools/terrain_pipeline/README.md` name `DEFAULT_DATA_ROOT` in `generate_hex_naming.py` and its layer constants (`COUNTRIES_SHP` and the others). Phase 12 and Phase 13 must keep those names importable from `generate_hex_naming.py`, or update both READMEs.
- `doc/ux/new-game-dialog.md` and `doc/ux/opponent-tab-commander.md` list the Godot classes behind those screens. Phase 19 adds its new helper class to both lists.
- `doc/ux/build-popup.md` and `doc/ux/reports-tab.md` list `BuildPopupTexts` and `ReportText`. Those classes stay, so nothing changes unless a class disappears.
- `doc/ui-style-guide.md` says `ChromeTheme` builds the theme. Phases 17 and 18 add a sentence there that names the new factories as the way to build a panel box, a button's state boxes and a label.

## Design Notes

### Records Over Rule 10's Limit

A scan of the product projects found 86 positional records and primary-constructor classes with 7 or more parameters: 39 in Core, 13 in Host, 31 in Presentation and 3 in Godot. 14 of them have more than 10, which breaks the hard limit. The user asked for every one of them to come down to 6 or fewer, except the ones that are serialized.

**How to convert a record.** Take `PlayerRowInput` as the example:

- `public sealed record PlayerRowInput(SeatId Seat, string Name, …, string? PlayedBy = null);` becomes `public sealed record PlayerRowInput { … }` with one property per former parameter.
- A parameter with no default becomes `public required T Name { get; init; }`.
- A parameter with a default becomes `public T Name { get; init; } = <the same default>;` and is not `required`. `ImmutableArray<T> X = default` becomes `public ImmutableArray<T> X { get; init; }`, with no initializer, because that keeps the same default value.
- Keep every property name, type, nullability and the declaration order exactly as the parameters were. The compiler-generated `Equals`, `GetHashCode` and `ToString` then stay the same.
- Move each `<param name="X">` text into the property's `<summary>`, and give the property the four remark paragraphs of rule 04. Keep the record's own comment.
- Change every construction site from `new PlayerRowInput(a, b, …)` to an object initializer, `new PlayerRowInput { Seat = a, Name = b, … }`, in product code and tests. Keep the argument expressions exactly as they were, and in the same order, so that no side effect or evaluation order changes.
- Deconstruction (`var (a, b) = row;`) and positional patterns (`row is PlayerRowInput(x, _, …)`) no longer compile. Rewrite them as property reads or property patterns (`row is { Seat: x }`).
- `with` expressions keep working and need no change.
- A `readonly record struct` keeps `readonly`, and its properties are `{ get; init; }`. A positional record struct without `readonly` has `{ get; set; }` properties, so a converted one keeps `set`.
- An attribute on a parameter (`[property: …]` or a plain parameter attribute) moves to the property. None of the records listed below has one today, but check again.
- Fix the construction sites in every project and test project that builds the record, not only the one the record lives in. A Core record is built in Host, Presentation, Godot and all four test projects.
- The property comments add lines. Before you convert a record, check the length of its file. A record in a file that would pass 600 lines moves to its own file (and, under `AgentWars.Godot`, gets its `.cs.uid`), never into a `partial` file. The record files are short today, apart from `CoinLook` in `AgentWars.Godot/Terrain/CoinStack.cs` (591 lines), which moves to `AgentWars.Godot/Terrain/CoinLook.cs`.

A primary-constructor class (`SessionRequests`, `BattleOthers`) is different, because its parameters are usually its dependencies. Give it a parameter record instead, such as `SessionRequestsParts` with `required init` properties, as `TurnCycleParts` already does for `TurnCycle`, and take that record as the one parameter.

**Which records stay as they are.** A record stays positional when any of these is true. Log each one you leave as a decision with its reason.

1. **It is serialized.** A positional record and a `required init` record read the same JSON differently. A positional parameter with a default is optional in the JSON, while a `required` property makes a missing property an error. Changing a record that a save file, a pack or the wire carries is therefore a format change, which the user ruled out. A record is serialized when any of these reaches it, directly or through a property, an element type or a subclass:
   - a message in `AgentWars.Host/Protocol` (`MessageCodec`)
   - `StoredJson`, `BattleJson`, `CommanderJson` or another `*Json` class in `AgentWars.Core/Storage`
   - `RecordPayload` and `ViewJson` in `AgentWars.Core/Storage/Records` and `AgentWars.Core/Views`
   - the `ExchangeBuilder` completion in `AgentWars.Core/Consultations`
   - a pack reader (`PackReader`, `VectorPackReader`, `PlaceNamePack`, `RoadRailReader`, `FlagAtlas`)
   - `RecentGames` in `AgentWars.Host/Clients`
   - `MapMeasurement` in `AgentWars.Godot`

   To check, grep for the record's name with `-w` across `AgentWars.Core`, `AgentWars.Host`, `AgentWars.Presentation` and `AgentWars.Godot`. For each type that holds it, repeat until you reach one of those roots or run out of holders. Write the chain you followed, or "no holder reaches a root", into your report for each record.
2. **Its body uses its parameters.** This covers a property re-declared from a parameter (`public int X { get; } = X;`), a validation call in an initializer, or a parameter used to compute another member. Converting such a record can lose the check. Leave it, unless the check moves into an `init` accessor with exactly the same exception and message, and a test covers it.
3. **You are not sure.** Leave it and log why.

These are already known to be serialized, so leave them without further checking:

- **Core views:** `MatchView`, `SeatSummary`, `BattleView`, `TurnReport`, `MissileStrikeReport`
- **Core orders:** `BeatOrders`, `AssignOrderEdit`, `HireOrder`
- **Core storage:** `MatchFileSeat`, `StoredSubUnit`, `StoredDestroyedParent`
- **Host:** `StoredGame` and every record in `AgentWars.Host/Protocol` (`CommanderStatusRow`, `LobbyGameSetup`, `LobbySeat`, `LobbyStateUpdate`, `PauseUpdate`, `SignInRequest`)
- **Presentation pack readers:** `ElevationPackJson`, `PlaceNameFeatureJson`

`SeatRow` in `AgentWars.Core/Storage/Tables/SeatsTable.cs` is read and written by hand through `RowReader` and `RowWriter`, not as JSON. Check that. If it holds, convert it like any other record, and say so in your report.

**Finding the list again.** Re-run the scan at the start of each record phase, because earlier phases may have changed constructors. This short script prints every positional record and primary-constructor class with 7 or more parameters in the product projects. Run it from the repository root and keep it outside the repository, in your scratchpad:

```python
import re, subprocess
files = subprocess.run(["git", "ls-files", "*.cs"], capture_output=True, text=True).stdout.split()
pattern = re.compile(r"\b(record(?:\s+struct|\s+class)?|class|struct)\s+(\w+)(<[^>]*>)?\s*\(", re.S)
for name in files:
    if "Tests" in name.split("/")[0] or name.startswith("learning"):
        continue
    text = open(name, encoding="utf-8").read()
    for match in pattern.finditer(text):
        start = end = match.end()
        depth = 1
        while depth and end < len(text):
            depth += text[end] in "([<{"
            depth -= text[end] in ")]>}"
            end += 1
        body = re.sub(r"//.*", "", text[start:end - 1])
        if not body.strip():
            continue
        level, count = 0, 1
        for char in body:
            level += char in "([<{"
            level -= char in ")]>}"
            count += char == "," and level == 0
        if count >= 7:
            print(f"{count}\t{match.group(2)}\t{name}:{text[:match.start()].count(chr(10)) + 1}")
```

Methods and explicit constructors with more than 6 parameters are outside this plan, and so are records in test projects.

### Shared Test Support

The user decided that shared C# test support lives in `AgentWars.Core.Tests/Support` and is compile-linked into the other test projects. `AgentWars.Presentation.Tests` already links `PackFolder.cs` and `TemporaryFolder.cs` that way, and `AgentWars.Host.Tests` links `ScriptedModelServer.cs`, `ManualTimeProvider.cs` and `StateWalker.cs`. 55 Host.Tests files already have `using AgentWars.Core.Tests.Support;`.

Helpers that need Host types cannot live in Core.Tests, because Core.Tests does not reference Host. `TestClient`, the topologies, `Waiting` and the barrier stay in `AgentWars.Host.Tests/Support`.

### Godot Pictures

The user wants before-and-after pictures to prove that the style factories (Phases 17 and 18) and the popover helpers (Phase 19) change nothing visible.

Phase 14 takes the "before" pictures from a temporary `git worktree` of the branch's merge base with `origin/main`. They therefore show the program before any change on this branch, whatever earlier phases did. They go to a folder under the system temp folder, so that later runs on this machine find them:

```powershell
$Pictures = Join-Path ([IO.Path]::GetTempPath()) 'agent-wars-reuse-pictures'
```

If a later phase finds `$Pictures/before` missing, it runs Phase 14's steps again first.

**The picture set.** Every picture is taken at 1,920 by 1,080, with `effects-off=waves,glint,markmotion,lostcoins,routeflow,warmup` to cut animation noise. `project.godot` sets no window size, so Godot's default is 1,152 by 648: pass `--resolution 1920x1080` before `--` on every run, before and after alike. Every run uses a fresh scratch `APPDATA` and `LOCALAPPDATA`, and the same flags each time.

| File | Options after `--` | Shows |
|---|---|---|
| `new-game.png` | `sides=3` | The new-game screen |
| `settings-computer.png` | `panel=settings-computer` | Settings, This computer tab |
| `settings-about.png` | `panel=settings-about` | Settings, About tab |
| `game-options.png` | `panel=game-options` | The game options popover |
| `commander.png` | `panel=commander` | The commander popover |
| `load-seats.png` | `panel=load-seats` | The load seats dialog (a `ModalDialog`) |
| `match.png` | `match=western_europe sides=3 seed=1 battles=off` | The console, top bar, chat panel and map |
| `settings-match.png` | `match=western_europe sides=3 seed=1 battles=off panel=settings-match` | Settings, Match tab |
| `lobby-options.png` | `host=on network=this-computer panel=lobby-options` | The lobby and its options dialog |
| `replay.png` | `recording=<samples>/fog-on.agentwars recording-turn=5 view=middle` | The replay panel |
| `replay-finished.png` | `recording=<samples>/finished.agentwars` | The replay result panel |

Each command also takes `screenshot=$Pictures/<set>/<file>`. Add `matches=<scratch folder>` to every `match=` and `host=on` run. The sample recordings come from `SampleRecordingTests` written into a new, empty folder (`$Pictures/samples`), as AGENTS.md describes. A second run into a folder that already holds them fails (see `.spec/known-test-failures.md`), so write them once.

**The comparison.** Keep this script outside the repository, in your scratchpad, and run it with `python -I compare.py <before> <after>`. Pillow is installed.

```python
import sys
from PIL import Image, ImageChops
before, after = (Image.open(path).convert("RGB") for path in sys.argv[1:3])
if before.size != after.size:
    sys.exit(f"sizes differ: {before.size} {after.size}")
diff = ImageChops.difference(before, after)
mask = diff.convert("L").point(lambda value: 255 if value > 16 else 0)
changed = sum(1 for value in mask.getdata() if value)
print(f"{changed} of {before.width * before.height} pixels differ; box {mask.getbbox()}")
mask.save(sys.argv[2].replace(".png", ".diff.png"))
```

Phase 14 takes `match.png`, `replay.png` and `lobby-options.png` twice and compares each pair, which gives the noise of an unchanged program. Write those noise counts into your report. A later picture passes when its changed-pixel count is within that noise, or when its diff box lies only in the map area and not on any panel, dialog or popover.

Open every failing pair, and the diff image, with the Read tool and look at them. A real difference on a panel means the helper changed a style. Fix the helper call, and never adjust the before picture.

Some changed dialogs cannot be opened from a launch option: the charts dialog, the game menu, the message window, the stack callout, the build popup, the problem notice, the network result strip and the confirm dialogs. For those, the phase report holds a table for each replaced style box. The table lists every field the old code set (background, border color and widths, each corner radius, each content margin, shadow color, size and offset, anti-aliasing) and the value the helper sets. The two columns must be identical, field for field.

## Phase 1: Repository Paths and Temporary Folders for Every Test Project

**Goal.** One way to find the repository, the packs and a temporary folder in C# tests.

**Evidence.**
- `AgentWars.Host.Tests/Support/TemporaryFolder.cs` and `AgentWars.Host.Tests/Support/PackFolder.cs` match the `AgentWars.Core.Tests/Support` copies apart from the namespace and comments. Host.Tests uses `TemporaryFolder` in 44 files and `PackFolder` in about 20.
- Three more repository-root walkers exist:
  - `FindRepositoryRoot` at `AgentWars.Presentation.Tests/Style/FlagAtlasTests.cs:116`
  - `RepositoryFiles.Root()` at `AgentWars.Guardrails.Tests/Support/RepositoryFiles.cs:28`
  - `"..", ".."` appended to `PackFolder.Root()` at `AgentWars.Host.Tests/Runner/DedicatedOptionsTests.cs:19` and `DedicatedSettingsTests.cs:27`
- Seven tests make temporary folders by hand with `try`/`finally`:
  - `MapLoadingRefusalTests:161`
  - `RoadRailSidesTests:86`, `:122`
  - `PackFolderLocatorTests:24`
  - `GroundLineDataTests:82`, `:104`
  - `InstalledMapsTests:26`
  - `Elevation/TestPackBuilder.cs:134`

**Steps.**
1. **Add `RepositoryPaths`.** Add `AgentWars.Core.Tests/Support/RepositoryPaths.cs`, a static class with:
   - `Root()`: the folder that holds `AgentWars.slnx`, found by walking up from `AppContext.BaseDirectory`. When none is found, throw `DirectoryNotFoundException` with the message `AgentWars.slnx was not found above the test assembly.`, which `PackFolder.Root()` and `RepositoryFiles.Root()` throw today.
   - `Generated()`: `Path.Combine(Root(), "data", "generated")`.
   - `Of(params string[] parts)`: `Path.Combine` under the root.

   Read how `PackFolder.Root()`, `FindRepositoryRoot` and `RepositoryFiles.Root()` find the root today. Use the same marker file that they agree on. If they disagree, use the one that holds on both Windows and Linux CI, and log it.
2. **Point `PackFolder.Root()` at it.** Make `PackFolder.Root()` in Core.Tests call `RepositoryPaths`, with the same result. `AgentWars.Presentation.Tests` already links `PackFolder.cs`, so link `RepositoryPaths.cs` there in the same step, or it stops building.
3. **Use the Core.Tests copies in Host.Tests.**
   - Delete `AgentWars.Host.Tests/Support/TemporaryFolder.cs` and `PackFolder.cs`.
   - Link `TemporaryFolder.cs`, `PackFolder.cs` and `RepositoryPaths.cs` from Core.Tests in `AgentWars.Host.Tests.csproj`, as the existing links are written.
   - Fix the usings. A file that already has `using AgentWars.Core.Tests.Support;` needs nothing. For the rest, add that using, or add a `<Using Include="AgentWars.Core.Tests.Support" />` to the csproj if that is clearer. Watch for name clashes with Host.Tests types.
4. **Use it in Presentation.Tests and Guardrails.Tests.**
   - Link `RepositoryPaths.cs` into both test projects.
   - Replace `FlagAtlasTests.FindRepositoryRoot` with `RepositoryPaths.Root()`.
   - Make `RepositoryFiles.Root()` return `RepositoryPaths.Root()`, or replace its callers.
   - Replace the `"..", ".."` appends in the two Dedicated tests.
5. **Replace the hand-made temporary folders.** Replace the seven `try`/`finally` temporary folders with `using TemporaryFolder folder = new();`, or whatever form the existing users have. Leave any that test folder deletion itself, and say so.

**Checks.**
- `dotnet build` with no warnings.
- `dotnet test AgentWars.Guardrails.Tests`, which is small and fast.
- The tests of every file you edited, by class name. For example:

  ```powershell
  dotnet test AgentWars.Host.Tests --filter "FullyQualifiedName~DedicatedOptionsTests|FullyQualifiedName~DedicatedSettingsTests"
  dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~FlagAtlasTests"
  dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~MapLoadingRefusalTests|FullyQualifiedName~RoadRailSidesTests|FullyQualifiedName~PackFolderLocatorTests|FullyQualifiedName~GroundLineDataTests|FullyQualifiedName~InstalledMapsTests"
  ```

- For the Host.Tests files that only changed usings, the build proves them.

**Documents.** None expected. Search `doc/` for `PackFolder` and `TemporaryFolder` to confirm.

## Phase 2: Text Differences, Waits, Barriers and Topologies

**Goal.** One copy of each test helper that test files now copy among themselves.

**Evidence.**
- **`FirstDifference`:** private copies in about 11 prompt and golden tests, and `Cut` in 7. They come in three variants: line only, line with the nearest `#` section, and column. Files:
  - `Core.Tests/BattleMatch/BattleMatchPromptTests.cs:325`
  - `Battles/Briefing/ExportedBattle{Briefing,Prompt,SystemPrompt}Tests.cs`
  - `Briefings/Options/BestOptionsTableTests.cs`
  - `Briefings/Units/UnitBriefingTests.cs`
  - `Consultations/{ConsultPrompt,ExportedTalkSituation}Tests.cs`
  - `Prompts/{ExportedTalkSystemPrompt,SystemPrompt}Tests.cs`
  - `Host.Tests/Support/ReplayedModelCalls.cs:234`

  Grep finds the name in 29 files. Only replace the copies that really diff two texts.
- **Deadline loops:** 19 hand-rolled `DateTime.UtcNow.AddMinutes(2|5)` loops in Host.Tests, 7 of them as a private `WaitUntilAsync`. They are in:
  - `Clients/SeatClientHeartbeatTests.cs:132`
  - `Saving/LoadedConsultBasisTests.cs:39`
  - `Saving/LoadedModelMatchTests.cs:79`
  - `Saving/SavedMatchTests.cs:40`, `:265`
  - `Sessions/ClientConnection{Flush,Heartbeat,Limit}Tests.cs`
  - `Sessions/Clocks/{Session,Battle,Turn}ClockTests.cs`
  - `Sessions/Clocks/ClockTestKit.cs:44`, `:87`
  - `Sessions/ReplayRequestTests.cs:495`
  - `Transports/SocketLimitTests.cs:78`

  `AgentWars.Host.Tests/Support/Waiting.cs` already does the same job.
- **`BarrierAsync`:** a private copy in 11 session test files, `Sessions/{CommanderSecrets,HostSessionCargo,HostSessionEdit,HostSessionKnockedOutMessage,HostSessionMessage,HostSessionOptions,HostSessionPlayback,MessageFeed,RelationsFeed,StatisticsFeed,WordsFeed}Tests.cs`. Each sends a `ClaimSeatRequest` and waits for `RequestRejected`. Four of them take a seat.
- **`Topologies` and `TopologyOf`:** in 7 files:
  - `Sessions/Battles/{BattleBeatRequest,BattleEveryOrder,BattleOfferProtocol,BattlePause,BattleViewProtocol,PlanningBattle}Tests.cs`
  - `Sessions/HostSessionCargoTests.cs`

  `BattlePauseTests` uses `GateTopology` for "socket", not `SocketTopology`.
- **`NoEnvironment`:** defined in 5 `Runner/*Tests.cs` files. Four copies are identical, and the one in `LoadOptionsTests` is stricter.

**Steps.**
1. **Add `TextDifference`.**
   - Add `AgentWars.Core.Tests/Support/TextDifference.cs` with `First(string wanted, string got, int cut = 300)`. It returns a message naming the first differing line, its column, the nearest preceding line that starts with `#`, and both lines cut to `cut` characters. It returns null when the texts are equal.
   - Replace each true copy, keeping each call's cut length. Two copies take `(got, wanted)`, so swap their arguments rather than the helper's.
   - Link the file into Host.Tests for `ReplayedModelCalls`.
   - A test's assertion still fails on the same inputs. Only the wording of the failure message may grow.
2. **Use `Waiting.UntilAsync` for the deadline loops.**
   - Give it an optional `TimeSpan? limit` (default 5 minutes) and an optional poll interval (default 5 ms).
   - Replace the loops that only poll a condition. Keep each site's limit and interval.
   - Leave a loop that does more than poll, such as one that sends a message each round, reads a client's updates, or returns what it found, and say so.
   - Leave a loop whose failure text reports state, such as `ClockTestKit.ReceivedAsync`, which lists the messages received. `Waiting` writes only `{what} did not come true.`, so that loop would lose its diagnosis.
3. **Move the barrier into `TestClient`.**
   - Add `TestClient.BarrierAsync(int seat = 1)` in `AgentWars.Host.Tests/Support/TestClient.cs`. It sends `ClaimSeatRequest(new SeatId(seat))` and waits for any `RequestRejected`, exactly as the copies do.
   - Replace the 11 copies.
4. **Add `TestTopologies`.**
   - Add `AgentWars.Host.Tests/Support/TestTopologies.cs` with `Names => ["inProcess", "socket"]` as `TheoryData<string>`, and `Of(string name, Func<ITestTopology>? socket = null)`. The socket factory defaults to `new SocketTopology()`. Read the copies first to confirm that default.
   - Replace the 7 copies, keeping the `MemberData` attributes working. `BattlePauseTests` passes `() => new GateTopology()`.
5. **Add `RunnerEnvironment.None`.** Put the four identical `NoEnvironment` copies into `AgentWars.Host.Tests/Support/RunnerEnvironment.cs` as `RunnerEnvironment.None`. Leave the stricter one in `LoadOptionsTests`, and say why.

**Checks.**
- `dotnet build` with no warnings.
- `dotnet test` on each edited test class, by name. In Host.Tests add `--filter "Category!=TwoProcess&(FullyQualifiedName~…|…)"`.
- Confirm in the output that each edited class ran and passed. A filter that matches nothing passes silently.

**Documents.** None expected.

## Phase 3: `ProseList` and `OrdinalSuffix`

**Goal.** One serial-comma joiner, one "A, B and C" joiner, one hex list and one ordinal suffix, in `AgentWars.Core/Text`.

**Evidence.**
- **The serial-comma joiner**, each copy commented "Ports `joinWithSerialComma`". All three are byte-identical: `list.Length <= 1 ? string.Concat(list) : list.Length == 2 ? "A and B" : "A, B, and C"`.
  - `PausedProduction.Join` at `AgentWars.Core/Briefings/Production/PausedProduction.cs:179`
  - `ReportText.Join` at `AgentWars.Presentation/Reports/ReportText.cs:52`
  - `BuildPopupTexts.JoinList` at `AgentWars.Presentation/Build/BuildPopupTexts.cs:137`
- **`HexList`**, two copies:
  - `PausedProduction.cs:160` uses `Trim`, `Distinct` and `Order(StringComparer.Ordinal)`.
  - `ReportText.cs:67` uses `SortedSet` with the ordinal comparer and `IsNullOrWhiteSpace`.

  The two give the same text: the codes trimmed, distinct and sorted ordinally, then "an unidentified hex" when any code was empty. `ReportText` also throws `ArgumentNullException` on a null list.
- **"A, B and C" with no serial comma**, three copies that differ on an empty list:
  - `AgentWars.Presentation/Lobby/LobbyWaiting.cs:88`
  - `AgentWars.Presentation/Players/BattleBannerText.cs:47`, which returns "" for an empty list
  - `AgentWars.Presentation/Diagnostics/FailureTexts.cs:61`, which uses `Concat`
- **The ordinal suffix** ("st", "nd", "rd", "th"), four copies. Each formats its number differently (`N0`, plain, `Math.Max(1, …)`, `Math.Abs`).
  - `AgentWars.Core/Bonuses/GameDateLabel.cs:58`
  - `AgentWars.Core/Units/UnitLabels.cs:81`
  - `AgentWars.Presentation/Panels/Ordinals.cs:22`
  - `AgentWars.Presentation/Panels/TopBarModel.cs:206`

**Steps.**
1. **Add `ProseList`.** Add `AgentWars.Core/Text/ProseList.cs`, a static class:
   - `WithSerialComma(IEnumerable<string> parts)`: the serial-comma joiner above, byte for byte, which throws `ArgumentNullException` on null.
   - `WithAnd(IEnumerable<string> parts)`: "A", "A and B", "A, B and C", and "" for an empty list.
   - `Hexes(IEnumerable<string?> codes)`: the hex list above, joined with `WithSerialComma`.
2. **Replace the serial-comma and hex list copies.** Replace the three serial-comma copies and the two `HexList` copies. `ReportText.Join` and `ReportText.HexList` are public, so replace their callers too. Grep for `ReportText.Join` and `ReportText.HexList`, then delete the old members.
3. **Replace the "A, B and C" copies where the output is identical.**
   - Before you replace a copy, read it and confirm that `WithAnd` gives the same text for every input that copy can get, including an empty list.
   - Keep a copy whose empty-list behavior differs and matters, such as `LobbyWaiting`, where an empty list may be impossible, or handle the empty case at that site before the call. Log what you chose.
4. **Add `OrdinalSuffix`.** Add `AgentWars.Core/Text/OrdinalSuffix.cs` with `Of(int number)`, which returns only the suffix. Use the rule the copies share: 11, 12 and 13 take "th", then the last digit decides. Make the helper take the absolute value, as the `Math.Abs` copy does. Read each copy and confirm that it agrees for every number its caller can pass. Each caller keeps its own number formatting, so that the text stays byte-identical.
5. **Add unit tests.** Add `AgentWars.Core.Tests/Text/ProseListTests.cs` and `OrdinalSuffixTests.cs` with these cases:
   - zero, one, two and three parts
   - null and blank hex codes, and duplicate hex codes
   - the ordinals 0, 1, 2, 3, 4, 11, 12, 13, 21, 22, 23, 101, 111, 112, 113 and a negative number

**Checks.**
- `dotnet build` with no warnings.
- `dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~ProseList|FullyQualifiedName~OrdinalSuffix|FullyQualifiedName~PausedProduction|FullyQualifiedName~GameDateLabel|FullyQualifiedName~UnitLabels|FullyQualifiedName~Prompt|FullyQualifiedName~Briefing|FullyQualifiedName~Exported"`. `PausedProduction` and `UnitLabels` text reaches the model prompts, and the prompt and exported golden tests prove it is unchanged.
- `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Report|FullyQualifiedName~BuildPopup|FullyQualifiedName~Lobby|FullyQualifiedName~BattleBanner|FullyQualifiedName~FailureText|FullyQualifiedName~Ordinal|FullyQualifiedName~TopBar"`.
- Also run the tests of any other class whose caller you changed (grep the test projects for the class name).

**Documents.** `doc/ux/reports-tab.md` and `doc/ux/build-popup.md` list `ReportText` and `BuildPopupTexts`, which stay. Search `doc/` for `joinWithSerialComma`, and point any C# mention at `ProseList`.

## Phase 4: `Counted`

**Goal.** One "1 hex" or "3 hexes" helper.

**Evidence.**
- 34 inline `== 1 ? "x" : "xs"` ternaries in 26 files: 15 in Core, 18 in Presentation and 1 in Host. The most common words are hex, mercenary, city cell, unit and turn.
- Three helpers already exist:
  - `AgentWars.Presentation/Reports/ReportText.cs:103`
  - `AgentWars.Core/Briefings/Operations/OperationsSection.cs:123`
  - `AgentWars.Presentation/Battles/Reports/BattleSummary.cs:92`

**Steps.**
1. **Add `Counted`.** Add `AgentWars.Core/Text/Counted.cs` with:
   - `Word(int count, string singular, string plural)`: the word only.
   - `Of(int count, string singular, string plural)`: `$"{count.ToString(CultureInfo.InvariantCulture)} {word}"`.

   Read the three existing helpers first. If one of them formats the number differently, such as with `N0`, that call site uses `Word` and keeps its own number.
2. **Replace the helpers and the ternaries.**
   - Replace the three helpers and the ternaries where the output is the same.
   - A ternary that tests something other than `== 1` stays, such as `> 1` or `count is 1 or -1`. So does one whose two words are not a plain singular and plural.
3. **Add tests.** Add `AgentWars.Core.Tests/Text/CountedTests.cs` covering 0, 1, 2 and a large number.

**Checks.**
- `dotnet build` with no warnings.
- `dotnet test` on Core.Tests and Presentation.Tests with a filter on the class names you changed, plus `FullyQualifiedName~Prompt|FullyQualifiedName~Briefing|FullyQualifiedName~Exported` in Core.Tests.
- For the Host site, the Host.Tests class that covers it.

**Documents.** None expected.

## Phase 5: Host Option Parsing, and `TurnCycleParts` in Its Own File

**Goal.** One option-pair reader, one on/off parser and one "offered number or `unlimited`" parser in `AgentWars.Host/Runner`. Also move the separate `TurnCycleParts` class out of the 597-line `TurnCycle.cs`.

**Evidence.**
- The name/value loop in `AgentWars.Host/Runner/RunnerOptions.cs:365-384` and `AgentWars.Host/Runner/DedicatedOptions.cs:35-53` is the same, with the same three `FormatException` texts.
- `DiplomacyOptions.Switch` at `AgentWars.Host/Runner/DiplomacyOptions.cs:54-67` is a private copy of `SwitchOption.Parse` at `AgentWars.Host/Runner/SwitchOption.cs:22-36`.
- The strict "number from the offered list, or `unlimited`" parse appears here:

  | File | What it parses |
  |---|---|
  | `AgentWars.Host/Runner/HumanOptions.cs:62` | The beat limit |
  | `AgentWars.Host/Runner/HumanOptions.cs:77` | The turn timer |
  | `AgentWars.Host/Sessions/HumanOptionChange.cs:86` | `TryReadTimer` |
  | `AgentWars.Host/Runner/BattleOptions.cs:61` | |
  | `AgentWars.Presentation/Map/BattleLaunchOptions.cs:246` | |

  Each uses `NumberStyles.None`, then `IsOffered`, then checks that the number written back equals the text. The error text "20, 30, 40, 50, 100 or unlimited" is written out in 6 places.
- `TurnCycleParts` at `AgentWars.Host/Sessions/TurnCycle.cs:24-106` is a separate class in the same file.

**Steps.**
1. **Add `OptionPairs.Read`.** Add `AgentWars.Host/Runner/OptionPairs.cs` with `OptionPairs.Read(IReadOnlyList<string> args, …)`, which returns the pairs exactly as the two loops do and throws the same exceptions with the same texts. Read both loops and parametrize anything that differs between them, such as the set of allowed names. Replace both loops.
2. **Remove `DiplomacyOptions.Switch`.** Replace it with `SwitchOption.Parse`, but only if the accepted values, the result and the error texts are identical. If the error texts differ, give `SwitchOption.Parse` the text as a parameter, or leave `DiplomacyOptions.Switch` alone and log why.
3. **Add `PlainNumber.TryRead`.**
   - Add `AgentWars.Core/Text/PlainNumber.cs` with `TryRead(string text, Func<int, bool> isOffered, out int value)`. It holds the strict parse: `NumberStyles.None`, `CultureInfo.InvariantCulture`, the offered check and the round-trip check. It goes in Core because Presentation's `BattleLaunchOptions` needs it too.
   - Replace the five copies. Each caller keeps its own "unlimited" keyword handling and its own error text. Do not move the error texts.
   - Do not touch the save-file read path (`AgentWars.Core/Storage/Tables/HumanOptionsConfig.cs` and `AiOnlyBeatLimit.FromStored`), which is lenient on purpose.
   - Add `AgentWars.Core.Tests/Text/PlainNumberTests.cs` covering "30", "030", "+30", " 30", "30.0", "-1", an unoffered number and "".
4. **Move `TurnCycleParts`.** Move it to `AgentWars.Host/Sessions/TurnCycleParts.cs` unchanged, with its comments.

**Checks.**
- `dotnet build` with no warnings.
- `dotnet test AgentWars.Host.Tests --filter "Category!=TwoProcess&(FullyQualifiedName~Runner|FullyQualifiedName~HumanOptionChange|FullyQualifiedName~TurnCycle)"`.
- `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~BattleLaunchOptions"`.
- `dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~PlainNumber"`.
- The usage and option error tests in `Runner` prove the texts are unchanged.

**Documents.** Search `doc/` for `RunnerOptions`, `DedicatedOptions` and `TurnCycleParts`, and update any file path that moved.

## Phase 6: Long Records, the Procedure and the Presentation Lobby and Network Records

**Goal.** Apply the conversion in **Records Over Rule 10's Limit** to the lobby and network records, which hold the worst offenders.

**Records.** All are in `AgentWars.Presentation`. The parameter counts are in brackets.

| Folder | Records |
|---|---|
| `Lobby/` | `HostLobbyView` (19), `LobbyInput` (15), `LobbySeatInput` (11), `LobbySeatRow` (10), `LobbySettingsInput` (9), `LobbySeatControls` (9), `LobbyRoleControls` (8) |
| `Network/` | `JoinView` (12), `JoinInput` (7), `OpenToPlayersView` (12), `OpenToPlayersInput` (7) |

**Steps.**
1. **Re-run the scan.** Re-run the scan script in the Design notes and confirm the list.
2. **Check each record for serialization.** Use the three tests in the Design notes. These are view models and inputs that Presentation builds for Godot, so all of them are expected to pass, but write the result for each into your report.
3. **Convert the records.** Convert each one, then fix every construction site, deconstruction and positional pattern in `AgentWars.Presentation`, `AgentWars.Godot` and `AgentWars.Presentation.Tests`.
4. **Log every record you left**, with its reason.

**Checks.**
- `dotnet build` with no warnings. This also compiles `AgentWars.Godot`.
- `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Lobby|FullyQualifiedName~Network|FullyQualifiedName~Join|FullyQualifiedName~OpenToPlayers"`.
- `dotnet test AgentWars.Guardrails.Tests --filter "FullyQualifiedName~Naming"`.

**Documents.** Search `doc/` for each record's name. A document that lists a record's parameters in order gets the same list as properties.

## Phase 7: Long Records, Presentation Battles, Players, Banners and Playback

**Records.** All are in `AgentWars.Presentation`. The parameter counts are in brackets.

| Folder | Records |
|---|---|
| `Battles/` | `BattleHeaderInput` (18), `BattleHeaderModel` (15) |
| `Players/` | `PlayerRowInput` (15), `PlayersFeedContext` (10), `PlayersRowView` (7), `PlayersTabInput` (7), `Banner` (7), `BannerPause` (7) |
| `Playback/` | `DiceChipRow` (9) |

**Steps.** As Phase 6. `PlayerRowInput` already ends with `PlayedBy = null`, so that one becomes an `init` property with a `null` default.

**Checks.**
- `dotnet build` with no warnings.
- `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Battle|FullyQualifiedName~Player|FullyQualifiedName~Banner|FullyQualifiedName~DiceChip|FullyQualifiedName~Playback"`.

## Phase 8: Long Records, the Rest of Presentation

**Records.** All are in `AgentWars.Presentation`. The parameter counts are in brackets.

| Folder | Records |
|---|---|
| `Build/` | `BuildTabRow` (13) |
| `Forces/` | `ForcesTabRow` (8) |
| `Map/` | `CellLook` (8) |
| `Names/` | `DrawnPlaceName` (9), `PlaceNameFeature` (8), `PlacedPlaceName` (8) |
| `Panels/` | `PopupRequest` (7) |
| `Selection/` | `GesturePress` (9) |
| `Settings/` | `ClientPreferences` (7) |

**Steps.** As Phase 6.

**Notes.**
- `PlaceNameFeature` is built from `PlaceNameFeatureJson`, which stays as it is because it is the pack format. Check that `PlaceNameFeature` itself is never deserialized.
- `ClientPreferences` is read and written by `AgentWars.Godot/Play/ClientSettings.cs`. Check whether that writes it through JSON or by hand. If through JSON, it stays as it is, because the settings file is a saved format.

**Checks.**
- `dotnet build` with no warnings.
- `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Build|FullyQualifiedName~Forces|FullyQualifiedName~CellLook|FullyQualifiedName~PlaceName|FullyQualifiedName~Names|FullyQualifiedName~Popup|FullyQualifiedName~Gesture|FullyQualifiedName~Selection|FullyQualifiedName~Settings"`.

## Phase 9: Long Records, Core Prompt, Briefing and Campaign Inputs

These records feed model prompts. The conversion changes only how they are built, and the prompt golden tests prove the text is unchanged.

**Records.** All are in `AgentWars.Core`. The parameter counts are in brackets.

| File | Records |
|---|---|
| `Campaigns/CampaignObjectiveResolution.cs` | `ObjectiveResolutionInput` (14) |
| `Prompts/SituationGates.cs` | `CombatRuleGateInput` (12) |
| `Campaigns/CampaignObjectiveFlow.cs` | `CampaignStateInputs` (7) |
| `Campaigns/CampaignPlan.cs` | `CampaignPlanInput` (8), `CampaignPlan` (9), `CampaignCity` (8) |
| `Prompts/BriefingGuideText.cs` | `BriefingGuideGates` (7) |
| `Prompts/CoachingGates.cs` | `CoachingGates` (8) |
| `Briefings/StatusInjection.cs` | `StatusInjection` (8) |
| `Briefings/Units/UnitBriefing.cs` | `UnitBriefing` (9) |
| `Briefings/Options/OptionTableRow.cs` | `OptionTableRow` (9) |
| `Briefings/Options/RawOptionRow.cs` | `RawOptionRow` (9) |
| `Briefings/Map/MapGrid.cs` | `MapCellState` (9) |
| `Briefings/Operations/MissileForcesSection.cs` | `Target` (8) |

**Steps.** As Phase 6, fixing the construction sites in every project and test project.

**Notes.** `CampaignPlan` and `CampaignCity` may be kept in the match state or a save. Check them with the serialization test and leave them if a root reaches them.

**Checks.**
- `dotnet build` with no warnings.
- `dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Campaign|FullyQualifiedName~Prompt|FullyQualifiedName~Briefing|FullyQualifiedName~Gate|FullyQualifiedName~Option|FullyQualifiedName~MapGrid|FullyQualifiedName~Missile|FullyQualifiedName~Exported|FullyQualifiedName~Consult"`.

## Phase 10: Long Records, Core Battle, Combat, Consultation and Reply Records

**Records.** All are in `AgentWars.Core`. The parameter counts are in brackets.

| File | Records |
|---|---|
| `Battles/Beats/TacticalLossInput.cs` | `TacticalLossInput` (9) |
| `Battles/Movement/LandMarchCosts.cs` | `LandEnterStep` (8) |
| `Battles/Movement/MarchPlan.cs` | `MarchPlan` (8) |
| `Battles/Movement/MarchPlanCache.cs` | `MarchQuery` (7) |
| `Battles/Start/PlacementGround.cs` | `PlacementInput` (7) |
| `Combat/HeadOnContact.cs` | `HeadOnPick` (7), `HeadOnRecord` (7) |
| `Combat/FlightRecord.cs` | `FlightRecord` (7) |
| `CommanderTools/EngagementOdds.cs` | `EngagementPrediction` (7) |
| `Consultations/ConsultSettings.cs` | `ConsultSettings` (7) |
| `Consultations/ConsultSpend.cs` | `ConsultSpend` (8) |
| `Operations/OperationFacts.cs` | `OperationFacts` (10) |
| `Replies/ReplyOutcome.cs` | `ReplyOutcome` (8) |
| `Storage/Tables/SeatsTable.cs` | `SeatRow` (10) |

**Steps.** As Phase 6, fixing the construction sites in every project and test project.

**Notes.**
- Check `HeadOnRecord`, `FlightRecord`, `ConsultSettings`, `ConsultSpend`, `OperationFacts` and `ReplyOutcome` with special care. Combat records may be carried in `TurnReport`, and consultation and reply records may be stored through `RecordPayload`. Leave any that a root reaches.
- `MarchQuery` is a cache key. Record equality does not change with the conversion, so the cache still works. Keep the declaration order, which `GetHashCode` follows.
- See the Design notes for `SeatRow`.

**Checks.**
- `dotnet build` with no warnings.
- `dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~Battle|FullyQualifiedName~March|FullyQualifiedName~Placement|FullyQualifiedName~HeadOn|FullyQualifiedName~Flight|FullyQualifiedName~Engagement|FullyQualifiedName~Consult|FullyQualifiedName~Operation|FullyQualifiedName~Repl|FullyQualifiedName~Seats"`.

  This is a broad filter, because these records are built in many tests.
- Add `FullyQualifiedName~Parity|FullyQualifiedName~Exported|FullyQualifiedName~Recorded` when a converted record is built in rule code that those tests run. Grep the converted names in `AgentWars.Core` to see.

## Phase 11: Long Records, Host and Godot

**Records.** The parameter counts are in brackets.

| Project | Records |
|---|---|
| `AgentWars.Host` | `SessionRequests` (a primary-constructor class, 7), `LobbySeatSpec` (7), `LobbyStartSeat` (10), `SeatView` (10), `NewLobbyRequest` (7), `RecentGame` (7) |
| `AgentWars.Godot` | `BattleOthers` (a primary-constructor class, 7), `CoinLook` (9), `SceneContent` (8) |

**Steps.** As Phase 6, fixing the construction sites in every project and test project.

**Notes.**
- `RecentGame` is turned into `StoredGame` for the recent-games file. Check that `RecentGame` itself is never serialized.
- Check whether `SeatView` in `Host/Lobby` or `LobbyStartSeat` is ever put into a protocol message or saved.
- The two classes get a parameter record, as the Design notes describe.
- `BattleOthers` and the two Godot records do not derive from Godot types, so they are plain C# classes and records. A new `.cs` file under `AgentWars.Godot` needs its `.cs.uid`.
- `CoinLook` is a `readonly record struct` in `Terrain/CoinStack.cs`, which has 591 lines. Move it to `Terrain/CoinLook.cs` with its comment, convert it there, and write its `.cs.uid`. `CoinStack.cs` must end shorter than it started.

**Checks.**
- `dotnet build` with no warnings.
- `dotnet test AgentWars.Host.Tests --filter "Category!=TwoProcess&(FullyQualifiedName~Lobby|FullyQualifiedName~Session|FullyQualifiedName~RecentGame)"`.
- `dotnet test AgentWars.Guardrails.Tests --filter "FullyQualifiedName~GodotScriptUid"` when you added a Godot file.
- After this phase, re-run the scan. Every line it prints must be a record you logged as left with a reason.

## Phase 12: Shared Python Repository Paths, Data Root, H3 Cells and File Hashing

**Goal.** One definition of the repository root, the raw data default, the list of H3 cells at a resolution, and the SHA-256 of a file.

**Evidence.**
- **The repository root** is computed in 10 modules under different names:
  - `tools/export_client.py:27` (`REPO_ROOT`)
  - `tools/godot_download.py:24`
  - `tools/play_matrix.py:36` (`REPOSITORY`)
  - `tools/generated_packs.py:19` (`REPOSITORY_ROOT`)
  - `tools/check_scene.py:14` (`CLIENT_DIR`)
  - `tools/flag_atlas/build.py:26`
  - `tools/history_scan/__main__.py:20`
  - `tools/chimes/build.py:19`
  - `tools/terrain_pipeline/qa_landmass_corridor.py:15` (`ROOT`)
  - `tools/weather_pipeline/generate_res1_weather.py:16`
- **`"F:/Data"`** is written 14 times in 6 files:
  - `regional_pipeline/regional_cli.py` (6)
  - `terrain_pipeline/road_rail_sides_cli.py` (3)
  - `terrain_pipeline/road_rail_vectors_cli.py` (2)
  - `terrain_pipeline/config.py:48`
  - `naming_pipeline/generate_hex_naming.py:45`
  - `basemap_pipeline/basemap_settings.py:16`, as `F:/Data/gmted2010`
- **`_generate_cells_for_resolution`** has an identical body in four places:
  - `naming_pipeline/generate_hex_naming.py:108`
  - `terrain_pipeline/landmass.py:90`
  - `terrain_pipeline/metadata_pipeline.py:30`
  - `terrain_pipeline/pipeline.py:465`, as a method
- **The SHA-256 of a file** has three copies: `generated_packs.sha256_of`, `terrain_pipeline/pipeline.py:646 _sha256` and `terrain_pipeline/road_rail_sides.py:115 _sha256_file`.

**Steps.**
1. **Add `tools/repo_paths.py`.** It holds `REPOSITORY_ROOT: Final[Path]`, `GENERATED_ROOT` and `DEFAULT_DATA_ROOT: Final[Path] = Path("F:/Data")`, each with the module's docstring style.
   - Do not add an environment variable or any new behavior. The data root stays a default that `--data-root` overrides.
2. **Point the root constants at it.**
   - In each module above, set its existing constant from `repo_paths`, for example `REPO_ROOT: Final[Path] = repo_paths.REPOSITORY_ROOT`.
   - Keep each module's own constant name, because tests and other modules read it, for example `release_package.py` reads `export_client.REPO_ROOT`. Grep `tools` for each name before you change it.
   - A module run as a script with `python tools/check_scene.py`, not with `-m`, cannot import `tools.repo_paths`. Check how AGENTS.md and the READMEs run each one, and leave any module that runs as a plain script as it is. Log that. Two are known: `tools/check_scene.py` (AGENTS.md) and `tools/terrain_pipeline/qa_landmass_corridor.py`, which `tools/terrain_pipeline/README.md` runs as a script and which needs its own `ROOT` to put the repository on `sys.path` before it imports `tools`.
   - `tools/chimes/build.py` has no root constant, only `OUTPUT`, which it builds from the root. Build `OUTPUT` from `repo_paths.REPOSITORY_ROOT` with the same result.
3. **Replace the `"F:/Data"` strings.** Replace them with `DEFAULT_DATA_ROOT`, or `str(DEFAULT_DATA_ROOT)` where the argument is a `str` today. Keep each site's type, so that `str` stays `str` and `Path` stays `Path`. The basemap default becomes `DEFAULT_DATA_ROOT / "gmted2010"`.
4. **Share the H3 cells helper.** Add `tools/terrain_pipeline/h3_cells.py` with `cells_at_resolution(resolution) -> list[str]`, the identical body, which ends in `sorted(set(cells))`. Replace the four copies. The pipeline method calls the function.
5. **Share the hashing helper.** All three read in chunks and return lower-case hex, so they give the same digest.
   - Replace `TerrainPipeline._sha256` with `tools.generated_packs.sha256_of`, and delete the method.
   - Keep `_sha256_file` in `road_rail_sides.py`, with its docstring and its `LOGGER.debug("Computing SHA-256 for %s.", path)` line, and make its body call `sha256_of`. `road_rail_sides_export.py` imports it, and keeping it there keeps the debug line and its logger name.
6. **Leave these alone:**
   - The pipelines' paths relative to the current folder, such as `Path("data/generated/...")`. Provenance and `SHA256SUMS` record them.
   - `configure_logging` in `generate_hex_naming.py`, whose format differs from `terrain_pipeline.logging_utils`.
   - The `GODOT_PATH` lookups, whose messages differ.

**Checks.**
- `python -m unittest discover -s tools/tests -t . -p "test_*.py"`
- `foreach ($name in 'terrain','weather','regional','basemap','naming') { python -m unittest discover -s "tools/${name}_pipeline/tests" -t . -p "test_*.py" }`
- `python -m tools.generated_packs verify`, which proves the hashing still reads the packs.
- Run `python -m <module> --help` for each CLI whose defaults you changed, and check the shown default.

**Documents.** `tools/naming_pipeline/README.md` and `tools/terrain_pipeline/README.md` say `DEFAULT_DATA_ROOT` is in `generate_hex_naming.py`. Keep that name importable there, `from tools.repo_paths import DEFAULT_DATA_ROOT`, or update both READMEs to name `tools/repo_paths.py`.

## Phase 13: Python Files Over 600 Lines Split

**Goal.** No Python file over 600 lines, by moving code only.

**Evidence and target.**
- **`tools/naming_pipeline/generate_hex_naming.py`** has 715 lines.
  - Move lines 115-315, the shapefile and geometry helpers (`_to_float`, `_feature_transformer`, `_h3_overlap_cells`, field resolution and validation, scope clipping), to `tools/naming_pipeline/naming_inputs.py`.
  - Move lines 317-517, the four `_insert_*` layer loaders, to `tools/naming_pipeline/naming_layers.py`.
  - The command line and `run_pipeline` stay.
- **`tools/terrain_pipeline/pipeline.py`** has 655 lines and is one `TerrainPipeline` class.
  - Move the input and predicate-context builders (about lines 373-464) to `pipeline_inputs.py`.
  - Move the CSV and staging writers (about lines 557-645) to `pipeline_outputs.py`.
  - Each moves as module-level functions that take what they read from `self` as parameters, at most 6 of them (rule 10).
- **`tools/regional_pipeline/side_group_catalog.py`** has 620 lines.
  - Move the rule data (`SIDE_GROUP_RULES`, about lines 164-416, and `ORIGIN_GRAIN`, about 417-455) to `tools/regional_pipeline/side_group_rules.py`.
  - Re-export both names from `side_group_catalog.py`, so that every importer keeps working.

**Steps.**
1. **Move code only.** Keep every name that another module or a test imports. Grep `tools` for each moved name and re-export it from the old module when anything imports it from there.
   - A new module never imports the module it was cut from, because that is a circular import. What both need moves to the new module and is re-exported from the old one. In `generate_hex_naming.py` that is the `NamingScope` dataclass (used by the scope helpers) and `REQUIRED_FIELDS_BY_LAYER` if a moved function reads it. `DEFAULT_DATA_ROOT` and the `*_SHP` constants stay in `generate_hex_naming.py`, which the two READMEs name.
   - A moved function that logs uses `logging.getLogger(__name__)` of its new module. The `_insert_*` loaders' debug lines then show `tools.naming_pipeline.naming_layers` as the logger's name where they showed `__main__` (the name of a module run with `-m`). Nothing reads those lines, so this is the one output difference the split allows.
2. **Keep the docstrings**, and give each new module a module docstring in the style of its neighbors.
3. **Change no logic and no order.** A list of rules keeps its order.

**Checks.**
- The unit tests of the three pipelines and `tools/tests`, as in Phase 12.
- `python -m tools.naming_pipeline.generate_hex_naming --help`.
- Confirm that no file in `tools` is over 600 lines. In PowerShell:

  ```powershell
  git ls-files 'tools/*.py' | % { "$((Get-Content $_).Count) $_" } | sort -Descending | select -First 5
  ```

**Documents.** The two READMEs name `generate_hex_naming.py` constants. Keep them importable there, or update the READMEs.

## Phase 14: The "Before" Pictures

**Goal.** Pictures of the program as it was before this branch, for Phases 17 to 19 to compare against.

**Steps.**
1. **Set up the folders.** Set `$Pictures` as in the Design notes, and create `$Pictures/before`. If it already holds all eleven pictures and `$Pictures/noise.txt`, stop here and report that they were already taken.
2. **Write the sample recordings.** Write them once into `$Pictures/samples`:

   ```powershell
   $env:AGENT_WARS_SAMPLE_RECORDINGS = "$Pictures/samples"
   dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~SampleRecordingTests"
   ```

3. **Make a worktree of the merge base.** Run `git worktree add <system temp>/aw-reuse-before $(git merge-base origin/main HEAD)` in a folder under the system temp folder, never in the repository.
4. **Build and import the worktree.** Run `dotnet build` in the worktree, then the Godot import there, with a scratch `APPDATA` and `LOCALAPPDATA`:

   ```powershell
   & $env:GODOT_PATH --headless --path <worktree>/AgentWars.Godot --import
   ```

5. **Take the pictures.** Take every picture in the table of the Design notes with:

   ```powershell
   & $env:GODOT_PATH --resolution 1920x1080 --path <worktree>/AgentWars.Godot -- <options>
   ```

   - Use a fresh scratch profile for each run, add `matches=<scratch>` where the table says, and save into `$Pictures/before`.
   - Read each run's output for `ERROR:` and `SCRIPT ERROR:` lines. Godot exits with 0 even when a script fails.
6. **Measure the noise.** Take `match.png`, `replay.png` and `lobby-options.png` a second time into `$Pictures/before-again`. Compare each pair with the comparison script, and write the counts to `$Pictures/noise.txt`.
7. **Check the pictures by eye.** Open each "before" picture with the Read tool and confirm it shows what the table says. A picture of an error screen or a blank window is no use, so fix the options and take it again.
8. **Remove the worktree.** Run `git worktree remove --force <worktree>`, and delete the scratch profiles.

**Checks.** Eleven pictures in `$Pictures/before`, the noise counts, and no `aw-reuse-before` worktree left (`git worktree list`). Other worktrees listed there belong to other sessions: leave them alone. Nothing in the repository changes in this phase.

**Documents.** None.

## Phase 15: `FreeChildren()` for Godot Nodes

**Goal.** One way to empty a node.

**Evidence.**
- The loop `foreach (Node child in x.GetChildren()) { x.RemoveChild(child); child.QueueFree(); }` appears in 31 files under `AgentWars.Godot`.
- It is wrapped as a private `Clear(...)` in `Chrome/BuildTab.cs:198`, `Chrome/ForcesTab.cs:249`, `Chrome/NetworkSeatTable.cs:359` and `Chrome/PlayersTab.cs:212`.
- It is written out inline in `TopBar` (2), `NetworkInviteColumn` (2), `ChartLegend`, `ChatHistoryView`, `LobbyScreen`, `FormColumns` and others.

**Steps.**
1. **Add `NodeHelpers`.** Add `AgentWars.Godot/NodeHelpers.cs`, an `internal static class NodeHelpers` with `public static void FreeChildren(this Node node)`. It removes and queues each child for freeing, in the same order as the loop. Rule 14 allows no new role suffix such as `Extensions`, and `Helpers` is on its list. The namespace `AgentWars.Godot` is visible from every folder below it, so callers need no new using.
2. **Replace the loops.**
   - Replace every loop that does exactly that, and delete the four private `Clear` methods.
   - A loop with a filter, a skipped child, a `Free()` in place of `QueueFree()`, or a missing `RemoveChild` stays as it is. List those in your report.
3. **Write the `.cs.uid`** for the new file.

**Checks.**
- `dotnet build` with no warnings.
- `dotnet test AgentWars.Guardrails.Tests --filter "FullyQualifiedName~GodotScriptUid"`.
- Grep for the loop again, and account for every remaining site in your report.

**Documents.** None.

## Phase 16: Small Godot Helpers

**Goal.** Remove four small duplications, and free lines in files at the 600-line limit.

**Evidence and steps.**
1. **Relief choice.**
   - **Evidence:** `options.ReliefGiven ? options.Relief : ClientSettings.NameOf(settings.Relief)` appears 8 times:
     - `Play/GameClient.cs:183`, `:212`, `:428`, `:443`
     - `Play/MatchLaunch.cs:81`
     - `Play/SoloLoadFlow.cs:141`
     - `Replay/ReplayScreen.cs:149`
     - a variant that parses the value in `Battles/BattleHostParts.cs:103`
   - **Change:** add `AgentWars.Godot/Play/ReliefChoice.cs` with `static string NameFor(MapLaunchOptions options, ClientSettings settings)`, and replace the identical copies. Leave the parsing variant unless it can call the helper and then parse, with no other change.
2. **Task faults.**
   - **Evidence:** `x.Exception?.GetBaseException().GetType().Name ?? "<fallback>"` appears 12 times. `x.Exception?.GetBaseException() ?? new InvalidOperationException("<message>")` appears 9 times. They are in `JoinFlow`, `LiveReplay`, `LoadGameFlow`, `SaveGameFlow`, `TitleContinue`, `RecordingHost`, `ReplayPlayer`, `HostedLobbyStage`, `GameClient`, `LobbyPreview`, `MatchLaunch`, `HostLoadFlow` and others.
   - **Change:** add `AgentWars.Godot/TaskFaults.cs` with `NameOf(Task task, string fallback)` and `CauseOf(Task task, string message)`. Each site keeps its own fallback and message text exactly.
3. **Console pan.**
   - **Evidence:** `BattleMap.FollowConsole`, `UnitsPerPixel` and `_shiftedPixels` at `Battles/BattleMap.cs:571-593` copy `Play/ConsolePan.cs` line for line.
   - **Change:**
     - Move `ConsolePan.cs` and its `.cs.uid` to `AgentWars.Godot/Terrain/` with `git mv`, change its namespace, and update its users.
     - Make `BattleMap` hold a `ConsolePan`. It calls `Follow(ViewShift?.Invoke() ?? 0f)` each frame, uses `UnitsPerPixel` where it used its own, and sets `Shifted = 0` wherever it reset `_shiftedPixels`.
     - Read every use of `_shiftedPixels` in `BattleMap` before you remove it.
     - `BattleMap` makes its rig in `_Ready` (`_rig = new CameraRig { … }`). Make the `ConsolePan` right after that line, because `UnitsPerPixel` is also read for the scale bar and `MetersPerPixel`.
4. **Coin position.**
   - **Evidence:** `CoinBottomOf` is identical at `Battles/BattleMap.cs:514-521` and `Play/MatchMap.cs:465-472`.
   - **Change:** move its body to a static helper in `AgentWars.Godot/Terrain/`, for example `MapScreenPoints.CoinBottomOf(...)`, with the parameters it reads. Both public `CoinBottomOf` methods stay, because other code calls them, and each becomes one call to the helper.
5. **Write the `.cs.uid`** for each new file.

**Checks.**
- `dotnet build` with no warnings.
- `dotnet test AgentWars.Guardrails.Tests --filter "FullyQualifiedName~GodotScriptUid"`.
- `BattleMap.cs`, `MatchMap.cs` and `GameClient.cs` each end shorter than before.

**Documents.** Search `doc/` for `ConsolePan`, and update the path if it is named.

## Phase 17: Style Factories for Panel Boxes, Button State Boxes and Padded Buttons

**Goal.** Build the common style boxes in one place in `ChromeTheme`, with no visible change.

**Evidence.**
- **Panel boxes.** About 17 hand-built panel `StyleBoxFlat`s, `new StyleBoxFlat { BgColor = …Panel, BorderColor = …Border … }` with `SetBorderWidthAll(1)` and a corner radius, in:
  - `Chrome/`: `ChartsDialog` (under `Charts/`), `BuildPopupParts:38`, `ChatPanel:534`, `ConsoleFrame:265`, `GameMenu:47`, `LobbyFrame:55`, `MessageWindow:108`, `ModalDialog:73`, `NetworkFrame:109`, `NetworkResultStrip:72`, `ProblemNotice:48`, `SettingsDialog:129`, `StackCallout:48`
  - `Replay/`: `ReplayPanel:354`, `ReplayResultPanel:69`
  - the two popover frames that Phase 19 handles

  Three private `PanelBox()` helpers already exist, in `NetworkFrame`, `ChatPanel` and `ReplayPanel`. The shadow `new Color(0, 0, 0, 0.35f)` appears in 7 files.
- **Button state boxes.** 16 loops of `foreach (string state in new[] { … }) AddThemeStyleboxOverride(state, …)` in:
  - `ModalDialog:132`
  - `ChartsDialog:310`
  - `StackCallout:239`
  - `LobbyParts:248`
  - `MessageWindow:247`
  - `SettingsDialog:185`
  - `BuildQueueCard`, `CommanderCardRow`, `FilterButtons`, `LobbyCommanders`, `PopupTabBar` and `ReadyButton`
- **Padded buttons.** `ModalDialog.DialogButton`, `ChartsDialog.ModalButton` and `StackCallout.SquareButton` are the same padded face and hover button, with padding 16×8, 14×6 and a given value.

**Steps.**
1. **Read `ChromeTheme`** (`AgentWars.Godot/Chrome/ChromeTheme.cs`), including its private `Box()` and public `PaddedButtonBox`.
2. **Add the factories** to `ChromeTheme`, or to a new `AgentWars.Godot/Chrome/ChromeBoxes.cs` if `ChromeTheme.cs` would pass 600 lines:
   - **`PanelBox(…)`** returns a new `StyleBoxFlat` with the panel background, the border color, a border width of 1 and a corner radius. It takes optional parameters for a different background, border, radius, content margins and shadow, and needs no more than 6 parameters, so group the shadow and margins in small records if needed. It sets a content margin only when the caller gives one, because a `StyleBoxFlat`'s unset content margin is -1, not 0, and setting it to 0 would change the layout. The same goes for every other field: set exactly what the old code set.
   - **`SetBoxes(Control control, StyleBox box, params string[] states)`** applies one box to each named state.
   - **`PaddedButton(Button button, int horizontal, int vertical)`** does what the three padded-button helpers do.
3. **Replace the sites.** Replace each site whose fields map exactly. For every site, write the before-and-after field table from the Design notes into your report, whether or not a picture covers it. Leave a site whose fields do not map exactly.
4. **Take the "after" pictures.** Build, then take the full picture set from the working tree into `$Pictures/after-boxes`, with the same options and scratch profiles as Phase 14. Use `--path AgentWars.Godot`.
5. **Compare.** Compare each picture with its "before" picture. Fix any real difference.

**Checks.**
- `dotnet build` with no warnings.
- `dotnet test AgentWars.Guardrails.Tests --filter "FullyQualifiedName~GodotScriptUid"`.
- The picture comparison passes for all eleven pictures.
- The field tables show no difference for the dialogs that no picture covers.

**Documents.** In `doc/ui-style-guide.md`, next to the `ChromeTheme` line, name `PanelBox`, `SetBoxes` and `PaddedButton` as the way to build a panel box, a button's state boxes and a padded button.

## Phase 18: Label Factory

**Goal.** One way to make a styled label, with no visible change.

**Evidence.**
- Across `AgentWars.Godot`, `AddThemeFontSizeOverride` appears 171 times, a `font_color` override 104 times and a `SemiBold` font override 64 times. 48 places set the size and the color on consecutive lines, and 16 of those are the 12 px muted text in 13 files.
- `Text(string, int, RgbColor, bool semibold)` is byte-identical at `Chrome/BuildQueueCard.cs:87` and `Chrome/ForcesUnitRow.cs:89`.
- Near copies of `Muted` and `Small` are at `LobbyParts:211`, `NetworkLobbyRows:190` and `:276`, `BattleHeader:197` and `JoinScreen:326`.

**Steps.**
1. **Add `ChromeLabels`.** Add `AgentWars.Godot/Chrome/ChromeLabels.cs` with:
   - `Make(string text, int? size = null, RgbColor? color = null, bool semibold = false)`: a new `Label`, with each override set only when its argument is given, in the order the existing code sets them.
   - `Muted(string text, int size = 12)`.

   Read how the existing code turns an `RgbColor` into a Godot `Color` and gets the SemiBold font, and use the same calls.
2. **Replace the label sites.**
   - Replace the two identical `Text` helpers, the `Muted` and `Small` copies whose overrides match exactly, and the size-and-color pairs that build a new `Label`.
   - Keep the per-site settings (`MouseFilter`, `ClipText`, `AutowrapMode`, `HorizontalAlignment`, size flags) as initializer properties at the call site: `ChromeLabels.Make(...)` then set them, or wrap the call in an object initializer.
   - Leave sites that restyle an existing label.
3. **Write the `.cs.uid`.**
4. **Take and compare the pictures.** Take the full picture set into `$Pictures/after-labels` and compare it with `$Pictures/before`.

**Checks.**
- `dotnet build` with no warnings.
- The uid guardrail.
- The picture comparison passes for all eleven pictures.

**Documents.** Add `ChromeLabels` to the `doc/ui-style-guide.md` sentence from Phase 17.

## Phase 19: Shared Popover Chrome

**Goal.** Build the two anchored popovers from shared parts, with no visible or behavioral change.

**Evidence.**

| Part | `Chrome/CommanderPopover.cs` | `Chrome/GameOptionsPopover.cs` |
|---|---|---|
| The frame in `_Ready`: a `StyleBoxFlat` with 10 px margins, radius 6 on each corner, shadow 12 at alpha 0.35, border 1 | 210-226 | 265-281 |
| Closing on Escape or a click outside, in an identical `_Input` override | yes | yes |
| A title row with a flat `ChromeIcons.Cross` close button | `Header()` | `Title()` |
| The placement that clamps the popover below or above its anchor | 463-468 | 141-144 |

`GameOptionsPopover.AddNickname` (356-362) re-implements `CommanderPopoverParts.Field` (`Chrome/CommanderPopoverParts.cs:37-47`), and adds only a placeholder color.

**Steps.**
1. **Add `PopoverChrome`.** Add `AgentWars.Godot/Chrome/PopoverChrome.cs`, a static class, not a base class (see the decisions log), with:
   - `Frame()`: the shared style box, built with `ChromeTheme.PanelBox` from Phase 17 if it maps exactly.
   - `TitleBar(string title, string closeTip, Action close)`: or the parameters the two headers really share. Read both first.
   - `Place(Rect2 anchor, Vector2 size, Rect2 window)`: the clamp, returning the position. Read both copies, and keep any difference as a parameter.
   - `CloseBy(InputEvent @event, Rect2 popover, Rect2 anchor)`: returns a small enum, such as `PopoverClose { None, Escape, PressOutside }`. Escape is a pressed, non-echo Escape key. PressOutside is a mouse press outside both the popover's global rectangle and the anchor's rectangle (`_anchorRect`), so a press on the anchor never closes the popover. That is exactly how both `_Input` overrides decide today.
2. **Use the parts in both popovers.** Each keeps its own `ZIndex` (20 and 21) and its own close side effects (`CommitKey`, `Keep`). Their `_Input` overrides keep the `Visible` and `IsVisibleInTree()` test, call `CloseBy(@event, GetGlobalRect(), _anchorRect)`, and then their own `Close()`. Only Escape marks the input handled (`GetViewport().SetInputAsHandled()`). A press outside does not, so the press still reaches what it landed on.
3. **Share the field.** Move `CommanderPopoverParts.Field` to `PopoverChrome.Field` or keep it where it is, and give it an optional placeholder color, so that `GameOptionsPopover.AddNickname` can call it.
4. **Write the `.cs.uid`.**
5. **Take and compare the pictures.** Take the full picture set into `$Pictures/after-popovers` and compare. `game-options.png` and `commander.png` must pass.
6. **Remove the pictures** once all three comparisons pass. Delete `$Pictures`, so that a later build on this machine takes fresh ones.

**Checks.**
- `dotnet build` with no warnings.
- The uid guardrail.
- The picture comparison.
- `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Commander|FullyQualifiedName~GameOption"` for the models behind them.

**Documents.** Add `PopoverChrome` to the Godot class lists in `doc/ux/new-game-dialog.md` and `doc/ux/opponent-tab-commander.md`.

## Rejected Candidates

The survey also found these. They are left out on purpose. Do not add them.

- **One shared map cache for every test project** (about 45 direct `GameMapLoader.Load` calls and 6 caches). It is safe only if no test changes a `GameMap`, and some tests load a fresh map on purpose.
- **A partial `SeatClient.Requests.cs`.** Rule 09 forbids spreading a class over `partial` files.
- **Grouping the parameters of `MatchView` and the protocol records.** They are a saved and wire format.
- **One layer setup for `BattleMap` and `MatchMap`.** Their `AddLayer` orders differ, which would change the drawing order.
- **Merging battle and strategic consultations, or `BattleReplyOrders` and `ReplyOrderRun`.** Their lifecycles and rules differ. The duplicate-stripping block they share sits on a parity path, with little gain.
- **One set of JSON options for `StoredJson`, `ViewJson` and `MessageCodec`.** They differ on purpose, for the save and wire formats.
- **Moving `MatchDatabase`'s write queue out.** It is concurrency code at medium risk.
- **Builders to shrink the 560-600-line test files.** Most of their length is required doc comments, and their factories are local to each file.
- **A shared Python argparse base, one `configure_logging`, one `GODOT_PATH` lookup.** The arguments, log formats and messages differ.
- **SQLite helpers.** `RowReader` and `RowWriter` already exist.
- **Hex neighbour loops.** `HexGrid.Disk` already covers them.
- **Form rows.** `FormColumns` already covers them.
