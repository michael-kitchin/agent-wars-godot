# Execution Plan: Client-Side Parts of Settings, First Run and Resilience (G8.1)

This plan builds the client-side parts of Milestone G8.1 in [doc/devleopment-plan-godot-v2.md](../doc/devleopment-plan-godot-v2.md): first run, a check of key storage on every platform, graceful failures, and logs that a player can find and send. It covers the Godot client and `AgentWars.Presentation` only. The host's error paths wait for save and load (G3.8), which reworks them.

Read the decisions log first: [2026-12-16-feature-vg8-1-client-resilience-decisions.md](2026-12-16-feature-vg8-1-client-resilience-decisions.md). Its **User** rows bind you. The Design section below follows them and records the agent's choices.

The invisible, low-risk phases come first (1 to 4). The visible ones (5 to 7) follow, each on its own, so the work can stop at any phase boundary before the filming on Friday, December 18, 2026 and still leave a working client.

## Before You Start

### Read These

1. `AGENTS.md` and every rule in `.cursor/rules/`. These rules apply to every phase:
   - 02: `AgentWars.Presentation` does not log. Only the logger and its sinks call `GD.Print` or `GD.PushError`.
   - 04: orienting comments. Every type and member gets Purpose, When to use, Expected outcome and Exceptions, as the existing code does.
   - 09: 600 lines is desirable and 1000 is the hard limit. Don't split one class over `partial` files to stay under it.
   - 10: at most 6 parameters.
   - 11: no commits unless your run allows one.
   - 12: no plan labels (phase numbers, milestone step numbers, run numbers) in code, `doc/`, the decisions log or commits.
   - 13, 14 (and `doc/naming-conventions.md`: no `Utils`, `Manager`, `Service`, `Helper` without `s`, and so on), 15 and 17.
2. `doc/architecture-v1.md`: the `AgentWars.Godot` bullet (around line 86, "`Main` sets up the log") and the key bullet (around line 134, "A key stays in memory, or in one encrypted file").
3. `doc/ux/settings.md`, `doc/ux/notifications-and-feedback.md` (around line 99, "The match stopped"), `doc/ux/modes-and-transitions.md` (around line 19, the loading screen), `doc/ux/replay-panel.md` (around line 34), and `doc/ux-specification.md` (Settings, around lines 134, 219 and 348).
4. `doc/release-checklist.md` and the README's Installing and Known Issues paragraphs.
5. The code this plan builds on:
   - `AgentWars.Godot/Main.cs`, `AgentWars.Godot/GodotLogSink.cs`, `AgentWars.Core/Logging/GameLog.cs` (read only, don't change).
   - `AgentWars.Presentation/Panels/TitleModel.cs` and its tests in `AgentWars.Presentation.Tests/Panels/TitleModelTests.cs`.
   - `AgentWars.Host/Keys/KeyFile.cs` and `AgentWars.Host.Tests/Keys/KeyFileTests.cs` (how it captures log lines and which fake ciphers it has).
   - `AgentWars.Godot/Play/ClientSettings.cs`, `AgentWars.Godot/Play/GameClient.cs` (`_Ready` and `FinishStart`), `AgentWars.Godot/Play/MatchStarter.cs`, `AgentWars.Core/Storage/MatchFile.cs` and `MatchStorageException.cs`.
   - `AgentWars.Godot/Chrome/LoadingScreen.cs`, `MatchStoppedDialog.cs`, `ModalDialog.cs`, `SettingsDialog.cs`, `ThisComputerPage.cs`, `TitleScreen.cs` (its `Version()`), `TopBar.cs` (`BarHeight`), `ChromeTheme.cs`, and `AgentWars.Presentation/Style/ChromeColors.cs`.
   - `tools/check_scene.py`: it looks for the ready line as a substring and fails on lines that start with `ERROR:`, `SCRIPT ERROR:`, `USER ERROR:`, `WARNING:` or `USER WARNING:`. Nothing in this plan may break either rule.
6. The Godot 4.7.2 API in `~/.nuget/packages/godotsharp/4.7.2/lib/net8.0/GodotSharp.xml`: `Godot.Logger` (`_LogError`, `ErrorType`), `OS.AddLogger`, `OS.RemoveLogger`, `OS.ShellShowInFileManager`, `Engine.GetVersionInfo`, `RenderingServer.GetVideoAdapterName`, `GetCurrentRenderingMethod` and `GetCurrentRenderingDriverName`. Read the warning on `_LogError`: it is called from any thread, at the same time, and must not log.

### What Already Exists and Must Not Be Rebuilt

- **Key storage.** `KeyFile` encrypts with Windows data protection on Windows and keeps nothing on Linux and macOS (`MemoryOnlyCipher`). `KeyFileTests` already covers a round trip, damaged, newer and missing files, a failing cipher, Forget, memory only, the Windows cipher and `ChooseCipher`. Add only the cases that Phase 4 lists. Linux and macOS stay memory-only (User decision).
- **Godot's own log file.** Godot already writes `user://logs/godot.log` (on Windows `%APPDATA%\Godot\app_userdata\Agent Wars\logs\godot.log`) and keeps older runs beside it. Keep it. Don't turn it off, and don't write a second log file (User decision).
- **The version text.** `TitleModel.Footer` already turns the informational version into "Version 0.1.0-preview.1" or "Development build". Reuse its rule. Don't write a second one.
- **Graceful paths that exist.** A missing pack folder, a map that won't load, a refused recording and a stopped match each already show one sentence. A settings file or key file that can't be read or written already logs one line and carries on. Phase 4 and Phase 5 only check and reword these.

### Do Not Touch

- `AgentWars.Host/Sessions` (`HostSession`, `HostedMatch` and the turn resolution), `StrategicTurn`, `StoredStates` and the match file format. The tactical battle branch owns them.
- All battle code: anything tactical in Core, Host or the client, and `MapView`'s `battle=` path.
- `AgentWars.Core/Logging` (`GameLog`, `ILogSink`, `LogLevel`). The host shares it. Everything this plan adds to logging lives in the client's sink and in `AgentWars.Presentation/Diagnostics`.
- `AgentWars.Host/Runner/LocalMatch.cs`. It logs "Match database: <path>". The client's redaction (Phase 1) hides the home folder in that line, so the host doesn't change.
- `AgentWars.Godot/Play/MatchChrome.cs` (595 lines) and `PlayedMatch.cs` (559 lines). Nothing in this plan needs them.
- The reference clone, and every file under `reference/`.

### Files Near Their Size Limit

Check each file you edit with `wc -l` after every phase.

| File | Lines now | What to do |
|---|---|---|
| `AgentWars.Godot/Play/GameClient.cs` | 560 | Phase 5 changes one expression in `FinishStart`. Add no lines |
| `AgentWars.Godot/Main.cs` | 73 | Logging setup moves into the new `ClientDiagnostics`. `Main` stays under 120 lines |
| `AgentWars.Godot/Chrome/SettingsDialog.cs` | 249 | Phase 6 adds a third tab. Keep it under 320 lines |
| `AgentWars.Host.Tests/Keys/KeyFileTests.cs` | 276 | Phase 4 adds three tests. Keep it under 400 lines |

### Commands

Run these from the repository root in PowerShell:

```powershell
$env:GODOT_PATH = [Environment]::GetEnvironmentVariable('GODOT_PATH', 'User')
dotnet build
dotnet test <project> --filter "FullyQualifiedName~<name>"
```

- `dotnet build` builds the whole solution, the Godot project included, and must finish with no warnings, because warnings are errors here.
- For the Host tests, always add `Category!=TwoProcess`: `--filter "Category!=TwoProcess&FullyQualifiedName~KeyFile"`.
- Each phase lists its targeted test filter. Run no full suite, no Godot load check, no client run and no smoke test in these phases. The later stages run every suite, `python tools/check_scene.py` and the client.
- Build before you trust a test command that doesn't build.
- Keep each file's line endings. Some files use CRLF.
- `dotnet test AgentWars.Guardrails.Tests` checks names and comments across the code. It is fast, so run it at the end of each phase that adds a type.

---

## Design

This section settles what the milestone leaves open. Each choice that is not a User row is an Agent row in the decisions log.

### Where the New Code Lives

- **Pure logic** that the tests can reach goes in a new folder, `AgentWars.Presentation/Diagnostics` (namespace `AgentWars.Presentation.Diagnostics`), with tests in `AgentWars.Presentation.Tests/Diagnostics`. It holds no Godot types and does not log (rule 02).
- **Godot wiring** goes in `AgentWars.Godot` beside `GodotLogSink`: `ClientDiagnostics` (sets up the sink, writes the header, watches for errors and crashes), `ErrorWatch` (the engine logger), `LogFolder` (opens the log folder) and `ClientVersion` (reads the assembly's informational version). `Main` calls `ClientDiagnostics` and stays small.
- **One place reads the version attribute.** `TitleScreen`, `ClientDiagnostics` and `AboutPage` all need the informational version. `ClientVersion.Informational`, an `internal static` property in `AgentWars.Godot`, reads `AssemblyInformationalVersionAttribute` from the client's assembly, and all three call it (rule 06). Phase 2 adds it and makes `TitleScreen.Version()` use it.
- **Visible parts** go in `AgentWars.Godot/Chrome`: `AboutPage` and `ProblemNotice`. Their words are constants in `AgentWars.Presentation`, so tests can read them.

### The Log Line

- Every line the client's sink writes starts with the local time as `HH:mm:ss.fff` (invariant culture) and one space. The header line gives the date and the UTC offset, so the time of day is enough on each line. Only the first line of a multi-line entry (an exception with its stack) gets the time.
- Before the time is added, the player's home folder (`Environment.SpecialFolder.UserProfile`) is replaced with `~` in the line:
  - Both separator forms are replaced, `C:\Users\name` and `C:/Users/name`, because Godot writes paths with forward slashes.
  - The match ignores case on Windows and keeps case elsewhere.
  - A match counts only at a path boundary: the end of the line, `\`, `/`, or a character that is not a letter, a digit, `_`, `-` or `.`. So `C:\Users\bob` is not replaced inside `C:\Users\bobby`.
  - A home folder that is empty, or shorter than 3 characters after its trailing separators are removed (such as `/`), replaces nothing.
- Lines that Godot itself writes (engine errors and warnings) don't pass through the sink. They keep their text, and they rarely hold a path (User decision).
- The ready line, "Agent Wars client ready with AgentWars.Host", keeps its exact words. `check_scene.py` finds it as a substring, so the time in front of it is fine. An error line from `GD.PushError` still starts with `ERROR:`, because Godot adds that before the message.

### The Header Line

One line at start, written before the ready line, through `GameLog.Info`, so it gets the time and the redaction too:

```
Agent Wars 0.1.0-preview.1 started 2026-12-16 14:03:07 +01:00 on Windows 10.0.19045, Godot 4.7.2-stable (official), renderer forward_plus (vulkan), GPU NVIDIA GeForce RTX 3080
```

- The version is the build version (see `BuildVersion` in Phase 2), or "development build".
- The GPU reads "no display" when the adapter name is empty, as in a headless run.
- The Godot part is whatever `Engine.GetVersionInfo()["string"]` gives (major, minor, patch, status and build in one string). The example above only guesses its form, so no test, document or check may expect an exact engine string.
- It never holds a user name, a computer name, a path, the language or a key.

### Unexpected Errors and the Notice

- **What counts as unexpected:**
  - an engine error of type `Error` or `Script` that Godot reports to `ErrorWatch`, which includes an exception that a C# callback threw and Godot caught
  - a task exception that nothing observed
- **What doesn't count:**
  - warnings and shader messages
  - every `GameLog.Error`, because each one is a failure the code already caught and handled, with its own screen where one is needed

  The sink marks its own writes on its thread (`OwnLogWrites`) while it calls `GD.PushError`, and `ErrorWatch` ignores errors raised during such a write.
- **An unhandled exception** on any thread logs one error line, "An unhandled error stops the client", with the exception, through the `AppDomain` event. The process still ends, as .NET decides. The line is there so that the log says why.
- **The notice** is a small panel, not a modal dialog, at the top center below the top bar. It shows "Something went wrong. The log has the details.", with the buttons "Open log folder" and "Close". It shows the first time an unexpected error happens in a run, and never again in that run. It doesn't block the map. It is not added when `screenshot=` or `measure=` is given, so pictures and measurements stay comparable. The error is still logged.

### The Log Folder

- `LogFolder.Open()` reads the project setting `debug/file_logging/log_path` (default `user://logs/godot.log`), takes its folder, globalizes it and creates it if missing. It then calls `OS.ShellShowInFileManager(folder, true)`. A failure logs one line with the error code and never the path.
- The client never shows the folder's path on screen, because it holds the player's user name. The README names it with `%APPDATA%`.
- "Open log folder" appears in three places:
  - the About tab
  - the loading screen whenever it shows a failure (a refused recording included, since its refusal is logged too)
  - the dialog "The match stopped"

### Failure Sentences

| When | Sentence |
|---|---|
| The start was cancelled | The start was cancelled. |
| The match file could not be made (a `MatchStorageException` anywhere in the failure's exception chain) | The match could not be started, because its match file could not be written. The log has the details. |
| Any other start failure | The match could not be started. The map's data may be missing or damaged. The log has the details. |
| An error ended the match | An error ended this match, and it cannot go on. The log has the details. |
| Unexpected error notice | Something went wrong. The log has the details. |

`MatchFile` wraps the system's `IOException` in a `MatchStorageException`, so `GetBaseException()` gives the inner `IOException`. The text must walk the chain from the outside in, and through each inner exception of an `AggregateException`, to find a `MatchStorageException`.

### The About Tab

- **Where it sits.** Settings gets a third tab, About, after Match and This computer, as board 13 of the mockups shows. The dialog still opens on Match in a match and on This computer without one.
- **What it shows:**
  - a muted group title "ABOUT", in the style of This computer's group titles
  - the row Version, with "0.1.0-preview.1" or "Development build"
  - the row Godot, with the engine's version string from `Engine.GetVersionInfo()["string"]`, such as "4.7.2-stable (official)"
  - the row Log files, with the button "Open log folder"
  - under the rows, a wrapped muted sentence: "When you report a problem, attach godot.log from the log folder to an issue or an email. Keys and messages are never written to it."
- **What it leaves out.** No path, no licenses and no links. The Electron game has no About tab. Board 13 decides that the tab exists, and the user chose what it holds.

### First Run

A fresh profile has no `user://` folder, no `settings.cfg`, no `commander-key.bin` and no matches folder. It must start on the title screen with no error or warning line in the log. Today a missing settings file logs "Settings file not read (FileNotFound); using the defaults". It becomes one plain line, "No settings file yet, so the defaults are used". No new screen (User decision). The fresh start is checked by tests of the parts that have no Godot types and by a by-hand step in the release checklist.

---

## Phases

Each phase ends with a green build and its targeted tests. Each phase also updates the documents that its change makes wrong, in the same change. Each phase is one commit when the run allows commits.

### Phase 1: Log Lines with the Time and Without the Home Folder

**Goal:** every line the client's sink writes starts with the time, and no line shows the player's home folder.

1. New `AgentWars.Presentation/Diagnostics/LogLines.cs`, a static class:
   - `public const string HomeMark = "~";`
   - `public static string Redact(string line, string? home, bool ignoreCase)`. It follows The Log Line in Design: both separator forms, the boundary rule and the short-home rule. Write it as a loop over `IndexOf` with `StringComparison.OrdinalIgnoreCase` or `StringComparison.Ordinal`. Don't use `Regex`, because a home folder can hold characters that a pattern would read as syntax. Return the same string when nothing matched.
   - `public static string Stamp(DateTimeOffset time, string line)` returns `time.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture) + " " + line`.
2. `AgentWars.Godot/GodotLogSink.cs`:
   - Add a constructor `GodotLogSink(string? home, bool ignoreCase)`.
   - `Write` writes `LogLines.Stamp(DateTimeOffset.Now, LogLines.Redact(line, _home, _ignoreCase))`.
   - Keep errors on `GD.PushError` and the rest on `GD.Print`.
   - Update its orienting comment.
3. `Main._Ready`: pass `Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)` and `OperatingSystem.IsWindows()`. Phase 2 moves this into `ClientDiagnostics`, so keep the change small.
4. Tests in a new `AgentWars.Presentation.Tests/Diagnostics/LogLinesTests.cs`:
   - `Match database: C:\Users\Alex Doe\AppData\Local\AgentWars\matches\x.db` with home `C:\Users\Alex Doe` becomes `Match database: ~\AppData\Local\AgentWars\matches\x.db`.
   - The forward-slash form `C:/Users/Alex Doe/AppData/Roaming/Godot` is replaced too.
   - With `ignoreCase: true`, `c:\users\alex doe\x` is replaced. With `ignoreCase: false`, `/home/Alex/x` is not replaced by home `/home/alex`.
   - `C:\Users\Alex Doe2\x` is not replaced by home `C:\Users\Alex Doe`. `C:\Users\Alex Doe` at the end of the line is replaced. `'C:\Users\Alex Doe'` inside quotes is replaced.
   - Two occurrences in one line are both replaced.
   - A null, empty, `/` or `C:\` home changes nothing.
   - A home given with a trailing separator, `C:\Users\Alex Doe\`, behaves like the one without it.
   - `Stamp` of `2026-12-16T09:05:03.007+01:00` and `"x"` gives `"09:05:03.007 x"`.
   - Use made-up names only. Never a real user name or a machine path from this computer.
5. Docs: in `doc/architecture-v1.md`, in the `AgentWars.Godot` bullet, add one sentence: the client's log lines start with the local time, and the player's home folder shows as `~` in every line the game writes.

**Verify:** `dotnet build`, then `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Diagnostics"` and `dotnet test AgentWars.Guardrails.Tests`.

### Phase 2: The Header Line and One Version Rule

**Goal:** the log of every run starts with one line that a bug report needs, and the version text has one source.

1. New `AgentWars.Presentation/Diagnostics/BuildVersion.cs`, a static class with `public static string? Of(string? informationalVersion)`. It returns the text before `+`, trimmed, or null when that is empty or `"1.0.0"` (the default the build tools give, which `TitleModel` treats as no version). Move that rule out of `TitleModel.Footer`, and make `Footer` call `BuildVersion.Of`. `TitleModelTests` must pass unchanged.
2. New `AgentWars.Presentation/Diagnostics/LogHeaderFacts.cs`: `public sealed record LogHeaderFacts(string? Version, string System, string Godot, string Renderer, string Adapter, DateTimeOffset StartedAt);`, with orienting comments on the record and each parameter.
3. New `AgentWars.Presentation/Diagnostics/LogHeader.cs`, a static class with `public static string Line(LogHeaderFacts facts)`. It writes the format in The Header Line in Design, with `CultureInfo.InvariantCulture`. The date part is `yyyy-MM-dd HH:mm:ss zzz`. A null version reads "development build", and an empty or blank adapter reads "no display".
4. New `AgentWars.Godot/ClientVersion.cs`, an `internal static class` with `public static string? Informational`, which returns `typeof(ClientVersion).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion`. Make `TitleScreen.Version()` return it, so the title footer reads the same as before.
5. New `AgentWars.Godot/ClientDiagnostics.cs`, an `internal sealed class`:
   - `public static ClientDiagnostics Start()`: configures `GameLog` with `LogLevel.Info` and the sink from Phase 1, then logs the header with `GameLog.Info("{0}", LogHeader.Line(facts))`.
   - It gathers the facts as follows:
     - the version from `ClientVersion.Informational` through `BuildVersion.Of`
     - the system as `OS.GetName() + " " + OS.GetVersion()`
     - Godot as `Engine.GetVersionInfo()["string"].AsString()`
     - the renderer as `RenderingServer.GetCurrentRenderingMethod() + " (" + RenderingServer.GetCurrentRenderingDriverName() + ")"`
     - the adapter as `RenderingServer.GetVideoAdapterName()`
     - the start time as `DateTimeOffset.Now`
   - `public void Stop()`: configures `GameLog` with no sink, as `Main._ExitTree` does today.
6. `Main`: `_Ready` calls `_diagnostics = ClientDiagnostics.Start()` in place of its own `GameLog.Configure`, then logs the ready line exactly as today. `_ExitTree` calls `_diagnostics?.Stop()`.
7. Tests:
   - New `AgentWars.Presentation.Tests/Diagnostics/BuildVersionTests.cs`: `"0.1.0-preview.1+abc"` gives `"0.1.0-preview.1"`. `null`, `" "` and `"1.0.0+abc"` give null.
   - New `LogHeaderTests.cs`: the exact line for a full set of facts, at a fixed `DateTimeOffset` with a `+01:00` offset. The development-build and no-display wording. A line built from facts whose fields hold only the given texts contains no `\n`.
8. Docs: in the same `doc/architecture-v1.md` bullet, say that the first line of each run names the version, the system, Godot, the renderer and the GPU, and nothing personal.

**Verify:** `dotnet build`, then `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Diagnostics|FullyQualifiedName~TitleModel"` and `dotnet test AgentWars.Guardrails.Tests`.

### Phase 3: Crashes Leave a Line, and Unexpected Errors Are Counted

**Goal:** a crash and an unobserved task failure are logged, and every unexpected engine or script error is counted for the notice that Phase 7 shows. Nothing changes on screen yet.

1. New `AgentWars.Presentation/Diagnostics/UnexpectedErrors.cs`, a `public sealed class` that is safe on every thread:
   - `public void Report()` adds one with `Interlocked.Increment`.
   - `public int Count` reads with `Volatile.Read`.
   - `public bool TakeNotice()` returns true exactly once in the object's life: on the first call after `Count` is above 0. Use `Interlocked.CompareExchange` on a private int flag. Before any report it returns false and doesn't use up the one true.
2. New `AgentWars.Presentation/Diagnostics/OwnLogWrites.cs`, a static class with a `[ThreadStatic] private static int _depth`:
   - `public static void Begin()` adds one.
   - `public static void End()` takes one away and never goes below 0.
   - `public static bool IsActive => _depth > 0`.

   The orienting comment says that the client's sink wraps its own engine writes in it, so that the engine logger can tell them apart.
3. `GodotLogSink.Write`: around the `GD.PushError` call only, call `OwnLogWrites.Begin()` and then `End()` in a `finally`.
4. New `AgentWars.Godot/ErrorWatch.cs`: `internal sealed partial class ErrorWatch : Logger`, with `public required UnexpectedErrors Errors { get; init; }`, the way the client's nodes take their parts (`SettingsDialog.Preferences`, for example). That keeps the parameterless constructor that Godot needs for a `GodotObject` it may make itself.
   - Override `_LogError(string function, string file, int line, string code, string rationale, bool editorNotify, int errorType, Godot.Collections.Array<ScriptBacktrace> scriptBacktraces)`. When `OwnLogWrites.IsActive` is true, return. When `errorType` is `(int)Logger.ErrorType.Error` or `(int)Logger.ErrorType.Script`, call `Report()`.
   - Nothing else: no `GD` call, no `GameLog` call and no engine object, because the engine forbids logging here and calls it from any thread.
5. `ClientDiagnostics`:
   - Owns one `UnexpectedErrors` (expose it as `public UnexpectedErrors Errors { get; }`) and one `ErrorWatch`, made with `new ErrorWatch { Errors = Errors }`.
   - `Start` also calls `OS.AddLogger(watch)`, and subscribes to `AppDomain.CurrentDomain.UnhandledException` and `TaskScheduler.UnobservedTaskException` with two private methods.
   - The unhandled handler logs `GameLog.Error(exception, "An unhandled error stops the client")`. When `ExceptionObject` is not an `Exception`, it logs a new `InvalidOperationException` that names its type.
   - The unobserved handler logs `GameLog.Error(e.Exception, "A background task failed and nothing handled it")`, then calls `e.SetObserved()` and `Errors.Report()`. It reports by hand because the sink's own write is ignored by `ErrorWatch`.
   - `Stop` unsubscribes both handlers, calls `OS.RemoveLogger(watch)` and then clears the sink. Unsubscribing matters, because the editor reloads assemblies.
6. Tests:
   - New `AgentWars.Presentation.Tests/Diagnostics/UnexpectedErrorsTests.cs`:
     - no notice before a report
     - one report gives one true and then false
     - 8 threads each report 1,000 times while 8 others call `TakeNotice` in a loop. After every thread is joined, the test calls `TakeNotice` once more on its own thread. `Count` is 8,000, and exactly one of all the calls, that last one included, returned true. The last call is needed because the callers may all finish before the first report, and then none of their calls could return true

     Join the threads with no time limit shorter than minutes.
   - New `OwnLogWritesTests.cs`:
     - `Begin` twice and `End` once is still active, and `End` again is not
     - `End` with nothing begun stays inactive
     - while one thread is between `Begin` and `End`, another thread sees it inactive

     Use a `Thread` and `Join`, and end in a `finally` so that the next test on the thread starts clean.
7. Docs: in `doc/architecture-v1.md`, near the `Main` sentence, say that `ClientDiagnostics` logs an unhandled error and an unobserved task failure, and counts the engine's and scripts' own errors through an engine logger for the notice.

**Verify:** `dotnet build`, then `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Diagnostics"` and `dotnet test AgentWars.Guardrails.Tests`.

### Phase 4: Key Storage and First-Start Checks

**Goal:** tests show what each platform does with a key, a fresh profile starts quietly, and the release checklist holds the checks that only a person can make.

1. `AgentWars.Host.Tests/Keys/KeyFileTests.cs`. Add three tests in the file's style, and reuse its temporary folder, its made-up key and its log capture.
   - **The system's own file keeps a key only where it can be encrypted.** Use a `KeyFile` with no cipher, on a subfolder of the test folder that doesn't exist yet. On Windows, `Save` returns true, the file exists and `Load` gives the key back. Elsewhere, `Save` returns false and no file exists under the test folder.
   - **A folder that can't be written keeps no key and throws nothing.** Write an ordinary file at `X`, and make the `KeyFile` on `Path.Combine(X, "keys")` with the file's storing fake cipher, so that the test runs the same on every system. `Save` returns false, `Load` returns null, and the one log line contains neither `X` nor the key.
   - **A fresh folder logs nothing.** On a subfolder of the test folder that doesn't exist yet, `Load` returns null and no line is logged, and `Save` then creates the folder. `AMissingFileLoadsAsNoKey` already asserts a clean log, but only on a folder that exists, so this one is still needed.
2. `AgentWars.Godot/Play/ClientSettings.cs`, `Load`: when the error is `Error.FileNotFound`, log `GameLog.Info("No settings file yet, so the defaults are used")`. Every other error keeps its line.
3. Read the start path for a fresh profile and list every line it can log: `GameClient._Ready` and `FinishReading`, `CommanderDesk` (the key file), `ClientSettings`, `PackFolderLocator`, `InstalledMaps`, `LobbyPreview`, `ModelList` and `TitleScreen`. If any of them logs an error or a warning on a fresh profile when the maps are installed, fix it the same way: one plain info line. If none does, change nothing more. Note what you found in your report.
4. `doc/release-checklist.md`: add an H3 section **Checks by Hand Before a Release** inside Publishing the Preview, just before the H3 Release Notes to Paste, so the heading tree stays whole (rule 16), with three numbered checks:
   1. **A fresh profile.** Start the exported program as a Windows user who has never run it, or with `APPDATA` set to a new empty folder for that one process. Godot takes its user folder from `APPDATA`, but .NET finds the local data folder (the default matches folder) through Windows and not through the variable, so say that this check covers the start only and that a match started in it writes to the real matches folder. The title screen shows, the new `godot.log` has the header line, it has no line that starts with `ERROR:` or `WARNING:`, and no line shows the user's name.
   2. **Switching Windows users.**
      - Type a key and start a match, so that `commander-key.bin` is written.
      - Copy that file into the same folder of another Windows user, or reset the first user's password as an administrator.
      - Start the program as that user. The key field is empty, the log has one line, "The key file could not be read (CryptographicException)", and nothing else fails.
   3. **Linux and macOS,** once their downloads exist. Type a key and start a match. The key popover says "Kept in memory only.", no `commander-key.bin` appears in the program's user folder, and after a restart no key is filled in.
5. `doc/devleopment-plan-godot-v2.md`, the Keys paragraph (around line 676): replace "G8.1 checks the key storage of every platform." with one sentence. The tests on the Windows and Linux check machines cover what each platform keeps, and the release checklist holds the checks by hand for macOS and for another Windows user. Keep the edit to that sentence. The other branch shares this file.

**Verify:** `dotnet build`, then `dotnet test AgentWars.Host.Tests --filter "Category!=TwoProcess&FullyQualifiedName~KeyFile"`.

### Phase 5: Failure Sentences That Point to the Log

**Goal:** each failure the player sees says the log has the details, offers to open it, and tells a match-file failure apart from a map failure.

1. New `AgentWars.Presentation/Diagnostics/FailureTexts.cs`, a static class:
   - Constants for the sentences in the table under Failure Sentences in Design: `StartCancelled`, `MatchFileProblem`, `MapProblem`, `MatchStopped` and `Unexpected`. Also `OpenLogFolder = "Open log folder"`.
   - `public static string ForStart(Exception? failure)`:
     - return `StartCancelled` when `failure.GetBaseException()` is an `OperationCanceledException`, exactly as `FinishStart` decides today
     - return `MatchFileProblem` when a `MatchStorageException` is anywhere in the chain: walk `InnerException`, and every `InnerExceptions` entry of an `AggregateException`, with a depth limit of 32 against a loop
     - return `MapProblem` otherwise, null included
2. `GameClient.FinishStart`: replace the conditional sentence with `FailureTexts.ForStart(start.Exception)`. Keep the `GameLog.Error` line as it is. The file must not grow.
3. New `AgentWars.Godot/LogFolder.cs`, an `internal static class` with `public static void Open()`, as The Log Folder in Design says. Use `DirAccess.MakeDirRecursiveAbsolute` for a missing folder. On a failure, log `GameLog.Info("The log folder could not be shown ({0})", error)` and never the path.
4. `AgentWars.Godot/Chrome/LoadingScreen.cs`:
   - Add a second button with `FailureTexts.OpenLogFolder`, styled like the existing `_button`. It is hidden at first and in `Begin`, and shown in `Fail`, and it calls `LogFolder.Open()`.
   - Put both buttons in one `HBoxContainer` at the end of the row, the log button first and Back last.
   - Keep `Cancelled` and every caller as they are. `RecordingHost` gets the button through the same `Fail`.
5. `AgentWars.Godot/Chrome/MatchStoppedDialog.cs`: the copy becomes `FailureTexts.MatchStopped`. Add `DialogButton(FailureTexts.OpenLogFolder, "OpenLog")` before New game. It calls `LogFolder.Open()` and leaves the dialog open.
6. Tests in a new `AgentWars.Presentation.Tests/Diagnostics/FailureTextsTests.cs`:
   - `null` and `new IOException()` give `MapProblem`.
   - `new AggregateException(new OperationCanceledException())` gives `StartCancelled`.
   - These give `MatchFileProblem`:
     - `new AggregateException(new MatchStorageException("m", new IOException()))`
     - a bare `MatchStorageException`
     - an `InvalidOperationException` whose inner exception is a `MatchStorageException`
   - Every sentence except `StartCancelled` ends with "The log has the details."
   - Check the constructors of `MatchStorageException` first.
7. Docs:
   - `doc/ux/modes-and-transitions.md` (around line 19): a load error shows one sentence, Back and Open log folder, and a start that failed because of its match file says so.
   - `doc/ux/notifications-and-feedback.md` (around line 99): the new copy and the button.
   - `doc/ux/replay-panel.md` (around line 34): Back and Open log folder.
   - Add to each document's Known Deviations that the reference has no log button.

**Verify:** `dotnet build`, then `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~FailureTexts"` and `dotnet test AgentWars.Guardrails.Tests`.

### Phase 6: The About Tab

**Goal:** Settings has a third tab, About, with the version, Godot's version and Open log folder.

1. New `AgentWars.Presentation/Settings/AboutTexts.cs`, a static class:
   - The constants `Tab = "About"`, `Group = "ABOUT"`, `VersionLabel = "Version"`, `GodotLabel = "Godot"`, `LogLabel = "Log files"`, and `LogSentence` with the sentence in The About Tab in Design.
   - `public static string Version(string? informationalVersion)`, which returns `BuildVersion.Of(...)` or `TitleModel.DevelopmentBuild`.
2. Shared rows. Move the group title and the row builder out of `ThisComputerPage` into a new `AgentWars.Godot/Chrome/SettingsRows.cs`, an `internal static class`:
   - `Heading(string text)` returns the muted group title.
   - `AddRow(Container page, string text, Control control)` adds the row and then its 1 px rule to `page` as two children, exactly as `ThisComputerPage.AddRow` does today. Don't wrap the two in one container, because that would put a box's separation between the row and its rule and change the page's spacing.

   Make `ThisComputerPage` call them, so it looks exactly as before. Read its `Heading` and `AddRow` first, and keep every size and color.
3. New `AgentWars.Godot/Chrome/AboutPage.cs`, a `VBoxContainer` with the same `separation` of 2 as `ThisComputerPage`, that uses `SettingsRows`:
   - The group title.
   - Version and Godot, each with a right-aligned value `Label`.
   - Log files, with a `Button` whose text is `FailureTexts.OpenLogFolder` and that calls `LogFolder.Open()`.
   - A `Label` with `AboutTexts.LogSentence`, `AutowrapMode = TextServer.AutowrapMode.WordSmart` and `ChromeColors.MutedText`, the color of This computer's group titles.

   It reads the version with `AboutTexts.Version(ClientVersion.Informational)`, and Godot's version with `Engine.GetVersionInfo()["string"]`.
4. `AgentWars.Godot/Chrome/SettingsDialog.cs`:
   - Replace the `bool` of `Choose` with a private nested enum `Page { Match, ThisComputer, About }`.
   - Add `_aboutTab` and `_aboutPage`.
   - Show the tabs in the order Match, This computer, About.
   - `Toggle` still opens on `Match` when there is a match and on `ThisComputer` otherwise. Escape, the cross and the backdrop behave as today.
5. Tests in a new `AgentWars.Presentation.Tests/Settings/AboutTextsTests.cs`: `Version("0.1.0-preview.1+abc")` gives `"0.1.0-preview.1"`, and `Version(null)` gives "Development build". The sentence names godot.log and doesn't contain `%` or `\`, so it shows no path.
6. Docs:
   - `doc/ux/settings.md`:
     - the opening line and Availability say three tabs
     - a new section **The About Tab**, after The Match Tab, with what it shows and that the button opens the folder in the system's file manager
     - Code Entry Points gains `AboutTexts`, `AboutPage` and `SettingsRows`
     - Known Deviations gains "The Electron game has no About tab. Board 13 shows one, and its rows are the user's choice."
   - `doc/ux/settings.md` Availability (line 11, "the second of the two tabs") changes too.
   - `doc/ux-specification.md`: around lines 134, 221 and 348, "two tabs" becomes three, naming About. Line 226 ("With no match in play, only This computer can be used") gains About, and the **Built so far** line (around 230, "the dialog with both tabs") names the About tab.

**Verify:** `dotnet build`, then `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~AboutTexts|FullyQualifiedName~TitleModel"` and `dotnet test AgentWars.Guardrails.Tests`.

### Phase 7: The One-Time Notice

**Goal:** the first unexpected error of a run shows a small notice with Open log folder.

1. New `AgentWars.Godot/Chrome/ProblemNotice.cs`, an `internal sealed partial class ProblemNotice : PanelContainer`:
   - `public required UnexpectedErrors Errors { get; init; }`.
   - Hidden at first. `_Process`, while hidden, calls `Errors.TakeNotice()` and shows itself when it returns true. Once closed it stays closed, because `TakeNotice` never returns true again.
   - Layout: anchored at the top center, 360 px wide, below the top bar: use `TopBar.BarHeight` (44 px) plus a small gap. It uses the panel style of `doc/ui-style-guide.md` (chrome background, 1 px steel border, 4 px corners).
   - Contents: a `Label` with `FailureTexts.Unexpected` (14 px, wrapped), and a right-aligned row with "Open log folder" (calls `LogFolder.Open()`) and "Close" (hides the panel).
   - `MouseFilter.Stop` on the panel only. It takes no focus, so keys still reach the map.
   - Set `Theme = ChromeTheme.Build()` on the notice. It sits in its own layer outside `GameClient`'s `InterfaceRoot`, so without it the label and buttons would draw in Godot's default theme.
2. `Main._Ready`: unless `options.Screenshot` or `options.Measure` is set, add `new CanvasLayer { Name = "Problems", Layer = 90 }`, which is above the interface and under the tooltips' layer of 100, holding a `ProblemNotice` with `Errors = _diagnostics.Errors`. Add it after the map proof or the game client, so it draws above them.
3. Tests: none new in Godot. `UnexpectedErrorsTests` already covers the once rule. Add one case to `FailureTextsTests`: `Unexpected` is "Something went wrong. The log has the details."
4. Docs:
   - `doc/ux/notifications-and-feedback.md`: a bullet for the notice, saying when it shows, its words and buttons, that it shows once per run, and that pictures and measurements leave it out. A Known Deviation: the reference has none.
   - `doc/architecture-v1.md`: one sentence beside the `ClientDiagnostics` sentence.

**Verify:** `dotnet build`, then `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~FailureTexts|FullyQualifiedName~UnexpectedErrors"` and `dotnet test AgentWars.Guardrails.Tests`.

### Phase 8: Telling Players and the Status Lines

**Goal:** the README and the release notes tell a player how to send the log, and the status lines say what is built.

1. `README.md`: replace the sentence "The client's log is at …" with a short paragraph, **Reporting a problem**:
   - open Settings, About, Open log folder
   - or go to `%APPDATA%\Godot\app_userdata\Agent Wars\logs`
   - attach `godot.log` to a GitHub issue or an email, and also the newest older `godot*.log` when the problem was in an earlier run, because each start begins a new `godot.log`
   - the log never holds a key or a message, and the game's own lines show the home folder as `~`
   - nothing is sent anywhere by the game
2. `doc/release-checklist.md`, Release Notes to Paste: the **The log** line says the same in one or two sentences.
3. Status lines, each a small edit, because the other branch shares these files:
   - `doc/devleopment-plan-godot-v2.md`: the G8.1 row says that the client-side parts are built on the day you finish (first run, the key check, failure sentences and the notice, the About tab and the log's format), and that the host's error paths wait for save and load (G3.8).
   - `AGENTS.md`, The Project: "the Settings dialog holds the match's options and the options of this computer" gains "and an About tab with the version and the log folder".
   - `README.md` and `doc/README.md`: change a status line only if one says that something this plan built is missing.
4. Search `doc/`, `README.md` and `AGENTS.md` for "two tabs", "both tabs", "only This computer", "godot.log" and "cannot go on", and fix anything that the earlier phases left behind.

**Verify:** no code changed, so `dotnet build` is enough. Read each edited paragraph once against **How to Write `doc/` Changes** in `doc/README.md`.

---

## After the Phases

- **Each phase is one commit** when the run allows commits. Stage the decisions log with every commit, as the run's preamble says.
- **The try stage** runs the client and checks:
  - **The log.** The log of a normal start has the header and timestamped lines, the ready line, and no user name in the game's lines.
  - **A fresh profile.** Set `APPDATA` and `LOCALAPPDATA` to a new scratch folder for the Godot process only, and pass `matches=` a scratch folder. First check that `godot.log` appears under the scratch folder. If it doesn't, stop, and never move or delete the developer's own `Agent Wars` folder.
  - **The About tab** and its button, which opens the folder.
  - **The loading failure.** Make the match file fail with `match=western_europe matches=<a path that is an existing file>`. The sentence about the match file and the log button show.
  - **No notice in normal use.** This matters most before the filming. Start a match, let a few turns resolve (an observed match with `observe=on` is enough), open Settings and each of its tabs, and open a sample recording. The notice must not show. If it does, find the engine error that raised it and report it. Don't change the filter without asking.
  - **The notice.** Raise one engine error in the running game through the `godot-scene` MCP server (a `push_error` call) and see the notice once. Raise a second one and see no second notice. Also check that a C# exception thrown in a callback reaches `ErrorWatch` as type `Error` or `Script`. If it reaches it with another type, say so in the report. Don't widen the filter without asking.
- **The final review stage** runs every suite and `python tools/check_scene.py`. With the timestamps, the ready line and the error prefixes must still be found.
- **Left for later, not in this plan:** the host's error paths and messages (with save and load), real key storage on Linux and macOS (with their downloads), a macOS check machine, and any report that is sent over the network.
