# Changes to Build With Build-Feature

The owner builds each item with the build-feature skill, one branch and one pull request each, in the order listed. Give the skill a branch name and the item's capability text. Items are added as they come up.

## Show Only the Newest of a Run of Waiting Views

**Capability:** When several match views wait in the client's playback queue and none of them carries a turn playback, show only the newest one, so that editing the build queues of many selected hexes redraws the client once instead of once for each hex. Time an edit of 40 hexes before and after.

**Why:** The multi-hex build pop-up sends one edit for each selected hex (`BuildHost.SendAll`, `MultiBuildChange.Apply`). The host answers each edit with a full seat view, and `PlaybackRunner.Process` shows every waiting view in one loop in one frame. Each view redraws the map, the Build and Forces tabs, the reports, chat, players, commanders and charts, so 40 hexes cost 40 full redraws before the frame ends, and only the last is seen.

**Notes for the plan:**

- Skip a waiting view only when the next waiting view is of the same turn and the same viewer, neither carries a turn playback, and nothing that the skipped view alone brings would be lost: reports, births, a result or a change of phase. Keep the rule in `AgentWars.Presentation` with unit tests, and leave `PlaybackRunner` to apply it.
- A view that carries a playback still plays, and a view held for a battle (`BattleHolds`) is untouched.
- The database is not the cause. The match file already uses one exclusive connection with `synchronous=NORMAL`, and `MatchDatabase.Store` keeps only the newest state for a background writer.

## Send the Edits of Many Hexes in One Request

**Capability:** Let the client send the build queue edits of many hexes in one request, which the host checks as one, applies and answers with one seat view, so that a multi-hex build change costs the host one view and not one for each hex.

**Why:** The host builds and sends a full seat view after each edit (`SessionRequests.Handle`), and updates the save keeper's planning copy for each one, so an edit of many hexes costs as many views. This matters most on the big maps. Build it after the client fix, and only if a 40-hex edit still shows a delay worth removing.

**Notes for the plan:**

- It adds a protocol message, so the host's checks of each edit (`SeatRequests.Edit`, `EditLimits`), the planning copy (`SessionKeeper.Changed`), the scripted players and the two-process tests need it too.
- Decide what a partly refused batch does. Today a queue edit keeps the entries that fit and refuses the rest, and the seat is sent the queue it now has.
- Every request is still checked by the host, as the design rules require.

## Lay Out the Build Tab's Two Buttons in Equal Columns

**Capability:** Make the Build tab's Edit Selected and Select All buttons the same width, each centered in one of two equal columns across the tab's footer, with Select All as wide as Edit Selected.

**Notes for the plan:**

- Today the footer is an `HBoxContainer` with Edit Selected at the left, a spacer and Select All at the right (`BuildTab` constructor), each as wide as its own text.
- Size both buttons to the wider label of the two, counts included, so that the next item's counts never make them differ.
- Record the layout in `doc/ux/` for the Build tab, as a difference from the reference where it has none.

## Show the Count of Hexes on the Build Tab's Buttons

**Capability:** While Select All or Edit Selected is enabled, end its label with the number of hexes it applies to in parentheses: "Select All (30)" with 30 hexes listed, and "Edit Selected (10)" with 10 hexes selected. A disabled button keeps its plain label.

**Notes for the plan:**

- Select All counts the hexes that it would select, the cards that the filters show, and Edit Selected the hexes selected now. Take both counts from the rules that enable the buttons (`BuildTabState.CanSelectAll` and `CanEditSelected`), in `AgentWars.Presentation` with unit tests, so the label and the enabled state never disagree.
- Build it with the equal columns above, or after them, because the counts widen the labels.

## Trim the Right Edge of the Settings Match Tab and Game Options

**Capability:** In the Settings dialog's Match tab and the Game Options popover, make the space at the right edge the same as at the left, let the check box labels wrap so that the form gets taller rather than wider, and top-align every control with its label.

**Why:** The picture of the Match tab shows a wide empty margin at the right of the lists and the checks. The long check labels, such as "Reveal direct messages after the match" and "Knocked-out players can message", set the form's width.

**Notes for the plan:**

- The lists are half the width of their longest item since `FormLayoutRules.NarrowLists`, so the check rows and the dialog's minimum width now decide the width. Look at `FormColumns`, `FormColumnWork`, the 440 px minimum of the Settings dialog and the 400 px floor of `GameOptionsPopover.PopoverWidth`.
- An autowrapped label in `FormColumns` reports a bad width, which is why values are forced to one line. Wrap the check labels with `TextLines.Break` at a measured width, as the About tab does, or solve the measure first.
- The lobby reuses the Game Options popover, so check it too, and update `doc/ux/settings.md` and `doc/ux/new-game-dialog.md`.

## Send Each Hex Only the Build Entries It Can Build

**Capability:** When the multi-hex build pop-up applies a queue to many hexes, send each hex only the entries that it can build, so that a unit type that some of the hexes cannot build, such as armor, raises no "Unit type "armor" is not available for this hex." toast for the others.

**Why:** `MultiBuildModel` offers every item that any selected hex can build, labels it with how many hexes can ("3 of 10"), and already leaves the unavailable entries out of each hex's turn estimate. `MultiBuildChange.Apply` sends the whole template to every hex, though, so the host keeps the entries that fit and refuses the rest, and each refusal shows a toast.

**Notes for the plan:**

- Filter each hex's template with `BuildRules.AvailableItems`, the same list that the model and its turn estimate use, in `AgentWars.Presentation` with unit tests. A hex that can build none of the entries gets an empty queue, or no edit: decide which, and check what the reference's multi-hex build does with a type that some hexes cannot build.
- The host still checks every entry and still refuses one that a hex cannot build, so a refusal that comes back points at a real disagreement.
- Build it before or with the one-request item, because a batch that holds unavailable entries would have to decide how to refuse them.
