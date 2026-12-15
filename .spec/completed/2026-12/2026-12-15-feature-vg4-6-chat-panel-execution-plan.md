# Execution Plan: Chat Panel and Simple Results (G4.6)

This plan builds Milestone G4.6 of [doc/devleopment-plan-godot-v2.md](../doc/devleopment-plan-godot-v2.md): the chat panel at the map's bottom right, and a simple end-of-match screen that replaces the match-over dialog.

Read the decisions log, [2026-12-15-feature-vg4-6-chat-panel-decisions.md](2026-12-15-feature-vg4-6-chat-panel-decisions.md), first. The **User** rows bind. Where two User rows disagree, the later one wins. The later User rows bring back the tabs, so the panel has tabs. The User row of the plan's review adds the one Core change of the second phase.

## Before You Start

### Read These

1. `AGENTS.md` and every rule in `.cursor/rules/`. Rules 04 (orienting comments: every type and member gets Purpose, When to use, Expected outcome, Exceptions, as the existing code does), 09 (600 lines desirable, 1000 hard), 10 (at most 6 parameters), 11 (no commits unless the run allows one), 12 (no plan labels in code, docs or commits), 13, 14 and 17 apply to every phase.
2. `doc/ux-specification.md`: The Interface Matches the Reference, the Chrome table (the chat panel row), Decisions (Messages, Knocked-out humans), Knocked Out, and Match Over.
3. `doc/commander-messages.md`: What a Message Is, Delivery, Who May Write, What a Human Sees, and The Message Window.
4. The reference's chat panel document and code at tag `v3.10.3`. Read files at the tag with `git -C ../agent-wars-public show v3.10.3:<path>`, never from the working tree:
   - `doc/ux/chat-panel.md`, which is the layout and behaviour to copy except for the tab row.
   - `static/chatChrome.css`, for sizes and colors.
   - `src/shared/chatPanelState.ts` and its `.test.ts`, `src/shared/sideMessageView.ts` and its `.test.ts`, and `src/shared/chatPanelSize.ts` and its `.test.ts`.
   - `src/renderer/chat/chatPanel.ts` and `src/renderer/chat/chatPanelResize.ts`.
   - `doc/ux/control-tooltips.md`, the lines that start with "Chat panel".
5. For the result screen: the reference's `doc/ux/new-game-dialog.md` (the game-over parts), and `src/shared/standings.ts` with `src/shared/standings.test.ts`.
6. The port code that this plan builds on:
   - `AgentWars.Godot/Play/MatchMessages.cs`. It is the pattern for a class in `Play` that owns a chrome control, takes updates and is processed each frame.
   - `AgentWars.Godot/Play/PlayedMatch.cs`, `AgentWars.Godot/Play/MatchSession.cs` and `AgentWars.Godot/Play/GameClient.cs`.
   - `AgentWars.Godot/Chrome/SelectionPanel.cs`, for the grip, the 150 ms slide and the clamped drag; `ResizeGrip.cs`; `SeatBadge.cs`; `SpeechText.cs`; `MapToast.cs`; and `MessageWindow.cs`.
   - `AgentWars.Godot/Chrome/LobbyScreen.cs`, `LobbyParts.cs`, `EndDialogLayer.cs`, `MatchOverDialog.cs` and `MatchOverLine.cs`.
   - `AgentWars.Presentation/Panels/EndDialogs.cs`, `AgentWars.Presentation/Messages/SideCodeText.cs` and `AgentWars.Presentation/Board/SideNames.cs`.
   - `AgentWars.Core/Views/SeatDiplomacy.cs`, `AgentWars.Core/Diplomacy/MessageDraft.cs`, `AgentWars.Core/Replies/SideMessageText.cs` (`Clean`) and `AgentWars.Core/Bonuses/GameDateLabel.cs`.
   - `AgentWars.Host/Clients/SeatClient.cs` (`StageMessageAsync`, `CancelMessageAsync`), `AgentWars.Host/Sessions/MessageRequests.cs` and `AgentWars.Host/Protocol/MessageLine.cs`.

### What Already Exists, and Must Not Be Rebuilt

- **The host side is done.**
  - `SeatClient.StageMessageAsync(turn, to, text)` and `CancelMessageAsync(turn, to)` exist, where a null `to` means Public.
  - The host answers an accepted stage or cancel with a new view for that seat alone. A refused one gets a `RequestRefused` with the texts of `commander-messages.md`, Who May Write, or "Withdraw your Ready before you write." or "That is not the current turn.".
  - `PlayedMatch.ReadUpdates` already shows every `RequestRefused` on the map toast.
- **What the view holds.** `MatchView.Diplomacy` (`SeatDiplomacy`) carries `CanWritePublic`, `Recipients` (the seats this seat may write to now, in seat order) and `Drafts` (this seat's own unsent drafts). An observer's view has `SeatDiplomacy.None`.
- **Lines arrive apart from the view.** They come as `MessagesArrived(IsRestart, Messages)`, with `MessageLine(From, To, Text, TurnNumber)` in delivery order and a null `To` for Public. A restart carries the whole history again and replaces what the client holds. The host has already filtered the lines, so the client shows everything it gets and filters nothing.
- **The message window and the Reports tab** already show the commanders' words. Leave them alone. `MatchMessages.Take` drops Public lines on purpose, because the window shows only the commanders' words.
- **`EndDialogs.MatchOver`** already writes the heading ("You placed 2nd of 4.", "{Winner} wins.", "No side won."), and the replay's result panel uses it too. Reuse it and don't change its wording.

### Do Not Touch

- The selection ring, `MapDrawOrder` and the map's ring drawing. Another branch changes them.
- `AgentWars.Host` and `AgentWars.Core`, except where a phase says so. The second phase makes the one Core change the user approved: `MatchViewProjection` fills `CityCounts` once the match has ended. No phase needs a host change. If you think another one is needed, stop and report it as a question.
- The preview's "coming soon" list and the Known Issues list in `doc/devleopment-plan-godot-v2.md`. The release packaging branch edits them.
- The reference clone. It is read-only.

### Files Near Their Size Limit

| File | Lines now | What to do |
|---|---|---|
| `AgentWars.Godot/Play/MatchChrome.cs` | 595 | Add nothing to it. The chat's host class adds the panel to the chrome itself, as `MatchMessages` does |
| `AgentWars.Godot/Chrome/LobbyScreen.cs` | 583 | Build the Result section in a new control. If the file still passes 600 lines, move the footer's building into `LobbyParts` |
| `AgentWars.Godot/Play/GameClient.cs` | 583 | If it passes 600 lines, move the methods that open the new-game screen over a match into a new class in `Play` |

Check with `wc -l` after each phase.

### Commands

Run from the repository root in PowerShell, starting with the first line:

```powershell
$env:GODOT_PATH = [Environment]::GetEnvironmentVariable('GODOT_PATH', 'User')
dotnet build
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Chat"
```

`dotnet build` must finish with no warnings, because warnings are errors here. Each phase lists its own targeted tests. Run no full suite, no load check and no smoke test in these phases: the final review stage runs every suite and the Godot load check.

---

## Design

This section settles what the plan left open. The decisions log records each choice.

### The Tabs

The user's decision, which the specification and the dev plan both state, is that tabs replace the reference's recipient drop-down. Everything else follows the reference's `chat-panel.md`.

- **Which tabs.** For a player:
  - **Public** comes first. It shows when the view's `CanWritePublic` is true, or when the history already holds a Public line, so the lines stay readable after the other humans have gone.
  - Then one tab for every other seat of the view, human or AI, in seat order, including seats that are out, so their history stays readable.

  An observer gets one tab for each seat. The same Public rule applies to it: `MessageVisibility.CanRead` gives every reader the Public lines, watchers included, so an observer whose history holds a Public line (for example after two humans went out) has a Public tab first. Its `CanWritePublic` is always false.
- **What a tab holds.** The Public tab holds the lines with a null `To`. A seat's tab holds every line that the seat wrote or received, other than Public lines. A line between two AI sides is in both of their tabs, as the user decided.
- **Unread counts.** A tab's count is the number of lines in it that arrived after it was last read, not counting lines the viewer wrote.
  - A tab is read while it is the chosen tab and the panel is unfolded. Unfolding the panel, or choosing a tab while unfolded, clears that tab's count.
  - A line between two AI sides counts in both tabs.
  - A restart of the feed counts nothing as unread: it is history the client already had, or a whole history after a reconnect.
- **The chosen tab is the recipient.** The first tab is chosen at first. A choice holds while its tab exists, and otherwise the first tab is chosen, as the reference's `nextRecipientSeatId` does.
  - A tab is writable when the viewer can send and the tab is Public with `CanWritePublic`, or the tab's seat is in `Recipients`.
  - On a tab that is not writable, the field and the send button are disabled, and the field's placeholder reads "That side is no longer in the match.", the host's own text.
- **The tab row** sits at the top of the panel in both states. It wraps onto a second line when the tabs do not fit, so that no tab and no count is ever hidden. Each tab shows the seat's numbered flag (`SeatBadge`) and name, or "Public", and a count chip when its count is above zero.

### The Panel

Copy the reference's `chat-panel.md` and `chatChrome.css`, with these changes:

- **Folded:** the tab row, the staged lines when there are any, then the bar. **Unfolded:** the tab row, the chosen tab's history, the staged lines, then the bar. The app opens folded.
- **The bar** is 50 px high: the expand chevron (32 px wide, with a divider), the field, and the send arrow (32 px). There is no recipient drop-down.
  - The field's placeholder names the chosen tab: "Write to {name}", or "Write to Public" on the Public tab.
  - While the viewer cannot send at all, as for an observer, a knocked-out player or a player with nobody to write to, the bar shows the chevron and the title "Messages". The field, the send button and the staged lines are hidden then, as in the reference.
- **The staged lines** are every draft of the view, whatever the tab: the drafts to writable tabs first, in tab order (Public first, then seat order), then any draft whose tab is not writable, in seat order. This is `stagedMessagesInSeatOrder`, where a draft to a side that has left the match is last.
  - Each row reads "{flag} {viewer's name} → {flag} {recipient's name}: {text}", where Public has no flag. The text is cut with an ellipsis, and the row's tip holds the full line.
  - Each row ends with Edit (a pencil) and × (cancel).
  - Above the rows, a muted caption reads "Sent when the turn resolves.", the wording of the specification.
- **The history** groups the chosen tab's lines by turn, oldest at the top, under "Turn N" headings.
  - Within a turn the lines go by sender seat number, then recipient seat number with Public last, then delivery order. This is `groupSideMessagesByTurn`, with the delivery order in place of the message id, because the port's lines have no id.
  - A row reads "{flag} {sender} → {flag} {recipient}: {text}". The viewer's own rows are semibold.
  - Side codes in the text become names (`SideCodeText.Replace`), and a changed row has its original text as a tip.
  - An empty tab reads "No messages yet."
  - The history keeps its scroll place unless it was within 8 px of the bottom, or the panel has just unfolded, or a different tab has just been chosen. In those cases it scrolls to the latest line.
- **Names** come from `SideNames.Of(map, seat)`, the same names as the top bar. The viewer is named by its own name, not "You", as in the reference's chat.
- **The size and place.** Its right edge is 12 px in from the console's left edge (the map's right edge), and its bottom edge 12 px in from the map's bottom edge. The history is at most half the map's height, rounded down.
  - **The width at first** is the reference's message band width with no tab row (`toastBandSpan` and `messageToastBandWidth` in `mapChromePlacement.ts`, used by `chatPanelPlacement`). The free space is the map's width less 12 px past the minimap panel's right edge and 12 px at the map's right edge. When that space is under 280 px, it runs from 12 px in at the map's left edge instead. The width is the smaller of that space and a third of the map's width, and never more than the map's width less 24 px. This default is not clamped to 280 to 640 px, as in the reference. The reference also starts the space past the terrain legend while it is open beside the minimap. The port ignores the legend here, so the panel does not change width when the legend opens, and the chat document lists that under Known Deviations.
  - **The grip,** at the top-left corner, resizes the panel within the reference's `clampChatPanelSize` limits: 280 to 640 px wide, and 140 px up to the map's height minus 24 px (140 px when the map is shorter). The bottom-right corner stays put.
    - A dragged width replaces the band width, in both states. A drag on the folded panel changes the width only.
    - A dragged height applies while the panel is unfolded and replaces the half-the-map limit. The history then fills the panel above the staged lines and the bar. When the staged lines do not fit, they scroll, so the bar stays in the panel.
    - A press on the grip during the slide does nothing.
  - The size lasts while the client runs, also while the panel is hidden or folded, and is not saved.
  - Folding and unfolding slide the height over 150 ms, as the selection panel does.
- **Draw order.** The panel lies over the minimap and the map scale, and under the top bar, the console, the selection panel, the toast and the popups, as the reference's z-indexes put it (above the minimap's 6050, under the selection panel's 6200). Add it to the chrome at `chrome.ScaleBar.GetIndex() + 1`, which is that place in `MatchChrome`'s children, so `MatchChrome` needs no change.
- **Visibility** follows the reference's `chatPanelShouldShow`. The panel shows only while a match is on screen and all of these hold:
  - no playback runs and the map toast is hidden;
  - "Start the next turn when every commander is ready" is unticked;
  - the result screen and the knocked-out dialog are not showing;
  - messaging is available, which means the match's `Diplomacy.AiMessages` is on or a human seat is still active.

  An observer has it read-only, as the reference's does. "Messaging is available" reads `view.Settings.Diplomacy.AiMessages`, and whether any human seat of `view.Seats` has no `Knockout`.

  When the panel hides while its field has the focus, the field gives up the focus (`ReleaseFocus`), as the reference's `syncChatPanelVisibility` blurs it, so map keys work again.
- **Input.**
  - Enter in the field stages the text, and Shift+Enter starts a new line. The send button stages too, and it is disabled while the field holds only whitespace.
  - Edit chooses that draft's tab, copies its text into the field with the caret at the end, and cancels the draft. × cancels the draft.
  - Clicks, drags and the wheel on the panel never reach the map. Map keys do nothing while the field has the focus. Entering the panel hides the hex tooltip.
- **While this seat is Ready,** staging, Edit and × are disabled, and their tip reads "Withdraw your Ready before you write.", because the host would refuse them. The field stays editable, so the text the player is typing is kept.
- **A refusal** shows on the map toast, which hides the panel until the toast closes, as in the reference. The typed text stays.
- **A successful stage** clears the field if it still holds the staged text. The client knows the stage succeeded when a view arrives whose drafts hold a draft to that recipient whose text equals `SideMessageText.Clean(sent, HumanDrafts.MaxChars)`.
- **Text safety.** Message text is shown with plain `Label` text or `RichTextLabel.AddText`, and never parsed as BBCode. `SpeechText` already does this, so reuse its approach.

### The Simple Results Screen

The user chose the heading, the date line and the result line now. The seat rows and "Model cost this match" come with the full screen of G4.3.

- **No dialog.** When a finished match's last view has been shown, the client opens the new-game screen over the finished match, in a new "result" state, in place of `MatchOverDialog`:
  - The header's message is the heading of `EndDialogs.MatchOver`, as plain text.
  - There is no close button, and Escape does nothing.
  - The body's first section is **RESULT**, above MAP. It holds the date line "Turn {N} · {date}" (just "Turn {N}" when there is no date), then the result line.
  - The footer button reads **New game** and starts a match with the screen's choices. A finished match is already replaced without the question.
- **The result line** follows `resultLine` in `standings.ts`:
  - Last side standing: "{Winner} is the last side standing. It knocked out {Side} on turn {N}.", naming the side it knocked out last. The second sentence is left out when the winner knocked out no side.
  - Turn limit: "{Winner} holds the most city hexes at the end of turn {N}."
  - Mutual wipe: "{Winner} holds the most city hexes."
  - Ended by the human: "You ended the match on turn {N}."
  - Shared first place under the turn limit or a mutual wipe: "{A} and {B} share first place with {n} city hexes each.", and with three or more names, "{A}, {B}, and {C} …".
  - Anything else gives an empty line, and then the line is not shown.

  The checks go in the reference's order: a shared first place under the turn limit or a mutual wipe first, then the match the human ended, then an empty line when first place is not one seat, then the mutual wipe, the turn limit and last side standing.

  First place is the seats with `Place == 1`, in seat order, and city hexes come from `MatchView.CityCounts`, which a finished match's view always holds after the second phase. Copy the reference's wording for one city hex: "1 city hex", otherwise "{n} city hexes" (`cityHexPhrase`).
- **Flags in the result line.** Each name in the line gets its numbered flag, by the user's rule that a flag goes with every name. Build the line as runs of text and seat names.
- **The chime** still plays once when the result first shows (`MatchChrome.ViewShown`).
- **Opening New game** from that screen, or Leave, frees the finished match as `ReturnToLobby` does today. Opening the new-game screen for a new match never shows an old Result.
- **A match that ends while the new-game screen is open over it** (opened from the game menu's New game…) switches that screen to the result state without opening it again: the close control goes, the message becomes the heading, RESULT appears above MAP, the body scrolls to the top, and the player's choices on the screen are kept. This is the reference's rule ("If the match ends while the screen is open, the close control goes and the message becomes the result", `new-game-dialog.md`).
- `MatchOverDialog` goes. `MatchOverLine` stays, because `ReplayResultPanel` uses it.

---

## Phase 1: The Chat's Presentation Model

**Goal:** Pure C# in `AgentWars.Presentation/Chat` that decides everything the panel shows. It has no Godot reference.

**New files** (one type per file, each with full orienting comments):

| Type | What it is |
|---|---|
| `ChatMessage` | Record `(SeatId From, SeatId? To, string Text, int TurnNumber)`, the Presentation copy of the host's `MessageLine`. `AgentWars.Presentation` references only `AgentWars.Core`, so it cannot see `MessageLine`. `MatchChat` converts each line, as `MatchMessages` converts to `SpokenMessage` |
| `ChatLine` | Record `(int Order, ChatMessage Message)`. `Order` is the delivery position |
| `ChatThread` | Immutable store. `Empty`, `Lines`, and `Take(bool isRestart, IEnumerable<ChatMessage> messages)`, which returns `(ChatThread Thread, ImmutableArray<ChatLine> Added)`. A restart replaces every line and returns no added lines. Otherwise it appends, numbering `Order` on from the last |
| `ChatTabKey` | Record struct holding `SeatId? Seat`, with a static `Public` (`Seat == null`) |
| `ChatSides` | Record: `SeatId? Viewer`, `ImmutableArray<ChatSide> Seats` (seat order, each a `SeatId` and its name), `bool CanWritePublic`, `ImmutableArray<SeatId> Recipients`. A static `From(GameMap map, MatchView view, SeatId? viewer)` builds it with `SideNames.Of` |
| `ChatSide` | Record `(SeatId Seat, string Name)` |
| `ChatTab` | Record `(ChatTabKey Key, string Label, int? SeatNumber, int Unread, bool Writable)` |
| `ChatRow` | Record holding the sender's seat and name, the recipient's seat (or null) and name, the shown text, the original text, and `IsOwn`. Use `required init` properties, because there are more than six |
| `ChatTurnGroup` | Record `(int TurnNumber, string Heading, ImmutableArray<ChatRow> Rows)` |
| `ChatStagedRow` | Record holding the tab key, the viewer's seat and name, the recipient's seat (or null) and name, the shown text, and the full line for the tip |
| `ChatPanelState` | The immutable state of the panel: the chosen tab, whether it is unfolded, the unread counts by tab, and the thread. Its methods each return a new state: `WithSides`, `Take`, `Choose`, `SetUnfolded`. It also answers `Tabs()`, `History()`, `Staged(ImmutableArray<MessageDraft>)`, `CanSend` and `ChosenWritable`, and `Content(ImmutableArray<MessageDraft> drafts, bool isReady)` |
| `ChatPanelContent` | What the control draws, so its `Show` takes one argument (rule 10): the tabs, the history, the staged rows, whether the viewer can send, whether the chosen tab is writable, whether the seat is Ready, and the placeholder. Use `required init` properties, because there are seven |
| `ChatVisibility` | `ShouldShow(ChatVisibilityInput)` and `MessagingAvailable(bool aiMessages, bool humanSeatActive)`, ported from `chatPanelShouldShow` and `chatMessagingAvailable` |
| `ChatVisibilityInput` | Record of the conditions: match on screen, playback, toast, auto-advance, result or knocked-out dialog showing, and messaging available. Use `required init` properties |
| `ChatPanelSize` | `Clamp(float width, float height, float mapHeight)`, plus the limits as constants, ported from `chatPanelSize.ts` with the reference's rounding: `Math.Round(x, MidpointRounding.AwayFromZero)` matches JavaScript for these positive sizes. Also `BandWidth(float mapWidth, float minimapRight)`, ported from `toastBandSpan` and `messageToastBandWidth` with no tab row, and `MaxHistoryHeight(float mapHeight)`, half the map rounded down, from `chatPanelPlacement` |
| `ChatTexts` | Constants and helpers: "Messages", "No messages yet.", "→", "Public", "Sent when the turn resolves.", "Withdraw your Ready before you write.", "That side is no longer in the match.", `Placeholder(string tabName)` giving "Write to {name}", and `CanStage(string text)` (true when the text holds a non-whitespace character) |
| `ChatDraftEcho` | `Holds(ImmutableArray<MessageDraft> drafts, SeatId? to, string sent)`: true when a draft to `to` has the text `SideMessageText.Clean(sent, HumanDrafts.MaxChars)` |

You may merge small records into fewer files if the naming rule (rule 14 and `doc/naming-conventions.md`) allows it. Every rule in the Design section above lives here, not in Godot code.

**Rules to get right:**

- History order inside a turn: sender seat number, recipient seat number (Public sorts after every seat), then `Order`. Turns go oldest first.
- Tab order: Public (when shown) and then the seats by number, without the viewer.
- `Writable` and `CanSend` follow the Design section. `CanSend` is false for an observer (`Viewer` null), and when the viewer has no recipients and no Public.
- Unread counting follows the Design section exactly, including the line between two AI sides that counts in both tabs and the restart that counts nothing.
- Side code replacement uses `SideCodeText.Names` and `SideCodeText.Replace`, as `MatchMessages` does.

**Tests** go in `AgentWars.Presentation.Tests/Chat/`, one file per type that has behaviour. Port the reference's tests where they test behaviour: `chatPanelState.test.ts` (staged order, keeping a chosen recipient, blank text, visibility, an observer with AI-to-AI messages off), `sideMessageView.test.ts` (grouping and order), `chatPanelSize.test.ts`, and the band width cases of `mapChromePlacement.test.ts` (`toastBandSpan`, `messageToastBandWidth` and `chatPanelPlacement`). Add these:

- **Two humans and two AI sides.** The first human sees Public first, then the other seats. The Public tab shows Public lines, the other human's tab shows only the lines between the two of them, and an AI tab shows that AI's lines with the viewer and with the other AI.
- A line between two AI sides raises the count of both their tabs. Choosing one tab while unfolded clears only that tab.
- A restart adds no unread count and replaces the history.
- The viewer's own lines never count, and are marked `IsOwn`.
- A knocked-out player with `Recipients` holding only humans gets writable human tabs and AI tabs that are not writable.
- An observer gets a tab per seat and `CanSend` false. It has no Public tab while its history holds no Public line, and a Public tab first once it does.
- A draft to a seat that is no longer in `Recipients` is staged last.
- The chosen tab falls back to the first tab when its seat's tab disappears, and when Public goes away and there are no Public lines.
- `ChatDraftEcho` matches cleaned text, so "  hi  " is matched by the draft "hi", and refuses a draft to a different recipient.

Follow rule 03: happy paths and the essential failures, and no tests of records or accessors.

**Verify:**

```powershell
dotnet build
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Chat"
```

**Commit subject:** "Add the chat panel's model of tabs, history, drafts and visibility".

---

## Phase 2: The Result Text

**Goal:** Pure C# that writes the Result section, and the city-hex counts it needs in every finished match.

**First, the Core change the user approved.** `MatchViewProjection.CityCounts` in `AgentWars.Core/Views` returns null in a match with no turn limit. A mutual wipe in such a match still ranks the sides by city hexes (`EndOfTurnRules.Decide`), so a shared first place needs the number.

- Make it also fill the counts when `state.Phase == MatchPhase.Ended`. Update its orienting comment and the `CityCounts` parameter comment of `MatchView`.
- Leave `SnapshotViews` (the Electron replay) alone. Its result panel does not use the counts.
- **Guard the top bar.** `TopBarReadouts.Create` shows Cities in place of Enemy homes whenever `view.CityCounts` is set. Make it test `view.Settings.Victory.TurnLimit is not null` as well, so a finished match without a limit keeps Enemy homes. No other code reads `CityCounts` (check with a search first).
- **Tests.** In `AgentWars.Core.Tests/Views/MatchViewProjectionTests.cs`, rename `CityCountsAppearOnlyWithATurnLimit` to say what it now checks, and add a case: an ended match with no turn limit has one count for each seat. In the top bar's tests (`PanelModelTests` or `GameMenuAndReadoutTipsTests`, whichever already covers the readouts), add a finished match without a limit that still shows Enemy homes.
- **Documents.** `doc/multiplayer-v1.md`, the Public line of what every seat may know ("in a match with a turn limit, each side's count of city hexes"), gets "and in every match once it has ended".

**New:** `AgentWars.Presentation/Panels/MatchResultText.cs` (a record: `string Heading`, `string DateLine`, `ImmutableArray<ResultRun> Line`), `ResultRun.cs` (a record of `string Text` and `SeatId? Seat`, where a run with a seat is drawn as the flag and the name) and `MatchResults.cs`. `MatchResults.Build(GameMap map, MatchView view, SeatId? viewer)` returns a `MatchResultText`:

- `Heading` comes from `EndDialogs.MatchOver(map, view, viewer).Heading`.
- `DateLine` is "Turn {N} · {date}", with the date from `GameDateLabel.ForTurn(map.Profile.Id, view.TurnNumber, view.Settings.Bonuses.StartMonth)`. Check that method's signature, and that `Bonuses.StartMonth` is the right path. If there is no date, the line is "Turn {N}".
- `Line` follows the Design section's result line. It throws `ArgumentNullException` for a null map or view, and returns an empty `Line` when the view has no result.

Use `CultureInfo.InvariantCulture` and ordinal comparisons.

**Tests:** `AgentWars.Presentation.Tests/Panels/MatchResultsTests.cs`. Port the result-line and date-line cases of `standings.test.ts`: two and three sides sharing first, one winner of a mutual wipe, a watched match, the match the human ended, and a nickname in place of the home name. Leave out the rows, the cost and the doctrine, which wait for G4.3. Add these:

- Last side standing with no victim.
- The victim chosen by the latest turn, then by seat order.
- The date line without a date.

Build the views the same way `EndDialogsTests` does.

**Verify:**

```powershell
dotnet build
dotnet test AgentWars.Core.Tests --filter "FullyQualifiedName~MatchViewProjection"
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~MatchResults|FullyQualifiedName~EndDialogs|FullyQualifiedName~PanelModel|FullyQualifiedName~ReadoutTips|FullyQualifiedName~ReplayReadouts"
```

**Commit subject:** "Give every finished match its city-hex counts, and write the result section's date and result lines".

---

## Phase 3: The Chat Panel Control

**Goal:** A Godot control that draws a `ChatPanelState` and raises events. It holds no rules: every decision comes from the model of the first phase.

**New:**

- `AgentWars.Godot/Chrome/ChatPanel.cs`, the frame: the grip, the tab row, the history, the staged rows and the bar. It also owns the fold and unfold, the slide and the resize. Its events are `TabChosen(ChatTabKey)`, `UnfoldToggled(bool)`, `StageRequested(string text)`, `EditRequested(ChatTabKey)`, `CancelRequested(ChatTabKey)` and `Resized`. Its methods are `Show(ChatPanelContent content)`, `ClearFieldIf(string sent)`, `SetFieldText(string)`, `Place(float rightEdge, Vector2 area, float minimapRight)` (the default width from `ChatPanelSize.BandWidth` unless the player dragged one, the history's limit from `ChatPanelSize.MaxHistoryHeight`) and `Unfolded`. When it is hidden while its field has the focus, it releases the focus.
- `AgentWars.Godot/Chrome/ChatHistoryView.cs`, which draws the turn groups and keeps the scroll place, and `ChatTabRow.cs` (an `HFlowContainer` of tab buttons with a `SeatBadge` and a count chip). Split further if a file passes 600 lines.

**Details:**

- **Widgets.** The field is a `TextEdit` with word wrap, 38 px high, which scrolls inside when its text is longer. Enter without Shift calls `StageRequested`. Shift+Enter inserts a new line. Cut the text to 280 characters as it is typed, as the reference's `maxlength` does.
- **Look.** Take the colors from `ChromeTheme` (the chrome background, border, divider, muted and raised colors), the 6 px radius, the 13 px text and the 12 px turn headings from `chatChrome.css`. Use the field and button look of the selection panel. The grip mirrors the selection panel's (`ResizeGrip`), with the `nwse` cursor.
- **Rows.** Draw history and staged rows with `SeatBadge` for flags and plain text, as `SpeechBody` does. Never use BBCode for message text.
- **Input.** Set `MouseFilter` to Stop on the panel, so nothing passes to the map.
- **Tips.** Add `ControlTipKind` values and texts in `AgentWars.Presentation/Tooltips` for the chevron (both states), each tab, the field, send, Edit, × and the grip. Take the reference's chat tips from `control-tooltips.md` and change "It is sent when you press Ready." to "It is sent when the turn resolves.". The tab tip is "Show the messages of this side, and write to it.", and the Public tab's is "Public reaches every human. AI commanders never see it.". The disabled controls of a Ready seat show `ChatTexts` "Withdraw your Ready before you write.". Use the same mechanism the selection panel uses (`SetTip`).
- **No session or match code** goes in this control.

**Verify:**

```powershell
dotnet build
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Tooltips|FullyQualifiedName~Chat"
```

Only run the Tooltips filter if that folder has tests that enumerate the tip kinds.

**Commit subject:** "Add the chat panel's control with tabs, history, staged lines and the message bar".

---

## Phase 4: The Chat in a Played Match, and Its Documents

**Goal:** A player writes from the panel, and the line arrives when the turn resolves.

**Changes:**

1. **`MatchSession`.** Add `StageMessage(int turnNumber, SeatId? to, string text)` and `CancelMessage(int turnNumber, SeatId? to)`, sent through `_client.StageMessageAsync` and `_client.CancelMessageAsync` in the same way as `Edit`.
2. **New `AgentWars.Godot/Play/MatchChat.cs`**, built like `MatchMessages`.
   - It adds a `ChatPanel` to the chrome at `chrome.ScaleBar.GetIndex() + 1` (see Draw order in the Design section), and holds the `ChatPanelState`.
   - `Take(ClientUpdate?)` takes `MessagesArrived` only, and converts each `MessageLine` to a `ChatMessage`.
   - `OnView(map, view, viewer, seats)` sets the sides and the drafts, remembers whether the viewer's `SeatStatus.Phase` is Ready, and calls `ClearFieldIf` when `ChatDraftEcho.Holds` says the pending stage landed.
   - `Process(delta, busy)` sets visibility through `ChatVisibility.ShouldShow`, using `chrome.ReportToast.Visible`, `chrome.AutoAdvanceTicked`, `busy` and whether an end dialog or the result shows. It redraws only when something changed, and places the panel with `chrome.ConsoleLeft()`, `chrome.Size` and the minimap's right edge (`chrome.Minimap.Position.X + chrome.Minimap.Size.X`).
   - Its event handlers call the session with the turn number of the current view. Edit cancels the draft and fills the field from the draft text of the view.
3. **`PlayedMatch`.** Create `MatchChat` beside `MatchMessages`, pass every update in the `default` branch of `ReadUpdates` to both, call `OnView` in `ShowView`, call `Process` in `_Process`, and dispose of it in `_ExitTree`. Keep the file under 600 lines.
4. **Map keys.** Check that every map key (camera keys, N, T, H and Shift) does nothing while a `TextEdit` has the focus. `CameraRig` and `InspectionKey` already check for this. Check `MapInput` and `OrderInput` too, and add the same check where one is missing.
5. **Hex tooltip.** Make entering the panel hide the hex tooltip, the same way the selection panel does it. Find how in `HexTips` or `TooltipLayer`.

**Documents, in the same change:**

- **New `doc/ux/chat-panel.md`**, with the port's heading set (`ux-specification.md`, Element Documents), the Several Humans heading included. It describes the Design section's panel.
  - Known Deviations lists each difference from the reference, with its reason:
    - the tab row and unread counts in place of the drop-down (the user's decision);
    - Public (several humans);
    - "Sent when the turn resolves" and the delivery at the start of the resolution (the user's decision of December 14);
    - the disabled controls while Ready (several humans and the host's rule);
    - the history shows the host's lines, not every line (`commander-messages.md`);
    - names use the numbered flag;
    - no battle marker ` (battle)` until tactical battles (G5);
    - the default width ignores the terrain legend beside the minimap.
  - Code Entry Points name the new types.
- **`doc/ux-specification.md`:** link the Chrome row to `ux/chat-panel.md`.
- **`doc/ux/input-map.md`:** replace "The chat keys come with the chat panel" with the chat keys (Enter, Shift+Enter, and map keys ignored while the field has the focus).
- **`doc/ux/notifications-and-feedback.md`:** check that the toast and chat sentence still holds, and that "Writing is the chat panel" points to the new document.
- **`doc/commander-messages.md`, The Message Window:** replace "The client cannot write a message yet: its chat panel comes with G4.6." with a sentence that points to `ux/chat-panel.md`.
- **`doc/ux/reports-tab.md`:** "Messages between humans come with the chat panel" becomes "show in the chat panel", in both places.
- **`doc/ux/control-tooltips.md`:** add the chat tips.

**Verify:**

```powershell
dotnet build
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~Chat"
```

**Commit subject:** "Show the chat panel in a played match and send staged messages to the host".

---

## Phase 5: The Simple Results Screen, and Its Documents

**Goal:** A finished match shows the new-game screen with its Result section in place of the match-over dialog.

**Changes:**

1. **New `AgentWars.Godot/Chrome/LobbyResult.cs`.** It builds the RESULT section from a `MatchResultText`: a section title like the others, the date line muted, and the result line as an `HFlowContainer` of word labels and flag-and-name pairs. It is padded and followed by the same rule as the other sections.
2. **`LobbyScreen`.**
   - Add `ShowResult(MatchResultText? result)`, which sets a field and renders again.
   - While a result is set, the header's message is `result.Heading` and the header has no close button. RESULT is the first body section. The footer and folded button read "New game". Escape does nothing.
   - `SetOverMatch(false)` and every new open clear the result.
   - Mind the size limit (see Before You Start).
3. **`EndDialogLayer`.** Remove the match-over dialog. `Show` raises a new event `MatchOverShown` (or returns a value the caller reads) instead of opening a dialog, and it still opens it only once. Delete `MatchOverDialog.cs` and its `.uid`. Keep the knocked-out and stopped dialogs as they are. Keep the call in `PlayedMatch.ShowView` that stops the observation (`_session?.Observe(null)`) when `EndDialogs.ShowsEverySide` holds, whatever the new event does.
4. **`PlayedMatch`.** Raise `ResultReady(MatchResultText)` with `MatchResults.Build(map, view, player)` when the match is over. Keep `_resultShown` and the chime.
5. **`GameClient`.** On `ResultReady`, open the screen over the match as `OpenNewGameOverMatch` does, then call `ShowResult`. When the screen is already open over that match, only call `ShowResult` and scroll the body to the top: do not call `Reopen`, so the player's choices stay (see the Design section).
   - Start from that screen goes through `Ask` and `BeginStart`. The match is not running, so no question is asked, and `BeginStart` frees it.
   - Leave is not offered on this screen. "New game" is the way on, as in the reference.
   - The game menu's New game… over a running match opens without a result, and switches to the result only if the match ends while it is open.
6. **The chat panel** hides while the result shows. `MatchChat` reads the flag that the third change makes available.

**Documents, in the same change:**

- **`doc/ux/new-game-dialog.md`:** a result state under Availability, Information Displayed, States and Inputs and Responses. Known Deviations, under Not Built Yet: the seat rows and "Model cost this match" wait for G4.3. Add `MatchResults` and `LobbyResult` to Code Entry Points.
- **`doc/ux/modes-and-transitions.md`, Match Over:** the screen in place of the dialog, and New game in the transitions table. Remove or correct the deviation about the map behind the dialog if it no longer holds. The finished match's map still shows around the panel.
- **`doc/ux/notifications-and-feedback.md`:**
  - Dialogs lists only the knocked-out dialog.
  - Remove the deviation "The match-over dialog is a dialog of its own."
  - Correct "How these were checked".
- **`doc/ux/input-map.md`:** Escape on the result screen does nothing: item 4 of the Escape list excludes it, and "never closes the knocked-out dialog or the match-over dialog" names the result screen instead.
- **`doc/ux/selection-panel.md` (Availability) and `doc/ux/resolution-playback.md` (Availability):** change "match-over dialog" to the result screen. `selection-model.md` and `map-surface.md` do not name it, and another branch edits `map-surface.md`, so leave both alone.
- **`doc/ux/modes-and-transitions.md`, Code Entry Points:** replace `MatchOverDialog` with `LobbyResult` and `MatchResults`.
- **`doc/ux-specification.md`:** the Escape paragraph already says "match-over screen"; check that it still holds.
- **`doc/ux/replay-panel.md`:** it says "the sentence of the live match's dialog". Make it "the heading of the live match's result screen".

**Verify:**

```powershell
dotnet build
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~MatchResults|FullyQualifiedName~EndDialogs"
```

**Commit subject:** "Show the result on the new-game screen when a match ends".

---

## Phase 6: Status Lines and the Plan's Section

**Goal:** Every document says what is now built.

- **`doc/devleopment-plan-godot-v2.md`:**
  - G4.6's row in the G4 table and its section become **Built**, with the date.
  - Add "What was checked" and "What it leaves over": the rows and the cost go to G4.3, the lobby chat to G6.1, and the battle marker to G5. Keep the wording of the plan's other "Built" sections.
  - Update the Order of Work table and "What comes next".
  - Leave the user's tab decision as it stands: the panel has tabs.
- **`AGENTS.md`, `README.md` and `doc/README.md`:** replace "The Godot client shows what the commanders say, but has no chat panel for writing yet." with a sentence saying that players write from the chat panel. Add a mention of the simple results screen where the client's paragraph lists screens.
- **`doc/README.md`:** register `ux/chat-panel.md` in the index if the UX documents are listed there. Otherwise the routing table of `ux-specification.md` is enough.
- Search `doc/` for "G4.6", "chat panel", "match-over dialog" and "MatchOverDialog", and fix every sentence that is now wrong. Today they appear in `commander-messages.md`, `multiplayer-v1.md`, `ui-style-guide.md`, `game-vision-v3.md`, `README.md` and the UX documents named above. `ui-style-guide.md` and `game-vision-v3.md` already describe the panel correctly, so expect no change there.
- In the development plan, change only G4.6's row and section, the Order of Work table and "What comes next". The release packaging branch edits the preview's "coming soon" and Known Issues lists.

**Verify:** `dotnet build`, and `dotnet test AgentWars.Guardrails.Tests` if a guardrail reads the documents (look at its folder names first).

**Commit subject:** "Bring the documents up to date for the chat panel and the result screen".

---

## Left to Later Stages

- **The final review stage** runs every suite, and the Godot load check (`python tools/check_scene.py` after an `--import`), because `AgentWars.Godot` changed.
- **The try stage** plays a match with `match=western_europe sides=3` and writes to an AI side. The line must show in that side's tab after the turn resolves. It also plays to an end, or uses a small map with a short turn limit, to see the result screen. A model-led reply needs a key and the user's go-ahead, so a scripted commander is enough there.
- **Two humans** can't be tried in the client before G6.1. The model tests of the first phase cover Public and the human tabs, and `SeveralHumansTalkTests` in the host already cover delivery.
