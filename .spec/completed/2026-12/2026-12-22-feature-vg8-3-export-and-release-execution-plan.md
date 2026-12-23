# Execution Plan: Export and Release (G8.3)

This plan builds Milestone G8.3 of [doc/devleopment-plan-godot-v2.md](../doc/devleopment-plan-godot-v2.md), the row "Export and release". It adds export presets for Windows, Linux and macOS, a scripted headless export, the dedicated host in each download with instructions, clean-machine tests, the notices bundle, and the port's own README and play documents. Two things are out of scope: making the repository public, and signing (G8.4). This work never creates a release, a tag or an upload, and never changes a GitHub setting. The release workflow may build more, but it still publishes nothing.

Read the decisions log first: [2026-12-22-feature-vg8-3-export-and-release-decisions.md](2026-12-22-feature-vg8-3-export-and-release-decisions.md). Its **User** rows bind you. The Agent rows explain the choices in the Design section below. When this plan and a User row disagree, the User row wins.

## How to Work With This Plan

- **Order.** Do the phases in order. A phase is done when:
  - it builds with no warnings,
  - it passes its own targeted checks,
  - it updates the documents that its change makes wrong.
  - Each phase is one commit when your run allows commits.
- **Reading.** Before a phase, read every file and document section that it names. This plan gives the contracts, and the code gives the details.
- **Names.** Type, file and function names here are proposals. Check each one against rule 14 and `doc/naming-conventions.md`. When the code already has a better name, use it and log the change as an Agent row.
- **Facts the plan can't know yet.** Phase 1 finds out what Godot's Linux and macOS exports really produce on this machine: file names, folder layout, warnings and runtime notices. Later phases read those facts from the Agent rows that Phase 1 logs. When a fact differs from what this plan expects, follow the fact, adapt the phase, and log an Agent row.
- **Stop and report** when a phase seems to need any of these:
  - a change to a User decision
  - a game rule
  - the match file format (version 9) or the protocol number (2)
  - a file that the other session owns (see Other Work)
  - signing with an identity, an Apple or Microsoft account, or any upload
  - the macOS export failing on Windows in a way that no option of the preset fixes

### Rules That Are Easy to Break

- **No path, key or password in a log line, a sentence, a document or a download.** The download must not hold the build machine's paths either. Tests use made-up folder names under the system temp folder.
  - Every process that a tool or a test starts gets an environment without `AGENT_WARS_OPENROUTER_KEY`, `AGENT_WARS_STAND_IN_KEY` and `AGENT_WARS_MATCH_PASSWORD`.
  - Every run of the client sets `APPDATA` and `LOCALAPPDATA` to scratch folders, and on Linux also `HOME` and the `XDG_*` folders. `tools.check_scene.scratch_environment` already does this, so reuse it.
- **`AgentWars.Core`, `AgentWars.Host` and `AgentWars.Presentation` never reference Godot.** Host and Presentation never reference each other. That is why Phase 2 moves the pack-folder search into Core.
- **Orienting comments** on every new C# type and member: a summary, then Purpose, When to use, Expected outcome and Exceptions (rule 04). Python functions get the "Why this exists / When to use / What to expect" docstring that `tools/export_client.py` uses.
- **No plan labels** in code, comments, test names, `doc/`, commit messages or the decisions log (rule 12). That means no phase numbers, decision numbers, or "G8.3" or "g83". The milestone name may stay in `doc/devleopment-plan-godot-v2.md`, where milestone names already appear.
- **Text for files, models and tests.** Use invariant culture, `StringComparison.Ordinal` and `\n` for every text that a test or a file reads. Python writes text with `encoding="utf-8", newline="\n"`.
- **Arguments.** A method takes at most six parameters (rule 10).
- **Line endings.** Keep each file's existing line endings. Some files use CRLF.
- **Tests that last.**
  - Wait for a condition, never for a duration. A limit may only catch a hang that lasts minutes.
  - Use no fixed port, no order between tests, and no leftovers of another test.
  - Every new test must pass on Windows and Linux: build paths with `Path.Combine` or `pathlib`, and match file name case exactly.
- **Python tools use only the standard library,** like `tools/release_package.py`. The pull request checks run `python -m unittest discover -s tools/tests -t . -p "test_*.py"`. Every new test file goes in `tools/tests` and must pass without Godot, Docker, a network or an export.
- **Isolation.**
  - Exports and scratch files go to `dist/` (git-ignored, used only through the documented tools) or to a new folder under the system temp folder.
  - Docker containers that this work starts are named `aw-g83-<something>`, through the tool's `--name-prefix aw-g83-` option, and are removed afterward. Never stop, change or reuse the developer's own containers, images or volumes.
  - Stop only processes that you started, by process id.
  - Never use `git stash`.
- **The interface matches the reference's.** Read **The Interface Matches the Reference** in [doc/ux-specification.md](../doc/ux-specification.md) before Phase 8. Each remaining difference goes under Known Deviations in its element document, with the reason.

### Other Work

Another session builds `feature/column-layout-fixes` in `../agent-wars-godot`. Never open, build in or write to that folder. Its plan and decisions log may be read at `F:/Projects/Personal/agent-wars-godot/.spec/2026-12-22-feature-column-layout-fixes-*.md`.

- **What it touches.**
  - `SettingsRows` (This computer and About tabs), the About page builder, `MatchOptionsPage`, `GameOptionsPopover`, `CommanderPopover`, `NetworkSetupColumn`, maybe `LobbyScreen`, and `LoadSavedDialog`.
  - A shared layout model in `AgentWars.Presentation` with a Godot container.
  - A `panel=<name>` launch option: the launch-option parsing, AGENTS.md and the launch documents.
  - The `doc/ux` element documents of those dialogs.
- **Keep clear of all of them.** In particular, add or change no row of the Settings dialog's About or This computer pages, not even for licenses, notices or a link to the guide. If something seems to need one, leave it out and name it in your report as a follow-up for after that branch merges.
- **What this plan touches in the client:**
  - `GameMenuModel.cs`, `GameMenuHost.cs`, `TopBar.cs`, and one or two lines of `AgentWars.Godot/Play/MatchChrome.cs`, where `Bar.SettingsButton.Pressed` is wired today
  - one new file in `AgentWars.Presentation/Panels`, and one in `AgentWars.Godot/Chrome`
  - `using` lines in `MapView.cs`, `MapLaunchActions.cs` and `GameClient.cs`
  - the documents `doc/ux/game-menu.md`, `doc/ux/top-bar.md`, `doc/ux/control-tooltips.md` and one line of `doc/ux-specification.md`
- **Shared status lines.** `AGENTS.md` and `README.md` hold status lines that both sessions may edit. Edit only the lines your work changes. In AGENTS.md that means the Commands list, the `--data` sentence and the export paragraphs.

### Files Near Their Size Limit

Rule 09: 600 lines is desirable and 1,000 is the hard limit. Check each file you edit with `wc -l` after each phase.

| File | Lines now | Phases | What to do |
|---|---|---|---|
| `tools/export_client.py` | 437 | 3, 4 | The platform table goes in a new `tools/export_platforms.py`. Stay at 560 or fewer |
| `tools/release_package.py` | 254 | 5 | Archive writing goes in a new `tools/release_archive.py` |
| `tools/tests/test_export_client.py` | about 340 | 3 | New tests go in `tools/tests/test_export_platforms.py` |
| `AgentWars.Godot/Chrome/TopBar.cs` | 475 | 8 | 20 lines at most |
| `AgentWars.Godot/Play/GameMenuHost.cs` | 159 | 8 | 15 lines at most |
| `AgentWars.Godot/Play/MatchChrome.cs` | 558 | 8 | 5 lines at most, so it stays under 600 |

### Commands

Run these from the repository root in PowerShell. Read `GODOT_PATH` again first, because a shell started before it was set does not see it:

```powershell
$env:GODOT_PATH = [Environment]::GetEnvironmentVariable('GODOT_PATH', 'User')
dotnet build
dotnet test AgentWars.Core.Tests --no-build --filter "FullyQualifiedName~<name>"
dotnet test AgentWars.Host.Tests --no-build --filter "Category!=TwoProcess&FullyQualifiedName~<name>"
dotnet test AgentWars.Presentation.Tests --no-build --filter "FullyQualifiedName~<name>"
dotnet test AgentWars.Guardrails.Tests --no-build
python -m unittest tools.tests.test_export_client tools.tests.test_export_platforms tools.tests.test_release_package tools.tests.test_release_archive tools.tests.test_clean_machine
python tools/check_scene.py
```

- **Build first.** Stop when the build fails or warns, because a test run on an old build proves nothing.
- **MSB3021.** If `AgentWars.Host.Tests.exe` fails to copy with MSB3021, build and test that project with `-p:OutDir=F:/Projects/Personal/agent-wars-godot-map/AgentWars.Host.Tests/bin/<a new folder name such as alt20>/`.
- **Check that each filter ran at least one test.**
- **Guardrails** run at the end of every phase that adds or moves a C# type, or changes a workflow, a vendored notice or a text file's encoding.
- **When a phase changes `AgentWars.Godot`,** run `python tools/check_scene.py` after the build. If Godot is not installed, say so and don't call the check passed.
- **What no phase runs:**
  - no full suite, no `TwoProcess` test, no end-to-end test and no smoke test
  - no export of all 24 maps
  - no clean-machine run against a full download

  Phases may export with `--maps none` or with one small map (`western_europe`). The "Try the feature" and "Final review and full tests" stages run the full export, `python -m tools.release_package` and the clean-machine checks.

---

## Design

This section settles what the milestone leaves open. Each choice that is not a User row is an Agent row in the decisions log.

### What Each Download Holds

Each archive has one top folder, named like the archive.

| | Windows | Linux | macOS |
|---|---|---|---|
| Archive | `AgentWars-<version>-windows-x86_64.zip` (unchanged) | `AgentWars-<version>-linux-x86_64.tar.gz` | `AgentWars-<version>-macos-universal.zip` (the architecture as Phase 1 finds it) |
| Game program | `AgentWars.exe`, `AgentWars.pck` (no `AgentWars.console.exe`: the preset's `debug/export_console_wrapper=1` makes one for debug exports only) | `AgentWars.x86_64`, `AgentWars.pck` | `AgentWars.app`, with `AgentWars.pck` inside it |
| .NET and the host | `data_AgentWars.Godot_windows_x86_64/` with `AgentWars.Host.exe` | `data_AgentWars.Godot_linuxbsd_x86_64/` with `AgentWars.Host` (names from Phase 1) | Inside `AgentWars.app/Contents/Resources/`, at the path that Phase 1 records |
| Next to the program | `data/generated/` (all 24 maps), `LICENSE`, `THIRD-PARTY-NOTICES.md`, `OFL.txt`, `licenses/`, `README.md`, `DEDICATED-HOST.md`, `dedicated-host.json` | the same | the same, next to `AgentWars.app` |

- **The packs stay beside the program on every platform.**
  - The client already walks up from its program's folder to the first `data/generated/SHA256SUMS` (`PackFolderLocator`). On macOS it starts in `AgentWars.app/Contents/MacOS` and reaches the top folder.
  - Adding files inside the `.app` after Godot exported it would break the bundle's seal, so the packaging never does that.
  - A macOS player removes the quarantine attribute from the whole folder before the first start, and `README.md` says how. That also stops macOS from running the app from a random read-only copy (app translocation), where it could not see `data/`.
- **The dedicated host is the one that Godot already publishes into the data folder.**
  - The client references `AgentWars.Host`, so every export holds its program with its own copy of the runtime. Today's Windows export shows `AgentWars.Host.runtimeconfig.json` with `includedFrameworks`, and `hostfxr.dll` and `coreclr.dll` beside it, which means the host needs no installed .NET.
  - No second publish and no launcher script are added.
  - `DEDICATED-HOST.md` gives each platform's path to the host program.
- **The host finds the packs by itself** (Phase 2). The rule is the client's: the nearest `data/generated/SHA256SUMS` above the program's folder. In a download that is the top folder's `data/generated`. In the repository it is the committed `data/generated`. `--data` still wins.
- **Linux is a `.tar.gz`.** The modes are set from a table: `0755` for the game program, the host program, `createdump`, every `*.so` and every folder, and `0644` for everything else. The files come from an export made on Windows, so the archive writer sets the modes and never copies them from disk.
- **macOS is a `.zip` with Godot's own `.app` entries.**
  - On Windows, Godot writes the macOS export as a `.zip` that holds `AgentWars.app`. The release archive copies each entry of that zip, with its `ZipInfo` (and so its Unix mode bits), below the top folder, then adds the other files.
  - The `.app` is never unpacked to disk on Windows, because that would lose its modes and any symbolic links.
  - Godot's own `.zip` is not itself in the download.
- **macOS gets Godot's built-in ad-hoc code signature** (`codesign/codesign` built-in, with no identity). It needs no certificate and no account, and it is not the publisher signing that G8.4 covers.
  - Apple Silicon Macs refuse to run code with no signature at all.
  - Notarization stays off.
  - If the host program inside the bundle has no signature, `DEDICATED-HOST.md` gives the one command that signs it ad hoc on the Mac (`codesign --force --sign - <path>`), marked untested.
- **The bundle identifier** is `io.github.michael-kitchin.agent-wars`. The owner's GitHub user name is already public in every repository link.

### The Platform Table

A new module, `tools/export_platforms.py`, holds one frozen dataclass per platform and nothing that runs Godot. `export_client`, `release_package`, `release_archive` and `clean_machine` all read it. The proposed fields:

| Field | Windows | Linux | macOS |
|---|---|---|---|
| `key` (the `--platform` value) | `windows` | `linux` | `macos` |
| `preset` (name in `export_presets.cfg`) | `Windows` | `Linux` | `macOS` |
| `export_file` (what Godot writes) | `AgentWars.exe` | `AgentWars.x86_64` | `AgentWars.zip` |
| `archive_suffix` | `windows-x86_64.zip` | `linux-x86_64.tar.gz` | from Phase 1, such as `macos-universal.zip` |
| `data_folder_glob` | `data_*` | `data_*` | `AgentWars.app/Contents/Resources/data_*` (from Phase 1) |
| `host_program` | `AgentWars.Host.exe` | `AgentWars.Host` | `AgentWars.Host` |
| `pack_file` (the `.pck`, relative to the export folder) | `AgentWars.pck` | `AgentWars.pck` | inside `AgentWars.app/Contents/Resources/` (from Phase 1) |
| `data_folder_count` | 1 | 1 | from Phase 1: 1, or 2 for a universal app with a data folder per architecture |
| `runs_here` | True on Windows | False | False |
| `executables` (patterns that get `0755` in a tar) | none | the game program, `data_*/AgentWars.Host`, `data_*/createdump`, `*.so` | none, because the zip entries keep Godot's modes |

### The Scripted Headless Export

`python -m tools.export_client --platform windows|linux|macos` (default `windows`, so every existing command and `dist/windows` stay as they are). The default output is `dist/<platform>`.

1. Godot runs `--headless --export-release <preset> <output>/<export_file>`, as it does today for Windows.
2. The export check (`find_export_problems`) checks the platform's own files.
   - For macOS it reads the names inside the exported zip.
   - It allows only the export warnings that Phase 1 records, each matched by its exact text in a constant tuple named per platform, with a comment that says why it is harmless. Every other `WARNING:` or `ERROR:` line still fails.
3. The maps, the notices and the dedicated host's instructions are copied next to the program, as today.
4. The runtime notices check (`find_notice_problems`) finds every `AgentWars.Godot.runtimeconfig.json` through the platform's data folder glob, inside the zip for macOS. All copies must name the same `Microsoft.NETCore.App` version, and `licenses/` must hold exactly that version's folder.
5. The start check and the picture run only when `runs_here` is true. Otherwise the tool prints one line saying that the program was not started on this machine. The clean-machine check covers Linux.

### The Notices Bundle

Every download carries the license, the notices, the fonts' license and the whole `licenses/` folder, as the Windows download does now. Phase 1 compares `THIRD-PARTY-NOTICES.TXT` and `LICENSE.TXT` of the runtime packs that the Linux and macOS exports download into the NuGet cache (`microsoft.netcore.app.runtime.linux-x64`, `.osx-x64`, `.osx-arm64`) with `licenses/dotnet-runtime-<version>/`.

- **When they are identical,** the one folder serves every platform. `licenses/README.md` and `doc/licensing-and-data-v1.md` say so.
- **When any differs,** stop and report. The vendored notices guardrail expects one runtime folder, and changing that layout is a decision for the user.

The macOS and Linux templates add no package that ships. Godot's `COPYRIGHT.txt` already covers every platform's bundled libraries, and `SQLitePCLRaw`'s native libraries for each platform are already in `THIRD-PARTY-NOTICES.md` under that package. The notices bundle adds no row to the Settings dialog's About page (Other Work).

### The Release Package

`python -m tools.release_package --platform windows|linux|macos|all` (default `all`), with `--tag` or `--untagged` as today.

- **For each platform:**
  1. It exports with all 24 maps and copies `README.md`.
  2. It checks the folder (and, for macOS, the entries of Godot's zip) against the platform's required and forbidden patterns and the pack sums.
  3. It writes the archive.
- **Sums.** One `SHA256SUMS.txt` in the output folder lists every archive that the run wrote, one line each, in the order windows, linux, macos.
- **Required patterns** are today's list, with these changes:
  - The program, `AgentWars.pck`, `data_*/AgentWars.Godot.dll` and `data_*/AgentWars.Host.exe` become patterns of the platform table. On macOS all four sit inside `AgentWars.app` (the paths from Phase 1), so none of them is at the top.
  - Today a pattern with `*` must match exactly one file. A universal macOS app may hold one data folder per architecture, so the platform table also says how many data folders the export has (from Phase 1), and each data-folder pattern must match exactly that many files, one in each data folder.
  - `DEDICATED-HOST.md` and `dedicated-host.json`
- **Forbidden patterns** are the same on every platform.
- **`--platform all` builds every platform before it fails,** so that one run reports every problem. Each problem is prefixed with the platform key. The exit code is 1 when any platform failed, and no `SHA256SUMS.txt` is written then.

### Clean-Machine Checks

A new package, `tools/clean_machine/`, run as `python -m tools.clean_machine linux|windows --download <archive or export folder> [--name-prefix aw-clean-] [--keep-image] [--picture]`.

- **A folder is accepted for development.** The tool first writes it into a scratch archive with `tools.release_archive`, so the Linux modes come from the same code as the release.
- **`linux`** runs in Docker, in a container named `<name prefix><8 random hex characters>` (default prefix `aw-clean-`), started with `--rm` from the image `ubuntu:24.04`.
  - The archive is mounted read-only, and so is `tools/clean_machine/linux_check.sh`, each with `--mount type=bind,source=<absolute path>,target=<path in the container>,readonly` and not `-v`, because a Windows drive letter's colon breaks `-v`. The tool passes each container path as a list item, never through a shell, so that Git Bash does not rewrite it. The `docker` process itself also gets the scrubbed environment (no secret variable); a POSIX `sh` script with no Python. Python would pull in libraries that the game may need and so hide a missing one.
  - The tool first checks that Docker answers (`docker version`), and when it does not, it prints one sentence that Docker is not running and exits with 1. A stage that meets this says the check did not run, and never calls it passed.
  - The container installs exactly the packages of `LINUX_PACKAGES` (a constant in the package), and nothing else: `apt-get update` and `apt-get install -y --no-install-recommends <packages>`, both skipped when the list is empty. Then the script:
    1. Extracts the archive with `tar` inside the container, so the modes are real.
    2. Starts the client: `./AgentWars.x86_64 --headless --quit-after 120`, with `HOME` and the `XDG_*` folders under a scratch folder. It requires the ready line of `tools/check_scene.py` and no line that starts with one of its error prefixes. The tool passes both in as arguments, so there is one source. If a clean container makes the client print a `WARNING:` line that is harmless there, it goes in a constant tuple of allowed lines, matched by exact text with a comment that says why, as for the export warnings, and an Agent row records it. Never loosen the prefix rule itself.
    3. Writes a settings file: `port` 0, map `western_europe`, `turns` 2, one human seat and one AI seat.
    4. Starts `AgentWars.Host dedicated --settings … --matches … --logs …` with no `--data`, which proves that the host finds the download's packs. It waits for `Listening on port N`, with a five-minute limit.
    5. Runs `AgentWars.Host join --seat 1 --port N`. The joiner is in control with every seat filled, so it starts the match. The host ends it after two turns.
    6. Requires both programs to exit with 0, and `The match ended` in the host's output.
    7. Prints `CLEAN CHECK PASSED` or `CLEAN CHECK FAILED: <reason>` and exits with 0 or 1.
  - The image is pulled when it is missing and removed afterward only if this run pulled it. `--keep-image` keeps it.
  - The container is removed in a `finally`, by its name, even after a failure.
- **`windows`** runs on this machine, with the same steps written in Python:
  - The archive is unpacked into a new temp folder outside the repository.
  - The environment comes from `scratch_environment`, with every `PATH` entry that holds a `dotnet` program removed and `DOTNET_ROOT*` unset, which proves that no installed .NET is used. The three secret variables are removed too.
  - It runs the client the way `export_client.start_exported_program` does (`AgentWars.console.exe` when the export has one, which a release export does not, otherwise `AgentWars.exe`), and `AgentWars.Host.exe` for the host and the joiner. Reuse that choice instead of naming the console program.
  - It is not a clean machine. The release checklist keeps the owner's test on a clean Windows machine.
- **The Linux check is headless, so it does not prove that the client draws.** A desktop also needs X11 or Wayland and a Vulkan driver, which a desktop Ubuntu already has and an `ubuntu:24.04` container does not. Two things follow:
  - The README's Linux section says that the game needs a graphics driver with Vulkan, and the release checklist keeps the owner's test on a real Linux desktop, which G8.5 already asks for.
  - `--picture` (Linux only, off by default and off in the release workflow) also installs `LINUX_PICTURE_PACKAGES` (likely `xvfb`, `xauth` and `mesa-vulkan-drivers` for the software Vulkan driver, plus the X11 libraries that Godot loads) and takes a picture with `xvfb-run` and the client's own `screenshot=` option, as `export_client.take_picture` does on Windows, on `western_europe`. It is tried once in Phase 6. If Godot cannot draw a picture with the software driver within a limit of minutes, drop the option, keep the README sentence, and log an Agent row.
- **macOS has no check.** It is exported only, and the README and the checklist say so.
- **`LINUX_PACKAGES`** starts empty. Phase 6 finds the shortest list that passes, which is likely the ICU and OpenSSL libraries, by trying it in the container. The README's Linux section lists the same packages, and a unit test reads `README.md` and requires each package name in its `apt` line, so the instructions and the check cannot drift apart. When the final list is empty, the README has no `apt` line and the test requires that it has none.

### The Release Workflow

`.github/workflows/release.yml` keeps its triggers, `contents: read`, its pins and its refusal to publish.

- **The `package` job** runs `python -m tools.release_package --no-picture --platform all …`. It keeps three artifacts, each for 14 days:
  - `AgentWars-windows`, `AgentWars-linux` and `AgentWars-macos`
  - each holding its archive and the shared `SHA256SUMS.txt`, by explicit paths: `dist/release/*-windows-x86_64.zip`, `dist/release/*-linux-x86_64.tar.gz` and `dist/release/*-<the macOS suffix>`, so that no artifact takes another platform's archive. Today's `dist/release/*.zip` would put the macOS zip into the Windows artifact.
  - Its `timeout-minutes` stays 120 unless the later stages' timing of the three exports on this machine suggests a runner would come near it. Then raise it and log an Agent row.
- **A new job, `linux-clean-check`,** on `ubuntu-24.04`, with `needs: package`, no secrets and no environment:
  - it checks out the repository with `persist-credentials: false`
  - it sets up Python 3.13 with `actions/setup-python`, pinned to the same commit as the `package` job's, so the tools run on the version that the pull request checks use (the runner's own `python3` is 3.12)
  - it downloads the `AgentWars-linux` artifact with `actions/download-artifact`, pinned to a full commit id with its major version in a comment
  - it runs `python -m tools.clean_machine linux --download <the tar.gz>`
- **Pinning download-artifact.** Find the commit id with the steps of [doc/release-checklist.md](../doc/release-checklist.md), Updating an Action in the Release Workflow, and add the action to the list there.

### How to Play and Help

These follow the User rows. The guide's address is `https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/how-to-play.md`.

- **A new Presentation class, `AgentWars.Presentation/Panels/HowToPlayGuide.cs`,** holds three constants: `Url`, `Tip` and `FailedText`.
  - `Tip` is the reference's sentence: "Open the How to play guide on GitHub in your web browser."
  - `FailedText` is also the reference's: "The How to play guide could not be opened in the browser."
- **`GameMenuModel`** makes How to play an enabled entry with `HowToPlayGuide.Tip`, always.
- **A new Godot class, `AgentWars.Godot/Chrome/GuideOpener.cs`,** has one static method:
  - It calls `OS.ShellOpen(HowToPlayGuide.Url)`.
  - When the result is not `Error.Ok`, it logs one line with the error's name, and no address because the address is fixed, and shows `FailedText` as an error toast.
  - The reference does the same.
  - The toast arrives as a parameter, such as an `Action<string>`, so that the menu host and the top bar can both pass theirs.
- **`GameMenuHost`** calls the opener for `GameMenuAction.HowToPlay`.
- **`TopBar`'s Help** becomes enabled, with the same tip. Its press calls the same opener. Expose the button as `HelpButton` in the same way as `SettingsButton`, and wire it where `Bar.SettingsButton.Pressed` is wired, in `MatchChrome`, with the toast that the match chrome already shows.
  - The battle header keeps Help as it keeps Settings.
  - The new-game bar has no Help, as before.
- **Known Deviations** in `doc/ux/top-bar.md`: the reference keeps Help disabled ("Help is not available in this version."), and the port opens the guide by the user's choice.

### The Play Documents

- **`doc/how-to-play.md`, the port's guide.**
  - It follows the headings and order of the reference's `doc/how-to-play.md` at `v3.10.3` (`git -C ../agent-wars-public show v3.10.3:doc/how-to-play.md`). Each statement is checked against the port's own documents (`doc/ux/*.md`, `doc/combat-rules-v4.md`, `doc/multiplayer-v1.md`, `doc/save-files.md`, `doc/ux/input-map.md`) and describes the port.
  - It is text only. Each reference picture becomes nothing, or one sentence where the picture carried a fact.
  - It adds the port's own sections:
    - Playing With Friends: hosting, joining, a password, the firewall, rejoining and a host with no player, with a link to the dedicated-host guide.
    - The 3D map's camera: drag, wheel, Q and E, Home.
    - Two to six sides.
    - Recordings of the Electron game.
  - It ends with **About This Guide**: it follows the Electron game's guide, it has no pictures yet, and it lists the reference's pictures that it leaves out, by their captions (User row).
  - Links are relative to `doc/`. The guide is read on GitHub, and is not shipped in the downloads.
- **`doc/dedicated-host.md`, the player-facing instructions for running the host with no window.**
  - It covers what the host is, where it is in each download, a first run with the sample settings file, and the settings with a link to the table in `doc/multiplayer-v1.md`, Dedicated Hosts. It also covers:
    - keys and the password in each platform's shell (PowerShell `$env:NAME = …`, `export NAME=…` in bash), never in the file
    - letting others in: the firewall, and `listen` set to `network`
    - stopping it, and the exit codes
    - where the log and the match files go on each platform
    - joining it from the game
  - macOS is marked as built but untested, with the quarantine and ad-hoc signing commands.
  - The export copies it into every download as `DEDICATED-HOST.md`, with `doc/samples/dedicated-host.json` as `dedicated-host.json`.
  - Its links are absolute GitHub links, because the copy in the download can't follow relative ones. A unit test requires that it has no relative link.
- **`README.md`, the port's own README** (User row).
  - It is version-neutral and points to the latest download on the releases page.
  - It offers Windows and Linux, and says that the macOS build exists but waits for a test on a real Mac and for signing.
  - It keeps the status, Play With Friends, reporting, building and License content of today's README.
  - Its sections:
    - Install on Windows.
    - Install on Linux: unpack, the `apt` line of `LINUX_PACKAGES`, a graphics driver with Vulkan (the clean check runs headless, so it does not cover this), and `./AgentWars.x86_64`. A typed key is kept in memory only.
    - macOS (later), with the quarantine command for those who try the build.
    - A host with no player: one paragraph, a pointer to `DEDICATED-HOST.md` beside the program, and an absolute GitHub link to `doc/dedicated-host.md`.
    - How to play: an absolute GitHub link to `doc/how-to-play.md`.
  - The README ships in every download, where only `LICENSE` and `THIRD-PARTY-NOTICES.md` sit beside it. So those two stay relative links, as today, and every other link is an absolute GitHub link.
  - The preview's notes (`0.1.0-preview.1`, Windows, the bugs that the preview still has) shrink to one short paragraph, because that download is still the first one that G8.5 publishes.

---

## Phases

### Phase 1: Linux and macOS Export Presets, and What They Produce

**Read:**
- `AgentWars.Godot/export_presets.cfg`
- `tools/export_client.py`
- `tools/check_scene.py`
- AGENTS.md, Godot Setup
- Godot's export documentation for the options you set

**Do:**
1. Add `[preset.1]` named `Linux`, with the platform name that Godot 4.7 writes for Linux.
   - Architecture `x86_64`, `binary_format/embed_pck=false`, `dotnet/include_debug_symbols=false` and `dotnet/embed_build_outputs=false`.
   - The other options take Godot's defaults.
   - Copy the general keys (`export_filter`, `script_export_mode` and so on) from the Windows preset.
2. Add `[preset.2]` named `macOS`, platform `macOS`.
   - `binary_format/architecture="universal"`, `application/bundle_identifier="io.github.michael-kitchin.agent-wars"`, and `application/short_version` and `application/version` set to `0.1.0`.
   - `codesign/codesign` set to Godot's built-in ad-hoc value, `notarization/notarization` off, and `dotnet/include_debug_symbols=false`.
   - Write the presets by hand. Don't open the editor to add them: that needs mouse and keyboard input, which no agent may send. Take the exact option names and enum values from Godot's own class reference, written headless into a new temp folder outside the repository with `& $env:GODOT_PATH --headless --doctool <temp folder>` (read `EditorExportPlatformLinuxBSD.xml` and `EditorExportPlatformMacOS.xml`), or from Godot 4.7's export documentation. The export itself (step 3) reports an unknown or invalid option.
3. Build, then run each export by hand to a new temp folder outside the repository, with the Godot console program:

   ```powershell
   dotnet build AgentWars.Godot
   & $env:GODOT_PATH --headless --path AgentWars.Godot --export-release Linux <temp>/linux/AgentWars.x86_64
   & $env:GODOT_PATH --headless --path AgentWars.Godot --export-release macOS <temp>/macos/AgentWars.zip
   ```

   - **Universal fails.** If the macOS export fails because the universal architecture needs ETC2/ASTC textures, set `rendering/textures/vram_compression/import_etc2_astc=true` in `project.godot`, import again (`--headless --import`), and log it as an Agent row.
   - **Universal still fails** for a .NET reason after that. Try `arm64`, log it, and change the archive suffix in the platform table.
   - **Nothing works.** If no macOS export works from Windows, stop and report.
4. Record these facts as Agent rows, one sentence each:
   - the Linux file names and the data folder's name
   - whether the host's runtime configuration names `includedFrameworks` on Linux and macOS
   - the path of the data folders inside `AgentWars.app`, how many there are, and where `AgentWars.pck` is
   - whether Godot's zip keeps Unix modes on `Contents/MacOS/AgentWars` and on the host program (read `ZipInfo.external_attr >> 16` with a short Python snippet)
   - whether the host program inside the bundle is signed, when you can tell from the export's output
   - the exact text of every `WARNING:` line of each export, each with whether it is harmless
5. Compare the runtime notices of the Linux and macOS runtime packs with `licenses/dotnet-runtime-<version>/`, byte for byte. Record the result as an Agent row. Stop and report if they differ (Design, The Notices Bundle).
6. Delete the temp exports.

**Verify:**
- Both exports end without an `ERROR:` line, and with no `WARNING:` line other than the ones recorded.
- `python tools/check_scene.py` passes, because `project.godot` may have changed.

**Commit:** "Add Linux and macOS export presets".

### Phase 2: The Host Finds the Packs Beside Itself

**Read:**
- `AgentWars.Presentation/Elevation/PackFolderLocator.cs` and its tests
- `AgentWars.Host/Runner/PackFolders.cs`
- `AgentWars.Host.Tests/Runner/PackFoldersTests.cs`
- the callers of `PackFolderLocator` (`MapView.cs`, `MapLaunchActions.cs`, `GameClient.cs`, `InstalledMapsTests.cs`, `ElevationPackTests.cs`)
- `doc/multiplayer-v1.md`, Dedicated Hosts
- `doc/architecture-v1.md`, wherever it says how the packs are found (search for `SHA256SUMS` and `slnx`)

**Do:**
1. Move `PackFolderLocator` to `AgentWars.Core/Maps/PackFolderLocator.cs`, namespace `AgentWars.Core.Maps`, unchanged.
   - Move its test to `AgentWars.Core.Tests/Maps/PackFolderLocatorTests.cs`.
   - Update the `using` lines of every caller. Change nothing else in them.
2. In `PackFolders.Find`, keep `--data` first. Otherwise return `PackFolderLocator.Find([programFolder])`, where `programFolder` is `AppContext.BaseDirectory`.
   - Give the method an internal overload that takes the program folder, for the tests.
   - Catch `DirectoryNotFoundException` and throw a new one with today's sentence, "The map packs were not found. Give the folder with --data.". The locator's own message lists folders, and that can show a home folder.
   - The walk to `AgentWars.slnx` goes away. In the repository the locator finds the committed `data/generated/SHA256SUMS` on its way up.
3. Update the orienting comments of both methods.

**Tests** (in `PackFoldersTests` or a new `PackFoldersFindTests.cs`). Each uses a temp folder:
- A layout like a download (`top/data/generated/SHA256SUMS`, with the program in `top/data_AgentWars.Godot_x/`) finds `top/data/generated`.
- `--data` wins over a found folder.
- With nothing above the program, the exception holds the sentence above and no path.

**Documents:**
- `doc/multiplayer-v1.md`, Dedicated Hosts: the sentence that says the Windows download needs `--data` now says that the host finds the download's packs by itself.
- AGENTS.md, Playing a Match: `--data` "defaults to `data/generated` beside `AgentWars.slnx`" becomes the nearest `data/generated` with a `SHA256SUMS` above the program.
- `doc/architecture-v1.md`, if it describes the search.
- README.md's "A host with no player" paragraph waits for Phase 11.

**Verify:** build, the Core and Host filters for the locator and `PackFolders`, the Presentation tests of `InstalledMaps` and `ElevationPack`, the guardrails, and `python tools/check_scene.py`.

**Commit:** "Let the host program find the map packs of its download".

### Phase 3: The Export Script Knows Every Platform

**Read:**
- `tools/export_client.py` and `tools/tests/test_export_client.py`
- the Agent rows of Phase 1
- Design: The Platform Table and The Scripted Headless Export

**Do:**
1. Create `tools/export_platforms.py`:
   - the platform dataclass and the three platforms
   - `platform_for(key) -> ExportPlatform`, which raises `ValueError` for an unknown key and names the known ones
   - the allowed export warnings of each platform, each with its comment
2. In `export_client.py`:
   - Add `--platform` (default `windows`), and make the default output `dist/<platform>`.
   - `export_client(...)` takes the platform. Bundle its options in a small dataclass if it would pass more than six arguments.
   - `find_export_problems` checks the platform's program and assembly. It reads the zip's names for macOS, and drops only the allowed warning lines.
   - `find_notice_problems` reads every runtime configuration through the platform's glob, or from inside the zip.
   - `prepare_output` tries to open the platform's program files.
   - The start check and the picture run only when `runs_here`. Otherwise print "The <platform> program was not started on this machine."
3. Leave the Windows behavior and its tests as they are. Every existing test must still pass unchanged, apart from calls whose signature changed.

**Tests** in a new `tools/tests/test_export_platforms.py`:
- the table: every key resolves, an unknown key is refused, and the archive suffixes are distinct
- the export check for a fake Linux folder and for a fake macOS zip, built in a temp folder: good, a missing program, a missing assembly, and an unlisted warning
- the notice check over two runtime configurations that agree and two that disagree

**Documents:** AGENTS.md, Commands and the export paragraph of Running the Map: `--platform`, and that Linux and macOS are exported but not started here.

**Verify:**
- `python -m unittest tools.tests.test_export_client tools.tests.test_export_platforms`
- then the real exports, which may take a few minutes each:

  ```powershell
  python -m tools.export_client --platform linux --maps none --clean
  python -m tools.export_client --platform macos --maps none --clean
  ```

  Both must end with "Export passed".

**Commit:** "Export the client for Linux and macOS from the export script".

### Phase 4: The Dedicated Host's Instructions in Every Export

**Read:**
- `doc/multiplayer-v1.md`, Dedicated Hosts
- `doc/samples/dedicated-host.json`
- README.md, Play With Friends
- `AgentWars.Host/Runner/RunnerOptions.cs`, `UsageText`
- `doc/ux/join-screen.md`, for how a player joins

**Do:**
1. Write `doc/dedicated-host.md`, following Design: The Play Documents.
   - Use the paths that Phase 1 recorded, and the platform table's names.
   - Every command must be one that the usage text accepts.
   - Use `doc/samples/dedicated-host.json` as it is. If it doesn't suit a first run, change the sample itself, so that there is still one sample, and keep `doc/multiplayer-v1.md` true.
   - Follow **How to Write `doc/` Changes** in [doc/README.md](../doc/README.md), and rule 16.
2. In `export_client.py`, extend the notice copy, or add `copy_guides`, to copy `doc/dedicated-host.md` as `DEDICATED-HOST.md` and `doc/samples/dedicated-host.json` as `dedicated-host.json` into every export.
3. Register the new document in the index of [doc/README.md](../doc/README.md), with a role and a status. Link it from `doc/multiplayer-v1.md`, Dedicated Hosts.

**Tests:**
- In `test_export_client`: both files land next to the program.
- A new test reads `doc/dedicated-host.md` and requires that every Markdown link is absolute (`https://`), because the copy is read outside the repository.

**Verify:** `python -m unittest tools.tests.test_export_client tools.tests.test_export_platforms`.

**Commit:** "Ship instructions for the host with no player in every export".

### Phase 5: The Release Package for Every Platform

**Read:**
- `tools/release_package.py` and `tools/tests/test_release_package.py`
- Design: What Each Download Holds, and The Release Package

**Do:**
1. Create `tools/release_archive.py`:
   - `write_zip(folder, path)`: moved unchanged from `release_package`. Update its imports and tests.
   - `write_tar_gz(folder, path, platform)`: entries in ordinal order, below the top folder, with modes from the platform's `executables`, `uid` and `gid` 0, empty user and group names, and a fixed `mtime` taken from the newest file. That way the archive holds no build-machine name, and two runs over the same files give the same bytes.
   - `write_macos_zip(folder, godot_zip, path)`: Godot's entries first, copied with their `ZipInfo` below the top folder, then every other file of the folder except Godot's zip itself, deflated.
   - `archive_names(path)`: the names inside any of the three kinds, relative to the top folder, for the checks.
2. In `release_package.py`:
   - Add `--platform` (default `all`).
   - Make `package_name` take the platform, and add the platform's required patterns and `DEDICATED-HOST.md` and `dedicated-host.json`.
   - The macOS checks combine the folder's files with the names inside Godot's zip.
   - Write one `SHA256SUMS.txt` for every archive written, and none when any platform failed.
   - Keep the existing Windows name and checks. The test that pins `0.1.0-preview.1` stays (User row).

**Tests** in a new `tools/tests/test_release_archive.py`, plus `test_release_package`, all on small fake folders:
- The tar holds the top folder, the modes from the table and no `uid` or user name, and two runs give the same bytes.
- The macOS zip keeps an entry's `external_attr` from the source zip, and does not hold the source zip.
- The required patterns of each platform: a missing host program or `DEDICATED-HOST.md` is reported, and on macOS the `.pck` and the data folders are looked for inside `AgentWars.app`, with as many data folders as the platform table says and a missing assembly in one of them reported.
- `SHA256SUMS.txt` has one line per archive in platform order.
- A failed platform writes no sums.

**Verify:** `python -m unittest tools.tests.test_release_package tools.tests.test_release_archive tools.tests.test_export_client tools.tests.test_export_platforms`. No real package run, because that exports all 24 maps.

**Commit:** "Package the Linux and macOS downloads".

### Phase 6: The Clean-Machine Checks

**Read:**
- Design: Clean-Machine Checks
- `tools/check_scene.py` (`READY_LINE`, `ERROR_PREFIXES`, `scratch_environment`)
- `AgentWars.Host.Tests/Transports/TwoProcessDedicatedTests.cs`, for the host and join flow and its lines
- `doc/multiplayer-v1.md`, Running It
- `.gitattributes`

**Do:**
1. Create `tools/clean_machine/` with `__init__.py`, `__main__.py`, `linux_check.sh` and the Python flow for Windows. Keep the logic that both use in Python:
   - the settings text
   - the line parsing (`Listening on port`, the ready line, the error prefixes)
   - the scrubbed environment
   - the Docker command lines
2. `linux_check.sh` gets the packages, the archive's name, the map, the ready line and the error prefixes as arguments. It uses only `sh`, `tar`, `timeout`, `grep` and `sed`. Write it with `\n` line endings, and add a `.gitattributes` line that keeps `*.sh` at LF if none does yet.
3. Run the Linux check once against a one-map export, to find `LINUX_PACKAGES`. Use the `aw-g83-` prefix for this work's containers:

   ```powershell
   python -m tools.export_client --platform linux --maps western_europe --clean
   python -m tools.clean_machine linux --download dist/linux --name-prefix aw-g83-
   ```

   - Start with an empty list.
   - Add one package at a time from what fails, using the Ubuntu 24.04 names, such as `libicu74` and `libssl3t64`.
   - Record the final list, and why each package is needed, as an Agent row.
   - Try `--picture` once on the same export (Design, Clean-Machine Checks), and keep or drop the option as the Design says, with an Agent row either way.
   - Then run the Windows check once against `dist/windows`, after `python -m tools.export_client --maps western_europe --clean`.

   This is a check of the tool on one map. The milestone's clean-machine tests against the full downloads belong to the later stages.
4. Confirm afterward that no container with the prefix is left (`docker ps -a --filter name=aw-g83-`), and that the image was removed if this run pulled it.

**Tests** in a new `tools/tests/test_clean_machine.py`, with no Docker and no process:
- The settings text parses as JSON with one human seat.
- The parsing of `Listening on port 51234`.
- The scrubbed environment has none of the three secret names, no `PATH` entry with a `dotnet` program, whether it is named `dotnet` or `dotnet.exe` (use fake folders, so the test passes on Windows and Linux), and scratch `HOME`, `APPDATA` and `LOCALAPPDATA`.
- The Docker command holds `--rm`, the name prefix, the read-only `--mount` options (no `-v`), and no secret variable.
- The Windows client program is `AgentWars.exe` when the folder has no `AgentWars.console.exe`, and the console program when it has one.
- The README test (every package of `LINUX_PACKAGES` appears in README.md's Linux `apt` line) comes in Phase 11, when README.md gets that line.

**Documents:** AGENTS.md, Commands:
- `python -m tools.clean_machine linux --download <archive or folder>` and `… windows …`
- the unit test command
- one sentence that the Linux check needs Docker and starts a container named `aw-clean-…` that it removes

**Verify:** `python -m unittest tools.tests.test_clean_machine`, and the two one-map runs above.

**Commit:** "Check a download in a clean Linux container and a scrubbed Windows profile".

### Phase 7: The Release Workflow Builds Every Download

**Read:**
- `.github/workflows/release.yml`
- `.github/workflows/checks.yml`
- `AgentWars.Guardrails.Tests/Workflows/`
- `doc/release-checklist.md`, Updating an Action in the Release Workflow

**Do:**
1. Change the Package step to `--platform all`, and upload three artifacts as in the Design. Update the header comment.
2. Add the `linux-clean-check` job as in the Design. Pin `actions/download-artifact` to a full commit id, found with `git ls-remote https://github.com/actions/download-artifact "refs/tags/v<major>*"` as the checklist describes, with its major version in a comment.
   - The two actions' major versions do not move together: on December 22, 2026 `upload-artifact` is at v7 here and `download-artifact` has tags up to v8. Take the newest `download-artifact` major whose release notes say it reads artifacts that `upload-artifact` v7 wrote in the same run, and name the version in an Agent row.
   - Give it `timeout-minutes: 60` and no `environment`.
   - Reuse the pinned `setup-python` step of the `package` job, as in the Design.
3. Leave `checks.yml` untouched. Pull request checks still need no Godot, no key and no raw sources.

**Verify:** `dotnet test AgentWars.Guardrails.Tests --no-build`. Its workflow reader parses the file. Then read the changed lines once more for indentation.

**Documents:** `doc/release-checklist.md`:
- `release.yml` now uses five actions.
- Publishing names the three artifacts.
- The Linux and macOS section says what is built, what the Linux check proves, and that macOS waits for a Mac.

**Commit:** "Build the Linux and macOS downloads in the release workflow".

### Phase 8: How to Play and Help Open the Guide

**Read:**
- Design: How to Play and Help
- `GameMenuModel.cs` and its tests (find them with `grep -rl GameMenuModel AgentWars.Presentation.Tests`)
- `AgentWars.Presentation/Tooltips/ControlTips.cs` (its Unavailable tip must stay for the controls that remain disabled, and Help must stop using it) and `GameMenuModel`'s own summary, which names How to play as disabled
- `GameMenuHost.cs`, `TopBar.cs`, `MatchChrome.cs`, `MapToast.cs` and `LogFolder.cs` (for how the client calls an `OS` shell function and logs its failure)
- the reference's `src/renderer/chrome/gameMenu.ts` and `src/main/ipc/howToPlayIpcHandler.ts` at `v3.10.3`
- `doc/ux/game-menu.md`, `doc/ux/top-bar.md` and `doc/ux/control-tooltips.md`

**Do:** follow the Design. Touch no Settings dialog page (Other Work).

**Tests** in Presentation:
- `HowToPlayGuide.Url` is exactly the address of the User row, and starts with `https://github.com/`.
- The game menu's How to play entry is enabled with `HowToPlayGuide.Tip`, in solo play, in a network match and with the new-game screen open.
- Update any existing test that expected it disabled, and update the summary of `GameMenuModel` and the `TopBar` comment on `_help` ("disabled until Help exists"), which become wrong.

**Documents:**
- `doc/ux/game-menu.md`: How to play works, with its tip and failure toast. Remove it from Not Built Yet.
- `doc/ux/top-bar.md`: Help opens the guide, and goes under Known Deviations with the User row's reason. Remove the "With the help work" item.
- `doc/ux/control-tooltips.md`: take Help and How to play off the list of placeholders, and take Help out of the sentence that names the disabled controls whose tips still show (near the top of the document).
- `doc/ux-specification.md`, line ~365: Help is built.
- `doc/devleopment-plan-godot-v2.md`, the How to play and Help item in "What G4.2 leaves over": done.

**Verify:** build, the Presentation filters `GameMenu` and `HowToPlayGuide`, the guardrails, and `python tools/check_scene.py`.

**Commit:** "Open the How to play guide from the game menu and the top bar's Help".

### Phase 9: The How to Play Guide, Up to Battles

**Read:**
- the reference's `doc/how-to-play.md` at `v3.10.3`, whole
- the port's documents named in Design: The Play Documents, for each section you write
- [doc/README.md](../doc/README.md), How to Write `doc/` Changes
- rule 16

**Do:**
1. Write `doc/how-to-play.md`:
   - the title, the short opening, and the navigation lines with every planned anchor, including those of Phase 10
   - the sections from What This Is through Building and Paying, and Battles
2. Rules for every statement:
   - It describes the port. When you can't find the port's behavior in a port document or its code, leave the statement out, and list what you left out in your report.
   - Where the port differs from the Electron game (2 to 6 sides, the 3D camera, a model key per commander on the new-game screen, the scripted commander for a side without a model), say what the port does, and don't compare it with the Electron game.
   - No pictures (User row). Turn a reference picture's caption into a sentence only when it carries a fact.
   - Links: `combat-rules-v4.md` in place of the reference's `combat-rules-v3.md`, and `../README.md` for the download and keys.
3. Register `doc/how-to-play.md` in the index of [doc/README.md](../doc/README.md), and update Growing the Suite if the reference's guide is listed there.

**Verify:** a short Python snippet, not committed, that lists every relative link and anchor of the file and checks that the target file and heading exist. Anchors that Phase 10 will add may be missing for now, so list them in the report.

**Commit:** "Write the first half of the port's How to play guide".

### Phase 10: The How to Play Guide, the Rest

**Do:**
1. Write the remaining sections in the reference's order:
   - Talking to Commanders, Managing Commanders, Reading the Game, Agent-Only Games, Saving and Loading
   - Units at a Glance, How a Turn Resolves, Winning and Losing, Bonuses and Weather, Battle Terrain and Roads, Controls and Shortcuts, Things That May Surprise You
2. Add the port's sections: Playing With Friends, including a host with no player, which links to `dedicated-host.md`, and Recordings of the Electron Game.
3. Write the closing **About This Guide**, with the list of the reference's left-out pictures by caption.
4. Units at a Glance and every number come from `doc/combat-rules-v4.md` and the port's rules, not from the reference.
5. Controls and Shortcuts come from `doc/ux/input-map.md`.

**Verify:** the same link check, now with every anchor present.

**Commit:** "Finish the port's How to play guide".

### Phase 11: The Port's README

**Read:**
- today's README.md
- the reference's README.md at `v3.10.3`, for its structure
- Design: The Play Documents
- the Agent row with `LINUX_PACKAGES`

**Do:**
1. Rewrite README.md as the Design says.
   - Keep the status paragraphs, edited only where this work changes them. The other session may edit the same lines.
   - Keep the absolute GitHub links, because the README ships in every download.
   - Keep the License section.
2. Add the README test that Phase 6 left: every package of `LINUX_PACKAGES` appears in the README's `apt` line.

**Verify:** `python -m unittest tools.tests.test_clean_machine`, and the link check of Phase 9 on README.md's relative links (`LICENSE`, `THIRD-PARTY-NOTICES.md`).

**Commit:** "Rewrite the README for every platform's download".

### Phase 12: The Remaining Documents

**Do:** Update what this work made wrong. Search `doc/`, AGENTS.md and README.md for `dist/windows`, "Windows download", "Linux", "macOS", `export_presets`, "How to play", "Help" and `--data`. In particular:

- **`doc/devleopment-plan-godot-v2.md`:**
  - G8.3's row: **Built** with the date, and what is left (the repository made public, signing, and macOS untested on a Mac).
  - The Linux and macOS entries under G8.5's downloads.
  - Order of Work, where it names G8.3 as next.
- **`doc/licensing-and-data-v1.md`:**
  - What a Release Must Carry: every platform's download.
  - Checks, the release check: every platform.
- **`licenses/README.md`:** the runtime notices cover the platforms that Phase 1 compared.
- **`doc/release-checklist.md`:**
  - The key check by hand (Checks by Hand, item 3) now applies to Linux.
  - Release notes that mention Linux.
  - macOS, which waits for a Mac.
  - Publishing the Preview, item 3: the run now keeps three downloads, so the Actions storage it needs is about three times the one download's size. Leave the measured size to the later stages.
  - A test on a real Linux desktop that draws the map, because the clean check runs headless.
- **AGENTS.md:**
  - The paragraph on `python -m tools.export_client` and `python -m tools.release_package`, with the platforms and archives. Leave sizes as they are until the later stages measure them.
  - The `.github/workflows/release.yml` paragraph in Pull Request Checks.
- **`doc/architecture-v1.md`,** if it lists packaging or the locator.

**Verify:**
- `dotnet test AgentWars.Guardrails.Tests --no-build`, because the text files must stay valid UTF-8.
- The link check on every changed document.

**Commit:** "Bring the documents in line with the three downloads".

---

## Left for the Later Stages

These are not phases. The "Try the feature" and "Final review and full tests" stages run them:

- **The packages.** `python -m tools.release_package --untagged <sha> --platform all --output <a folder under dist>`: three archives, their sizes and `SHA256SUMS.txt`.
- **The clean-machine checks against the full downloads.** `python -m tools.clean_machine linux --download <tar.gz> --name-prefix aw-g83-` and `… windows --download <zip>`.
- **A picture from the exported Windows client** with `screenshot=`, and a check of How to play and Help in the running client, as far as they can be checked without a desktop capture or synthetic input.
- **Every test suite,** the `TwoProcess` tests included.
- **What only the owner can do,** which stays in `doc/release-checklist.md`:
  - a clean Windows machine
  - a real Linux desktop, which draws the map
  - a real Mac
  - publishing
  - making the repository public
  - signing
- **A follow-up after the column-layout branch merges:** whether the Settings dialog's About page should link to the notices or the guide. This plan adds no About row.
