# Execution Plan: Release Packaging for the Preview

This plan builds what the preview release needs from milestones G8.4 (signed builds) and G8.5 (public source and preview) in `doc/devleopment-plan-godot-v2.md`. It covers the code, checks, workflow and documents. Every account, payment, certificate, repository setting and published release stays the owner's own action, and `doc/release-checklist.md` describes those steps.

## Read This First

### What the User Decided

The decisions log, `.spec/2026-12-15-feature-vg8-4-release-packaging-decisions.md`, is binding. In short:

- **Windows only.** Linux and macOS appear in the owner's checklist as waiting for a test on a real machine. No Linux or macOS preset is added.
- **Unsigned for now.** The release workflow has no signing step. The README and the release notes tell players to expect "Unknown publisher" and how to check the SHA-256 sum. A guardrail still proves that no workflow a pull request can trigger reads secrets, so signing can be added later without weakening it.
- **The repository goes public as it is,** history and author addresses included. Nothing writes a snapshot or rewrites history. The scan still runs before the owner makes it public.
- **All of `.spec` becomes public** once the scan passes on it.
- **The history scan is a committed Python tool with unit tests.** It reports commit, path and kind, never the matched text. Personal patterns come from an untracked local file, or from a file named by an environment variable. It does not look at commit author or committer fields, because the owner chose to publish those. It does find personal data in file contents, paths and commit messages.
- **Electron signing** gets a checklist section only.
- **Version** `0.1.0-preview.1`, with the tag `v0.1.0-preview.1` that the owner creates. The release workflow refuses a tag that does not match.
- **Agent calls the user accepted:**
  - Godot 4.7.2's `COPYRIGHT.txt` and `LICENSE.txt`, and the .NET runtime's third-party notices and license, are vendored into the repository with a version check.
  - The README tells players where Godot's own log file is.

### Rules That Bind Every Phase

- **Branch.** Work on `feature/vG8.4-release-packaging`. Check it with `git branch --show-current` before any change.
- **Release safety.** Read the release safety rules in the run's preamble.
  - Never touch GitHub settings, releases, tags, secrets or visibility.
  - Never sign in to or create an account, and never spend money.
  - Never rewrite history.
  - Never open a recording or match file.
  - Never quote a key, an email address or personal data in a report.
- **Isolation.** Every export or package made for checking goes to a new empty folder under the system temp folder or your scratchpad, through `--output`, never to `dist/`. Never write under `%APPDATA%\Godot`, except what the exported client writes itself when it runs. Never install export templates. The owner's machine already has them.
- **No network in tests.** No test downloads anything. Only the release workflow on GitHub downloads Godot.
- **Rule 12.** Code, documents, commit messages and the decisions log never name this plan's phases or steps.
- **File size.** Every new or edited source file stays under 600 lines (rule 09). Split by purpose when it would grow past that.
- **Comments.** Python functions get the `Why this exists / When to use / What to expect` docstring that `tools/export_client.py` uses. C# follows the `<remarks>` pattern of `AgentWars.Guardrails.Tests`.
- **Cross-platform.** Every test must pass on Windows and Linux. Build paths with `pathlib` or `Path.Combine`. Never compare text that holds `\r\n`. Never depend on a fixed port, a fixed wait or test order.
- **Shared documents.** Another session (G4.6) edits `README.md`, `AGENTS.md`, `doc/README.md` and the development plan. Keep edits there small, limited to these milestones, and never rewrite their status paragraphs. If an edit would collide, raise it as a question.
- **Testing policy.** Run targeted tests only: the tests named in each phase, a build, and the checks the phase names. Run no full suite, no `TwoProcess` tests and no smoke test.

### What Exists Before This Plan

| Piece | State |
|---|---|
| `tools/export_client.py` | Exports Windows. It copies the named maps plus `LICENSE`, `THIRD-PARTY-NOTICES.md` and the fonts' `OFL.txt` next to the program, starts the program headless, then has it draw the first map. Tests are in `tools/tests/test_export_client.py` |
| `AgentWars.Godot/export_presets.cfg` | One preset, `Windows`. It has no version or product fields, and `application/modify_resources=false` |
| Export layout | `AgentWars.exe`, `AgentWars.console.exe`, `AgentWars.pck`, and `data_AgentWars.Godot_windows_x86_64/` holding the assemblies, `AgentWars.Host.exe` and the .NET runtime. `AgentWars.Godot.runtimeconfig.json` there names the runtime version (10.0.2 today) |
| Notices | `THIRD-PARTY-NOTICES.md` and its guardrail `AgentWars.Guardrails.Tests/Notices`. Its section "Still Required in a Release" says Godot's `COPYRIGHT.txt` and the .NET notices are not carried yet |
| Key store | `AgentWars.Host/Keys/KeyFile.cs`. DPAPI on Windows, memory only elsewhere. Nothing to build |
| Log | `GodotLogSink` prints to the engine. With Godot's default file logging, that lands in `%APPDATA%\Godot\app_userdata\Agent Wars\logs\godot.log` |
| Workflows | `.github/workflows/checks.yml` only, with `permissions: contents: read`, on `pull_request` and `workflow_dispatch`, and no secrets |
| Map packs | `data/generated/elevation/<id>/` for 24 maps: `global` and 23 regions |

### What This Plan Does Not Build

These are not prerequisites, and they belong to later milestones. The checklist names them where it matters:

- Signing (later, when the owner opens Azure Artifact Signing).
- Linux and macOS presets (G8.3).
- A log file of the client's own and the first-run flow (G8.1).
- An application icon (G8.3).
- The port's play documents (G8.3).
- The chat panel and end-of-match screen (G4.6, in another session).

## Phases

Each phase is one reviewable commit with nothing half done. Commit only when the run's commit permission allows it, and never stage this plan file. The commit messages below describe the work and carry the attribution lines that the run's instructions give.

---

### Phase 1: Carry Godot's and .NET's Notices in Every Export

**Goal:** Every export holds the engine's and the runtime's license and notices for the exact versions it ships, and a check fails when the vendored copies go stale.

**Files:**

- New `licenses/godot-4.7.2/COPYRIGHT.txt` and `licenses/godot-4.7.2/LICENSE.txt`.
  - Take them unchanged from the Godot repository at tag `4.7.2-stable`: `https://raw.githubusercontent.com/godotengine/godot/4.7.2-stable/COPYRIGHT.txt` and `.../LICENSE.txt`.
  - Download them with `curl` or `Invoke-WebRequest` into a new empty folder under the scratchpad, check that each is plain text of a plausible size (not an HTML error page), and copy them from there. This one-time download is the only network use in the plan besides reading action versions in Phase 6. The README names the tag, not the machine.
- New `licenses/dotnet-runtime-10.0.2/THIRD-PARTY-NOTICES.TXT` and `licenses/dotnet-runtime-10.0.2/LICENSE.TXT`.
  - Copy them unchanged from the runtime pack that the export itself ships, in the NuGet cache: `~/.nuget/packages/microsoft.netcore.app.runtime.win-x64/10.0.2/`. Those are the exact files of the shipped runtime. .NET 10 is built from the `dotnet/dotnet` repository, so a `v10.0.2` tag of `dotnet/runtime` may not exist or may differ. `licenses/README.md` names the package and version as the source, not a machine path.
  - First confirm that 10.0.2 is still the runtime a fresh export ships: read `includedFrameworks` in `AgentWars.Godot.runtimeconfig.json` of an export made in this phase's check. If it differs, use that version in the folder name.
  - Keep each file's original line endings. When the SDK in use differs from the one the workflow will install, the runtime patch may differ too. The checklist (Phase 7) says how to re-vendor in that case. Add a `.gitattributes` rule `licenses/** -text` so git never changes them.
- New `licenses/README.md`: a short note on what the folder holds, where each file came from (URL and tag), and that `tools/export_client.py` copies the folder into every export.
- `tools/export_client.py`:
  - Copy the whole `licenses/` folder to `<output>/licenses/`, keeping its subfolders, in `copy_notices`.
  - Add `find_notice_problems(output: Path, root: Path) -> list[str]`, which reads the runtime version from `<output>/data_*/AgentWars.Godot.runtimeconfig.json` (`Microsoft.NETCore.App`). The data folder holds a second runtimeconfig, for `AgentWars.Host`, so read the client's by name. It returns a problem when `licenses/` has no `dotnet-runtime-<that version>` folder, or more than one `dotnet-runtime-*` folder, or when `includedFrameworks` names any framework other than `Microsoft.NETCore.App`, whose notices `licenses/` would not hold. The message says which version the export ships and that `licenses/` must be updated from that version's runtime pack.
  - Call it in `main` after `copy_notices`.
  - Keep the existing `NOTICE_FILES` copied to the top level under their own names, so nothing that already reads them breaks.
- `tools/tests/test_export_client.py`: tests for:
  - the copy of `licenses/`, using a temporary root that holds a fake `licenses/` tree;
  - a matching runtime version;
  - a missing version folder;
  - two `dotnet-runtime-*` folders;
  - a missing runtimeconfig;
  - a second framework in `includedFrameworks`.
- New `AgentWars.Guardrails.Tests/Notices/VendoredNoticesTests.cs`:
  - `licenses/` holds exactly one `godot-*` folder. Its version equals the Godot SDK version that `ShippedPackages` already reads from `AgentWars.Godot.csproj`. It holds `COPYRIGHT.txt` and `LICENSE.txt`, and each is non-empty.
  - Exactly one `dotnet-runtime-*` folder. Its major and minor version equal the client's `TargetFramework` (`net10.0` gives `10.0`). It holds `THIRD-PARTY-NOTICES.TXT` and `LICENSE.TXT`, and each is non-empty.
  - Reuse `RepositoryFiles.Root()`. The exact patch is checked at export time, because the build machine's SDK decides it.
  - `ShippedPackages` keeps its `GodotSdk()` pattern private today. Expose the Godot version through one small method there, such as `GodotSdkVersion()`, with its `<remarks>`, and call it from `Find` and from the new test. Do not copy the pattern.

**Documents:**

- `THIRD-PARTY-NOTICES.md`: replace the section "Still Required in a Release" with a section saying that every export carries `licenses/` with Godot's and the runtime's files for the exact versions shipped.
- `doc/licensing-and-data-v1.md`, What a Release Must Carry: say these two are carried from `licenses/`. Under Checks, describe the new guardrail and the export's version check.
- `doc/architecture-v1.md`:
  - Add a row for `licenses/` to the folder table near line 33.
  - In the `tools/` paragraph near line 91, say that `export_client.py` copies the notices and `licenses/`.

**Verify:**

```powershell
$env:GODOT_PATH = [Environment]::GetEnvironmentVariable('GODOT_PATH', 'User')
dotnet build AgentWars.Guardrails.Tests
dotnet test AgentWars.Guardrails.Tests --filter "FullyQualifiedName~Notices"
python -m unittest tools.tests.test_export_client
dotnet build
python -m tools.export_client --output <new temp folder>/export --maps none
```

The export must print `Export passed`, and `<output>/licenses/` must hold both subfolders. Delete the temp folder afterward.

**Commit:** `Carry the engine's and the runtime's notices in every export`

---

### Phase 2: Give the Program Its Version and Export Every Map

**Goal:**

- The project and the Windows program carry the preview's version.
- `--maps all` exports every map with an elevation pack.

**Files:**

- `AgentWars.Godot/project.godot`: under `[application]`, add `config/version="0.1.0-preview.1"`.
  - Edit the file as text and keep Godot's formatting. If the editor or an `--import` run reorders the file, keep what Godot writes.
- `AgentWars.Godot/export_presets.cfg`, in `[preset.0.options]`:
  - `application/modify_resources=true`
  - `application/file_version="0.1.0.0"`
  - `application/product_version="0.1.0.0"`
  - `application/product_name="Agent Wars"`
  - `application/file_description="Agent Wars"`
  - Leave `application/company_name` and `application/copyright` empty, and leave the icon unset. Windows file versions must be four numbers, so the preview label lives only in the project version and the download's name.
  - These key names were checked against the Windows export class reference and the `4.7.2-stable` source (`platform/windows/export/export_plugin.cpp`). That source warns "Invalid file version" or "Invalid product version" unless the value is exactly four integers with no `-`, which is why the label cannot go in these two fields. With `modify_resources` on, Godot 4.7 edits the program and the console wrapper with its built-in template modifier, so no `rcedit` is needed. If the export still prints a warning about a key, take the name from Godot's documentation and log the difference as a decision.
- `tools/export_client.py`:
  - `parse_maps` accepts `all`, which `all_map_ids(generated)` turns into `global` first, then every region in ordinal order.
  - Take the regions from `region_ids` in `tools/generated_packs.py`, which already leaves out `data/generated/regions/qa`. That folder is a test fixture with no elevation pack, so listing every folder would make `all` fail on every run.
  - `all_map_ids` raises `ValueError` when a region folder has no `data/generated/elevation/<id>/elevation_pack.json.zip`, or when an elevation folder names a map that is not `global` or a region. A pack added without its elevation then fails loudly instead of shipping short.
  - Leave `DEFAULT_MAPS` as it is.
- `tools/tests/test_export_client.py`: tests of `all` with a temporary `generated` tree, covering the order, a `qa` folder that is left out, a region without elevation, and an elevation folder without a region. Also test that `all` mixed with other names is refused.

**Documents:**

- `AGENTS.md`, Running the Map: one sentence after the `export_client` sentence saying that `--maps all` copies all 24 maps.
- `doc/architecture-v1.md`, `tools/` paragraph: the same, in a few words.

**Verify:**

```powershell
dotnet build
& $env:GODOT_PATH --headless --path AgentWars.Godot --import
python tools/check_scene.py
python -m unittest tools.tests.test_export_client
python -m tools.export_client --output <new temp folder>/export --maps none
(Get-Item <temp>/export/AgentWars.exe).VersionInfo | Format-List FileVersion,ProductVersion,ProductName
```

The three values must read `0.1.0.0`, `0.1.0.0` and `Agent Wars` for both `AgentWars.exe` and `AgentWars.console.exe`. The export must pass with no error line and no "Invalid file version" or "Invalid product version" warning. Do not run a full export of all maps in this phase, because Phase 3 does.

**Commit:** `Give the Windows program the preview's version and let an export take every map`

---

### Phase 3: Build the Release Package

**Goal:** One command exports the client with all maps, checks the folder, zips it, and writes its SHA-256 sum. The release workflow runs the same command later.

**Files:**

- `tools/export_client.py`: move the body of `main` after argument parsing into `export_client(output: Path, maps: list[str], clean: bool, draw_picture: bool) -> list[str]`, which returns the problems.
  - `main` keeps its command line and output exactly, so `AGENTS.md` and `measure_busy_map` are unaffected.
  - `draw_picture=False` skips `take_picture`, because a GitHub runner has no GPU.
  - Add `--no-picture` to the command line.
- New `tools/release_package.py`, run as `python -m tools.release_package`. Options:
  - `--output` (default `dist/release`) and `--clean`, with the same rules as the export.
  - `--tag TAG`: refuse with exit code 1 unless `TAG == "v" + version`.
  - `--untagged SHA`: mark a build without a tag. It needs at least seven hex characters, and is mutually exclusive with `--tag`.
  - `--no-picture`.
  - Neither `--tag` nor `--untagged`: refuse with exit code 2 and the usage line, so a local run cannot make an unnamed download.
- Its functions, each with a docstring and each testable without Godot:
  - `read_project_version(project_file) -> str` reads `config/version="..."` from `project.godot`, and raises `ValueError` when it is missing or empty.
  - `check_tag(tag, version) -> str | None` returns a refusal message or `None`.
  - `package_name(version, untagged_sha) -> str` gives `AgentWars-<version>-windows-x86_64`, or `AgentWars-<version>-untagged-<first 7 of sha>-windows-x86_64`.
  - `find_package_problems(folder, maps) -> list[str]` returns every reason the folder is not a complete, clean release:
    - Required: `AgentWars.exe`, `AgentWars.console.exe`, `AgentWars.pck`, and `data_*/AgentWars.Godot.dll` and `data_*/AgentWars.Host.exe`.
    - Required: `LICENSE`, `THIRD-PARTY-NOTICES.md`, `OFL.txt` and `README.md`.
    - Required: `licenses/godot-*/COPYRIGHT.txt` and `licenses/dotnet-runtime-*/THIRD-PARTY-NOTICES.TXT`.
    - Required: `data/generated/SHA256SUMS`, and `data/generated/elevation/<id>/elevation_pack.json.zip` for every map.
    - The export's preset has `dotnet/include_debug_symbols=false`, and an earlier export held none of the forbidden files below. If a real export does hold one (for example a `.pem` in the runtime), do not loosen the pattern: report the file and ask.
    - Forbidden anywhere: `*.pdb`, `*.agentwars`, `*.sqlite`, `*.sqlite3`, `*.db`, `commander-key.bin`, `settings.cfg`, `*.log`, `.env*`, `*.pfx`, `*.p12`, `*.pem` and `*.key`. Match case-insensitively. Report the relative path and the pattern.
    - Every file under `data/generated/` that `SHA256SUMS` lists must match its sum. A listed file that was not copied is fine, because a map that is left out has none.
  - `write_zip(folder, zip_path)` writes every file under `folder` into the zip under a top folder of the package's name. It uses `ZIP_DEFLATED`, ordinal path order and forward slashes.
  - `write_sums(zip_path, sums_path)` writes `<sha256 hex>  <zip file name>\n`, which `sha256sum -c` and the README's PowerShell check both read.
  - `main` runs these in order:
    1. read the version and check the tag;
    2. prepare the output;
    3. call `export_client(<output>/<name>, all maps, ...)`;
    4. copy the repository's `README.md` into the folder;
    5. run `find_package_problems`;
    6. write `<output>/<name>.zip` and `<output>/SHA256SUMS.txt`;
    7. print the zip's path and sum.

    On any problem it prints `PACKAGE FAILED` and one line per problem, writes no zip, and exits with 1.
- `release_package`, `history_scan` and `godot_download` use only Python's standard library, so the release workflow installs no package.
- The README copied into the zip is read outside the repository, so the links of its Preview section (Phase 7) are absolute `https://github.com/...` links, not relative paths.
- New `tools/tests/test_release_package.py`: tests for:
  - reading the version: present, missing and empty;
  - the tag check: match, mismatch, missing `v` and `--untagged` with a short sha;
  - the package names;
  - `find_package_problems` on a temporary folder: complete, with each required file missing, with each forbidden pattern present, with a damaged map pack, and with a pack that was not copied;
  - the zip's top folder and order;
  - the sums file format.

  No test runs Godot or exports.

**Documents:**

- `AGENTS.md`, Commands: add `python -m tools.release_package --output <folder>` and `python -m unittest tools.tests.test_release_package`. In Running the Map, add one sentence on what the release package is.
- `doc/licensing-and-data-v1.md`, Checks: the release check is built by `tools.release_package`.
- `doc/architecture-v1.md`, `tools/` paragraph: one sentence.

**Verify:**

```powershell
python -m unittest tools.tests.test_export_client tools.tests.test_release_package
dotnet build
python -m tools.release_package --output <new temp folder>/release --untagged <HEAD sha>
```

This full run exports all 24 maps, which is about 457 MiB of elevation alone, so it can take several minutes. It must end with the zip and `SHA256SUMS.txt`. Check the sum with `Get-FileHash -Algorithm SHA256`, and record the zip's size in the report, because Phase 6 and the checklist depend on it (an export today holds about 120 MiB of program and runtime beside the maps, so expect roughly 550 to 650 MiB). Then delete the temp folder.

**Commit:** `Package the Windows download with every map, its notices and its checksum`

---

### Phase 4: Scan the History Before It Goes Public

**Goal:** A committed tool reads every commit reachable from any ref and reports what must not become public. It reports by commit, path and kind only.

**Files:** a new package `tools/history_scan/`, run as `python -m tools.history_scan`. Split it by purpose so that no file passes 600 lines:

- `kinds.py`: the built-in kinds, each a name, a compiled pattern and a one-line description.
  - **Path kinds:**
    - `recording` (`*.agentwars`)
    - `match-database` (`*.sqlite`, `*.sqlite3`, `*.db`)
    - `credential-file` (`*.pfx`, `*.p12`, `*.pem`, `*.key`, `*.keystore`, `id_rsa*`, `.env` and `.env.*` except `.env.example`, `credentials.json`)
    - `local-settings` (`.claude/settings.local.json`, `appsettings*.local.json`)
    - `saved-model-key` (`commander-key.bin`)
  - **Content kinds:**
    - `openrouter-key` (`sk-or-v1-` and hex)
    - `anthropic-key` (`sk-ant-`)
    - `openai-key` (`sk-` and 20 or more word characters, when not one of the others)
    - `github-token` (`gh[pousr]_` and 36 characters, and `github_pat_`)
    - `aws-access-key` (`AKIA` and 16)
    - `google-api-key` (`AIza` and 35)
    - `slack-token` (`xox[abprs]-`)
    - `private-key` (`-----BEGIN ` ... `PRIVATE KEY-----`)
    - `azure-account-key` (`AccountKey=`)
    - `home-folder-path` (a Windows `X:\Users\<name>` or `X:/Users/<name>`, or `/home/<name>/` or `/Users/<name>/`)
  - **Personal kind:** `personal` covers each line of the personal patterns file. Plain lines match as case-insensitive literals, and lines starting `re:` match as regular expressions.
  - **Pattern sources in this file.** The patterns must not match their own source file. Write them so the literal prefixes are built by concatenation or character classes. The self-scan test below proves it, because running the tool on the repository cannot see files that are not committed yet.
- `git_objects.py`: everything that calls git, through `subprocess.run([...], check=False, capture_output=True)` with `cwd` set to the repository. A non-zero exit raises a clear `RuntimeError` naming the git command, never its output.
  - **A fixed git.** Every call passes `-c core.quotePath=false`, and runs with an environment copied from the caller's minus every `GIT_*` variable. A hook or another tool that set `GIT_DIR`, `GIT_WORK_TREE` or `GIT_INDEX_FILE` would otherwise point the scan at another repository.
  - **Which refs.** Every walk uses `--exclude=refs/stash --all`, so the stash, which is never pushed and which other sessions share, is not read. Local branches that were never pushed are still read, which can only add findings.
  - `list_history(repo)` parses `git log --exclude=refs/stash --all --topo-order --reverse --root --no-renames --raw -z --no-abbrev --diff-merges=first-parent --format=commit %H`. `-z` keeps paths with spaces, tabs or other characters whole, and `--root` keeps the first commit's files even when a user setting hides them. It returns two things:
    - every distinct path with the first commit that holds it, for the path kinds;
    - each added or modified blob mapped to the first commit and path that introduced it, for the content kinds.
  - `all_blobs(repo)` reads `git rev-list --objects --exclude=refs/stash --all` and `git cat-file --batch-check`. Every blob there that the log did not attribute is reported once with the kind `unattributed`, so a gap in the attribution cannot hide content.
  - `read_blobs(repo, ids)` streams them through one `git cat-file --batch` process.
  - `commit_messages(repo)` reads `git log --exclude=refs/stash --all --format=%H%x00%B%x1e`.
  - Author and committer names and addresses are never read.
- `allowlist.py` reads the committed file `tools/history_scan/allowed.tsv`. It has one entry per line: `kind<TAB>path glob<TAB>reason`. `#` starts a comment, and an entry without a reason is an error. A finding is allowed when its kind and path match an entry. An entry that matched nothing is printed as `stale-allowance`, a warning that does not fail the run.
- `scan.py` brings these together:
  - Path kinds and the personal patterns run on every path in history.
  - Content kinds and personal patterns run on every blob up to 5 MiB that has no NUL byte in its first 8 KiB.
  - Larger or binary blobs are counted in the summary as not read, and still get the path kinds.
  - Commit messages get the content kinds and the personal patterns. Their path is printed as `(commit message)`.
  - **A path that is itself the finding is never printed.** When a personal pattern or a content kind matches the path rather than the file's contents, the finding prints `(path withheld, blob <first 12 of blob id>)` in the path column. Otherwise the output would print the very text it found, and the release workflow's log is public once the repository is.
- `__init__.py`, empty, because the other packages under `tools/` (`chimes`, `flag_atlas`) have one.
- `__main__.py`, the command line:
  - `--repo` (default: the repository root).
  - `--personal FILE`. Otherwise the environment variable `AGENT_WARS_PERSONAL_PATTERNS_FILE` names the file, and otherwise `.history-scan-personal.txt` at the root is used when it exists.
  - It refuses with exit code 2 when the personal file is tracked by git (`git ls-files --error-unmatch`).
  - When no personal file exists, it prints that personal data was not checked and goes on.
  - **Output.** One line per finding, `<commit 12>\t<path>\t<kind>`, in ordinal order. Then a summary with counts per kind, commits, blobs read, blobs not read, allowed findings and stale allowances.
  - **Exit codes.** 0 with no unallowed finding, 1 with one or more, 2 for bad usage.
  - **It never prints matched text,** and never writes a file.
  - **Errors print no data either.** A bad `re:` line in the personal file is reported by its line number only, never by its text. `main` catches every other exception and prints only its type name and a fixed sentence, with exit code 2, because an exception's own message can carry the text that was being read. Bytes are matched as bytes, or decoded with `errors="replace"`, so no decoding error is raised from a blob.
- New `tools/history_scan/allowed.tsv`: start with comment lines that explain the format. Add entries only in this phase's last step (below).
- `.gitignore`: add `.history-scan-personal.txt` under "Secrets and local settings".
- New `tools/tests/test_history_scan.py`, which builds throwaway repositories in temp folders.
  - Run git with an environment copied from the caller's minus every `GIT_*` variable, plus `GIT_CONFIG_GLOBAL=<empty temp file>`, `GIT_CONFIG_NOSYSTEM=1` and `GIT_CONFIG_COUNT=2`, with `user.name` and `user.email` set to `test` and `test@example.invalid`. The owner's own config, hooks and signing settings then never apply to fixtures, a `GIT_DIR` left by a hook can never send a fixture's commits into the real repository, and nothing is bypassed in the real repository.
  - Use `tempfile.TemporaryDirectory`, whose cleanup removes git's read-only object files on Windows too. Never call `shutil.rmtree` on a fixture directly.
  - When the test file would pass 600 lines, split it by purpose, for example the kinds and the allowlist in one file and the git walks and the command line in another.
  - Build every fake secret at run time by joining parts, so the test file itself never matches a kind. For example, `"sk-" + "or-v1-" + "0" * 64`.
  - Cases:
    - each content kind in a file;
    - a key added in one commit and deleted in the next, still found with the first commit;
    - a key only in a commit message;
    - each path kind;
    - a binary blob that is not read;
    - an allowlist entry that hides a finding, and one that is stale;
    - an allowlist entry without a reason, which is refused;
    - a personal literal and a `re:` pattern;
    - a tracked personal file, which is refused;
    - no personal file, which runs with the notice;
    - author metadata that matches a personal pattern, which is not a finding;
    - an unattributed blob, using `git hash-object -w` of an object that no commit holds but a tag points to;
    - a stash that holds a key, which is not read;
    - a path with a space and a non-ASCII character, found by a path kind;
    - a personal literal in a path, printed as withheld;
    - a bad `re:` line, refused by line number;
    - a `GIT_DIR` set in the caller's environment, which neither the tool nor the fixtures follow.
  - **The output test.** Capture the command's output and assert that no planted secret, personal literal or bad pattern's text appears in it, for the run with findings and for each refusal.
  - Tests that need git skip with a clear reason when `git` is not on the path.
  - **Speed.** Starting git on Windows is slow, so build one fixture repository per test class in `setUpClass` where several tests only read it, and make each commit with as few git calls as possible. Aim for the whole file to run in well under a minute.
  - **A self-scan test.** The scan reads history, so it cannot see this phase's own uncommitted files. Add a test that applies every content kind and the path kinds to the text and the paths of `tools/history_scan/*.py` and `tools/tests/test_history_scan*.py` read from disk, and asserts that none matches. This proves the patterns do not match their own source, and that the tests build their fake secrets at run time.
  - **Test data notice (rule 15).** The test file's docstring says that every secret and personal value in it is made up for testing.

**Run on this repository last:** `python -m tools.history_scan`, with no personal file, because the owner's file is private to the owner. It reads commits only, so it does not see this branch's uncommitted files, the plan or the decisions log. The owner's run before publishing, after the branch is merged, covers them.

- **What may be allowed.** For each finding, read the place it names. Add an `allowed.tsv` entry only when the value is plainly made up, such as a test key of repeated characters, a documentation example or the invented `Ann Lee` path in a test. Give the reason in the entry.
- **What goes to the report.** List every other finding in the run's report, by commit, path and kind only, and do not allow it. Only the owner decides what happens to a real finding, and history is never rewritten here.

**Documents:**

- `AGENTS.md`, Commands: add `python -m tools.history_scan` and `python -m unittest tools.tests.test_history_scan` (or each split test file), plus one sentence on the personal file and that its contents must never be committed.
- The scan is not added to `checks.yml`. Pull request checks check out one commit, and a whole-history scan there would need the full history on every run. Its unit tests already run there through `tools/tests`, and the scan itself runs by hand and in the release workflow.
- `doc/architecture-v1.md`, `tools/` paragraph: one sentence.

**Verify:**

```powershell
python -m unittest tools.tests.test_history_scan
python -m tools.history_scan
```

The second command must exit with 0 after the allowances, or the remaining findings must be in the report as questions for the owner.

**Commit:** `Scan the repository's history for keys, private files and personal data`

---

### Phase 5: Guard the Workflows and Fetch Godot Safely

**Goal:**

- A guardrail proves that no workflow a pull request can trigger reads secrets, and that any workflow that does read them runs only in a protected environment.
- A tool downloads and checks Godot for the release workflow.

**Files (guardrail):**

- New `AgentWars.Guardrails.Tests/Workflows/WorkflowFile.cs`: a small, tested text reader. Add no YAML package, because that would need a notices entry and is more than this needs. For one workflow file it gives:
  - the trigger names under the top-level `on:` key (also written `"on":` or `'on':`), quoted or not, in all three forms: `on: push`, `on: [push, pull_request]`, and a block of keys indented under `on:`;
  - whether a top-level `permissions:` key exists, and every permission value in the file, top level and job level, including the scalar forms `read-all` and `write-all`;
  - whether the text outside comments holds the word `secrets` anywhere. This covers `secrets.NAME`, `secrets['NAME']`, `toJSON(secrets)` and `secrets: inherit`, which a search for `secrets.` would miss;
  - whether any `uses:` names a local reusable workflow (`./.github/workflows/...`);
  - the jobs, which are the keys indented under top-level `jobs:`, and each job's environment, from `environment: NAME` or from `name:` under a block `environment:`, and whether the job's text holds the word `secrets`.

  Comments are a `#` at the start of a line or after a space, outside quotes. Anything it cannot read, an `on:`, a job or an `environment:` block, throws `InvalidDataException` naming the file, so the check fails closed.
- New `AgentWars.Guardrails.Tests/Workflows/WorkflowFileTests.cs`: one test for each trigger form, for comments, for each form of a secret reference, for both forms of `environment:`, for job-level permissions, and for an unreadable `on:`. Use small texts written in the test.
- New `AgentWars.Guardrails.Tests/Workflows/RepositoryWorkflowTests.cs`, over every `*.yml` and `*.yaml` in `.github/workflows`:
  1. Each declares top-level `permissions:`, and no workflow uses `write-all`.
  2. **Triggers come from an allowed list:** `pull_request`, `push`, `workflow_dispatch`, `merge_group` and `schedule`. Any other trigger fails. This shuts out every trigger that runs with the base repository's secrets on an outsider's input, such as `pull_request_target`, `workflow_run`, `issue_comment`, `issues`, `discussion`, `discussion_comment` and `pull_request_review_comment`, and also `workflow_call`, because a reusable workflow inherits its caller's trigger. Widening the list is a reviewed change to the test.
  3. No workflow calls a local reusable workflow, so no pull request workflow can reach secrets through another file.
  4. A workflow with `pull_request` or `merge_group` among its triggers holds no `secrets` and no `write` permission.
  5. In a workflow that holds `secrets`, every job whose text holds them runs under `environment: release`, every `environment:` in the file names `release`, and the workflow has no `pull_request` or `merge_group` trigger.
  6. The release workflow, the file named `release.yml`, has no `pull_request` or `merge_group` trigger.

  Each failure message names the file and the rule. The release workflow's own comments may mention secrets, because comments are not read.

**Files (Godot download):**

- New `tools/godot_download.py`, run as `python -m tools.godot_download --dest <empty folder outside the repository> [--github-env]`.
  - **Constants:** the version `4.7.2-stable`, and the two URLs `https://github.com/godotengine/godot/releases/download/4.7.2-stable/Godot_v4.7.2-stable_mono_win64.zip` and `.../Godot_v4.7.2-stable_mono_export_templates.tpz`.
  - **Pinned sums.** Two pinned SHA-512 sums. Copy them from that release's `SHA512-SUMS.txt`, read once by hand. The workflow never trusts a sums file it downloads.
  - `verify_sha512(path, expected) -> str | None`.
  - `safe_extract(zip_path, dest)` refuses any member with an absolute path, a drive or `..`.
  - **Where the editor is.** The editor zip holds one top folder, `Godot_v4.7.2-stable_mono_win64/`, with both programs and `GodotSharp/` inside. `godot_dir` below is that folder, the one that holds the console program, never `--dest` itself.
  - `find_console_program(extracted)` finds the single `*_console.exe` under the extracted tree and refuses none or several.
  - `install_templates(tpz, godot_dir)` uses Godot's self-contained mode:
    - It writes an empty `_sc_` file in `godot_dir`, next to the editor programs.
    - It extracts the `templates/` folder of the `.tpz` into `<godot_dir>/editor_data/export_templates/4.7.2.stable.mono/`.
    - It checks that `version.txt` there reads `4.7.2.stable.mono`.
    - Godot's "Data paths" page says that `_sc_` or `._sc_` next to the editor program makes the editor keep its data, settings and cache in `editor_data/` beside it, and that editor data holds the export templates. The page does not show the templates folder itself, so the first run of the release workflow confirms it: the export fails with a missing template otherwise. Note this in the checklist's first run.
  - **Writing `GODOT_PATH`.** With `--github-env`, it appends `GODOT_PATH=<path>` to the file that `GITHUB_ENV` names. Otherwise it prints the path.
  - **Refusals.** It refuses a `--dest` inside the repository, or one that exists and is not empty. A `--dest` that does not exist yet is created, because the workflow passes `$env:RUNNER_TEMP\godot`. It never writes under `%APPDATA%`.
  - Downloads go through one function, `download(url, path)`, so tests can replace it. It sets a socket timeout and retries a failed download up to three times with a growing pause, because a 1 GiB download on a runner can fail once. A retry restarts the file from nothing.
  - **No drift from the project.** The constants are the only copy of the version outside the project. A test reads the `Godot.NET.Sdk/<version>` pattern from `AgentWars.Godot/AgentWars.Godot.csproj` and asserts that `4.7.2` matches, so raising Godot in the project fails until the download tool and its pinned sums change too.
- New `tools/tests/test_godot_download.py`, with small zips made in temp folders and `download` replaced:
  - a matching sum, and a mismatched one that stops before extracting;
  - a zip-slip member, which is refused;
  - the templates layout and its `_sc_` file, with a fake editor zip that has the real top folder;
  - none and two console programs;
  - a wrong `version.txt`;
  - a destination inside the repository, one that is not empty, and one that does not exist yet;
  - the version constant against the project file;
  - the `GITHUB_ENV` line.

  Never run the real download on this machine.

**Documents:**

- `doc/architecture-v1.md`, Guardrails for Agents: add the workflow check as **Built**.
- `AGENTS.md`, Commands: add `python -m unittest tools.tests.test_godot_download`, and `python -m tools.godot_download --dest <empty folder outside the repository>` with a note that it downloads about 1 GiB and is meant for the release workflow, so a machine that already has Godot does not need it. Under Pull Request Checks, add one sentence: a guardrail keeps secrets out of every workflow that a pull request can start.

**Verify:**

```powershell
dotnet build AgentWars.Guardrails.Tests
dotnet test AgentWars.Guardrails.Tests --filter "FullyQualifiedName~Workflows"
python -m unittest tools.tests.test_godot_download
```

**Commit:** `Keep secrets out of pull request workflows and fetch Godot against pinned checksums`

---

### Phase 6: The Release Workflow

**Goal:** On a pushed tag, or by hand, GitHub builds the Windows download with the same tools and keeps it as a workflow artifact. The owner downloads it, tests it and publishes it. The workflow publishes nothing.

**File:** new `.github/workflows/release.yml`.

- **Header comments,** as in `checks.yml`: what it does, that it signs nothing yet, that it publishes nothing, and that it reads no secret.
- **Triggers:** `push: tags: ['v*']` and `workflow_dispatch`. Never `pull_request`. The guardrail enforces this.
- **Permissions and concurrency:** `permissions: contents: read`, and a `concurrency:` block with `group: release-${{ github.ref }}` and `cancel-in-progress: false`.
- **The one job,** `package`, on `windows-2025` with `timeout-minutes: 120`. Its steps:
  1. `actions/checkout@v7` with `fetch-depth: 0`, so the scan sees all history, and `persist-credentials: false`, because no later step needs the token.
  2. `actions/setup-dotnet@v6` with `global-json-file: global.json`, and `actions/setup-python@v7` with Python 3.13. These are the same actions and versions as `checks.yml`. Use no `cache:` option in this workflow, so nothing a pull request's run saved can reach the build.
  3. Show the SDK: `dotnet --version`, so a later "runtime version" failure can be read from the log.
  4. Scan: `python -m tools.history_scan`. No personal file exists on the runner, so the tool says so and checks the rest.
  5. Godot: `python -m tools.godot_download --dest "$env:RUNNER_TEMP\godot" --github-env`.
  6. Build: `dotnet build AgentWars.Godot`.
  7. Import: `& $env:GODOT_PATH --headless --path AgentWars.Godot --import`.
  8. Package, in PowerShell. When `$env:GITHUB_REF_TYPE` is `tag`, run `python -m tools.release_package --no-picture --tag $env:GITHUB_REF_NAME`. Otherwise run it with `--untagged $env:GITHUB_SHA`. A failed command fails the step. Check `$LASTEXITCODE` explicitly.
  9. Upload: `actions/upload-artifact` at the major version current when the phase is written. Find it by reading the action's latest release (`gh release list --repo actions/upload-artifact --limit 3`, which only reads), and if that is not possible, ask. Pin it by major version as the other actions are. It uploads `dist/release/*.zip` and `dist/release/SHA256SUMS.txt` under a fixed `name:` such as `AgentWars-windows`, with `if-no-files-found: error`, `compression-level: 0` and `retention-days: 14`.
- **The runtime patch.** `global.json` rolls forward to the latest installed 10.0.1xx SDK, and a Windows runner image may have a newer one than 10.0.102, so the runtime that the export ships can differ from the vendored `dotnet-runtime-10.0.2`. The export's version check then fails the run, on purpose. The checklist says how to re-vendor from the runtime pack of the version the log names.
- **Size.** The zip is about 550 to 650 MiB (Phase 3 records the real size). That is well under GitHub's 2 GiB limit for one release asset. Artifact storage is free for a public repository, but a private repository on the free plan has only about 500 MB of Actions storage and counts Windows minutes double, so a run before the repository is public can fail to upload. The checklist says to run the workflow only after the repository is public.
- **No signing step and no secret.** Leave one comment where signing will go. It says that signing will run under `environment: release` with named secrets, after the owner opens the account (see `doc/release-checklist.md`).

**Verify:** this cannot run before it is merged, so check it here:

- `dotnet test AgentWars.Guardrails.Tests --filter "FullyQualifiedName~Workflows"` passes with the new file.
- Read the file against `checks.yml` for consistent action versions and shell syntax. Every `run:` uses PowerShell, which is the Windows default.
- Run the same three tool commands locally, with `--output` in a temp folder, if Phase 3's run is no longer current.

**Documents:** `AGENTS.md`, Pull Request Checks: one sentence that `release.yml` builds the Windows download on a `v*` tag, or by hand, keeps it as an artifact for 14 days, and is not a pull request check.

**Commit:** `Build the Windows download on GitHub from a version tag`

---

### Phase 7: The Owner's Checklist, the README and the Plan's Text

**Goal:** The owner has one document with every action that is theirs. The README serves a player of the preview. The development plan says what was decided.

**Files:**

- **New `doc/release-checklist.md`,** with one `#` title, headings in order and title-case headings. Its sections:
  1. **Before the Repository Goes Public.**
     - Write `.history-scan-personal.txt` with what must stay private, and never commit it. Examples are private email addresses, the Windows user name, a home address or phone number. Leave out what is public by design. The owner's public name is in `LICENSE`, and the GitHub user name is in every repository link and merge message, so either would match hundreds of places and hide the real findings.
     - Fetch the pull request refs first, with `git fetch origin "+refs/pull/*/head:refs/remotes/origin/pr/*"`. GitHub keeps every pull request's commits public under those refs even after its branch is deleted, and a normal clone does not have them.
     - Run `python -m tools.history_scan`.
     - Each finding is either allowed in `allowed.tsv` with a reason, or is a real problem. A real problem in a past commit can only be removed by rewriting history, which is the owner's call alone.
     - State plainly that the commits' author and committer names and email addresses become public, as decided, and so do all of `.spec`.
     - Check that `LICENSE`, `THIRD-PARTY-NOTICES.md` and the README's data note are present.
     - Run the scan only on a checkout that holds the merged branch, so the plan and the decisions log in `.spec` are in the history it reads.
  2. **Making It Public.** The owner's GitHub steps:
     - Visibility.
     - Actions: require approval for workflows from outside contributors' pull requests.
     - Branch protection for `main`.
     - Create the `release` environment with the owner as required reviewer, and limit its deployments to tags matching `v*`, ready for signing.
     - No secrets yet.
     - Confirm that the workflows' default token permission is read-only.
  3. **Publishing the Preview.**
     - The checks in The Preview Release of the development plan.
     - Confirm that the project's version is `0.1.0-preview.1`.
     - Run `release.yml` only after the repository is public. A private repository on the free plan has too little Actions storage for the download, which is about 600 MiB.
     - Create and push the tag `v0.1.0-preview.1`.
     - Wait for `release.yml`, then download its artifact. On the first run, a "missing export template" error means the self-contained templates folder is wrong, and `tools/godot_download.py` must change.
     - If the run fails on the runtime version check, take the version from the log, add its runtime pack's two notice files to `licenses/` under `dotnet-runtime-<version>` (the NuGet package `microsoft.netcore.app.runtime.win-x64` of that version), remove the old folder, and run again.
     - Check the sum.
     - Test on a clean Windows machine with a person who has not built the project, who types a key and finishes a match.
     - Create a GitHub pre-release from the tag with the zip and `SHA256SUMS.txt`.
     - Include a release notes text to paste. It covers:
       - what the preview is;
       - "Unknown publisher" and SmartScreen: More info, then Run anyway;
       - the PowerShell check `Get-FileHash -Algorithm SHA256 <zip>` compared with `SHA256SUMS.txt`;
       - where the log is;
       - that the key is saved encrypted for the Windows account;
       - the non-commercial data term;
       - that a match cannot be reopened;
       - a link to the README.
  4. **Adding Windows Signing Later.**
     - Azure Artifact Signing: individuals in the US and Canada, about $9.99 a month, no free or trial subscription, and an identity check that can take days.
     - Create the signing account and certificate profile, and federated (OIDC) credentials for this repository's `release` environment.
     - The names that the later signing change will read as secrets: `AZURE_TENANT_ID`, `AZURE_CLIENT_ID`, `AZURE_SUBSCRIPTION_ID`, `ARTIFACT_SIGNING_ENDPOINT`, `ARTIFACT_SIGNING_ACCOUNT` and `ARTIFACT_SIGNING_PROFILE`.
     - What must be signed: `AgentWars.exe`, `AgentWars.console.exe`, and `AgentWars.Host.exe` and the `AgentWars.*.dll` files in the data folder. Every signature gets a trusted time stamp.
     - That SmartScreen can still warn at first, and that the Microsoft Store is the alternative.
  5. **Linux and macOS.** Both wait for a real test machine.
     - Linux needs a preset (G8.3) and SHA-256 sums.
     - macOS needs the Apple Developer Program at $99 a year, a Developer ID certificate, notarization with `rcodesign`, and a Mac to test on.
  6. **Signing the Electron Build.** This happens in its own repository, as a new release made there, with the same publisher. Its tag `v3.10.3` stays the reference, and nothing in this repository changes it.
- **`doc/README.md`:** add one row for `doc/release-checklist.md` to the index, with the role "The owner's steps to publish the repository and the preview, and to add signing later" and the status **Current**.
- **`README.md`:** add one section, `## Preview` or similar, after the status paragraphs, without rewriting them. It covers:
  - what the preview is, and a link to the release page;
  - what works;
  - "coming soon", from G8.5 and The Preview Release in the development plan;
  - **known issues.** Take them from "Known issues" under G4.2 in the development plan, read when this phase is written, not copied from this plan. The selection ring item is expected to be gone by then. Include only what a player can notice;
  - that a match that is left or open when the client closes cannot be reopened yet;
  - installing:
    - unzip;
    - expect "Unknown publisher" and SmartScreen;
    - check the sum with `Get-FileHash`;
  - that the model key is saved encrypted for the Windows account;
  - that the log is at `%APPDATA%\Godot\app_userdata\Agent Wars\logs\godot.log`. Confirm the path by running the Phase 3 export once and looking for the file, listing only that folder's names;
  - building from source, by pointing to `AGENTS.md`'s commands;
  - links to the Electron build's README and play documents at tag `v3.10.3`;
  - the non-commercial data term.
- **`doc/devleopment-plan-godot-v2.md`,** small edits that keep the existing wording elsewhere:
  - **G8.4:** a paragraph saying that the preview ships unsigned, decided December 15, 2026. Signing is added after the owner opens the account, and Done when applies to the first signed build.
  - **G8.4 and G8.5:** a **Built** line naming `licenses/`, `tools.release_package`, `tools.history_scan`, `release.yml`, the workflow guardrail and `doc/release-checklist.md`.
  - **G8.5 downloads:** "Windows, signed" becomes "Windows, unsigned for the preview (G8.4)". Linux and macOS wait for a test machine.
  - **The Preview Release, Before It Is Published, item 4:** "The signing in G8.4" becomes "The release workflow and checks in G8.4 and G8.5". In the review table, "the signed download" becomes "the download".
  - **What Only the User Can Do:** the signing accounts row is needed when signing is added, not for the preview. The row "Decide how the repository goes public" says it was decided December 15, 2026: with its history as it is.
  - **Open Decisions:**
    - "How the repository's history is published" is decided December 15, 2026: as it is, with the authors' addresses.
    - "Which platforms the preview includes" is decided December 15, 2026: Windows only, unsigned.
    - "Target platforms and signing" gets a note that the preview is the exception.
  - **What Changed in Version 2.2:** after "Builds are signed", add "(the preview excepted, decided December 15, 2026)".
- **`doc/licensing-and-data-v1.md`:** check the Open Items table and Checks section once more against what was built.

**Verify:**

- Search `doc/`, `README.md` and `AGENTS.md` for "signed", "Still Required", "release check" and "COPYRIGHT". Check that no text still says the preview is signed or that the notices are missing.
- Check the markdown structure of the new and edited files: one `#`, no skipped levels.
- Run no code tests, because this phase changes only documents.

**Commit:** `Write the owner's release checklist and the preview's README`

## Decisions an Executing Agent May Need

- **If the Godot preset keys or the self-contained layout differ in 4.7.2,** follow Godot's documentation, and log the difference as an Agent decision. The keys and the four-number rule were checked against the `4.7.2-stable` source when this plan was reviewed.
- **The preview label and Windows.** The user asked for `0.1.0-preview.1` in the Windows file and product version. Godot 4.7.2 refuses anything but four integers there, so those fields carry `0.1.0.0`, and the label lives in the project's version, the tag and the download's name. Say so in the report.
- **If the runtime version an export ships changes,** re-vendor `licenses/dotnet-runtime-<version>/` from the runtime's tag, and do not loosen the check.
- **If the scan finds something that is not plainly made up,** do not allow it and do not touch history. Report it by commit, path and kind, and ask.
- **If an edit to a shared document collides with G4.6's work,** stop that edit and ask.
