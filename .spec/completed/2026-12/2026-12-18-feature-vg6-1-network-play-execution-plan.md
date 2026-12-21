# Execution Plan: Playing a Match Between Computers

This plan implements **Milestone G6.1, Host and join**, in [doc/devleopment-plan-godot-v2.md](../doc/devleopment-plan-godot-v2.md). People on different computers play one match: one hosts from the game or from a program with no window, the others join by address, and a player who drops can come back to the same seat.

The binding choices are in [the decisions log](2026-12-18-feature-vg6-1-network-play-decisions.md). Read it first. When this plan and a User row disagree, the User row wins.

## How to Work With This Plan

- Do the phases in order. Each one builds, passes its own tests and can be reviewed as one commit.
- Before each phase, read every file it names and the sections of `doc/` it names. This plan gives contracts, and the code gives the details. Names of new types are proposals: check rule 14 and the neighboring files. When an existing name does not match, use the code's name and log the difference.
- Update the named documents in the same phase as the behavior. The last phase only closes gaps.
- Stop and report when a phase seems to need a change to a User decision, to solo play, or to game rules that this plan does not name.

### Rules That Are Easy to Break

- **Treat every byte from the network as hostile.** Bound it before you parse it, parse it before you trust it, and check it against the sender's seat. A bad message ends or refuses that one client and never the match.
- **Never log, save, record or show a secret:** the password, its proof, a token, an API key. Also never log a player's network address, the text a stranger sent, or a file path. Log "A client was refused (wrong password)", and nothing about who it was. **Never pass an exception of a connection to `GameLog.Error`**, because socket errors quote the address and JSON errors quote the input: log the type name only.
- **Compare secrets with `CryptographicOperations.FixedTimeEquals`.** Make random secrets with `RandomNumberGenerator`, never with the match's random source, whose draws are part of the game.
- **Tests and trials use loopback only.** Never bind another interface, change the firewall or contact another computer, not even once to try it. One class chooses the bind address (phase 5), and tests check what it chooses without opening a socket.
- **A seat's view never reaches another seat.** Each new host message gets a test that says who receives it and what it leaves out.
- **No plan labels** (phase numbers, "G6.1") in code, comments, test names, commit messages or the decisions log. Only the milestone plan in `doc/` names milestones.
- **600 lines per file and six arguments per method.** See Files at the Limit below. Put new behavior in new classes. Never use partial files to get under the limit.
- **Orienting XML comments** on every type and member: a summary, then Purpose, When to use, Expected outcome and Exceptions. Copy a neighboring file.
- **`AgentWars.Core`, `AgentWars.Host` and `AgentWars.Presentation` never reference Godot.** The Godot project has no test project and holds no rules, so every text, count and decision goes in `AgentWars.Presentation` or `AgentWars.Host`, with tests.
- **`AgentWars.Host` and `AgentWars.Presentation` do not reference each other.** Both reference only `AgentWars.Core`, and `AgentWars.Godot` references both. So a Presentation model never takes a Host type such as `LobbyState` or `matchPause`. Each model takes an input record that Presentation owns, and a thin adapter in `AgentWars.Godot/Net` copies a host message into it, field for field, with no decision in it (the existing `CommanderChoice` works the same way). The host sends **structured facts** (a reason code with a seat or a name), and Presentation turns them into sentences. The texts that the host program itself prints (the refusals and the connection warning of phase 6) live in `AgentWars.Host`, with tests in `AgentWars.Host.Tests`, and the client passes them to the Presentation models as strings.
- **Only the session's event loop changes match state.** Timers, heartbeats and sign-ins post events or stay outside the state.
- **Never make a connection between computers without TLS.** There is no option, launch value, environment variable or test switch that turns it off, and no fallback when it fails.
- **Use the session's `TimeProvider`** for every clock, deadline and delay, so tests move time by hand.
- **Solo play does not change.** A match with one human and no network starts, looks and ends as today. New option rows, the clock, the Players tab's host controls and the banners do not appear in it.
- Invariant culture, ordinal comparison and `\n` for text. Keep each file's existing line endings, because some use CRLF.
- Commit the `.cs.uid` file of each new Godot script. Undo import rewrites with `git checkout -- AgentWars.Godot/Assets`.

### Files at the Limit

Line counts on the branch today. A phase that touches one of these first moves one whole responsibility out (a class of its own, never a partial file) until the file is at the "Room" size, and then adds at most the "Adds" lines. The same limit holds for test files. Count with `wc -l` after each phase.

| File | Lines | Phases that touch it | Room first | Adds, at most |
|---|---|---|---|---|
| `GameClient` | 600 | 19, 20, 21 | 19 moves it to 520 or fewer | 25 in all |
| `PlayedMatch` | 592 | 19, 23 | 19 moves it to 520 or fewer | 20 |
| `MatchChrome` | 597 | 19, 22, 23 | 19 moves it to 540 or fewer | 30 in all |
| `BattleHost` | 598 | 24 | 24 moves the battle clock and the paused battle out first | 0 net |
| `MatchMap`, `BuildHost`, `BattleRunner`, `LobbyModel`, `LobbyScreen`, `GameOptionsPopover` | 600, 600, 595, 566, 560, 536 | none | no phase may touch them. Add a class beside them | 0 |
| `HostSession` | 564 | 7 to 12 | 7 moves `DropAsync` and the finished-match serving out first, to 500 or fewer | 30 in all |
| `HostedMatch` | 572 | 3, 11 | the phase that needs more than 15 lines moves a part out first | 15 in all |
| `TurnCycle` | 559 | 9, 10 | 9 moves `RecordTurn` and `RecordBeat` out first, about 70 lines | 40 in all |
| `AiConsultations` | 552 | 11 | none | 20 |
| `ConsoleFrame` | 546 | 22 | none | 20 |
| `MapLaunchOptions` | 504 | 20, 21 | new options go in a new class `NetworkLaunchOptions` | 30 |
| `RunnerOptions` | 485 | 2, 6, 11, 15 | each phase's options go in a new class beside `BattleOptions` | 60 in all |
| `MatchSession` | 475 | 19 | the interface goes in a new file | 30 |

### Quitting and Closing

The client waits for its match file before it quits, and this is already on the branch. Build on it:

- Quit with `ProgramExit.Quit(node, code)`, and never with `GetTree().Quit()`. It frees the screen and then waits until `MatchSession.Closings` (a `PendingClosings` of `AgentWars.Host/Runner`) has nothing left to close, for at most 10 seconds.
- Close a match through `MatchSession.Close`. Anything else that must finish before the program ends, such as a lobby with no match yet, goes through `MatchSession.Closings.Run`.
- The goodbye to joined players (phase 8) is part of the session's normal close, so the same wait covers it. A close that was asked for takes at most 2 seconds for all clients together. Today a client that does not read can hold a close for over 30 seconds (`ClientConnection.SendLimit`), which is longer than the 10.
- A dedicated host has its own wait (phase 15). A joined client writes no match file and needs none: when its program ends, the system closes the connection, and the host sees the drop at once.

### Checks for Each Phase

Run only the targeted tests that the phase names. Build first and stop if the build fails, because a test run on an old build proves nothing:

```powershell
dotnet build
dotnet test AgentWars.Host.Tests --no-build --filter "Category!=TwoProcess&FullyQualifiedName~<name>"
```

- Use the same filter form for `AgentWars.Core.Tests` and `AgentWars.Presentation.Tests`, without the category. The filter names below include the new test classes a phase adds. Check that each filter runs at least one test.
- When a phase adds a public type or a package, also run `dotnet test AgentWars.Guardrails.Tests --no-build`.
- A phase that changes `AgentWars.Godot` is checked by the build and by the tests of its Presentation models. The later full-test stage runs the client.
- Tests must last: no fixed ports (use port 0), no short time limits, no sleeps, no dependence on order. Wait for a condition, and give a hang limit of minutes. Use a fake `TimeProvider`, `TemporaryFolder`, and the harnesses in `AgentWars.Host.Tests/Support` (`SessionTestHarness`, `TestClient`, `InProcessTopology`, `SocketTopology`, `GatedTransport`, `FaultyTransport`, `StuckTransport`, `ModelSessionHarness`).
- No test calls a real model. Use `FakeModelCalls` or `HeldModelCalls`.

## Scope

**In:** everything in the milestone's row, plus the User rows of the decisions log, TLS between computers, and a one-time upgrade of version 8 match files.

**Out:** port forwarding, relays, join codes, accounts, matchmaking, certificates from an authority, spectators without a seat, general save and load screens (G4.3), shipping the host program in the Windows download, and the playtest itself (G6.2).

## Overlap With the Rule-Parity Branch

`feature/vG3-core-parity-gate` (in another worktree, read-only from here) adds tests, reference data and small fixes in `AgentWars.Core`. It does not change the match file format, the listener or the connections, and its author will say before a rule in Core changes. It was empty when this plan was reviewed.

- **Shared Core files.** Phases 1 to 3 touch `MatchSeat`, `MatchSettings`, `SeatHandover`, `MessageVisibility`, `AiOnlyBeat`, `LoadedStates`, `StoredStates` and `StoredStateCoverageTests`. Before each of those phases, run `git -C ../agent-wars-godot-map diff $(git -C ../agent-wars-godot-map merge-base origin/main HEAD)` (read only) and `git status` there, and look for the same files. If the other branch changed one, stop and raise it as a question. Keep each change small and additive.
- **Phase 3 is the largest overlap.** It changes what rules ask for a seat. It must change only the places that ask "whose seat is it?" and only for a stand-in seat, so that no rule changes for seats that are human or AI as today, and the other branch's parity tests pass unchanged. List the places in the commit message so its author can read them.
- **The hidden-state test.** That branch adds a test that no client of a socket match receives hidden state, on the transport of main. Phase 4 changes `SocketTopology` to TLS: keep its public members (names and signatures) as they are, so that the test compiles and runs on the new transport once both branches are merged. Do not write that test here. Phase 7 and phase 12 add tests of their own for the messages they add.
- **Do not build** the parity tests, the reference exports or any fix in `AgentWars.Core` that is not named here.

## Design Overview

```text
other computer                            host computer
SeatClient -- SocketTransport --TLS-->  SocketListener > ConnectionGate > LobbySession <-> HostSession
RemoteConnection (reconnects)                           (limits, sign-in) (seats, chat)   (the match)
                                        PlayerRegister (tokens) is shared by both sessions
the host's own client ---------------- InProcessTransport ----------------> the same two sessions
```

- **`SocketTransport`** exists only over a finished TLS handshake, in both directions.
- **`ConnectionGate`** owns a connection until it has signed in. Nothing unsigned reaches a session.
- **`PlayerRegister`** knows the players of one run of the host: an ID, a name, a token, and the seat each holds. It lives as long as the host's run, over several matches.
- **`LobbySession`** runs before a match and **`HostSession`** runs the match. A signed-in connection moves from the first to the second, and back for another match, without reconnecting.
- **`HostControl`** answers one question: whose client makes the host's choices now? It is the host seat. On a dedicated host it is the player who signed in first among the connected players **who hold a human seat**, so a stranger without a seat never has it.
- The host player's own client uses the same messages as a joined one, over the in-process transport. Only key entry, commander settings and the activity log stay local.
- A solo match keeps using `LocalMatch` with no gate, register, lobby or TLS.

### What TLS Does and Does Not Do

Read this before you build phase 4 or 6, and say nothing stronger in a text or document.

- The host makes a new certificate for each run. Nobody vouches for it, so the client cannot check it the usual way.
- **Somebody who only listens** learns nothing: not the match, the token or a proof to test passwords against.
- **Somebody between the two computers, with a password set,** must show a certificate of their own. Each side puts the fingerprint of the certificate that **it** sees or uses into its proof, so the proofs do not match and both sides stop. That attacker still holds one proof of the client and can test guesses against it offline, so a long password matters.
- **Without a password,** a new player cannot tell a false host from the true one. The warning says so. A returning player can, because the token's proof covers the fingerprint too.

The warning on the host's and the join screen is one constant, `ConnectionWarning.Text` in `AgentWars.Host/Protocol` (the console prints it too, and Presentation cannot see Host, so the client hands it to its models as a string): "The connection is encrypted. Without a password, anyone who can reach this computer can join, and nobody can check that they reached the right host. Use a long password that you use nowhere else."

### Fixed Values

Keep each group as named constants in one class, with a comment that says why.

| What | Value |
|---|---|
| Default port | 47800, as today |
| TLS | 1.2 or 1.3, no renegotiation |
| Certificate | ECDSA on P-256 with SHA-256, name `CN=agent-wars`, valid from a day ago for 10 years, made for each run and never stored by this program |
| Unsigned connection | 4 KiB a line, 10 seconds for the handshake and the sign-in together, 8 at once, 4 at once from one address |
| One address | An IPv4 address, also when it arrives as IPv6, or the first 64 bits of an IPv6 address |
| Wrong password | The answer waits 1 second. After 5 failures from one address within a minute, passwords from it are refused for a minute. At most 256 addresses are remembered, the oldest dropped first. A valid token is never refused for this |
| Signed-in connections | 12 at once, and a valid token is always let in. 1 MiB a line, as today. Without a seat in a running match, 2 minutes |
| Requests from one client | 40 a second, with bursts of 400, and at most 32 requests or 2 MiB read but not yet handled. Over any of them, the host stops reading from that client until it has room, and does not cut it off |
| Heartbeat | A ping every 5 seconds. A side that hears nothing for 20 seconds treats the connection as lost. Time in which this side chose not to read does not count |
| Password | 1 to 64 characters. The stretched key is PBKDF2 with **SHA-512**, 210,000 rounds and 32 bytes, fixed by the protocol |
| Token, nonce, salt | 32, 32 and 16 random bytes |
| Reconnecting | 10 attempts, waiting 1, 2, 4, 8 and then 15 seconds between them |
| Turn timer | Off, 2, 3, 5, 10 or 15 minutes |
| Beat and offer clock | A quarter of the turn time, at least 30 seconds and at most 2 minutes |
| Wait for playback | At most 60 seconds after the turn opened |
| Wait for drafts after the clock ends | 5 seconds |
| Others may answer on a dedicated host | 2 minutes after the question opened |
| Lobby chat | 300 characters a line, the last 100 lines kept, one line a second from each player with bursts of 5 |
| Log of refused connections | One line a minute for each reason, with the count |
| Goodbye and last messages on a close that was asked for | 2 seconds for all clients together |

## Phase 1: The New Match File Version and Its Upgrade

**Goal:** the match file can hold everything this branch adds, and a version 8 file becomes a version 9 file once, when it is loaded. Nothing uses the new values yet.

**Read first:** everything in `AgentWars.Core/Storage` that names `FormatVersion`, `MatchFile.OpenWrite`, `MatchFileChecks.Check`, `MatchFileInspector`, `MatchFileCopy`, `SeatsTable`, `SideMessagesTable`, `BattleConfig`, `ConfigGroups`, `StateFrames`, `StoredStates` and `StoredStateCoverageTests`, and `doc/save-files.md`.

1. **Make the sample first, with today's code, before you change any storage code.** Write a temporary test that creates a match file from a state, with an unsent message and one recorded step with a frame, and then writes the file's schema and rows as an SQL script. Leave out the rows of `hexes`, which the test fills from the map. Commit the script as `AgentWars.Core.Tests/Storage/Samples/format-8.sql`, with `\n` line endings, and delete the temporary test.
   - Use states of `StoredStates`, such as `SixSeats()` with `Talk()`. Every name, message, note and reason in it is an invented one from that class.
   - It is a script and not a `.sqlite` file, so that a reviewer can read it, and because `tools.history_scan` reports every committed match database.
   - Use a fixed match ID of repeated digits and fixed invented times. The script holds no path, computer name, account name, model key or real person's name. Begin it with a comment that says the values are invented for tests.
   - Compressed record payloads appear as hexadecimal, so also add a test that unpacks each one and finds only strings of the invented state.
2. Add the fields, with defaults that mean "as today":
   - `HumanSettings` in `MatchSettings`: `TurnTimer` (minutes or none), `PlayerDrops` (`StandingOrders` default, `AskHost`), `PauseOnDisconnect` (`AnyMatch` default, `AllHumanOnly`) and `KnockedOutSee` (`OwnView` default, `EverySide`).
   - `HumanBeatLimit` in `BattleSettings`: 20, 30, 40, 50 (the default), 100 or none. Make it an `init` property, so that today's callers of the positional record keep working.
   - `IsStandIn` in `MatchSeat`, and `FromStandIn` and `ToStandIn` in `SideMessage`.
3. Store the five values as `game_config` keys (`turn_timer_minutes`, `player_drops`, `pause_on_disconnect`, `knocked_out_see`, `human_beat_limit`), and the three marks as columns with `NOT NULL DEFAULT 0` (`seats.stand_in`, `side_messages.from_stand_in`, `side_messages.to_stand_in`). A key that is missing reads as its default. Note the trap: `AiOnlyBeatLimit.FromStored(null)` means **no** limit, so check for a missing `human_beat_limit` before that call and read it as 50.
4. Raise `MatchFileSettings.FormatVersion` from 8 to 9. This is the only rise on this branch, so a later phase that needs another column adds it here.
5. **The upgrade** is a class of its own, `MatchFileUpgrade`. `MatchFile.OpenWrite` calls it after the lock is held and the file's kind, version and map are checked, and before it returns. In one transaction it adds the three columns and then sets `user_version` to 9, so a failure leaves version 8 untouched. It changes no row.
6. **Who accepts version 8:** `MatchFileInspector`, which reads only a header that both versions have, and `OpenWrite`. Give `MatchFileChecks.Check` the lowest version that it may accept. `MatchStateReader.Read` opens a file for reading only and cannot upgrade it, so it goes on refusing version 8, and no load uses it. Version 7 and older, and version 10 and newer, keep today's sentence everywhere.
7. `MatchFileCopy.PrepareAsync` needs no change: it copies a file from outside the folder first and opens the copy with `OpenWrite`, so the original stays version 8. Inspecting a file never changes it. Recorded frames name their columns, so `StateFrames.Restore` reads old ones, and the new columns get their defaults. Prove each with a test.

**Tests:** round trips and refused values of every new field; the sample loads with the defaults, is version 9 afterwards, and plays a turn that is stored; it loads a second time without another upgrade; a failure inside the upgrade leaves version 8; a sample outside the matches folder stays byte for byte the same; inspecting changes nothing; a frame of the sample restores; versions 7 and 10 are refused; an upgraded file and a new one have the same columns. Two tests change on purpose: `DiplomacyConfigTests`, which expects the number 8, and `StoredStateRoundTripTests`, whose "one version lower" must become version 7 or keep testing the read-only path.

**Documents:** `save-files.md` (Its own format, the table of refusals, Where a Loaded Match Writes: an upgraded file no longer opens in an older build), `architecture-v1.md` (Storage as Built).

**Verify:** `AgentWars.Core.Tests` filters `Storage`, `StoredState`, `DiplomacyConfig`, `MatchFile`; `AgentWars.Host.Tests` filters `Saving`, `LocalMatch`. Read the whole sample script by eye before you commit it.

## Phase 2: Match Options for Several Humans

**Goal:** a match starts with the new options, and the host can change the ones that may change. Battles between two humans end by their own rule. The other options have no effect yet.

**Read first:** `BattleSettings`, `AiOnlyBeatLimit`, `AiOnlyBeat`, `BattleEnd`, `MatchSettings`, `BattleConfig`, `MatchOpening.Checked`, `ChangeOptionsRequest`, `OptionRequests`, `BattleOptionChange`, `BattleOptions`.

1. `MatchOpening.Checked` refuses a value of the new options that is not offered.
2. In `AiOnlyBeat.Finish`, when **both** parties are human, skip the three-quiet-beats ending and compare with `HumanBeatLimit` instead of `BeatLimit`. Elimination and exit stay first, in today's order. A battle between two AI sides must not change, because parity tests cover it. When one human and one AI side fight, nothing changes: that battle has no limit.
3. At the limit the battle closes as it does today at the AI limit (`BattleEnd.Close`, two-party mode), so both sides keep what stands and weakened units are lost.
4. Extend `changeOptions` so the host may change the turn timer, player drops, pause on disconnect and the human beat limit during a match. Add them as `init` properties, because the record already has six parameters, and a value that is missing changes nothing. What knocked-out players see is fixed at the start, like the two message options beside it.
5. Add console options for `local` and `host`: `--turn-timer off|2|3|5|10|15`, `--player-drops standing-orders|ask-host`, `--pause-on-disconnect any|all-human`, `--knocked-out-see own|every-side`, `--human-beat-limit 20|30|40|50|100|unlimited`. Parse them in a new class beside `BattleOptions`. A load refuses them, like the battle options.

**Tests:** refused values; a human-against-human battle passes three quiet beats and the AI limit, ends at its own limit, ends when one player exits, and goes on when the limit is off; AI-against-AI endings as before; `changeOptions` from the host seat, from another seat (refused), and with a value that is not listed.

**Documents:** `multiplayer-v1.md` (Tactical Battles: replace the paragraph on the end of a battle between two humans; Match Options), `combat-rules-v4.md`, the console options in `AGENTS.md`.

**Verify:** `AgentWars.Core.Tests` filter `AiOnlyBeat`; `AgentWars.Host.Tests` filters `HostSessionOptions`, `BattleOptions`, `RunnerOptions`.

## Phase 3: A Seat Played by the Stand-In, in the Rules

**Goal:** Core can hand a human seat to a stand-in commander and give it back, and nobody reads a message they should not. Nothing calls it yet.

**Read first:** `SeatHandover`, `BattleHandover`, `LoadedStates`, `MatchSeat`, `MessageVisibility`, `MessageAudience`, `SideMessage`, the code that builds a commander's message history, and `multiplayer-v1.md` (The stand-in commander).

1. A stand-in seat has kind AI, so consultations and orders work, and `IsStandIn` says that it belongs to a person. Add `CountsAsHuman` (human, or stand-in) to `MatchSeat`.
2. Add `SeatHandover.ToStandIn(state, seat, doctrine)` and `FromStandIn(state, seat)`. Reuse the private steps of `ToAi` and `ToHuman`. Unlike `ToAi`, the seat keeps the player's name, orders already given stay, and the player's unsent messages stay too. While the stand-in plays they are neither delivered nor deleted: `TurnDelivery.DeliverDrafts` skips them, and `HumanDrafts.Prune`, which deletes the drafts of a seat that may not write, must leave them.
3. Set `FromStandIn` and `ToStandIn` when a message is stored, from who plays each seat then.
4. Fix visibility:
   - For other people's reading rights, a stand-in seat counts as human. Otherwise two handed-over seats would open their players' old direct messages to everyone.
   - The stand-in's own history holds only messages with its mark. It never holds Public, the player's earlier messages, or a direct message from a human.
   - The player reads everything their seat sent or received, stand-in messages included.
5. **What a view shows.** `MatchView` and its seat list go on showing a stand-in seat as **human**, with a mark of its own. Otherwise every client would flip the seat's unit symbols, change its name to its home's, and offer commander controls for it. Only the host's own rules see kind AI. AI commanders are briefed as if the person still played, so no prompt changes.
6. Go through every use of `SeatKind.Ai`, `SeatKind.Human` and `IsHuman` in `AgentWars.Core` (39 files today). See Overlap With the Rule-Parity Branch first. Decide for each whether it asks "who makes the orders?" (keep the kind) or "whose seat is it?" (use `CountsAsHuman`). Change only the second kind, such as the battle option's human-against-AI rule, the Public audience, human drafts, and "another human still plays". List the changed places in the commit message.
7. A load turns a stand-in seat back into a vacant human seat, in `LoadedStates`, because a load opens every human seat.

**Tests:** hand over and back, with orders kept; a seat in an open battle; each visibility rule above, with two handed-over seats; a load of a match with a stand-in seat; an unsent message that is still there when the player returns; another seat's view before and after a handover, which differs only in the mark; a battle offer between a stand-in seat and an AI side under human-against-AI.

**Documents:** `save-files.md`, `commander-messages.md`.

**Verify:** `AgentWars.Core.Tests` filters `SeatHandover`, `StandIn`, `MessageVisibility`, `StoredState`, then the parity filters for talk and battles, because step 6 touches shared rules.

## Phase 4: Encrypted Connections

**Goal:** every socket connection is TLS, and a plain one cannot be made by accident. The listener still accepts this computer only.

**Read first:** What TLS Does and Does Not Do, `AgentWars.Host/Transports`, `HostMatch`, `JoinMatch`, `SeatClient`, and `SocketTransportTests`, `SocketListenerTests` and `SocketTopology`.

1. Add `HostCertificate`, made once for each run of a host with `CertificateRequest.CreateSelfSigned` and the values in Fixed Values, and disposed with the host. **Export it as PFX and load it again with `X509CertificateLoader.LoadPkcs12`, on every system.** On Windows the certificate that `CreateSelfSigned` returns fails the handshake (tried on Windows 10: the client reads an unexpected end of the stream). Dispose the first one. Never write the certificate or its key to a file. Windows itself keeps the key in the user's key folder until the certificate is disposed, so a killed program can leave one unused key there.
2. Add `SecureChannel` with two methods, one for each side. Each takes a connected `TcpClient`, runs the handshake, and returns the authenticated `SslStream` together with the **fingerprint**: the SHA-256 hash of the whole certificate (its DER bytes).
   - Both sides allow `Tls12 | Tls13` by name, because Windows 10 offers 1.2 and Linux 1.3, and both set `AllowRenegotiation = false`.
   - The host returns the fingerprint of its own certificate and asks for no client certificate.
   - Cancellation, and the 10 seconds of an unsigned connection, end a handshake that hangs.
3. **The client's certificate callback, exactly:**
   - No certificate: refuse, always.
   - A certificate with any error of name, chain or date: accept it **for the handshake only**, and keep its fingerprint. These errors are expected for a certificate that the host made itself. Do not ask the player, and do not open a certificate store.
   - The connection then counts as **unchecked** until the sign-in has compared the fingerprint (phase 6). Say this in the method's comment, so that nobody reads it as a check that was switched off.
   - If an analyzer rule reports the callback or the named protocols, suppress it on that line with this reason, and not for the project.
4. `SocketTransport` takes a result of `SecureChannel` in its constructor, and never a `TcpClient` or a bare `NetworkStream`. It exposes the fingerprint. There is no plain variant, also not in the tests. The line limit counts decrypted bytes.
5. **`SslStream` allows one write at a time** and throws `NotSupportedException` for a second one (tried). Today `SeatClient` can send from two tasks at once, through `MatchSession.Send` and its request line. Guard `SendAsync` with a semaphore in the transport, and flush after each line.
6. A read or write that was canceled leaves an `SslStream` unusable, so either one ends the connection. Check that the close path still reports an ordinary close as the end of the stream and not as a failure.
7. `SocketListener.AcceptAsync` must not run the handshake, or one silent client would hold up all others. It returns the accepted socket, and the handshake runs in the connection's own task. Until phase 6, `HostMatch` runs it there, with the 10 seconds and the limit of 8 at once.
8. The tests and the two-process mode of the console use TLS like everything else. Change `SocketTopology`, so that all socket tests run over it.

**Tests:** messages in both directions over TLS; two sends at once; a client that speaks plain text, and a host that does, are refused, and no message is read or sent; a handshake that stalls while another client connects; a close while a read waits; both sides report the same fingerprint, and two hosts have different ones; a certificate changed by one byte has another fingerprint; a guardrail test that finds no `GetStream()` outside `SecureChannel` and no second constructor of `SocketTransport`. All of them run on Windows and Linux in the pull request checks, because TLS comes from the system on each: use no certificate store, no system tool and no text of an error message.

**Documents:** `architecture-v1.md` (Transports, The Protocol as Built). `THIRD-PARTY-NOTICES.md` stays as it is, because this part of TLS comes with .NET.

**Verify:** `AgentWars.Host.Tests` filters `Socket`, `SecureChannel`, `HostCertificate`, `HostSessionSocket`; the guardrail tests.

## Phase 5: Addresses and Limits

**Goal:** the listener can listen beyond this computer when told to, a client can connect to any address, and one client cannot use up the host.

**Read first:** `AgentWars.Host/Transports` as the phase before left it, `HostMatch.AcceptAllAsync`, `ClientConnection`, `SessionQueue`, `SocketListenerTests`.

1. Add `ListenScope` (`ThisComputer`, `EveryNetwork`) and one class that maps it to a bind address: loopback, or every interface, with IPv6 in dual mode when the system has it. `SocketListener` takes the scope, and its default stays this computer. No option or screen offers `EveryNetwork` until phase 6 has added sign-in.
2. `SocketConnector.ConnectAsync` takes a host name or address and a port. Retrying moves out of it and to its caller. Failures log one line at Info without the address. Add `HostAddress.TryParse`: a name or IPv4 address with an optional port, IPv6 in brackets, at most 255 characters.
3. Make the line limit of `SocketTransport` a constructor value that can be raised once, to 1 MiB. A line over the limit ends the connection before it is decoded. **Until phase 6 there is no sign-in, so until then `HostMatch` and `JoinMatch` pass 1 MiB from the start.** Phase 6 passes 4 KiB for an unsigned connection and raises it at sign-in. Otherwise the two-process mode would break between the two phases.
4. `MessageCodec` refuses nesting deeper than the deepest legal message needs. Its log for a bad line names the failure type only, because a JSON error can quote the input. `ClientConnection`, `SeatClient` and `SocketConnector` log the whole exception today: change them too.
5. Add `RequestRate`, a token bucket on `TimeProvider`, to the read loop of `ClientConnection`. Local clients are exempt.
6. **Cap what was read and not yet handled,** at 32 requests or 2 MiB for each client. The read loop waits for room, and the session gives it back when it has handled a request. The rate alone is not enough: a burst of 400 lines of 1 MiB would fill the memory while a global turn resolves. All clients together then stay under the 1,024 events of `SessionQueue`, so one client never blocks the events of the others.
7. The accept loop survives any failure of one connection. Only a broken listener ends it, and then the match **keeps running**, with an error in the log: the players already connected are not affected.
8. Add `OwnAddresses`: the computer's usable network addresses, private IPv4 first. It reads local interfaces only.

**Tests:** the scope-to-address map with no socket; parsing of addresses; a line over each limit, a line that never ends, deep nesting, wrong kinds, invalid UTF-8; a flooding client while a second one is still served; a rate limit that slows and then recovers, on a fake clock; many large lines while the session is held, of which no more than 2 MiB are read; a flood of Ready and Unready, each of which sends views to everyone, while another client's request is still answered; no address and no input in the log of any failure; a listener that outlives a connection that resets. Extend `MessageSizeTests` with the largest legal order set, and with the largest view of every side on the global map, and confirm that both fit in 1 MiB.

**Documents:** `architecture-v1.md` (transport and limits).

**Verify:** `AgentWars.Host.Tests` filters `Socket`, `MessageCodec`, `MessageSize`, `RequestRate`, `HostAddress`, `ListenScope`.

## Phase 6: Signing In

**Goal:** no session sees a connection that has not proved the password and the version.

The exchange, inside TLS and before any other message:

1. **Host:** `greeting` with the protocol number, the game version, whether a password is needed, a random nonce, the run's salt and the run's ID. It says nothing about the match.
2. **Client:** `signIn` with the same two versions, a name, its own nonce, the IDs of its installed maps, and **either** the password proof, if one is needed, **or** a player ID and a proof of its token when it rejoins.
3. **Host:** `welcome` with the player ID, its own proof and the stage (lobby or match), or `refused` with a reason, after which it closes. Sending a refusal takes at most 2 seconds.

**Steps**

1. Build `PlayerRegister` here, because the gate needs it: players, tokens (in memory only), the order of sign-in, and connected or away. The host must keep the token itself and not a hash, because the token is the key of its proof. The next phase adds the seats. The gate and the session's loop both use the register, so it guards its state with a lock and never waits for anything inside it.
2. Add these messages as their own pair of polymorphic types, so an unsigned client cannot even name a game request.
3. Add `PasswordKey`. It stretches the password once for each run with the salt, outside every loop, because it takes about a third of a second. A new password (phase 14 lets the host change it) makes a new `PasswordKey` with a new salt, and the greeting always carries the current salt. A proof is an HMAC-SHA-256 with that key over these fields, each written with its length first: a fixed label, the protocol number, **the certificate's fingerprint**, the host's nonce, the client's nonce, the salt, the run's ID, and the player ID or nothing. The host's and the client's proof have different labels, so a proof cannot be sent back, and so do the password's and the token's.
4. **The fingerprint comes from the sender's own side of the connection,** never from a message: the client uses the one that it saw in the handshake, and the host uses its own certificate's. Make it a required parameter of the proof, with no default, and refuse one that is not 32 bytes. An attacker between the two must show another certificate, so the host refuses the client's proof, and the client refuses a proof that was passed on.
5. **The client checks the host's proof before it uses anything else of `welcome`,** whenever it sent a proof itself. A missing or wrong one ends the connection with the sentence "This is not the host you were looking for, or someone is in between." The client does not retry by itself.
6. **A host that asks for no password when the player typed one** gets no sign-in at all. The client stops and says "This host uses no password. Clear the password to join it anyway." Otherwise a false host could skip the check by not asking.
7. The token proof has the same form, with the token as the key. It takes the place of the password, because the password is never stored and only a player who holds a seat has a token (phase 7 issues it). The host proves the token back, so this works without a password too. A token is sent once, inside TLS, when it is issued. Build the proof and its check here with a token that the test makes up.
7a. **Build the client side of the exchange here, as `SignInClient` in `AgentWars.Host/Clients`,** so that these tests and the console's `join` can use it before phase 16. It takes a connected `SocketTransport` (with its fingerprint) and a sign-in request, performs steps 5, 6 and 8, and returns the welcome or a refusal. Phase 16's `RemoteConnection` calls it and adds reconnecting.
8. On a rejoin the client compares the run's ID first. For another run it keeps its entry, sends no proof, and offers Join instead.
9. Add `ConnectionGate` with the limits in Fixed Values. It answers one reason at a time, in this order: too many connections, version, password or token, map, full. A missing map is told only after the password. A wrong token proof counts as a failure, like a wrong password. A valid token is let in also while its address is blocked or the host is full, because several players can share one address.
10. Count refused connections and log them once a minute for each reason, so that a stranger cannot fill the log.
11. The version is the protocol number plus the assembly's version without its commit suffix. Both programs read it from `AgentWars.Host`. Its project file sets no version today, so set one there and add a guardrail test that it equals `config/version` in `project.godot`.
12. Clean names with `Nicknames.Normalize`. An empty name becomes "Player". Cap the list of map IDs at 64 and keep only known ones.
13. Put one sentence for each refusal in `RefusalTexts` in `AgentWars.Host/Protocol` (so the console can print them, and the client can show them), with `ConnectionWarning`: wrong password, another version (names both), missing map (names it), too many tries, full, every seat is taken, the seat is no longer kept, the match is over, not an Agent Wars host (also when the TLS handshake fails), and the two sentences above.
14. The console's `host` and `join` use the gate. The password comes only from `AGENT_WARS_MATCH_PASSWORD`. `host` takes `--listen this-computer|network` (default `this-computer`), and `join` takes `--address` (default this computer). Local in-process connections skip the gate.

**Tests:** right, wrong, missing and unneeded passwords; a replayed proof; the host's proof sent back as the client's; a tampered nonce; **a relay between client and host with a certificate of its own, which both sides refuse when there is a password or a token**; a certificate that was replaced between two connections to one run; a host whose proof is missing or wrong; a host that asks for no password although one was typed; a fingerprint that is empty or too short; a token that works without the password, from a blocked address and on a full host; two IPv6 addresses of one network, counted as one; another version; a missing map; too many unsigned connections, in total and from one address; the pause after failures, on a fake clock; a client that sends nothing; a game request before sign-in. One test runs a whole sign-in with a log sink and checks that no password, proof, token, nonce or address was written, like `KeyNeverLeaksTests`.

**Documents:** `multiplayer-v1.md` (Joining and Rejoining: replace No encryption in the first release with What TLS Does and Does Not Do, and say that a token stands in for the password), `architecture-v1.md` (the protocol as built), the `host` and `join` options in `AGENTS.md`.

**Verify:** `AgentWars.Host.Tests` filters `SignIn`, `ConnectionGate`, `PasswordKey`, `PlayerRegister`, `RunnerOptions`, `Refusal`, `ConnectionWarning`; the guardrail tests.

## Phase 7: Seats That Are Kept, Released and Taken Away

**Goal:** a dropped player gets their own seat back and nobody else does, until the host says so.

**Read first:** `SeatClaims`, `HostSession.DropAsync`, `SessionRequests`, `ObserverRequests`, `OptionRequests`, `SeatHandovers`.

0. **Make room first.** `HostSession` has 564 lines and phases 7 to 12 add to it. Move `DropAsync` and the serving of a finished match (`ServeFinishedAsync`) into classes of their own, so that it has 500 lines or fewer. Change no behavior, and run the `HostSession` filters before you go on.
1. `PlayerRegister` now also knows the seat that each player holds. Both sessions share it. A player gets a token when they get a seat, and giving up the seat ends it. **A player without a seat is forgotten when their connection ends,** so a stranger who signs in again and again cannot make the register grow.
2. `SeatClaims.TryClaim` takes the player. A seat kept for somebody else is refused with a new reason, `SeatKept`. An open seat is taken, and its player gets a `seatToken` message. Solo and console players who claim over the in-process transport behave as today.
3. A rejoin with a valid token replaces that player's old connection, even when the host still thinks it is alive. The old one is closed before the new one gets a view. The seat changes hands in one step of the loop, so the swap never looks like a drop: no vacant status, no question and no pause.
4. Add `HostControl`, and use it in `OptionRequests.MayChange`, `SeatHandovers` and the new requests. On a dedicated host it names the player who signed in first among the connected ones who hold a human seat. That person may start the match, release and remove players, and answer for a dropped one, but may not change options or commanders.
5. Add `releaseSeat` (the seat's player is away) and `removePlayer` (connected or away). Both open the seat and end its token. A removed connection is closed. The host's own seat cannot be removed. A removed player may join again as a new player if a seat is open, and the confirmation text must not promise more. A released or removed seat follows its standing orders until somebody claims it, raises no question, and is no longer waited for.
6. **A network client must hold a human seat to observe.** Today `ObserverRequests` accepts any client once no human plays, so a stranger could read every side and, because every observer must ask for the turn, hold up the match. The in-process client of a solo match keeps today's right.
7. In a network match whose humans are all knocked out, only the watcher with control has to ask for the next turn. The others' Ready has no effect. Solo play and the console keep today's rule.

**Tests:** claim, drop and rejoin; a wrong token and another player's token; a released seat taken by another person, whose predecessor's token then fails; removal of a connected and of an away player; a thousand sign-ins without a seat, after which the register is empty; a half-open connection replaced, with no drop seen by anyone; an observe request from a client without a seat; a request from a seat without control; control that passes on while the first person is away, on a dedicated host, and comes back; a player without a seat who signed in first and has no control; a watcher without control who does not ask; two seats never get each other's view across a rejoin.

**Documents:** `multiplayer-v1.md` (Who Is Who, Joining and Rejoining, and the Dedicated Hosts line that says the first human seat makes the choices: it becomes the connected player with a human seat who signed in first), `architecture-v1.md`.

**Verify:** `AgentWars.Host.Tests` filters `PlayerRegister`, `SeatClaims`, `HostSessionDrop`, `HostSessionObserver`, `HostControl`, `HostSessionSocket`.

## Phase 8: Goodbyes and Heartbeats

**Goal:** every end of a connection has a reason, a dead connection is noticed, and a close is quick.

**Read first:** `ClientConnection`, `SessionClosing`, `SeatClient`, `LocalMatch.DisposeAsync`, `PendingClosings`.

1. Add the `goodbye` message with a reason: host left, match over, removed, replaced, host stopped. The host closes the connection after it. Use it for the removal and the replacement of the phase before.
2. Send it to every client in `SessionClosing`, also when the match is canceled.
3. **A close that was asked for is quick.** After a normal end, `FlushAsync` waits up to 30 seconds for a client that does not read. Give the close the session's outer cancellation token: once the host wants to leave, everything still waiting gets 2 seconds together, also when the flush had already begun. The match file is then closed well inside the 10 seconds of `PendingClosings`.
4. Add `leave`, which a client sends when its player leaves. It counts as a drop at once, with no 20-second wait, and the token stays valid.
5. Add `Heartbeat` beside each socket connection, with a `ping` and a `pong` in both message families. It runs outside the session's event loop, because resolving a global turn can take longer than a ping. Clients answer from their read loop for the same reason. Pings use the connection's ordinary send queue. Keep the latest round trip for the Players tab. In-process connections have none.
6. **A host that is not reading must not blame the client.** The read loop stops for the rate limit and for the cap on unhandled requests, and a pong then waits unread. Stop the 20-second clock while the loop holds back, and start it again from zero when it reads on. Only whole messages count as heard, so a line that trickles in does not keep a connection alive.

**Tests, on a fake clock where time matters:** a lost heartbeat on each side; a client held back by each limit for a minute that stays connected; a line that trickles in and is cut off; a goodbye on each way of ending; a client that does not read while the host closes after a normal end and after a cancel; `leave` followed by a rejoin.

**Documents:** `architecture-v1.md`.

**Verify:** `AgentWars.Host.Tests` filters `Heartbeat`, `Goodbye`, `ClientConnection`, `HostSessionLifecycle`, `HostSessionDrop`, `LocalMatch`.

## Phase 9: The Turn, Beat and Offer Clocks

**Goal:** with the timer on, no human can hold up the match. With it off, no message or timing changes.

1. Put the turn clock in a new class that `TurnCycle` calls. Move `RecordTurn` and `RecordBeat` out of `TurnCycle` first, to make room.
2. Add `SessionClock`, which runs one countdown on the session's `TimeProvider` and posts `ClockElapsed` with a key (turn, or battle and beat, or offer). The loop ignores a key that is no longer current. It can stop and go on with the time that was left.
3. **Turn clock.** It is armed when a turn opens for planning and every human seat has been claimed. It starts when every connected, active human has sent `playbackFinished` for that turn, or 60 seconds after the turn opened. `SeatClient` offers the call, and the console's players send it at once. A drop or a removal checks the condition again, so a player who leaves during playback holds nobody up, and with no such human left the wait is over at once. A player who joins later does not move the clock.
4. It stops while a battle holds the turn, also one started during planning, and while the match is paused. After a battle that followed the resolution, the new turn opens and arms it afresh.
5. **At zero,** the host sends `sendNow` to each unready human. The client answers with `timedReady` and its draft orders. The host keeps the legal ones with `OrderRules.KeepLegal` and tells that seat what it dropped. A seat that does not answer within 5 seconds commits nothing and keeps its standing orders. A seat that is already Ready is left alone. From zero on, nobody can take Ready back or start a battle (`startBattle`) in that turn. An edit that arrives within the 5 seconds still counts.
6. The turn then resolves when the AI consultations have settled. The clock never cuts one off.
7. **Beat clock.** It starts when a beat opens for a human party that is connected, or when such a party returns during the beat. At zero it works like the turn clock, with beat orders.
8. **Offer clock.** It starts when an offer reaches a seat. At zero the offer counts as Ignore, through the same path as the request. Offers are asked one seat at a time, so each gets its own clock. The beat and the offer clock stop while the match is paused.
9. Send `clock` to every client when a clock starts, stops or changes: its kind, total and remaining milliseconds, and whether it runs. A seat that does not see a battle's hex gets no beat clock, because that would let it count beats.
10. A change of the timer option takes effect when the next turn opens.

**Tests, all on a fake clock:** start on the last playback, and at 60 seconds; a stop and resume around a battle; drafts with one illegal order; no answer; Ready before zero; an unready after zero (refused); a late `timedReady` for an earlier turn; a model still planning; a beat and an offer running out; quarter values for all five choices; a drop during playback; a battle asked for after zero; timer off sends no `clock`.

**Documents:** `multiplayer-v1.md` (Turn timer).

**Verify:** `AgentWars.Host.Tests` filters `SessionClock`, `TurnClock`, `BeatClock`, `HostSessionReady`.

## Phase 10: When a Player Drops

**Goal:** the host can wait, play on or ask, and a match with nobody in it can pause.

1. Add `MatchPause` with two causes: waiting for named seats, and nobody connected. While it holds, `TurnCycle` resolves no turn or beat, starts no consultation and no battle, and **answers no battle offer for an absent seat**, which `BattleRequests.Announce` does today at once. Put the check at the top of `Resume`. The loop goes on reading requests, so connected players may still plan and press Ready. A consultation that already runs may finish, and its orders are kept. Entering a pause saves the match and stops the clocks.
   - **A pause begins only with a drop,** never because nobody has connected yet. A session starts before its first player claims a seat, and solo play and the console would otherwise begin paused, with their AI planning late.
   - A person counts as connected when their client holds a human seat, also one that is knocked out and watches. A match whose human seats were all handed to the AI for good has none, and never pauses.
2. **Ask the host** (`PlayerDrops`): a drop of an active seat pauses the match with an open question. The person with control answers with `answerDrop`: wait, standing orders, or stand-in (phase 11 enables it). Waiting lasts until the player returns or the answer changes. A seat that was knocked out, released or removed raises no question. **"Standing orders" lasts until the player returns** and covers every later turn, offer and battle of that seat.
   - On a dedicated host, when 2 minutes pass with no answer, every connected player with a seat may answer, as well as the person with control. The first answer counts. The 2 minutes run on the session's `TimeProvider`, start again for a new question, and do not depend on the turn timer. A match hosted from a player's game has no such rule, because its player is at that computer.
3. `waitForPlayer` with a seat and on or off works under either option, for the switch on the Players tab.
4. **Nobody connected** (`PauseOnDisconnect`): pause when no human is connected, in any match set up with a human seat, or only in all-human ones. When it does not pause, vacant seats play standing orders, because nobody can answer a question. When a human returns, the pause ends, and seats that are still vacant follow the `PlayerDrops` option.
5. **A battle whose human parties have all dropped** stays paused, as decided on December 16, 2026. With other people waiting, the answer "standing orders" must not leave them there forever, and a human-against-AI battle has no beat limit. So that answer leaves the battle for the absent seat, and the turn goes on. The person with control can give it under either option, from the Players tab and the banner, and the 2-minute rule of a dedicated host holds for it too.
   - **Take back the absent seat's plan for the beat first, and then call `Exit`.** With a plan there, `BattleRunner.Exit` only marks the wish to leave and waits for a beat that a paused battle never plays.
   - The seat's other chosen battles, which wait in `BattleQueue`, are left the same way when their turn comes, so they do not pause the match again.
   - A seat that is released or removed leaves its open battle in the same way.
6. Send `matchPause` to every client with a seat: the seats waited for, whether a question is open, since when, and whether this client may answer. Send it again when the 2 minutes have passed.
7. The first human who returns after an empty pause is told that the match was paused.
8. **Three states wait on purpose.** Write them and their reasons into `multiplayer-v1.md`:
   - Nobody is connected, also on a dedicated host: the match is saved and costs nothing while it waits. The operator can stop the program and load the match later.
   - A battle whose only human party is gone, with nobody else connected and Pause on disconnect set to all-human matches: it waits for any player, because the decision of December 16, 2026 keeps the battle for them. It calls no model.
   - The person with control chose to wait: they can change the answer, and so can whoever has control next.

**Tests:** each option and answer; committed orders that count after a drop; a question taken over by the next person in control; on a dedicated host an answer from another player before and after 2 minutes, and from a client without a seat; the start of a solo match, a console match and a loaded match, none of which begins paused; a solo player who is knocked out and watches; an offer to an absent seat during a pause; both pause values with and without AI seats; a running model call during a pause; a turn clock that stops and goes on; a file written on entry; the switch for a seat that returns by itself; a paused battle answered with standing orders, with and without a plan of the absent seat, and with a second battle waiting; a seat removed in a battle; an AI-only match, which never pauses.

**Changed on purpose:** today the host plays the turns on when every human has left. With the default it now pauses. Find the tests of `HostSessionDrop` and of the console that rely on the old way, and give them Pause on disconnect for all-human matches or the new result, whichever they mean to test. The console's `local` and `host` modes must still end by themselves with exit code 0 after their last turn, so check that their own players leaving at the end does not begin a pause.

**Documents:** `multiplayer-v1.md` (Vacant human seats, Pause on disconnect, the paused battle).

**Verify:** `AgentWars.Host.Tests` filters `MatchPause`, `PlayerDrops`, `HostSessionDrop`, `HumanBattleLoad`, `LoadedWait`.

## Phase 11: The Stand-In Commander

**Goal:** the host can give a dropped seat to a commander of its own until the player returns.

1. `SessionOptions` gets an optional stand-in set-up: key, model, reasoning, provider and doctrine. Without it, `answerDrop` with stand-in is refused as "No stand-in commander is set up". Never fall back to another commander's key.
2. **The answer ends the question at once, but the seat changes later.** Keep the choice as pending. For the rest of the turn the seat stays a vacant human seat and plays what its player committed, or standing orders. When the next planning phase opens, before its consultations start, call `SeatHandover.ToStandIn` and add the seat to `CommanderRoster` with its own memory. Changing the kind earlier would resolve a person's orders under the AI sides' rules, such as those for going ashore.
   - **The exception is a battle that the seat is fighting:** the change happens at once, so that the stand-in can play the beats. If that battle began during planning, the seat's orders for the turn resolve under the AI sides' rules, which is accepted and tested.
   - A player who returns while the choice is pending simply gets the seat back.
3. `SessionSeats` must change a seat both ways. Rules that ask "does a human play?" (`AnyHumanPlays`, the pause, the battle option) use `CountsAsHuman`. A vacant seat that the stand-in plays does not hold up the turn, and the pause for "nobody connected" still counts it as away.
4. When the player returns: cancel its consultation, drop a late answer, call `FromStandIn`, restore the seat, and send the view. Orders already given stand.
5. In a battle it plays the seat's beats like any AI party, after `BattleHandover.Apply`.
6. `SeatStatus` keeps kind human and gets a flag for a stand-in, with its planning state, and message lines get the mark from phase 3.
7. **Its private notes stay private until the match ends.** For a seat that counts as human, `WordsFeed` sends the strategy notes, and `RelationsFeed` the stances, the postures and the agreements that the seat itself recorded, only to that seat's own player.
   - `AgreementVersion`, `AgreementVerdict` and `AgreementAttack` carry no seat, so leave them out by the ID of a hidden agreement.
   - The stand-in's public broadcasts go to everyone, and so does what another AI commander recorded about agreements with the seat.
   - The rule asks whose seat it is and not who plays now, so the notes stay hidden after the player has returned. `WordsFeed` reads only seats of kind AI today, so it must also read the seat of a returned player, for that player.
   - An observer of every side during the match sees them no more than a player does. When the match ends, both feeds send everything again from the start, as `StatisticsFeed` does.
8. Console: `--stand-in-model`, `--stand-in-effort`, `--stand-in-sort` and `--stand-in-doctrine` for `host`, with the key from `AGENT_WARS_STAND_IN_KEY`.

**Tests, with fake model calls:** no call before a handover; the first call in the next turn; a dropped player's committed move of a unit aboard a ship, which is treated as a person's; a player back before the next turn; another player, the returned player, an AI commander's prompt and an observer of every side, each searched for a marker in the stand-in's notes, stances, postures and agreement reasons, during the match, after the return and after the end; two seats at once with separate memory; a return during a call; a prompt that holds no Public line, earlier message or human direct message; a return in a battle; the refusal without a set-up; a save and load; the second key in the log-leak test.

**Documents:** `multiplayer-v1.md`, `save-files.md`, `commander-messages.md`, the options in `AGENTS.md`.

**Verify:** `AgentWars.Host.Tests` filters `StandIn`, `AiConsultations`, `CommanderRoster`, `WordsFeed`, `RelationsFeed`, `CommanderSecrets`, `KeyNeverLeaks`.

## Phase 12: What Every Client Is Told

**Goal:** joined players see what they need for the Players tab, the Command tab, the charts and the results.

1. Add `commanderStatus`, sent to every client when it changes and at most twice a second: for each AI or stand-in seat its model, state, planning time and cost. Never a key, a prompt, the activity log or the set-up of a stand-in that is not playing. Build it from `CommanderStatusBoard`.
2. Send the final costs before the end of the match, so the results are complete.
3. Add `players` (seat, name, connected or away, kept or open, stand-in, round trip), sent on a change, and for round trips alone at most every 5 seconds. It also says whether this client has control and whether the host is dedicated. **A signed-in client without a seat gets this message and nothing else about the match:** no view, clock, pause, commander or battle message. It may send only a claim, and in a running match it is let go after 2 minutes without a seat (in the lobby it may wait). A new player who signs in when no seat is open is refused.
4. **Knocked-out players see every side:** when the option is `EverySide`, `ObserverRequests` accepts a knocked-out human while others play. Such a watcher never holds up a turn. It reads messages as a player, not as a watcher, because the option does not open other people's direct messages or a human's messages with an AI side.
5. Check that `StatisticsVisibility` gives every client the AI sides' model cost, as its rule says today. The rule asks for kind AI today, so make it ask whose seat it is: a stand-in seat's row stays hidden from others while the match runs, because it holds a person's strength.

**Tests:** who gets each message and what it leaves out, for a player, a knocked-out player under both values, the host, and a client without a seat, which must get only the player list; the limit on how often; messages hidden from a knocked-out watcher; costs at the end.

**Documents:** `ux-specification.md` (the AI commanders note says only the host sees costs: correct it), `multiplayer-v1.md` (Knocked-Out Humans, The End of a Match, Cost and Trust).

**Verify:** `AgentWars.Host.Tests` filters `CommanderStatus`, `PlayersUpdate`, `HostSessionObserver`, `HostSessionKnock`, `StatisticsVisibility`, `MessageFeed`.

## Phase 13: The Lobby on the Host

**Goal:** players gather and choose, with no window needed. Start is checked here and carried out in the next phase.

**Read first:** `MatchOpening`, `LoadedRun`, `SessionQueue`, `LobbyModel` (for which rules must also hold on the host), `ClientConnection`.

1. Add `LobbySession` with its own event loop, and an immutable `LobbyState`: map, settings, seats (human, AI or closed, with player, home, commander name and model), whether the host is open, what Start waits for, and whether this client has control. Send the whole state on each change. **Chat lines travel in a message of their own,** with the limit in Fixed Values: inside the state, one line from anybody would send everything again to everyone. Only the host player's own client is told about the stand-in set-up, without its key.
2. Requests from any player: take an open seat (which sends its `seatToken`), leave it (which ends the token), pick a home, change their name, chat. From control: start, release and remove. From the host player's own client only: change the map, options, seats and commanders, open and close. A dedicated host refuses the last group from everyone.
3. Validate on the host: homes are unique and belong to the map, the seat count fits it, and a seat fixed by a settings file keeps its name and home.
4. Changing the map or closing a seat that a player holds needs a `confirmed` flag. Without it the host refuses and says who would lose a seat. A player without the new map is refused with the missing-map sentence.
5. A player who drops in the lobby keeps the seat as away. Start waits for them until they return or the seat is released.
6. Start is possible when every seat is an AI, closed, or held by a connected player with a home. The host sends the reasons as structured facts (a reason code with a seat and a name), and a Presentation class turns them into sentences ("Waiting for Halyard to pick a home region"), from its own input record.
   - **On a dedicated host, empty human seats do not block Start.** The person with control is asked first, with the seats named, and the request carries `confirmed`. It is refused when fewer than two sides would be left. A seat that an absent player holds is not empty: it must be released first. In a match hosted from a player's game, that player closes the seat or gives it to an AI instead.
   - A new match leaves the empty seats out. The seats after them move up, so each one's name, home and commander settings must move with it.
   - A loaded match keeps them. They count as claimed, so `EveryHumanSeatWasClaimed` does not hold the first turn. They follow their standing orders as after that answer, which also leaves an open battle of theirs, and anyone may take one later.
7. **A loaded match** opens a lobby whose map, options and seats are fixed. Its active human seats are open to anyone, and knocked-out ones may be claimed but are not needed. The host player may hand a seat to an AI, as `handSeatToAi` allows now. A finished match is refused with a sentence, because there is nothing to host.
8. The lobby's chat is dropped at the start, and is never logged or saved.

**Tests:** each request from each role; two players who want one seat or one home; a chat line that is too long or holds control characters, and a flood of them; an occupied seat closed with and without `confirmed`; a start on a dedicated host with an empty seat, with a held seat whose player is away, and with one side left; the order of homes and commanders after a seat was left out; a loaded match with an empty seat; a finished one.

**Documents:** `multiplayer-v1.md`, `architecture-v1.md`.

**Verify:** `AgentWars.Host.Tests` filters `LobbySession`, `LobbyState`; `AgentWars.Presentation.Tests` filter `LobbyWaiting`.

## Phase 14: From the Lobby to the Match and Back

**Goal:** one object hosts a game from the open door to the last goodbye, and nobody is lost between its sessions.

**Read first:** `LocalMatch`, `MatchRunner.CreateSession`, `LoadedRun`, `ClientConnection`, `SessionQueue`, `SessionClosing`.

1. Add `HostedGame`, which owns the certificate, the listener, the gate, the register and the sessions, with these members, which later phases call by these names: `OpenAsync(port, password, scope)` and `CloseAsync`; `BeginLobby` (a new match's description, or a `LoadedRun` for a loaded match, which opens its lobby with the map, options and seats fixed); `StartMatchAsync` (carries out the checked start of phase 13); `ReturnToLobby` (after a normal end, for another match); and `AttachLocal` (the host player's own client over the in-process transport, which skips the gate and is never listed as a guest). It starts closed, with no listener and no port. The sessions in it use the same `PlayerRegister` and `HostControl`.
2. **Let a connection change its session.** Today `ClientConnection` gets its `postAsync` once, and `SessionQueue.PostAsync` drops an event silently when its queue is closed. A drop that arrives during the change would be lost and leave a seat that nobody plays. Give the connection a target that can be exchanged, and let an event that a closed queue refused go to the new target. `Start` must not run twice.
3. **The change to the match.** Build the map, the store and the `HostSession`. Then for each connection: send `matchStarting` with the map and seat, exchange the target, and attach it already seated with its player. Then close the lobby's queue and go through what is left: a drop goes to the new session, and any other request is ignored. If building fails, return to the lobby with a sentence, and nobody is disconnected. A sign-in that finishes during the change waits for the new session.
4. **The way back.** `SessionClosing` disposes every client today. Let a session of a `HostedGame` hand its connections back after a normal end: the last messages are sent, but the connections stay open. `HostedGame` then keeps them in a small waiting state that answers pings, notes drops and refuses every request with "The match is over." A canceled session, and solo play, close their clients as now.
5. **After the end,** a player who signs in between two matches is refused with "The match is over.", because nothing is kept to show them. Tokens stay valid for the whole run, so a player who was away at the end can rejoin the next lobby.
6. **Closing the door** closes the listener and keeps the connected players. Nobody can join or rejoin until the host opens it again, which is possible in the lobby and during the match, and the port and the password may change. A changed password applies to later sign-ins. When the listener breaks, the match goes on, and the host sees the closed door with a sentence.
7. `CloseAsync` says goodbye in every state: lobby, match or between. It stops the listener first, then the session, then closes the match file.

**Tests:** a drop at each moment of the change, also one that waits on a full queue; a failed start; a sign-in during the change; a loaded match with two humans; a round from lobby to match, results and a second lobby with the same connections; a player who was away at the end and returns to the second lobby; open, close and open again on port 0, also during a match; a close in each state; a match played for two turns over loopback sockets after a lobby.

**Documents:** `multiplayer-v1.md`, `architecture-v1.md`.

**Verify:** `AgentWars.Host.Tests` filters `HostedGame`, `ClientConnection`, `SessionQueue`, `HostSessionLifecycle`.

## Phase 15: The Dedicated Host

**Goal:** `AgentWars.Host` runs a real match with no window and no player.

```powershell
dotnet run --project AgentWars.Host -- dedicated --settings <file.json> [--load <match file>] [--data <pack folder>] [--matches <folder>] [--log-level info]
```

1. Add the mode `dedicated` with `DedicatedOptions` and `DedicatedSettings` in their own files. `HostedGame` does the work.
2. The settings file is JSON, at most 256 KiB: `port`, `listen` (`this-computer` by default, or `network`), `map`, `seed`, the match options under the same names as the console's, `seats` (kind, and optionally `name`, `home`, `model`, `effort`, `sort` and `doctrine`), and `standIn`. An unknown name, a wrong value or an unknown home is refused with its place in the file and exit code 2. So is a file without a human seat, because nobody could start it: a match of AI sides runs with `local`. `--load` with a finished match says so and exits with 0, as the console does now.
3. Refuse a file with a property that looks like a secret (`key`, `apiKey`, `password`, `token`), and say which environment variable to use. Never repeat the value.
4. Secrets come from `AGENT_WARS_OPENROUTER_KEY` (every AI seat), `AGENT_WARS_STAND_IN_KEY` and `AGENT_WARS_MATCH_PASSWORD`. Log a warning when it listens on the network without a password.
5. It waits in the lobby until the person with control starts. It keeps running when everybody leaves, and exits with 0 when the match ends and the last messages are out, after at most 30 seconds. A player who was away then finds no host, and the client says so.
6. **Stopping.** Handle Ctrl+C, the stop signal and a closed console window with `PosixSignalRegistration` (SIGINT, SIGTERM and SIGHUP), which takes the place of `Console.CancelKeyPress` in this mode. **The handler for a closed window must not return before the stop is finished,** because Windows ends the program when it does. Say goodbye, finish writing the match file, and then exit with 1. Windows gives a closed window about 5 seconds, so the whole stop takes at most 4. Extend `Program.cs` without changing the other modes' exit codes.
7. Commit a sample file, `doc/samples/dedicated-host.json`, and a test that reads it.

**Tests:** the sample; each refusal; a fixed home and name; a secret in the file, whose value is not in the message; a match with two socket clients that starts from the lobby and exits by itself; a stop that leaves a file that loads; a restart with `--load`. Add one `TwoProcess` test for start, join and stop, which targeted runs leave out.

**Documents:** `multiplayer-v1.md` (Dedicated Hosts), commands in `AGENTS.md`, `save-files.md`.

**Verify:** `AgentWars.Host.Tests` filters `Dedicated`, `ExitCode`, `RunnerOptions`.

## Phase 16: The Client's Connection

**Goal:** a client without Godot joins, survives a lost connection, and remembers its seat.

1. Add `RemoteConnection` in `AgentWars.Host/Clients`: connect, run the TLS handshake, sign in with `SignInClient` (phase 6), then give a `SeatClient` its transport. It reports its state (connecting, signed in, reconnecting with the attempt number, ended with a reason).
2. On a lost connection it reconnects with the token, following Fixed Values. Within one run the certificate must stay the same: another fingerprint ends the attempts with the sentence of phase 6, and no proof is sent. The password is not needed again by a player who holds a seat, and nothing keeps it after the first sign-in. A player without a seat has no token, so a lost connection takes them back to the join screen with the fields kept, and they type the password again. It does not retry after a goodbye (host left, removed, replaced, match over, host stopped) or a refusal. A player may retry by hand after the last attempt.
3. After a rejoin, the pairing of views and playbacks starts afresh (`UpdatePairing`). A request that was on its way when the connection broke is not sent again. The drafts stay in the client, so nothing is lost.
4. `SeatClient` gets the lobby requests and the updates of phases 7 to 14, answers pings, and never closes the process on a bad message.
5. Guard the client too, because a host is also a stranger. Keep the line limits, refuse a wrong host proof, bound lists before using them, and stop reading when 1,024 updates or 64 MiB wait, because `SeatClient` keeps them in a queue without a limit. A client that far behind also stops answering pings, so the host drops it and it reconnects. Loading a map must not come near the limit.
6. Add `RecentGames`: up to 8 entries with address, port, name, last use, the run's ID, player ID and token. Store the whole file encrypted with `IKeyCipher`, in its own file beside the key file. Where the cipher cannot store, keep it in memory only. Never store the password. Drop the token when the player is removed or the host says that it left or stopped. Keep it when the match ends, because the host can open the lobby again, and when the host is another run or cannot be reached, because somebody else can give that answer. A token of an ended run is harmless. Take the shared "write to a temporary file, then move" part out of `KeyFile` instead of copying it.
7. The console's `join` uses `RemoteConnection`.

**Tests:** a connection cut at each stage; ten failed attempts on a fake clock; a goodbye that stops retrying; a host with another run's ID, or with another certificate, at the same address, neither of which gets a proof; a recent-games file that is damaged, or from another user (a cipher that throws); a hostile host that sends too much; one seat's drafts after a rejoin.

**Documents:** `multiplayer-v1.md`, `architecture-v1.md`.

**Verify:** `AgentWars.Host.Tests` filters `RemoteConnection`, `RecentGames`, `SeatClient`, `KeyFile`, `UpdatePairing`; the guardrail tests.

## Phase 17: Texts and Models Before a Match

**Goal:** every text, state and choice of these screens exists in `AgentWars.Presentation`, with tests, before any screen does.

Look at the boards that `ux-specification.md` names (New Surfaces for Several Humans), and at the reference's setup panel for the look. Names may repeat, so show the side's numbered flag beside a name everywhere.

Each model takes an input record of its own in `AgentWars.Presentation` (see the rule that Host and Presentation do not see each other), and the phase that builds the screen adds the adapter in `AgentWars.Godot/Net`. A test of a model builds its input by hand.

- `TitleModel`: Host multiplayer, Join multiplayer, and recent games with Rejoin (a token is there) or Join.
- `JoinModel`: name, address, password, the note that joining needs no OpenRouter key, the warning (`ConnectionWarning.Text`, passed in as a string), what is wrong with a field, and the connecting states.
- `HostLobbyModel`: from a lobby input record that mirrors `LobbyState`, the seat rows, invite panel, chat, footer, and which controls each role has. Battles offered starts at every battle when all seats are human, else at human against AI, until the host picks. On a dedicated host it also asks before a start with empty seats, and names them.
- `HumanOptionTexts`: the labels and tips of the new options and the human beat limit.
- `OpenToPlayersModel`: port, password, the firewall note, the computer's own addresses as given by `OwnAddresses` (nothing else, and no lookup of a public one), and the same warning, which stands out more while the password is empty.

**Tests:** one class for each model, with every state, plus the solo cases that must read as today.

**Verify:** `AgentWars.Presentation.Tests` filters for the new classes and `Title`.

## Phase 18: Texts and Models During a Match

**Goal:** every text, state and choice of these screens exists in `AgentWars.Presentation`, with tests, before any screen does.

Look at the boards that `ux-specification.md` names (New Surfaces for Several Humans), and at the reference's setup panel for the look. Names may repeat, so show the side's numbered flag beside a name everywhere. Inputs are Presentation's own records, as in the phase before.

- `PlayersTabModel`: rows, and the host's controls with their disabled tips. Save match stays disabled, and its tip says that the host saves the match by itself. For the host's own client it also has Open to players, and says while the door is closed that nobody can join or come back.
- `DropDialogModel`, `RemovePlayerText` and `LeaveMatchText`: the questions. The last differs for a guest (the seat is kept), a host with guests (the match ends for everyone), and solo (today's words). On a dedicated host the dialog opens for the others after 2 minutes, with a sentence that says why.
- `MatchBanners`: one ordered list from pause, players, clock, connection and battle facts. Players without control read "{name} dropped out. The host is deciding."
- `ClockModel`: the pill, and the last 15 seconds.
- `BattleBannerText`: names the sides and the continent, never the hex, and has Watch only for a seat that sees the battle.
- `SeatReadiness` and the top bar: a stand-in seat is shown as a person's with a mark, and counts as a commander that plans and not as a human who has yet to press Ready.

**Tests:** one class for each model, with every state, plus the solo cases that must read as today.

**Verify:** `AgentWars.Presentation.Tests` filters for the new classes and `GameMenu`, `ReadyState`, `TopBar`.

## Phase 19: A Match That Runs Somewhere Else

**Goal:** the client's match screen no longer needs a `LocalMatch`. Solo play behaves as before, and no screen changes.

1. Take an interface, `IMatchSession`, out of `MatchSession` for what the match screen needs: updates, requests, the seat, whether commanders can be set up here, and close. `MatchSession` implements it for the local match and keeps its static `Closings`, which `ProgramExit` reads. Add `JoinedMatchSession` around `RemoteConnection` (a guest: no commander controls), and `HostingMatchSession` around `HostedGame.AttachLocal` (the host player: commander controls, keys and the activity log stay local, as phase 21 needs). Build `HostingMatchSession` here as a thin shell that phase 21 fills in.
2. Commander controls, keys, the activity log and the commander popover are optional parts. A session without them hides them. `CommandersTab` then shows read-only cards from `commanderStatus`.
3. `MatchSession.StartAsync` claims seat 1 today. Take the seat from the start request.
4. Take the creation and wiring of sessions out of `GameClient`, and the reading of updates out of `PlayedMatch`, each into its own class. Both files must get shorter.
5. `PlayedMatch` sends `playbackFinished` when `PlaybackRunner` reports the end of a turn's playback, or at once when there is none.

Updates arrive through `TryRead` on the main thread as now, and no worker touches a node or posts to one (rule 17). `JoinedMatchSession` reports a lost connection as a state, and `ConnectionClosed`, which opens the dialog that the match stopped, only after the last attempt or a goodbye.

6. **Make room** for phases 22 and 23: move one whole responsibility out of `MatchChrome` so that it has 540 lines or fewer. Reach the sizes in Files at the Limit for `GameClient` and `PlayedMatch`, and check with `wc -l`.

Do this phase as a refactoring with no new behavior for solo play, and keep the diff easy to compare.

**Verify:** build, then `AgentWars.Host.Tests` filter `LocalMatch` and `AgentWars.Presentation.Tests` filters `Commander`, `ReadyState`.

## Phase 20: Join a Match From the Title Screen

**Goal:** a player joins a hosted match by address and plays it.

1. The title screen gets Join multiplayer and the recent games. Host multiplayer follows in the next phase, so do not show it yet.
2. Add `JoinScreen` and `NetworkLobbyScreen`, which shows `HostLobbyModel` for a guest: take a seat, pick a home on the map preview, chat, leave.
3. On `matchStarting`, load the map behind the loading screen. The connection goes on answering pings meanwhile. Cancel leaves the match.
   - Use `BackgroundLoad`, as a solo start does. Connecting, stretching the password and signing in also run on a worker, and `_Process` polls their state. Never wait for them on the main thread, and make no deferred call from them (rule 17).
   - `_ExitTree` ends the connection, also while it still connects.
4. A rejoin goes straight into the match. A refusal shows its sentence on the join screen, with the fields kept.
5. Launch options: `join=<address:port>` and `player=<name>`, with the password only from `AGENT_WARS_MATCH_PASSWORD`, because other programs can read a command line. They clash with the solo, map and recording options, as the existing ones do. Parse them in a new Presentation class `NetworkLaunchOptions` (not in `MapLaunchOptions`) with tests of every clash, a bad address and a password on the command line (refused, and never echoed).

**Documents:** new `doc/ux/join-screen.md` and `doc/ux/network-lobby.md` with the fixed headings, and rows in the routing table; `doc/ux/title-screen.md`.

**Verify:** build; `AgentWars.Presentation.Tests` filters `LaunchOptions`, `JoinModel`, `TitleModel`.

## Phase 21: Host a Match From the Game

**Goal:** a player opens a lobby, lets others in when ready, and starts or resumes a match.

1. Host multiplayer on the title screen opens `NetworkLobbyScreen` (phase 20) in its host role. Its host-only parts go in a new class beside it, and `LobbyScreen` is not changed. The screen builds a `HostingMatchSession` and calls `HostedGame.BeginLobby`. Reuse the new-game screen's map, forces, options and commander parts (`LobbyMapTabs`, `LobbyForces`, `LobbyOptionsHost`, `LobbyCommanders`), and do not add the new rows to the solo screen.
2. The option rows: Turn timer, Battles offered, Beat limit between players, Player drops, Pause on disconnect, Knocked-out players see, Knocked-out players can message, and Reveal direct messages.
3. The stand-in set-up uses the commander popover. Only the host's computer ever holds it.
4. Open to players opens the dialog for port and password, and only its button starts the listener. Show the addresses from `OwnAddresses` with Copy, and a busy port as a sentence. Stop letting players in closes the listener, after a sentence that nobody can join or come back until it is opened again.
5. Load saved match opens the system's file dialog, then a lobby with the seats to claim. A file that is refused shows the sentence that loading has now. Never show or log its path.
6. Leaving the lobby or quitting from it closes the `HostedGame` through `MatchSession.Closings.Run`, so that the goodbye is sent although there is no match yet.
7. Launch options: `host=on`, which also works with `load=`, and `network=this-computer`, which makes Open to players listen on this computer only. **Every trial on the development machine uses that last option.**
8. Keys go from the popover to the host's `CommanderSetup`, never into a message. Add a test that serializes every message of a full lobby with keys set and finds no key.

**Documents:** `doc/ux/network-lobby.md`, `doc/ux/title-screen.md`, the client's options in `AGENTS.md`, `save-files.md`.

**Verify:** build; `AgentWars.Presentation.Tests` filters `HostLobby`, `HumanOption`, `OpenToPlayers`, `LaunchOptions`; `AgentWars.Host.Tests` filters `KeyNeverLeaks`, `HostedGame`.

## Phase 22: The Players Tab and Leaving

**Goal:** everyone sees who is there, and the person with control can act.

1. Enable the Players tab in a network match, with `PlayersTabModel`. In solo play it stays as it is today.
2. Controls: the wait switch, Copy join address, Save match (disabled), Release seat, and Remove player with a confirmation. The host's own client also gets Open to players here, which opens the door again after it was closed or the listener broke.
3. The drop dialog opens for the person with control. It blocks nothing: closing it leaves the match paused and the question on the Players tab. On a dedicated host it also opens for the others when `matchPause` says that they may answer, and it closes for everyone with the first answer.
4. The game menu's leave and quit questions use `LeaveMatchText`. A guest sends `leave`. A host with guests ends the match for all. Closing the window follows the same path without a question, as today: `ProgramExit` frees the screen, and the close that `Closings` waits for says goodbye.
5. Other people's AI seats are read-only everywhere.

**Documents:** new `doc/ux/players-tab.md`, `doc/ux/console.md`, `doc/ux/game-menu.md`.

**Verify:** build; `AgentWars.Presentation.Tests` filters `PlayersTab`, `DropDialog`, `GameMenu`, `LeaveMatch`.

## Phase 23: Clock, Banners and Waiting

**Goal:** waiting is never silent.

1. A strip at the top of the map shows `MatchBanners`. It takes no focus. Only the disconnect notice is filed in Reports.
2. The top bar gets the clock pill. The Ready button shows "{ready} of {humans} ready" when several humans play. Seat chips get Away, Stand-in playing and Vacant.
3. On `sendNow`, the client sends its drafts through the same code as Ready, and the order panel locks. A toast says what the host dropped.
4. A lost connection shows "Reconnecting, attempt {n} of 10" with Leave match, and the map stays in view with orders still editable. A goodbye shows its reason with Leave.
5. The automatic Ready after a battle (`AutomaticReadyHost`) must not act while the match is paused or the connection is down.
6. Attach all of it through one new class, so that `PlayedMatch` and `MatchChrome` each gain only its creation (see Files at the Limit: `MatchChrome` was made room for in phase 19).

**Documents:** new `doc/ux/match-banners.md`, `doc/ux-specification.md`, and `doc/ux/top-bar.md`.

**Verify:** build; `AgentWars.Presentation.Tests` filters `MatchBanners`, `ClockModel`, `ReadyState`, `TopBar`.

## Phase 24: Watching a Battle

**Goal:** a seated player who sees the hex can follow another player's battle.

**Read first:** `BattleViewer`, `BattleReady`, `BattleHeaderModel`, `BattleHost`, `BattleWiring`, `BattleEntry`, and `multiplayer-v1.md` (Tactical Battles). The host already sends each seat only what it may see.

0. `BattleHost` has 598 lines. Move the battle clock and the paused-battle state into new classes first, and add no net lines to it.
1. The battle banner's Watch opens the battle. It does not open by itself. Check what the client does today for a player who is not a party, and keep the all-AI observer's behavior.
2. The header has a Watching tag, "World map (view only)" in place of Exit Battle, a note that the watcher sees only their own sight and gives no orders, and the beats that remain when there is a limit. Escape goes back to the map.
3. A watcher sends no battle request. If a battle ends or the seat loses sight of the hex, the view closes.
4. The beat clock shows for the parties and for watchers. The offer dialog shows its own clock, and closes as Ignore when the host says so.
5. A paused battle says whom it waits for.
6. The header names the human beat limit when two humans fight.

**Tests:** presentation models for party, watcher and non-seeing seat; a host test that a seat that does not see the hex gets no beat, count or clock; and a battle between two humans watched by a third whose fog hides one cell.

**Documents:** `doc/ux/tactical-battle-controls.md` and `doc/ux/tactical-battles-list.md`.

**Verify:** build; `AgentWars.Presentation.Tests` filter `Battle`; `AgentWars.Host.Tests` filter `BattleWatch`.

## Phase 25: Options During a Match, Results and Another Match

1. The Match tab of Settings shows the new options. The host changes the ones that may change, and everyone else sees them locked. On a dedicated host they are locked for all.
2. The results of a joined client show every commander and cost from `commanderStatus`. Remove that known deviation.
3. A knocked-out player under "Every side" gets the view picker. Under "Own view" there is none. The chat follows the message option.
4. After a network match the host gets New match, which reopens the lobby with the same people, seats and options, over the connections that `HostedGame` kept (phase 14). Guests wait on the results screen and get the lobby when it opens. A dedicated host exits instead, and its clients keep the results.
5. Chat lines written by a stand-in say so.

**Tests:** Presentation classes `MatchOptionRows` (which row is locked for which role), `MatchResults` rows of a joined client and `KnockedOutChoices` (the view picker and the chat rule), each with every state; a host test for the second lobby with one guest gone.

**Documents:** `doc/ux/new-game-dialog.md`, `doc/ux/settings.md`, and `doc/ux/chat-panel.md`.

**Verify:** build; `AgentWars.Presentation.Tests` filters `MatchOptionRows`, `MatchResults`, `KnockedOutChoices`; `AgentWars.Host.Tests` filter `HostedGame`.

## Phase 26: Documents

1. Search `doc/`, `README.md` and `AGENTS.md` for statements this work made wrong: "loopback", "this machine only", "no sign-in", "not encrypted", "isn't encrypted", "No encryption", "never upgraded", "until networked play", "Not built yet", "shown disabled", "one human seat", "$0.00", and "only the host sees costs".
2. Mark the milestone as built in `doc/devleopment-plan-godot-v2.md`, with what it leaves out, and bring its decision rows up to date.
3. Write a short "Play with friends" section in `README.md`: how to host, the firewall prompt, the port to open on a router, the password, and the warning of the Design Overview.
4. Correct the decision tables that still state the old rules for encryption, for old match files and for a start with empty seats.
5. Check that every new element document is in the routing table, and that a document names the sample settings file.
6. `THIRD-PARTY-NOTICES.md` changes only if a package was added. None should be needed.

**Verify:** the guardrail tests, and every relative link in the changed documents.

## Risks

| Risk | What to do |
|---|---|
| A hostile or broken client harms the host | Phases 4 to 6 come before anything can listen beyond this computer. Their security tests are not optional |
| Moving connections from the lobby to the match loses a message or a drop | Phase 14 exchanges the target first and empties the queue second, sends a refused event on, and tests a drop at each moment |
| A seat changes between human, vacant and stand-in, and a rule reads the wrong question | Phase 3 sorts every use before phase 11 depends on it. Parity tests guard the shared rules |
| A pause, a clock and a battle overlap and the match hangs | One class owns the pause and one the clock. Each combination has a test on a fake clock |
| Solo play changes by accident | Phase 19 is a refactoring only, each new control asks whether the match is on the network, and a pause begins only with a drop |
| The upgrade damages a saved match | One transaction that adds columns and changes no row, tests with a sample made by today's code, and files outside the matches folder are copied first |
| TLS behaves differently on Windows and Linux | The same export and reload of the certificate on both, no certificate store and no error text, and the socket tests run over TLS in the pull request checks of both systems |
| TLS is taken for more than it is | One constant holds the warning, and What TLS Does and Does Not Do is the only wording for documents |
| A trial opens a Windows firewall prompt or a real port | `network=this-computer` in every trial, and `--listen this-computer` by default |

## Notes for the Final Stage

- The socket tests run over TLS on Windows here and on Linux in the pull request checks. Trials need no certificate and no change to a system store.
- On loopback, with `matches=` set and `battles=off` where no battle is needed, try: a host and one guest in two windows; a guest killed and rejoined; a host that leaves; a loaded match; a dedicated host with two clients; a battle between two people watched by a third; and the turn timer at 2 minutes.
- Stop only the programs that the trial started, by process ID.
- Load a match file that the build before this branch wrote, and check that it goes on, and that an original outside the matches folder stays as it was.
- Check that a solo match starts and plays as before.
- A real test between two computers belongs to the playtest, because it needs the user's network and firewall.
