# Execution Plan: Close Three Gaps That No Milestone Held

This plan closes three gaps that no milestone held:

1. **Battle options during a match.** The host seat changes AI-only battles, Beat limit, Battles offered and Beat limit between players from the Match tab of Settings. The host already accepts them in `ChangeOptionsRequest`, but the client never sends them, and the Match tab shows them read-only or not at all.
2. **Handing a vacant seat to the AI while a loaded match waits.** The host already accepts `HandSeatToAiRequest` (`SeatHandovers`), but no screen sends it. The Players tab gets a Give to AI button on each seat that the host would hand over, and a banner says what a loaded match waits for.
3. **A calmer map palette.** The map's colors move into one swappable palette type, a few whole candidate palettes become selectable by a launch option without changing the default, and side-by-side pictures of them go to the user. **The plan stops there with a question.** Only after the user's answer does a later phase make one palette the default.

Read the decisions log first: [2026-12-22-feature-vg6-3-match-controls-and-palette-decisions.md](2026-12-22-feature-vg6-3-match-controls-and-palette-decisions.md). Its **User** rows bind you, and a later User row replaces an earlier one it names. The **Agent** rows are the planner's calls, and the Design section below follows them.

The three parts are independent. Do them in the order below. Each phase ends at a state that builds, passes its targeted tests and can be committed on its own.

| Phase | Part | What it delivers | Stops for the user |
|---|---|---|---|
| 1 | Battle options | The Match tab's model knows the four battle options and offers them | No |
| 2 | Battle options | Apply sends them, and the documents say so | No |
| 3 | Vacant seat | The host tells every client which seats it would hand to the AI | No |
| 4 | Vacant seat | The Players tab's Give to AI button with its confirmation, and the documents | No |
| 5 | Vacant seat | The banner of a loaded match that waits for open seats | No |
| 6 | Palette | One `MapPalette` type that holds today's colors, read everywhere, with no visible change | No |
| 7 | Palette | Candidate palettes and the `palette=` launch option, the default unchanged | No |
| 8 | Palette | Side-by-side pictures of every candidate, then **QUESTIONS** | **Yes. Stop here** |
| 9 | Palette | The chosen palette becomes the default, as the user's answer says | Runs only after the answer |

## Before You Start

### Read These

1. `AGENTS.md` and every rule in `.cursor/rules/`. These rules bite in this plan:
   - 01 and 02: `AgentWars.Presentation` does not log. The host logs through `GameLog` only, and never a key, a password, a path or a message text.
   - 04: orienting comments. Every new type and member gets Purpose, When to use, Expected outcome and Exceptions, as the code around it does.
   - 09: 600 lines is desirable and 1000 is the limit. `AgentWars.Host/Sessions/HostSession.cs` is at exactly 600 lines: add no line to it (see Phase 3).
   - 10: at most 6 parameters. A positional record's parameters count. Add a new member to a record that already has 6 or more as an `init` property with a default, as `PlayerRowInput.PlayedBy` and `ChangeOptionsRequest.TurnTimer` do.
   - 11: no commits unless your run's prompt allows them.
   - 12: no plan labels (phase numbers, run numbers, decision numbers) in code, `doc/`, the decisions log or commit messages.
   - 13, 14 and `doc/naming-conventions.md`, 16 for Markdown, 17 for Godot C#.
2. The design rules in `doc/architecture-v1.md`: Core, Host and Presentation never reference Godot; only the host changes the state; every seat is a peer; the host validates every request. Nothing in this plan changes a rule of the game.
3. For the battle options: `doc/ux/settings.md` (The Match Tab and Known Deviations), `doc/ux/new-game-dialog.md` (the Game Options bullet around line 31), `doc/ux/network-lobby.md` (around lines 50 and 52), `doc/ux/game-menu.md` (Offer tactical battles, around lines 24 and 44), `doc/multiplayer-v1.md` (Not Built Yet, Tactical Battles around line 609, and Who may send them around line 648).
4. For the vacant seat: `doc/ux/players-tab.md`, `doc/ux/match-banners.md`, `doc/save-files.md` (Handing Over a Seat and Giving It Back, around line 183), `doc/multiplayer-v1.md` (around lines 656 to 658, and the decision row of December 17, 2026 around line 743) and the protocol table of `doc/architecture-v1.md` (the `handSeatToAi` row around line 286).
5. For the palette: `doc/ux/map-surface.md` (Terrain and Exploration, Ground Lines, Known Deviations around lines 211 to 243), `doc/ux-specification.md` (The Interface Matches the Reference, Map Look around lines 170 to 190), `doc/ui-style-guide.md` (around lines 68 to 96), `doc/ux/terrain-legend.md` (No map themes, around line 52), and the reference's own palettes at the tag:
   - `git -C ../agent-wars-public show v3.10.3:src/shared/mapThemes.ts` (the themes Standard, Topographic, Nautical and Night, with water, coastline, border, label and road colors).
   - `git -C ../agent-wars-public show v3.10.3:src/renderer/rendering/terrainHexPalettes.ts` (the hex palettes `default` and `wargame`, and `TERRAIN_SWATCH_COLORS`).
   - `git -C ../agent-wars-public show v3.10.3:src/shared/seatPalette.ts` (the seat colors, which the port already uses unchanged).

### Shared Work With Another Session

Another session builds `feature/vG4.7-beat-replay-and-network-load` in `../agent-wars-godot`. Never open, build in or write to that folder. It owns the replay of battle beats and the host player's Load game… during a networked match, and touches `HostLoadFlow`, `SoloLoadFlow`, `MatchFileMenu`, the Load panel (`LoadGamePanel`), the seat dialog (`LoadSavedDialog`), `AgentWars.Godot/Replay`, `Play/LiveReplay`, `AgentWars.Host/Replay`, `Sessions/ReplayRequests` and the replay protocol messages. It owns `TurnClockTests`.

- **Do not touch** any of those files, nor line 309 of `HostSession.cs` (the `SessionRequests` initializer with its `ReplayRequests` call, which the other plan changes), and do not change `HostedGame` or the lobby's seat controls (`HostSeatKindChoices`, `NetworkSeatTable`, `LobbySideRow`). The vacant-seat screen lives in the Players tab and the banner strip for this reason.
- **Shared files you will touch:** `doc/multiplayer-v1.md` (only the two bullets of Not Built Yet that this plan closes, and no other line of that list), `doc/architecture-v1.md` (the `handSeatToAi` and `players` rows of the protocol table), `doc/save-files.md` (lines 188 and 189), and `AGENTS.md` (only the Running the Map table, for `palette=`). Keep each edit to the lines named, so a merge stays simple.
- **The network protocol number stays 2.** Phase 3 adds one optional field to `PlayerRow`. Protocol 2 has not been released, and the other session's user decided the same for its own additions. Do not raise the number.

### What Already Exists and Must Not Be Rebuilt

- **The host's side of both requests.** `OptionRequests.Change`, `BattleOptionChange.Apply`, `HumanOptionChange.Apply` (the human beat limit) and `SeatHandovers.Handle` already check and apply everything. Phase 3 only lifts the checks of `SeatHandovers` into a method that `PlayersFeed` can ask too.
- **The codec.** `MessageCodec` already carries `aiOnlyBattles`, `beatLimit`, `humanBattles` and `humanBeatLimit` of `changeOptions`, and `MessageCodecTests` covers them. Read the test around line 260 before you write a new codec test.
- **The client end of the handover.** `HostControls.HandSeatToAiAsync` already sends the request, through `SeatClient.Controls`.
- **The Match tab's machinery.** `MatchOptionsEdit` (draft, marks, Apply, refusal), `MatchOptionsPage` and `MatchOptionsEditor` are generic over `MatchField`. New fields need no new page code.
- **The game menu's Offer tactical battles.** `BattleOfferSwitch` already reads `view.Settings.Battles.WithHumans` on every view, so it follows a change of Battles offered without new code. Check it, and change nothing unless the check fails.
- **The confirmation dialog.** `ConfirmDialog` and `ConfirmText`, as Release seat and Remove player use them (`RemovePlayerText`, `MatchPlayers`).
- **The look switch pattern.** `LookEffect`, `MapLaunchOptions.EffectsOff` and `LookSwitches` are the model for `palette=`.

### Do Not Touch

- The match file format (version 9). Nothing in this plan needs a change. Older files must load. No test may pin the version.
- The rules: Core's battle offers, the host's turn cycle, `SeatClaims`, `MatchPause`.
- `SeatPalettes` values, the coin looks and every color of the console chrome (`ChromeColors`, `ChartColors`). The side colors are the reference's and stay recognisable. A candidate palette changes the ground, the sea, the lines, the hints, the haze and the hex grid around them.
- The reference clone, `reference/`, `F:\Data`, and anything in the user's Documents folder.

### Commands

Run these from the repository root in PowerShell:

```powershell
$env:GODOT_PATH = [Environment]::GetEnvironmentVariable('GODOT_PATH', 'User')
Remove-Item Env:AGENT_WARS_OPENROUTER_KEY -ErrorAction SilentlyContinue
dotnet build
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~<name>"
dotnet test AgentWars.Host.Tests --filter "Category!=TwoProcess&FullyQualifiedName~<name>"
dotnet test AgentWars.Guardrails.Tests
python tools/check_scene.py
```

- `dotnet build` builds the whole solution, the Godot project included, and must end with no warnings, because warnings are errors here. Confirm that it succeeded before you trust a test command.
- If `AgentWars.Host.Tests.exe` fails to copy with MSB3021, build and test that project with `-p:OutDir=F:/Projects/Personal/agent-wars-godot-map/AgentWars.Host.Tests/bin/alt13/` (or a higher number that is free).
- Run independent test projects side by side in one call.
- Each phase names its targeted tests. Run no full suite, no `TwoProcess` test, no baseline and no smoke test. The final review stage runs everything.
- `AgentWars.Guardrails.Tests` checks names, comments and shader includes. It is fast. Run it in every phase that adds a type or edits a shader.
- Run `python tools/check_scene.py` in every phase that changes `AgentWars.Godot`. It sets scratch user folders by itself.
- Tests already failing on main are in `.spec/known-test-failures.md`.
- Keep each file's line endings. Some files use CRLF.

### Tests That Last

A check machine can be much slower and can pause for seconds. No test may depend on a short time limit, a fixed wait, the order tests run in, a fixed port or another test's leftovers. Wait for a condition, and give a limit that only catches a hang of minutes. Build paths with `Path.Combine`. Compare strings with `StringComparison.Ordinal`.

---

## Design

### Battle Options During a Match

**Which options.** The four that `ChangeOptionsRequest` carries for battles:

| Row | Group | Values | Shown |
|---|---|---|---|
| AI-only battles | VICTORY | Default, Unbalanced, Random, None (`LobbyOptionTexts.AiOnlyModes`, labels from `AiOnlyBattleModes.Label`) | Always, as today |
| Beat limit | VICTORY | 20, 30, 40, 50, 100 beats, Unlimited (`LobbyOptionTexts.BeatLimits`) | Always. Under None it reads Unlimited and is locked, as on the new-game screen |
| Battles offered | PLAYERS | Off, Human against AI, Every battle with a human (`HumanOptionTexts.BattleChoices`) | Only where PLAYERS shows, in a match between computers |
| Beat limit between players | PLAYERS | 20, 30, 40, 50, 100 beats, Unlimited (`HumanOptionTexts.HumanBeatLimits`) | Only while the draft's Battles offered is Every battle with a human, as in the lobby |

The PLAYERS rows follow the lobby's order: Turn timer, Battles offered, Beat limit between players, Player drops, Pause on disconnect, Knocked-out players see. Labels and tips come from `LobbyOptionTexts` and `HumanOptionTexts`, never new words.

**Why these four.** The reference's match dialog changes AI-only battles and the beat limit in a match (`matchOptionsDialog.ts`, `LIMIT_DRIVER_IDS`). The lobby sets the two options for several humans, and the host accepts all four. `doc/ux/settings.md` lists the read-only rows as a Known Deviation "by the user's decision"; the capability, which the user confirmed for this work, asks to close that gap, so the deviation goes away (decisions log). That deviation came from a User row of December 17, 2026 in the battle interaction work's decisions log ("stay read-only during a match"); the capability confirmed on December 22 is the newer word and replaces it, and the final report must say so plainly so that the user can object.

**Who changes them, and when.** As every other row of the tab: the host seat, or the observer of a match with no human, while a turn is planned. Everything else stays as `MatchTabModel` already decides it (locked during playback, a battle and after the match, and for every other player with the note that names the host seat).

**How the values are held.** `MatchField` gets four members after `PauseOnDisconnect`: `AiOnlyBattles`, `BeatLimit`, `HumanBattles`, `HumanBeatLimit`. They are not rules (`MatchOptionsEdit.IsRule` stays `field <= MatchField.Weather`), so they travel in the options request, with AI messages and the rest. `MatchOptionsDraft` holds them as `AiOnlyBattles AiOnlyBattles`, `int? BeatLimit`, `HumanBattles HumanBattles` and `int? HumanBeatLimit`, read from `settings.Battles` in `Of`. `Value` and `With` give each one int: the enum's number, or the limit with `0` for Unlimited (null). Write that mapping once, as two small private static methods (`LimitValue`, `LimitOf`), and use them for both limits.

**Locked beat limit.** Under AI-only battles None, `Differs` ignores `BeatLimit` when both drafts are None, as it ignores `TurnLimit` under Deathmatch. So changing the mode to None and back does not count as an edit, and the limit chosen last comes back with a mode, as on the new-game screen. In the same way, `Differs` ignores `HumanBeatLimit` while both drafts' Battles offered are not Every.

**What Apply sends.** `SeatRequestSession.ChangeOptions` adds the four values whenever the talk part changed, as it does for Turn timer today: the host leaves a value that did not change as it is. A new record `BattleOptionValues(AiOnlyBattles AiOnly, string BeatLimit, HumanBattles WithHumans, string HumanBeatLimit)` in `AgentWars.Host/Protocol`, beside `HumanOptionValues`, carries them, and `SeatClient.ChangeOptionsAsync` gets a fifth parameter `BattleOptionValues? battles = null`. The limits go as text through `AiOnlyBeatLimit.ToStored` and `HumanBeatLimits.ToStored` (check their exact names and how each writes Unlimited, and use the same functions the lobby uses). The record crosses no socket itself: it only fills the request's existing fields.

**What a change does.** Nothing new on the host: AI-only settings count from the next offer and only while no human plays (`BattleOffers.For`), the beat limit from the next beat, Battles offered from the next offer. The tips already say "This applies only while you are observing."

### The Vacant Seat

**Who may see the button.** The host decides which seats a handover would take. `SeatHandovers` gets a method that runs every check of `Handle` except the first (who asks), and returns the refusal sentence or null:

```csharp
public string? Refusal(SeatId seat)
```

`Handle` calls it after its control check, so the rule lives in one place and its sentences stay the same. Every refusal after the control check uses `RejectionReason.SeatCannotBeHandedOver`, so `Handle` wraps the sentence in that reason. `PlayerRow` gets an `init` property `CanHandToAi` (false by default), and `PlayersFeed.Rows` sets it to `Refusal(seat.Id) is null` for each human seat. Every client gets the flag, so a guest's banner can say what the match waits for. Only the player in control gets the button.

**When a loaded match really waits.** Read this before you test or try the feature. A match that a lobby starts marks every seat that the lobby left empty as claimed (`MatchBuilder`, `EmptySeats`, `SeatClaims.MarkClaimed`), so it never waits for those. It waits for a seat that had a player in the lobby who has not taken it in the match yet, and in a console `host --load` run (`LoadedRun`) for every human seat except the host seat. In the first case the row usually reads the player's name and "Away", and it already offers Release seat. In the console case the host seat is the console's own scripted player, so no person holds control and only the banner's guest sentence shows. So the button sits on a row that reads "Open seat" and "Open" or a name and "Away", and the tests must cover both rows. Release seat stays as it is: it lets anyone take the seat, and Give to AI makes it an AI seat for the rest of the match.

**The screen.** The Players tab row of such a seat gets a **Give to AI** button for the person in control, beside the existing row actions, with the lobby's words ("Give to AI", `HostSeatKindChoices`). A press asks first, with a new `HandToAiText` in `AgentWars.Presentation/Players` that follows `RemovePlayerText`:

- Title: `Give {side} to an AI commander?`
- Text: `A scripted commander plays the seat from this turn, and the match stops waiting for it. Only a later load can give the seat back to a person.`
- Button: `Give to AI`

`{side}` is the row's home name when it has one (`PlayerRowInput.HomeName`), otherwise `seat {n}`. The words "scripted commander" are true: `SeatHandover.ToAi` makes a scripted commander, and the host player may pick a model on the Command tab afterwards where that is allowed.

On Confirm, `MatchPlayers` calls `client.Controls.HandSeatToAiAsync(new SeatId(n))`. A refusal comes back as a `RequestRejected` and shows as the client already shows a refused Release seat or Remove player: read how `MatchPlayers` handles those and do the same. Do not invent a new toast.

**The banner.** A loaded match that waits for open seats is silent today, and `doc/ux/match-banners.md` says waiting is never silent. While some row has `CanHandToAi`, the strip shows one amber banner:

- Title: `Waiting for {names} to take their seats.` (names as `BattleBannerText.List` joins them, each the row's home name or `seat {n}`).
- For the person in control: `The match was loaded and waits for every human seat. Give a seat to an AI commander from the Players tab, or wait for its player.` with a **Players** button that opens the Players tab.
- For everyone else: `The match was loaded and waits for every human seat. The host can give a seat to an AI commander.`

It sits after the other waiting banners and before the clock banner. Phase 5 builds it on its own, so the review can judge it apart from the button.

**Solo play** never shows either: the Players tab is disabled there, and a solo load hands every other human seat to the AI before the start, so a solo match never waits for one.

### The Palette

**What "palette" covers.** One record, `MapPalette` in `AgentWars.Presentation/Map`, holds every color and color strength that the map surface reads and that a calmer look may change. From the inventory of the current code:

| Part | Today's source | Moves into `MapPalette` as |
|---|---|---|
| Eight terrain colors | `TerrainPalette.ColorOf` | `Terrain` (an `ImmutableDictionary<TerrainKind, RgbColor>` or eight named properties; pick one and test that every kind has a value) |
| Unexplored land, explored and unexplored sea | `TerrainPalette.Unexplored`, `ExploredSea`, `UnexploredSea` | `UnexploredLand`, `ExploredSea`, `UnexploredSea` |
| Material strength of each class | `TerrainMaterials.Of` (the second number) | `MaterialStrength` per kind. Pattern and scale stay in `TerrainMaterials` |
| Shallow water tint and strength | `SeaLook.ShallowTint`, `ShallowStrength` | `ShallowTint`, `ShallowStrength` |
| Ground lines (coast, national, disputed, state, road, railway) | `GroundLineStyles` | `Lines`, the same `GroundLineStyle` values |
| Hint colors (tree, dune, rock, grass tuft, ice floe, block, reed) | `HintKinds.ColorOf` | `Hints` per hint kind |
| Place-name inks and halos | `PlaceNameColors` | `Names` (land, city, water) |
| Haze color and strengths | `MapHaze.Color`, `NearStrength`, `FarStrength` | `HazeColor`, `HazeNear`, `HazeFar`. The ratios stay in `MapHaze` |
| Hex edge colors and grid opacities | constants in `hex_marks.gdshaderinc` (`hex_edge_color`, `GRID_OPACITY`, `GRID_OPACITY_UNEXPLORED`) | `HexEdge`, `HexEdgeUnexplored`, `GridOpacity`, `GridOpacityUnexplored`, sent as shader uniforms |

Out of the palette: the seat colors and coins, the border, dash and ring opacities, the unknown border `B0B0B0`, the selection and hover rings, the lighting (`MapLight`, which tests tie to the palette's look on flat ground), the glint and waves, and the infra disks. A candidate that needs one of those changed is a question for the user, not a palette.

**How the palette reaches every reader.** The readers are many statics (`TerrainPalette`, `GroundLineStyles`, `HintKinds`, `PlaceNameColors`, `MapHaze`, `SeaLook`, `GroundColors`' per-map cache, `MinimapPainter`, `TipIcons`, `BattleGround`, `PreviewBoard`). Passing a palette through every call would touch dozens of files for a choice that is made once per process. So:

- `MapPalettes` (static, in `AgentWars.Presentation/Map`) holds the catalog: `Current` (today's values, named "Current"), and later the candidates, each a `static MapPalette` property, plus `All` and `TryFind(string name, out MapPalette palette)` (ordinal, case-insensitive).
- `MapPaletteChoice` (a sealed class, in the same folder) is a choose-once holder: `Palette` returns the chosen palette, or `MapPalettes.Current` before a choice; `Choose(MapPalette palette)` sets it once, accepts the same palette again, and throws `InvalidOperationException` for a different one after the first read or choice. `MapPaletteChoice.Process` is the one static instance that the program uses.
- The existing statics keep their names and signatures and read `MapPaletteChoice.Process.Palette`. For example `TerrainPalette.ColorOf(kind)` returns `MapPaletteChoice.Process.Palette.Terrain[kind]`. No caller changes.
- Tests never call `MapPaletteChoice.Process.Choose`. They test a fresh `MapPaletteChoice` instance, and they test each palette's values by passing the palette (see below). So no test changes global state, and tests can run in any order.
- The Godot client chooses once, in `Main` or wherever `LookSwitches` is first read (find the earliest point before any map, preview or minimap is drawn), from `MapLaunchOptions.Parse(OS.GetCmdlineUserArgs()).Palette`.

**Why choose-once and not a live setting.** `GroundColors` caches per map and the shaders get their uniforms when a terrain is built. A live switch would need every layer to redraw. The pictures need only a launch option. Whether the candidates that the user does not choose stay as a setting is part of the question at the stop (Phase 8).

**The relational tests guard every palette.** Today's tests check the current colors by relations (contrast of land and sea, distance between classes, each line readable on each ground, each ink readable on each ground, each hint apart from its ground). Phase 6 rewrites them to run for every palette in `MapPalettes.All` with `[Theory]` and `MemberData`, so a candidate that breaks a rule of readability fails. `GroundColorSet` becomes `GroundColorSet.Of(MapPalette)`, with `All` kept as `Of(MapPalettes.Current)` if other tests still read it. The exact pins of today's values (`GroundLineStylesTests.TheTableHoldsTheDecidedNumbers` and any other) stay pinned to `MapPalettes.Current`, so Phase 6 proves that nothing visible changed.

**The candidates.** Phase 7 adds three, each a whole palette. They keep the seat colors and the explored/unexplored rule, and each keeps the terrain classes at least 10 CIE76 units apart:

| Name | Idea | Sources |
|---|---|---|
| `current` | Today's palette, for comparison | The code |
| `calm` | Same hues, less of everything: terrain colors moved toward a shared mid-tone (lower chroma, closer lightness), material strengths about halved, hints closer to their ground, the hex grid at about half its opacity, national and state outlines softer, roads and railways thinner in contrast | Today's palette, toned down |
| `fewer` | Fewer color families: one green family for coastal, plains, wetlands and forest at four lightness steps, forest the darkest and each step at least 10 CIE76 units from the next, gray-brown for mountain, sand for desert, near-white for arctic; one neutral ink for roads and railways; borders in one dark slate with a light outline | The user's "cutting down the number of colors" |
| `standard` | Built from the reference's own Standard theme and `default` hex palette (`TERRAIN_SWATCH_COLORS.default`, its coastline `#6d8ea6`, borders `#4e6273`, label inks), adapted for the lit map: the sea stays dark enough for the lit-map rule of `doc/ux/map-surface.md` (Darker water), and the colors are judged as they look after lighting | The reference |

The planner gives the direction and the tests give the limits. The implementer picks the exact values, writes each candidate's reason in its orienting comment, and checks each against the relational tests. A candidate that cannot pass them is changed until it does, and the change is logged as a decision.

---

## Phase 1: The Match Tab Knows the Battle Options

Presentation only. Nothing is sent yet, and the client shows the new rows as open for the host seat, so Phase 2 must follow before a review of the screen.

Do this test first: write the tests below, watch them fail, then make them pass.

1. `AgentWars.Presentation/Settings/MatchField.cs`: add `AiOnlyBattles`, `BeatLimit`, `HumanBattles`, `HumanBeatLimit` after `PauseOnDisconnect`, each with its orienting comment.
2. `MatchOptionsDraft.cs`: the four properties, `Of`, `Value`, `With` and `Differs` as the Design says. Update the `Fields` comment ("Twelve fields") to the true count. Keep the file under 600 lines (239 now).
3. `MatchTabModel.cs`: AI-only battles becomes a `Choice` row with the four modes in `LobbyOptionTexts.AiOnlyModes` order. Beat limit becomes a `Choice` row with the six limits, open only while the draft's mode is not None, and showing a single locked "Unlimited" choice under None, written like the Turn limit row under Deathmatch. Keep the row names `AiOnlyBattles` and `BeatLimit` and the tips.
4. `MatchOptionRows.cs`: insert Battles offered after Turn timer, and Beat limit between players after it only while the draft's `HumanBattles` is `Every`. Row names `HumanBattles` and `HumanBeatLimit`.
5. Tests, in `AgentWars.Presentation.Tests/Settings`:
   - `MatchTabRowTests`: the four fields are not rules; `Value` and `With` round-trip every value, with Unlimited as 0 for both limits.
   - `MatchOptionsEditTests`: under None, a changed beat limit is not an edit; changing the mode to None and back is no edit; a view that changes the AI-only mode while the player edits the beat limit marks the beat limit as the other fields are marked; `TalkChanged` is true and `RulesChanged` false after a battle option changes.
   - A test of `MatchTabModel.Of` that the host seat sees AI-only battles and Beat limit open while planning, Beat limit locked and "Unlimited" under None, and a guest sees both locked. Put it where the existing `MatchTabModel` tests live (search for `MatchTabModel.Of(` in the test project).
   - `MatchOptionRowsTests`: Battles offered sits after Turn timer; Beat limit between players shows only under Every.
   - Existing tests that assert the read-only battle rows or a full list of row names (`MatchOptionsEditTests` around lines 107, 126 and 159, and the PLAYERS list in `MatchOptionRowsTests`) change to the new rows. Change only what the new rows make wrong, and say which in the report.

**Verify:** `dotnet build`; `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Settings"`; `dotnet test AgentWars.Guardrails.Tests`.

## Phase 2: Apply Sends the Battle Options

1. `AgentWars.Host/Protocol/BattleOptionValues.cs`: the record from the Design, with orienting comments.
2. `SeatClient.ChangeOptionsAsync`: the fifth parameter `BattleOptionValues? battles = null`, which fills `AiOnlyBattles`, `BeatLimit`, `HumanBattles` and `HumanBeatLimit` of the request. Update its comment. `SeatClient.cs` is at 582 lines: keep it under 600 by adding no more than the parameter, its comment line and the initializer.
3. `AgentWars.Godot/Play/SeatRequestSession.cs`: build the `BattleOptionValues` from the draft and pass it. Use the stored-text functions of `AiOnlyBeatLimit` and `HumanBeatLimits` for the limits.
4. Check `BattleOfferSwitch` (`AgentWars.Godot/Play/BattleOfferSwitch.cs`): it must disable the game menu's Offer tactical battles when a view arrives with Battles offered at Off, and enable it again. Read it. Change it only if it caches the value from the start.
5. Tests:
   - `AgentWars.Host.Tests/Clients`: a test that `ChangeOptionsAsync` with battle values sends a `changeOptions` request whose four fields hold them, and that without them they are null. Find how `SeatClientTests` captures what a client sends and do the same.
   - `AgentWars.Host.Tests/Sessions/HumanOptionChangeTests` or `Sessions/Battles/BattleOptionChangeTests` already cover the host. Add a test only if the host misses a case that Phase 1's rows can send, such as Unlimited for both limits in one request.
6. Documents:
   - `doc/ux/settings.md`: the VICTORY bullet (AI-only battles and Beat limit change, Beat limit locked under None), the PLAYERS bullet (Battles offered and Beat limit between players, in the lobby's order), the Apply paragraph (the battle options go with the options request), and remove the Known Deviation "AI-only battles and Beat limit are read-only during a match". Add nothing to Known Deviations: the reference changes them too.
   - `doc/ux-specification.md` around line 235: the built list no longer says "with AI-only battles and Beat limit read-only", and names the battle options.
   - `doc/ux/new-game-dialog.md` around line 31: the last sentence already sends the reader to the Match tab. Change only what is now wrong.
   - `doc/multiplayer-v1.md`, Not Built Yet: remove the bullet "Changing the battle options during a match". Touch no other bullet.
   - `doc/ux/game-menu.md`: if step 4 changed code, say that Offer tactical battles follows a change of Battles offered.

**Verify:** `dotnet build`; `dotnet test AgentWars.Host.Tests --filter "Category!=TwoProcess&FullyQualifiedName~SeatClient"` with `FullyQualifiedName~MessageCodec` and `FullyQualifiedName~OptionChange` (one filter with `|`); `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Settings"`; `python tools/check_scene.py`.

## Phase 3: The Host Says Which Seats It Would Hand Over

1. `AgentWars.Host/Sessions/SeatHandovers.cs`: add `Refusal(SeatId seat)` as the Design says, with every check of `Handle` after the control check, in the same order and with the same sentences. `Handle` calls it. The control check stays first in `Handle`.
2. `AgentWars.Host/Protocol/PlayersUpdate.cs`: `PlayerRow` gets `public bool CanHandToAi { get; init; }` with its orienting comment ("True when the player in control could hand this seat to an AI commander now: the match was loaded and still waits for it").
3. `AgentWars.Host/Sessions/PlayersFeedParts.cs`: a `Handovers` property of type `Func<SeatHandovers?>?` (`init`), like the existing `Clients` and `Wake` callbacks. `PlayersFeed.Rows` sets `CanHandToAi = parts.Handovers?.Invoke() is { } handovers && handovers.Refusal(seat.Id) is null` for each row, false when there are no handovers. Rows that differ only in this flag must count as changed, which the record's equality already gives.
4. `AgentWars.Host/Sessions/HostSession.cs` is at exactly 600 lines, and the other session changes the `ReplayRequests` call on line 309, the same line that makes `SeatHandovers` today. **Do not edit line 309.** Add only `Handovers = () => _requests?.Handovers` to the `PlayersFeedParts` initializer on line 291, as `Clients = () => _roster?.Clients ?? []` already does there. `SessionRequests.Handovers` is already readable. That adds no line, and the one `SeatHandovers` stays where it is. If the compiler or an analyzer refuses the `?.` on the non-nullable field, read how `_roster` is declared and do the same thing that compiles without a warning, still on line 291 only.
5. Tests:
   - `AgentWars.Host.Tests/Saving/SeatHandoverRequestTests`: `Refusal` answers null for a vacant human seat of a loaded match that waits, and each refusal sentence for a match that was not loaded, one that is over, one whose every human seat was claimed, an AI seat, and a seat claimed since the load. Keep the existing tests of `Handle` passing unchanged: they prove the sentences did not move.
   - `AgentWars.Host.Tests/Sessions/PlayersUpdateTests`: in a loaded match with a vacant human seat, every signed-in client's row of that seat has `CanHandToAi`; after the seat is claimed, or handed over, no row has it; in a match that was not loaded, no row has it. Read how the existing tests start a hosted match, and how `SeatHandoverRequestTests` starts a loaded one. Wait for the expected `players` message as a condition, never for a fixed time.
   - `AgentWars.Host.Tests/Protocol/MessageCodecTests`: a `players` message with `canHandToAi` round-trips, and one without the field (an older host) decodes with false.
6. Documents: `doc/architecture-v1.md`, the protocol table: the `handSeatToAi` row loses "No screen sends it yet" and names the Players tab; the `players` row (find it) says that each row tells whether the seat can go to the AI. `doc/save-files.md` lines 188 and 189: the lobby of a saved match does have a control (Give to AI in the seat's drop-down, as `AGENTS.md` says), and the request is sent from the Players tab. Do not edit anything else there.

**Verify:** `dotnet build`; `dotnet test AgentWars.Host.Tests --filter "Category!=TwoProcess&(FullyQualifiedName~SeatHandover|FullyQualifiedName~PlayersUpdate|FullyQualifiedName~PlayersFeed|FullyQualifiedName~MessageCodec)"`; `dotnet test AgentWars.Guardrails.Tests`.

## Phase 4: Give to AI on the Players Tab

1. `AgentWars.Presentation/Players/PlayersFeedHuman.cs` and `PlayerRowInput.cs`: an `init` property `CanHandToAi`. `PlayersFeedModel` copies it to the row input. `AgentWars.Godot/Net/PlayersAdapter.cs` copies it from `PlayerRow`.
2. `RowActions`: a fifth member `CanHandToAi`, true when `input.YouControl` and the row's `CanHandToAi`. `PlayersTabModel` sets it.
3. `HandToAiText` in `AgentWars.Presentation/Players`, with `ForRow(PlayersRowView? row)` and the three sentences of the Design. Name the side as the Design says: the row view needs the home name, so check what `PlayersRowView` holds and pass what is missing without adding a seventh positional parameter.
4. `AgentWars.Godot/Chrome/PlayersTab.cs`: a "Give to AI" button on the row, next to Release seat, raising an event with the seat number. Follow how Release seat is built and themed.
5. `AgentWars.Godot/Play/MatchPlayers.cs`: on the event, show `ConfirmDialog` with `HandToAiText.ForRow(row)`, and on Confirm call `HandSeatToAiAsync`. Handle a rejection as Release seat's is handled.
6. Tests, in `AgentWars.Presentation.Tests/Players`:
   - `PlayersTabModelTests`: the button shows only for the person in control and only on a row with `CanHandToAi`, both on an "Open seat" row and on an "Away" row (which keeps Release seat beside it); a guest sees no button on the same rows.
   - `PlayersFeedModelTests`: the flag carries from the feed to the row.
   - A `HandToAiTextTests` for the sentences, with and without a home name.
7. Documents:
   - `doc/ux/players-tab.md`: Inputs and Responses gets Give to AI with its confirmation and words; Code Entry Points gets `HandToAiText`. Under Known Deviations, add Give to AI to the existing bullet that lists the buttons board 05 does not have ("Copy join address, the door's button, Release seat and Wait for this player"), and say that it takes the lobby's words. Do not add a second bullet for it.
   - `doc/multiplayer-v1.md`, Not Built Yet: remove the bullet "A screen for handing a vacant seat to the AI while a loaded match waits". Touch no other bullet. Around line 658, say that the Players tab sends it.
   - `doc/ux-specification.md`: the Players Tab part names the new button.

**Verify:** `dotnet build`; `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Players"`; `dotnet test AgentWars.Guardrails.Tests`; `python tools/check_scene.py`.

## Phase 5: The Banner of a Loaded Match That Waits

1. `AgentWars.Presentation/Players`: a `BannerKind.WaitingForLoadedSeats` and a `BannerAction.ShowPlayers`. Do not name the kind `WaitingForSeats`: `PauseCauseInput.WaitingForSeats` already means a pause for players who dropped out, which is a different wait (`MatchPause` counts only seats that were claimed). `MatchBannersInput` gets an `init` property with the waiting names and whether this client is in control (one small record, such as `BannerSeatWait(ImmutableArray<string> Names, bool YouControl)`, null when nothing waits). `MatchBanners` adds the banner of the Design, amber (`BannerTone.Warning`), after the waiting and dropped banners and before the clock.
2. The Godot side: whatever builds `MatchBannersInput` (find it from `MatchWaiting` and `BannersFeed`) fills the new input from the last players message, and `MatchWaiting` handles `ShowPlayers` by opening the Players tab of the console (find how the console selects a tab).
3. Tests, in `MatchBannersTests`: the banner shows with the control sentence and the button for the person in control, with the other sentence and no button for everyone else, not at all when no row can be handed over, and in the right place among the others. Hidden under "Connection to the host lost", as every other banner is.
4. Documents: `doc/ux/match-banners.md`, the list of banners and Inputs and Responses; `doc/ux/players-tab.md` Related Documents if needed.

**Verify:** `dotnet build`; `dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Banner"`; `dotnet test AgentWars.Guardrails.Tests`; `python tools/check_scene.py`.

## Phase 6: One Palette Type, With No Visible Change

The aim is a refactor that changes no pixel. Every existing color test must pass with its expectations unchanged, except where a test moves to `[Theory]` over `MapPalettes.All` (which holds only `Current` in this phase).

1. `AgentWars.Presentation/Map/MapPalette.cs`: the record of the Design, with `required` `init` properties (it has far more than six members) and an orienting comment on each. Add a `Name` (the launch option's word) and a one-sentence `Purpose`.
2. `MapPalettes.cs`: `Current`, holding today's exact values, copied from `TerrainPalette`, `TerrainMaterials`, `SeaLook`, `GroundLineStyles`, `HintKinds`, `PlaceNameColors`, `MapHaze` and `hex_marks.gdshaderinc`. `All` and `TryFind`.
3. `MapPaletteChoice.cs`: the choose-once holder of the Design.
4. Make each static read the chosen palette: `TerrainPalette`, `TerrainMaterials.Of` (strength only), `SeaLook` (tint and strength), `GroundLineStyles`, `HintKinds.ColorOf`, `PlaceNameColors`, `MapHaze`. Keep every public name and signature. `GroundColorSet` gets `Of(MapPalette)`.
   - **Static values that hold a palette color must become computed getters,** or they freeze today's palette and read the holder before the client chooses, which makes `Choose` throw. The known ones: `TerrainPalette.UnexploredSea`, `ExploredSea` and `Unexplored` (`{ get; } =` becomes `=>`), `SeaLook.ShallowTint` and `MapHaze.Color` (`static readonly` fields become getters; callers compile unchanged), `PlaceNameColors.Land`, `City` and `Water`, the private `static readonly` styles of `GroundLineStyles`, `TerrainMaterials.All`, `GroundColorSet.All`, `MinimapPainter.Sea` and `TerrainLegend.Rows`. Then search `AgentWars.Presentation` and `AgentWars.Godot` for every other `static readonly` field, `{ get; } =` property and `Lazy` that reads one of the palette's statics, and convert it the same way. `TipIcons.UrbanChip` and the other colors that the Design leaves out of the palette stay as they are.
5. The hex grid: in `hex_marks.gdshaderinc`, turn `GRID_OPACITY` and `GRID_OPACITY_UNEXPLORED` and the two colors in `hex_edge_color` into uniforms with today's values as defaults (`uniform float grid_opacity = 0.85;` and so on). Keep the function names and both pinned calls exactly, `hex_edge_color(neutral), hex_grid_cover(marks)` in `terrain.gdshader` and `hex_edge_color(marks.neutral), hex_grid_cover(marks)` in `ground_line.gdshader`, because `ShaderSourceTests` pins them. Set the uniforms from the palette where `TerrainView` sets the other look uniforms, and add their names to `GroundLineMaterials.SharedNames` (or set them where it copies shared values), so both shaders agree. **Mind the color space:** today's edge colors are the raw shader numbers `vec3(0.04, 0.05, 0.07)` and `vec3(0.4, 0.43, 0.48)`. Keep them as plain `uniform vec3` without `source_color`, store the same numbers in `MapPalette` (as numbers, or as an `RgbColor` converted exactly the way `TerrainView.ShaderColor` and the shader hint expect), and prove with the pixel comparison below that nothing moved.
6. The shader defaults that the inventory found stale (`terrain.gdshader` `explored_sea`, `unexplored_sea`, `selection_color`; `sea_look.gdshaderinc` `shallow_tint`; `haze.gdshaderinc` `haze_color`) are always overridden. Leave them, unless a uniform of this phase needs the same line.
7. Tests, in `AgentWars.Presentation.Tests`:
   - `Map/MapPaletteChoiceTests`: before a choice the holder gives `Current`; `Choose` sets it once; the same palette again is accepted; another one throws. Use new instances only.
   - `Map/MapPalettesTests`: `TryFind` finds each name, ignores case, refuses an unknown word; every palette has a color for every `TerrainKind`, every `GroundLineKind` and every hint kind; names are unique.
   - Turn the relational tests into theories over `MapPalettes.All`, passing the palette in, not through `MapPaletteChoice.Process`: `TerrainPaletteTests` (contrasts), `TerrainMaterialsTests` (Lab distance, dark and light means), `GroundLineStylesTests` (readability on every ground of `GroundColorSet.Of(palette)`), `PlaceNameColorsTests`, `HintKindsTests`. To make that possible, give each tested static a form that takes a palette (for example `TerrainPalette.ColorOf(MapPalette palette, TerrainKind kind)`), and let the old form call it with the chosen palette.
   - Keep `TheTableHoldsTheDecidedNumbers`, `TheGroundSetHoldsTwentyNineColors` and every exact pin unchanged and aimed at `Current`.
   - `MapLightTests` checks the lighting against today's ground colors. It stays aimed at `Current`.
8. No document changes in this phase, because nothing visible changed. Code Entry Points of `doc/ux/map-surface.md` get `MapPalette`, `MapPalettes` and `MapPaletteChoice`.

**Before you edit anything in this phase,** build and take the "before" picture: one `screenshot=` run (see Phase 8 for the scratch profile and the rules of a run) of `match=western_europe sides=3 seed=1 view=middle battles=off effects-off=glint,waves,markmotion,routeflow,lostcoins`, which leaves out the effects that move with time. Take the "after" picture with the same options once the phase builds.

**Verify:** `dotnet build`; `dotnet test AgentWars.Presentation.Tests` (the whole project, because the palette's statics are read by tests in `Map`, `Surface`, `Names`, `Board`, `Tooltips`, `Battles`, `Panels` and `Lobby`); `dotnet test AgentWars.Guardrails.Tests`; `python tools/check_scene.py`. Then compare the two pictures pixel by pixel with Pillow (`ImageChops.difference(...).getbbox()` is None). If some pixels differ, find where: a few pixels of dither or of an effect that still moves are acceptable, and any difference in a hex fill, an edge, a line or a name is a bug of this phase. Report the result. Keep the pictures out of the repository.

## Phase 7: Candidate Palettes and `palette=`

1. `MapPalettes`: add `Calm`, `Fewer` and `Standard` as the Design describes, each with its reason in its comment, and add them to `All`. `Current` stays the default.
2. `MapLaunchOptions` (`AgentWars.Presentation/Map/MapLaunchOptions.cs`, 515 lines now; stay under 600): `palette=<name>`, parsed with `MapPalettes.TryFind`, stored as `Palette` (a `MapPalette`, `MapPalettes.Current` when absent). A bad word adds the problem `Bad option 'palette=X'. It is not a palette. It is ignored.` Like `effects-off`, it clashes with nothing, sets no proof request and changes no screen. Copy how `effects-off` is parsed and tested.
3. The Godot client chooses the palette once, before the first map, preview or minimap is drawn (Design). Log one line at Info with the palette's name when it is not `current`. No other log line.
4. Tests: `MapLaunchOptionsTests` for `palette=calm`, `palette=CALM`, a bad word, and that it goes with `match=`, `load=`, `recording=` and the proof without a problem. The theories of Phase 6 now run every candidate: each must pass. If a candidate fails a relational test, change the candidate, not the test, and log the change as a decision.
5. Documents: `AGENTS.md`, the Running the Map table, one row for `palette` ("A palette of the map, `current` (the default), `calm`, `fewer` or `standard`, for comparing them. It changes no screen. An unknown name is a problem and is ignored"). `doc/ux/map-surface.md`: one sentence under Known Deviations or Open Questions that candidate palettes exist for the user's choice and the default is unchanged.

**Verify:** `dotnet build`; `dotnet test AgentWars.Presentation.Tests` (the whole project, as in Phase 6); `dotnet test AgentWars.Guardrails.Tests`; `python tools/check_scene.py`.

## Phase 8: Pictures of Every Candidate, Then Stop

This phase writes no tracked file. It makes pictures with the client's own `screenshot=` option, puts them side by side, and ends the run with a question.

1. Make a new folder `$env:TEMP\agent-wars-palettes-2026-12-22` (if it exists, add a suffix; never delete what you did not make). Inside it, `raw`, `sheets` and `profile-<n>` folders.
2. Take the same views of each palette in `MapPalettes.All`. Each run is one process with `APPDATA` and `LOCALAPPDATA` set to a new `profile-<n>` folder for that process, with `AGENT_WARS_OPENROUTER_KEY` removed, and with `matches=` inside the scratch folder. The client has no `logs=` option: its log goes under the scratch `LOCALAPPDATA`. Its log must say "No settings file yet". Views:

   | Picture | Options |
   |---|---|
   | `global-wide` | `match=global sides=6 seed=1 view=wide battles=off` |
   | `we-wide` | `match=western_europe sides=4 seed=1 view=wide battles=off` |
   | `we-middle` | `match=western_europe sides=4 seed=1 view=middle battles=off` |
   | `we-close` | `match=western_europe sides=4 seed=1 view=close battles=off` |
   | `we-closest` | `match=western_europe sides=4 seed=1 view=closest battles=off` |
   | `we-observe-middle` | `match=western_europe sides=4 seed=1 observe=on view=middle` |

   Add `palette=<name> screenshot=<scratch>\raw\<picture>-<name>.png` to each. Run the processes one at a time, and stop only the processes you started, by id. A run that exits with 1 or writes no picture is retried once; then report it.
3. Write a short Python script in your own scratchpad (not in the repository) that uses Pillow to put, for each view, the palettes in one row with the palette's name above each picture, scaled to the same width, and saves `sheets\<picture>.png`. Also save `sheets\all.png` with one row per view. Run it with `python -I`.
4. Look at every sheet yourself before you report. Check that each candidate looks like a whole palette (no hex with a missing color, no black lines, no unreadable names) and that the side colors read on every ground. If a candidate is plainly broken, fix it in code, run Phase 7's verification again, and take its pictures again.
5. Report with a `QUESTIONS` heading and stop. Make no further change. The question:

   > **Which map palette should become the default?** The pictures are in `<full path>\sheets`: one sheet for each view, with the palettes side by side, and `all.png` with every view. `current` is today's palette. Options:
   > 1. `<the agent's recommendation and why, in one sentence>`
   > 2. One of the other candidates, by name.
   > 3. A mix: name the parts to take from each (for example, `calm`'s ground with `fewer`'s lines).
   > 4. Keep `current`.
   >
   > **And the other candidates?** (a) Remove them and the `palette=` option once one is chosen, or (b) keep them as a "Map palette" row on This computer in Settings, as the reference keeps its map themes, applied at the next match.

   Give the full absolute paths. Name each candidate's main differences in one line each. Name any difference from the reference that a candidate brings, with its reason, so the user can weigh it.

## Phase 9: The Chosen Palette Becomes the Default

Runs only after the user's answer, which arrives as a User row in the decisions log or in the run's prompt. Follow it exactly. If the answer is unclear, ask again and change nothing.

1. Make the chosen palette (or the mix) what `MapPalettes.Current` returns. If the user chose a candidate, rename as needed so that the default's name is the one the user picked, and keep `current` only as the answer says.
2. Per the second answer: (a) remove the other candidates, the `palette=` option, its tests, its `AGENTS.md` row and its sentence in `map-surface.md`; or (b) keep them, and add a "Map palette" row to This computer (`ClientPreferences`, `PreferenceTexts`, `ClientSettings` under `[display] palette`, `ThisComputerPage`), applied when the next match, preview or replay starts. Option (b) needs the choose-once holder to become a choose-per-map holder; plan that change in the run's report before writing it, because it touches `GroundColors`' cache and every terrain build.
3. Update the exact pins (`TheTableHoldsTheDecidedNumbers` and the others) to the new default's values.
4. Documents, in the same change:
   - `doc/ux/map-surface.md`: the palette table (around line 213), the water and land colors (around line 227), the ground line table (around line 125), the shallow tint and haze, each with the new values, and a Known Deviation for every color that now departs from the reference, with the user's decision as the reason.
   - `doc/ux-specification.md` around lines 174 and 190, and the Decisions list (one line with the date of the user's choice).
   - `doc/ui-style-guide.md` where it lists map colors.
   - `doc/ux/terrain-legend.md`: the chips read the new palette; with option (b), the "No map themes" deviation changes.
5. Take the Phase 8 pictures of the new default once more, into the same scratch folder, and name the paths in the report.

**Verify:** `dotnet build`; `dotnet test AgentWars.Presentation.Tests`, as in Phase 6; `dotnet test AgentWars.Guardrails.Tests`; `python tools/check_scene.py`; with option (b), `FullyQualifiedName~Settings` too.

---

## Risks and What to Do

- **A static that a test reads before the client chooses.** Tests must never use `MapPaletteChoice.Process.Choose`. If a test needs a candidate, pass the palette in.
- **The choose-once holder throws in the client.** That means something drew before the choice. Move the choice earlier; do not weaken the throw.
- **`HostSession.cs` at 600 lines, and line 309 belongs to the other session.** See Phase 3, step 4: edit line 291 only.
- **The other session merges first.** Rebase is not your call. If `doc/multiplayer-v1.md` Not Built Yet or the protocol table has changed under you, edit only your own bullets and rows, and report the overlap.
- **A banner or button that shows to the wrong client.** The host decides `CanHandToAi`; the client only adds "and you are in control". Do not compute eligibility in the client.
- **Paths that the plan names only by type.** `SeaLook` is in `AgentWars.Presentation/Surface`, `MapLaunchOptions` and `MapHaze` in `AgentWars.Presentation/Map`, `BattleOfferSwitch`, `MatchPlayers` and `SeatRequestSession` in `AgentWars.Godot/Play`, `PlayersTab` in `AgentWars.Godot/Chrome`. The other session also edits `PlayersFeedModel`'s neighbours (`SaveLoadInput`, `SaveLoadAvailability`): Phase 4 touches `PlayersFeedModel`, `PlayerRowInput` and `RowActions` only, so keep to those and report any overlap.
- **Beat limit under None.** It must not turn into an edit, and it must not send a limit the user never saw. The `Differs` rule of Phase 1 covers both.
