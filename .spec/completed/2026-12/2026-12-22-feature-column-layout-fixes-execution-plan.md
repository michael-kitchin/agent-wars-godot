# Execution Plan: Labels and Controls in Aligned Columns

This plan makes every dialog, popup and panel of the Godot client that has more than one consecutive row of labeled controls lay its labels and controls out in orderly, aligned columns:

- Each control column is wide enough for the widest item in it, and controls of the same kind in one column share one width.
- Labels are left-aligned and wrap as needed. A label's first line sits level with the text inside its control.
- When a label would wrap to more lines than its control is tall, the label column may widen and take room from the controls, down to a floor.

One tested layout model in `AgentWars.Presentation` decides every width and offset. One Godot container in `AgentWars.Godot` applies it, and each screen moves onto that container in its own phase. A `panel=` launch option then lets a later stage take a picture of each fixed dialog.

Read the decisions log first: [2026-12-22-feature-column-layout-fixes-decisions.md](2026-12-22-feature-column-layout-fixes-decisions.md). Its **User** rows bind you. The **Agent** rows are the planner's calls, and the Design section below follows them. If you depart from one, append a new Agent row that says so and why. Never edit an earlier row.

| Phase | What it delivers | Code it touches |
|---|---|---|
| 1 | The layout model and its tests | `AgentWars.Presentation/Forms`, `AgentWars.Presentation.Tests/Forms` |
| 2 | The Godot container, its text measure, and the style guide's rule | `AgentWars.Godot/Chrome/Forms`, `doc/ui-style-guide.md` |
| 3 | Settings: This computer and About | `SettingsRows`, `ThisComputerPage`, `AboutPage`, `doc/ux/settings.md` |
| 4 | Settings: the Match tab | `MatchOptionsPage`, `doc/ux/settings.md` |
| 5 | The Game Options popover | `GameOptionsPopover`, `doc/ux/new-game-dialog.md` |
| 6 | The commander popover | `CommanderPopover`, `CommanderPopoverParts`, `CommanderModelPicker`, `doc/ux/opponent-tab-commander.md` |
| 7 | The multiplayer lobby's setup column | `NetworkSetupColumn`, `doc/ux/network-lobby.md` |
| 8 | The seat dialog of a saved match | `LoadSavedDialog`, `doc/ux/save-and-load.md` |
| 9 | The `panel=` launch option: parsing and its tests | `AgentWars.Presentation/Map`, its tests |
| 10 | The `panel=` launch option: opening the dialog for `screenshot=` | `MapScreenshot`, a new opener, `SettingsDialog`, `AGENTS.md` |

Each phase ends in a state that builds with no warnings, passes its targeted checks, and can be committed on its own. Phases 3 to 8 depend on phases 1 and 2 only, and not on each other. Phase 10 depends on phase 9.

## Before You Start

### Read These

1. `AGENTS.md` and every rule in `.cursor/rules/`. These rules matter most in this plan:
   - 04: orienting comments. Every new type and member gets a summary and the remarks Purpose, When to use, Expected outcome and Exceptions, as the code around it does. `AgentWars.Guardrails.Tests` checks this.
   - 06: one shared way to build label and control columns. Do not add a seventh row builder.
   - 09: 600 lines is the target and 1000 the hard limit. `AgentWars.Godot/Play/GameClient.cs` is at 599 lines: add no line to it (see phase 10). `GameOptionsPopover.cs` is at 564: phase 5 says what to move out if it grows. `MapLaunchOptions.cs` is at 538.
   - 10: at most 6 parameters. A positional record's parameters count. Put any further members in `init` properties with defaults.
   - 11: no commits unless your run's prompt allows them.
   - 12: no plan labels (phase numbers, run numbers, decision numbers) in code, `doc/`, the decisions log or commit messages.
   - 13, 14 and `doc/naming-conventions.md` (no `Manager`, `Utils` or `Helper` suffixes), 16 for Markdown, and 17 for Godot C#.
2. The design rules in `doc/architecture-v1.md`. `AgentWars.Presentation` never references Godot, so the layout model takes measurements through an interface and never touches a node. Nothing in this plan changes a rule of the game, the protocol or a save file.
3. `doc/ux-specification.md`, **The Interface Matches the Reference**. This layout rule is the user's, and the user's decisions come before the reference. Wherever the result departs from the reference's layout, the element document records the difference under **Known Deviations**, with the reason "the user's rule for label and control columns". Each screen phase names its document.
4. `doc/ui-style-guide.md`. Phase 2 adds the rule to it.
5. The reference's grids, for comparison only: `git -C ../agent-wars-public show v3.10.3:static/newGameChrome.css`, lines 340 to 520 and 650 to 680. They use `max-content minmax(0, 1fr)` and, for two pairs per row, `max-content minmax(0, 1fr) max-content minmax(0, 1fr)`. The reference's Game Options popover is 400 px wide (`.new-game-options-popover`, line 533), with `max-width: calc(100vw - 24px)`.

### Godot APIs Checked Against GodotSharp 4.7.2

The plan review checked these signatures in `~/.nuget/packages/godotsharp/4.7.2/lib/net8.0/GodotSharp.xml`. They exist as written below:

- `Font.GetStringSize(string text, HorizontalAlignment alignment, float width, int fontSize, ...)` and `Font.GetHeight(int fontSize)`.
- `TextParagraph`: `Clear()`, `AddString(string text, Font font, int fontSize, ...)`, the properties `Width` and `BreakFlags`, and `GetLineCount()`.
- `TextServer.LineBreakFlag`: `Mandatory`, `WordBound`, `Adaptive`, `TrimEdgeSpaces`, `TrimStartEdgeSpaces`, `TrimEndEdgeSpaces`. `Label.AutowrapTrimFlags` exists, and `Label.LabelSettings` exists but no label in this project uses it.
- `Control`: `GetThemeFont`, `GetThemeFontSize`, `GetThemeConstant`, `GetThemeIcon`, `GetThemeStylebox`, `GetMinimumSize()` (the control's own minimum, without `CustomMinimumSize`), `GetCombinedMinimumSize()`, `UpdateMinimumSize()`, the override `_GetMinimumSize()`, and `GetViewportRect()`.
- `Container`: `FitChildInRect(Control, Rect2)`, `QueueSort()`, and `NotificationSortChildren`.
- `StyleBox.GetMinimumSize()` and `GetContentMargin(Side)`, `OptionButton.GetItemText(int)`, and `Node.FindChildren(string pattern, string type, bool recursive, bool owned)`.

Two traps the review found:

- The chrome's fonts come from the theme on the `InterfaceRoot` control (`GameClient.cs`, `ChromeTheme.Build()`). A node that is not under it, or not yet in the tree, measures with Godot's default font. Measure only inside the tree, and put every dialog under `InterfaceRoot`.
- `Node.FindChildren`'s type argument matches engine classes only, so it never matches a C# class such as `SettingsDialog`. Find by name pattern and filter with `is`.

### What Already Exists

These are the six row builders that this plan replaces, one per screen phase. Read the one your phase names before you change it:

| Builder | File | What is wrong today |
|---|---|---|
| `SettingsRows.AddRow` | `Chrome/SettingsRows.cs` | The label fills the row and never wraps, and the controls are pushed to the right edge at three different widths |
| The Victory, Rules and Agreements grids, and `NicknameRow` | `Chrome/GameOptionsPopover.cs` | Three separate 4-column grids, so the columns differ from section to section. Lists clip their text |
| `Part` | `Chrome/MatchOptionsPage.cs` | One 4-column grid per section, so the columns differ from section to section |
| `Fields`, `Choices` and `DoctrineRow`, with `CommanderPopoverParts.Pair` and `FieldLabel` | `Chrome/CommanderPopover.cs`, `Chrome/CommanderPopoverParts.cs` | Right-aligned 70 px labels in a grid, with two more lines of pairs that do not line up with it |
| `Row`, `OptionRow`, `TextRow` and `ValueLabel` | `Chrome/NetworkSetupColumn.cs` | Labels do not wrap. Controls vary in width, and values are right-aligned |
| The loop in `ShowRows` | `Chrome/LoadSavedDialog.cs` | A fixed 220 px label that does not wrap, beside a 170 px list |

These already exist and are reused, not rebuilt: `OptionPick<T>`, `NetworkFields.Light`, `NetworkFields.Caps`, `NetworkFields.NewTag`, `SettingsRows.Heading`, `CommanderPopoverParts.Field`, `CommanderPopoverParts.Note`, `LobbyParts.Rule`, `SeatBadge`, `ChromeTheme` and `ChromeColors`.

### Out of Scope

Leave these alone. The decisions log says why:

- **Tables** whose rows already line up in columns: the Tactical Battles list (`BattleListDialog`), the lobby's seat table (`NetworkSeatTable`, `NetworkLobbyRows`), the new-game screen's side rows (`LobbySideRow`), the Transport tab, and the Load game panel's list.
- **Grids and rows with no label column**: the Commanders tab's Tool groups grid (`ToolGroupsView`), whose toggles carry their own text in a grid that already lines up as the reference's does, and the queue rows of Build and Multi-build (`BuildPopup`, `MultiBuildPopup`), which have no labels.
- **Single rows**: Game size and Starting month (`LobbyForces`), the type and count rows of Hire and Build (`HirePanel`, `BuildPopupParts`), the chart blocks' header lists (`ChartTimelines`, `ChartsDialog`), Show reports from (`ReportsTab`), View as, the region row (`LobbyMapTabs`), and Observe only.
- **Forms with the caption above each field** stay stacked, by the user's decision: the Join screen, and Port and Password in Open to players.
- **Buttons only**: the Players tab's host controls and card actions (`PlayersTab`), and the choices of the drop dialog (`DropDialog`).
- **The other branch's areas**: the game menu's How to play and the top bar's Help belong to the export and release branch. Do not touch them. In `AGENTS.md`, add only the `panel` row of the **Running the Map** table and leave the status lines alone.

### Commands

Run these from the repository root in PowerShell:

```powershell
$env:GODOT_PATH = [Environment]::GetEnvironmentVariable('GODOT_PATH', 'User')
dotnet build
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~<name>"
dotnet test AgentWars.Guardrails.Tests
python tools/check_scene.py
```

- `dotnet build` builds the whole solution, the Godot project included, and must end with no warnings, because warnings are errors here. Confirm that it succeeded before you trust a test command.
- Each phase names its targeted checks. Run no full suite, no `TwoProcess` test, no baseline and no smoke test, and do not start the client with `screenshot=` in phases 1 to 10. The later review stages do that (see **How a Later Stage Proves the Layout**).
- Run `python tools/check_scene.py` in every phase that changes `AgentWars.Godot`. It sets scratch user folders by itself. It reads Godot's output, so a script error fails it even though Godot exits with 0. If Godot is not installed, say so in your report and do not call the check passed.
- `AgentWars.Guardrails.Tests` checks names, comments, text files and notices. It is fast. Run it in every phase that adds or changes a type.
- Tests that already fail on main are listed in `.spec/known-test-failures.md`.
- Keep each file's line endings. The C# files here use CRLF. A new C# file uses CRLF like its neighbours. Markdown in `doc/` and `.spec/` uses LF.

### Tests That Last

A check machine can be much slower than this one and can pause for seconds. No test may depend on a short time limit, a fixed wait, the order tests run in, a fixed port or another test's leftovers. The layout model is pure arithmetic, so its tests need none of these. Compare strings with `StringComparison.Ordinal`, and compare floats with a tolerance of 0.01.

---

## Design

### Words

- **Form**: one block of label and control rows that shares its column widths. One dialog usually holds one form, with its section titles as full-width rows inside it, so that the columns line up across all its sections.
- **Pair**: one label and its control. A form puts one or two pairs on each row (`PairsPerRow`). The pairs at the same position in their rows make up a **pair column**, and each pair column has its own widths.
- **Kind** (`FieldKind`): what the control is, for the User row that says controls of the same kind in one column share one width. The kinds are `List` (a drop-down), `Text` (a line field), `Check` (a bare check box with its label in the label column), `Slider`, `Button`, `Value` (read-only text) and `Other` (a composite, such as a slider with its percentage).
- **Self-labelled check**: a check box that carries its own text, such as Fog of war. By the User row it has no label in the label column. It takes a whole row, even in a form with two pairs per row, and starts at the first pair column's `ControlX`. It may run on to the form's right edge, and widens the form only when it runs past it. The port already stacks these checks one per line, so this adds no height.
- **Note row**: a muted, wrapping line under a field, such as the API key's note, the model list's status or the doctrine's description. Like a self-labelled check it takes a whole row from the first pair column's `ControlX` to the form's right edge. It wraps to that width, counts only while it is `Visible`, and never widens the form.
- **Lead** and **tag**: optional narrow columns before and after the label. The seat dialog puts its seat badge in the lead, and the lobby puts its NEW tag in the tag. Each has its own width across the pair column, so the labels and the controls still line up when only some rows have a lead or a tag.
- **Wide row**: a row that spans the whole form from its left edge, such as a section title, a divider rule or a block that is not a pair.

### The Layout Model (`AgentWars.Presentation/Forms`)

The namespace is `AgentWars.Presentation.Forms`. One type goes in each file.

```csharp
public enum FieldKind { List, Text, Check, Slider, Button, Value, Other }

// One pair as measured. Row index = position in the input list.
public sealed record FormRowSize(int Pair, FieldKind Kind, float LabelWidth, float ControlWidth, float ControlHeight)
{
    public float LeadWidth { get; init; }        // 0 when the row has no lead
    public float TagWidth { get; init; }         // 0 when the row has no tag
    public bool IsSelfLabelled { get; init; }    // a check box with its own text: LabelWidth is 0, Pair is 0, and the row holds nothing else
}

// What the model asks about a label's text, so the model needs no font.
public interface ILabelMeasure
{
    int LinesAt(int row, float width);   // lines the row's label takes at that width, at least 1; 0 for a self-labelled row
    float LineHeight(int row);           // the height of one line of the row's label, line spacing included
}

public sealed record FormLayoutRules
{
    public float Gap { get; init; } = 10f;              // between a label (or its tag) and the control column
    public float SideGap { get; init; } = 6f;           // between lead and label, and between label and tag
    public float PairGap { get; init; } = 18f;          // between two pair columns
    public float LabelFloor { get; init; } = 72f;       // a label column never shrinks below this (or below its widest label, if that is narrower)
    public float LabelCap { get; init; } = 220f;        // a label column never grows past this; longer labels wrap
    public float ControlShrink { get; init; } = 0.7f;   // the smallest share of its kind width that a control may shrink to
    public static FormLayoutRules Standard { get; } = new();
}

public sealed record FormInput(ImmutableArray<FormRowSize> Rows, int PairsPerRow, float? Available, FormLayoutRules Rules);

public sealed record FormPairColumn(float LeadX, float LabelX, float LabelWidth, float TagX, float ControlX, ImmutableDictionary<FieldKind, float> KindWidths)
{
    public float ControlColumnWidth { get; init; }   // the widest kind width
    public float Right => ControlX + ControlColumnWidth;
}

public sealed record FormRowPlace(int Row, float LabelTop, int LabelLines, float ControlWidth, float Height);

public sealed record FormLayout(ImmutableArray<FormPairColumn> Pairs, ImmutableArray<FormRowPlace> Rows, float Width);

public static class FormColumnLayout
{
    public static FormLayout Solve(FormInput input, ILabelMeasure measure);
}
```

`Solve` throws `ArgumentOutOfRangeException` when `PairsPerRow` is not 1 or 2, when a row's `Pair` is not below `PairsPerRow`, or when a self-labelled row's `Pair` is not 0. It throws `ArgumentNullException` for a null argument. It returns `Width` 0 and no rows for an empty list. Note rows are not part of the model: the container places them from the solved `Pairs[0].ControlX` and `Width`.

**The steps of `Solve`.** Write them in this order, as small private methods with names that say what they do. All x positions are relative to the form's left edge.

1. **Gather each pair column `p`.**
   - `lead[p]` is the largest `LeadWidth` and `tag[p]` the largest `TagWidth`.
   - `natural[p]` is the largest `LabelWidth` among the rows that are not self-labelled.
   - `kind[p][k]` is the largest `ControlWidth` among the rows of kind `k` that are not self-labelled. This is the User row: controls of the same kind in one column share one size, the largest.
   - `self` is the largest `ControlWidth` among the self-labelled rows (all in pair column 0).
2. **Start the labels.** `label[p] = natural[p] == 0 ? 0 : Math.Clamp(natural[p], Math.Min(Rules.LabelFloor, natural[p]), Rules.LabelCap)`.
3. **Place the columns** (write this once as a method, because later steps call it again):
   - `LeadX = pairX`.
   - `LabelX = LeadX + lead + (lead > 0 ? SideGap : 0)`.
   - `TagX = LabelX + label + (tag > 0 ? SideGap : 0)`.
   - `ControlX = TagX + tag + (label > 0 || tag > 0 ? Gap : 0)`.
   - `ControlColumnWidth` is the largest of `kind[p]`, or 0 when the pair column has none.
   - The next pair column starts at `Right + PairGap`, and `Width = Math.Max(last pair column's Right, Pairs[0].ControlX + self)`. A self-labelled check widens the form only when it runs past the last pair column's right edge.
4. **When `Available` is null** (the form sizes to its content), stop here and go to step 7.
5. **When the form is wider than `Available`**, shrink until it fits or nothing can shrink further:
   1. Shrink the labels toward their floors (`Math.Min(LabelFloor, natural[p])`), each in proportion to the room it has above its floor.
   2. If the form is still too wide, scale every kind width in every pair column by one factor `f = Math.Max(Rules.ControlShrink, 1 - excess / sum of the control column widths)`. Self-labelled checks never shrink, so a form whose widest part is a check stays as wide as that check.
   3. A form that is still too wide stays too wide. The container clips it. Do not throw.
6. **Balance the labels against their controls.** A row's label fits when `LinesAt(row, label[p]) <= Math.Max(1, (int)Math.Floor((ControlHeight + 0.5f) / LineHeight(row)))`. For each pair column with a row that does not fit, while `label[p] < Math.Min(natural[p], LabelCap)`:
   - widen `label[p]` by 4 px, taken first from the room left under `Available` (when it is null, the room is unlimited up to `LabelCap`),
   - and then from that pair column's kind widths, scaled down together but never below `ControlShrink` times their width from step 1.

   Stop when every row of the pair column fits, or when there is no more room. The labels that still do not fit wrap onto more lines. This is the user's "free to widen the label column".
7. **Place each row.**
   - `LabelLines = IsSelfLabelled ? 0 : LinesAt(row, label[p])`.
   - `LabelTop = IsSelfLabelled ? 0 : Math.Max(0, (ControlHeight - LineHeight(row)) / 2)`, the User row on where a label sits.
   - `Height = Math.Max(ControlHeight, LabelTop + LabelLines * LineHeight(row))`.
   - `ControlWidth = IsSelfLabelled ? ControlWidth : kind[p][Kind]` after any shrinking.
   - A self-labelled row sits at `Pairs[0].ControlX`.

Controls never stretch beyond their kind width. Room left over stays empty on the right, so a wider dialog does not change the columns.

**The User row on balance.** Every kind width starts at the widest control of that kind (step 1), and only the label column takes width back from it (step 6), never below `ControlShrink`. A dialog that has room shows every control at full width, and a label that would otherwise wrap past its control's height wins room before a control is cut.

### The Godot Container (`AgentWars.Godot/Chrome/Forms`)

`FormColumns` is an `internal sealed partial class FormColumns : Container`, like the chrome around it (rule 17: the file is `FormColumns.cs`). It does its own layout in `_Notification(NotificationSortChildren)` and reports its size in `_GetMinimumSize()`. Its API:

```csharp
public int PairsPerRow { get; init; } = 1;              // 1 or 2
public FormLayoutRules Rules { get; init; } = FormLayoutRules.Standard;
public float RowGap { get; init; } = 8f;                // between rows
public float RowMinHeight { get; init; }                // Settings uses 34
public float ViewportMargin { get; init; } = 64f;       // the comfortable width never exceeds the window's width less this
public bool FillsParent { get; init; }                  // true in a column whose width its parent sets: see Size

public FormPair AddPair(Label label, Control control, FieldKind kind);   // adds both as children; returns the handle
public void AddSelfLabelled(BaseButton check);                           // a check box with its own text; takes a whole row
public void AddNote(Label note);                                         // a note row; takes a whole row
public void AddWide(Control control);                                    // spans the whole form and ends the current row
public void EndRow();                                                    // ends a row that has fewer pairs than PairsPerRow
public void Refit();                                                     // call after a list's items change: UpdateMinimumSize() and QueueSort()
public void Clear();                                                     // removes and frees every child and empties the entry list
```

`FormPair` is a small class (not a node) with the settable properties `Control? Lead`, `Control? Tag` and `Control? AlignTo`. Setting `Lead` or `Tag` adds that control as a child. `AlignTo` names the control inside a composite cell that the label lines up with, such as the model list inside the model line. When it is set, its height is the `ControlHeight` that places the label, and the cell's own minimum width is still the width measured, so the refresh button counts.

Rules of the container:

- Every child goes in through one of the `Add` methods. The container keeps its own ordered list of entries, because the child order alone does not say which child is a label and which a control.
- **Visibility.** A pair or a self-labelled check counts only while its control is `Visible`. In every sort, the container sets the visibility of the label, lead and tag to match the control. Screens that hide a pair (Game Options' `_soloOnly`) keep hiding the label and the control as they do now, and that stays correct.
- **Rows.** Walk the visible entries in order. A pair takes the next slot of the current row, and starts a new row when the row is full. A self-labelled check and a note end the current row and take a row of their own. `AddWide` and `EndRow` end the row. A wide entry gets the full width and its own minimum height.
- **Measuring**, done in each sort and in `_GetMinimumSize`, never in a constructor. Theme lookups give the chrome's fonts only inside the tree (see **Godot APIs Checked**), so while `IsInsideTree()` is false `_GetMinimumSize` returns `Vector2.Zero` and the sort does nothing. Godot asks again when the form enters the tree.
  - **A label's natural width** is `font.GetStringSize(text, HorizontalAlignment.Left, -1, fontSize).X + 1` (one pixel of slack against rounding), with `font = label.GetThemeFont("font")` and `fontSize = label.GetThemeFontSize("font_size")`.
  - **`LinesAt` and `LineHeight`** come from `LabelMeasure : ILabelMeasure`, built for each pass from the visible rows' labels. Count lines with one reused `TextParagraph` (call `Clear()`, then `AddString(text, font, fontSize)`), with `Width` set and `BreakFlags = Mandatory | WordBound | Adaptive | label.AutowrapTrimFlags`, which is what a label with `AutowrapMode.WordSmart` uses. Read `GetLineCount()`. `LineHeight` is `font.GetHeight(fontSize) + label.GetThemeConstant("line_spacing")`. A note row's height is measured the same way, at the note's width.
  - **A control's natural width** comes from `FieldWidths.Natural(Control control, FieldKind kind)`:
    - A `List` is an `OptionButton` with `ClipText` on, so its own `GetMinimumSize().X` holds its stylebox, arrow and separation but no text. Its natural width is that, plus the widest item's text width in the list's own font and font size (`GetThemeFont("font")`, `GetThemeFontSize("font_size")`, so the 11 and 12 px overrides count), plus 1, and at least its `CustomMinimumSize.X`. `AddPair` sets `ClipText = true` and `FitToLongestItem = false` on a `List` before it measures, so the list can still shrink. Confirm in the first pictures that the widest item of a list at full width is not cut; if it is, add the `arrow_margin` constant.
    - A `Button` with `ClipText` on, such as the lobby's stand-in commander button, measures the same way from its own text.
    - A `Value` is a `Label`: its natural width is its text's width, as for a label.
    - Every other kind is `control.GetCombinedMinimumSize().X`.
  - **A control's height** is `(AlignTo ?? control).GetCombinedMinimumSize().Y`.
  - **A text field's width** is chosen by its screen, by the User row: `FieldWidths.Fit(LineEdit edit, string typical)` sets `CustomMinimumSize.X` to the width of the typical text in the field's font, plus its stylebox margins and 8 px for the caret. Each screen phase says what is typical. For a secret field, measure the typical text as the secret character repeated.
- **Labels.** `AddPair` sets `AutowrapMode = WordSmart`, `HorizontalAlignment = Left`, `VerticalAlignment = Top` and `SizeFlagsHorizontal = Fill`, and clears `ClipText`. It never changes the label's font, size or color. A screen that wants a muted or marked label styles it before the call.
- **Values.** A `Value` label never wraps: `AddPair` sets `AutowrapMode = Off`, `HorizontalAlignment = Left` and `TextOverrunBehavior = TrimEllipsis`, so a value in a shrunk column ends in an ellipsis instead of growing taller.
- **Controls.** `AddPair` sets the control's `SizeFlagsHorizontal = Fill`, because `FitChildInRect` gives a control with a shrink flag only its minimum width and not its kind width.
- **Placement.** Use `FitChildInRect`. A label gets `new Rect2(pairX + LabelX, rowY + LabelTop, LabelWidth, LabelLines * LineHeight)`. A control gets `new Rect2(pairX + ControlX, rowY, ControlWidth, its own minimum height)`, so a composite cell keeps its height. A self-labelled check gets its natural width at `Pairs[0].ControlX`. A note gets `Width - Pairs[0].ControlX`. A lead and a tag are centred on the control's first line, `(ControlHeight - their height) / 2`. A row's height is the largest of its pairs' `Height` and their controls' minimum heights, and at least `RowMinHeight`.
- **Size.** By default `_GetMinimumSize()` solves with `Available = null` and returns the comfortable width, capped at the window's width less `ViewportMargin`, with the height of the rows at that width. A sort solves with `Available = Size.X`. Do not return the shrunk width as the minimum, or a popup that sizes to its content will shrink every form to its floors. With `FillsParent`, the parent sets the width: `_GetMinimumSize()` returns the width at full shrink (labels at their floors, controls at `ControlShrink`), which is the `Width` that a solve with `Available = 0` gives, and the height at the present `Size.X` (or at that shrunk width before the first sort). When a sort finds that height changed, it calls `UpdateMinimumSize()`, as an autowrapped `Label` does. Call it only on a change of more than half a pixel, so the two never loop.
- **Refits.** A container sorts again when a child's minimum size changes, but a list whose items are replaced keeps its minimum size, because `ClipText` is on. Every screen that refills a list's items after building calls `Refit()`. Each screen phase names where.

### Screens

| Screen | Form(s) | Pairs per row | Wide rows | Notes |
|---|---|---|---|---|
| Settings, This computer | One | 1 | Group headings and the rule under each row | `RowMinHeight = 34`. Toggle is `Check` (its text "On" stays), the lists (Rotation speed, Window, Relief exaggeration, Map palette) are `List`, and Volume is `Other` |
| Settings, About | One | 1 | The rules and the log sentence | Values are left-aligned `Value`s, and the Open button is `Button` |
| Settings, Match tab | One for the whole tab | 2 | Each section's divider, spacers and title | The check rows of a section are self-labelled, one per row, and follow its lists. A marked label keeps its `Selection` color |
| Game Options popover | One for the whole body | 2 | Each section's title and rule (`Part`) | Nickname is a `Text` pair followed by `EndRow()`. The four Other checks are self-labelled, one per row |
| Commander popover | One | 1 | None | Nickname and API key are `Text`. Model is `Other`: the list and the refresh button, aligned to the list, with the list's width chosen from a typical model label. Reasoning, Provider and Doctrine are `List`, each on its own row. The key's note, the model status and the doctrine's description are note rows under their fields |
| Lobby setup column | One, from the Map row down, with `FillsParent` | 1 | The Caps headings, the rule under each row, the sides line, spaces, the Forces block of `LobbyForces`, the unit strip, the defaults note and the Edit game options button | The map tabs stay above the form. The NEW tag is the pair's `Tag`. A read-only value is a left-aligned `Value` label. A bare check box is `Check`. The stand-in commander button is `Button` |
| Load seat dialog | One | 1 | None | The seat badge is the pair's `Lead`, and the list is `List` |

Every dialog in the table lays its form out at the comfortable width, so it grows past its present width when its widest items need more room. Where a dialog places itself from a fixed width constant (the Game Options and commander popovers), it places itself from its real `Size.X` after `ResetSize()` instead, and keeps the constant as its minimum width.

### The `panel=` Launch Option

By the User row, `panel=<name>` opens a named dialog so that `screenshot=` can take its picture. It is only a picture tool:

| Name | Opens | Needs |
|---|---|---|
| `settings-computer` | Settings, This computer tab, over the new-game screen | `screenshot=` |
| `settings-about` | Settings, About tab, over the new-game screen | `screenshot=` |
| `settings-match` | Settings, Match tab | `screenshot=` with `match=` or `load=` |
| `game-options` | The new-game screen's Game Options popover | `screenshot=` |
| `commander` | The new-game screen's commander popover of the first AI side | `screenshot=` |
| `lobby-options` | The multiplayer lobby, whose setup column shows at once | `screenshot=` with `host=on` |
| `load-seats` | The seat dialog of a saved match, with three sample seats, over the new-game screen | `screenshot=` |

- Parse the name in any case. A name that is not in the table, `panel=` without `screenshot=`, and a name together with an option it does not go with are each a problem that is reported in `Problems`, and the option is then ignored, as `palette=` does.
- `screenshot=` alone opens the map proof (`ProofRequested`), and the client shows the new-game screen only when `sides=` or `observe=` comes with it (`MapLaunchOptions.cs`, the `NewGameScreenRequested` line). The five panels that open over the new-game screen do the same: a good name of one of them, with `screenshot=` and no clash, sets `ProofRequested = false` and `NewGameScreenRequested = true`, so `sides=` is not needed.
- The panels over the new-game screen clash with `match`, `load`, `recording`, `join`, `host` and every option of `ProofOnly` (`map`, `relief`, `view`, `look`, `turn`, `select`, `battle`, `measure`, `busy`). `settings-match` needs `match=` or `load=`, and clashes with `recording`, `join`, `host` and `measure`. `lobby-options` needs `host=on`, and clashes with `measure`.
- `load-seats` shows fixed sample rows, because no file is read for a picture. Put them in Presentation as `LaunchPanels.SampleSeats` (the rows), `LaunchPanels.SampleWasHuman` and `LaunchPanels.SampleSubtitle`, because `LoadSavedDialog.ShowSolo` takes all three. Use the wording that `LoadHandoverModel` gives real seats, so the picture tests real lengths: seat 1 "Human seat" with `[Me, Ai]` and default `Me`; seat 2 a nickname of the full 16 characters (`Nicknames.MaxLength`), such as "Admiral Hartwell", with `[Me, Ai]` and default `Ai`; and seat 3 "Marshal Grey (AI now)" with `[Ai, Me]`, default `Ai`, and was-human true. The subtitle is "Turn 12 · Western Europe", in the shape of `LoadHandoverModel.Subtitle`.

---

## Phase 1: The Layout Model

**Goal.** `FormColumnLayout.Solve` and its types, as the Design says, with tests. Nothing uses it yet.

**Files.**
- New: `AgentWars.Presentation/Forms/FieldKind.cs`, `FormRowSize.cs`, `ILabelMeasure.cs`, `FormLayoutRules.cs`, `FormInput.cs`, `FormPairColumn.cs`, `FormRowPlace.cs`, `FormLayout.cs`, `FormColumnLayout.cs`.
- New: `AgentWars.Presentation.Tests/Forms/FormColumnLayoutTests.cs`, with a private fake `ILabelMeasure`. The fake's `LinesAt` is `Math.Max(1, (int)Math.Ceiling(labelWidth / width))`, using the row's `LabelWidth`, and its `LineHeight` is 17.

Keep `FormColumnLayout.cs` under 300 lines, with one private method per step.

**Tests.** Rule 03 limits them to the contract and the essential failures. Write one test for each of these:

1. One pair per row with no limit: the label column is the widest label, every `List` gets the widest list's width, every `Text` gets the widest text width, and the two kinds stay apart. `ControlX = label + Gap`.
2. A label wider than `LabelCap` wraps: the label column is `LabelCap`, the row's `LabelLines` is 2 and its `Height` grows. `LabelTop` is `(ControlHeight - 17) / 2` for a 30 px control.
3. Too narrow an `Available`: the labels shrink to their floor first, and the controls shrink only after that, never below `ControlShrink`.
4. Balance: with `Available` set and a label that wraps to more lines than its 30 px control holds, the label column widens by taking width from the controls until the label fits on one line, and no control goes below its floor.
5. Two pairs per row: each pair column has its own label and kind widths, and the second starts at the first's `Right + PairGap`.
6. A self-labelled check starts at `Pairs[0].ControlX`, keeps its own width, has `LabelLines` 0, and does not widen the kind widths. In a two-pair form, a check that fits before the last pair column's right edge leaves `Width` alone, and a longer one widens `Width` to `Pairs[0].ControlX` plus its width. A self-labelled row with `Pair` 1 throws `ArgumentOutOfRangeException`.
7. Leads and tags: `LabelX` and `ControlX` move by the widest lead and tag, plus `SideGap`, on every row, including the rows that have none.
8. Failures: `PairsPerRow` 3 and a row with `Pair` 1 in a one-pair form throw `ArgumentOutOfRangeException`. An empty list gives `Width` 0 and no rows.

**Checks.**

```powershell
dotnet build
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~FormColumnLayoutTests"
dotnet test AgentWars.Guardrails.Tests
```

**Done when** the build has no warnings and the three commands pass.

## Phase 2: The Container and the Style Guide

**Goal.** `FormColumns`, `FormPair`, `LabelMeasure` and `FieldWidths`, as the Design says, and the rule in the style guide. No screen uses them yet.

**Files.**
- New: `AgentWars.Godot/Chrome/Forms/FormColumns.cs`, `FormPair.cs`, `LabelMeasure.cs`, `FieldWidths.cs`, each with its `.uid` file if Godot makes one during the load check. Keep each `.uid` beside its source (rule 17).
- `doc/ui-style-guide.md`: add a section **Label and Control Columns** after the type sizes. It holds the rule in the capability's words, the User rows that shape it (same kind, same size; first line level with the control's text; self-labelled checks in the control column; fixed text field widths from a typical value), the two-pairs-per-row case, note rows, the out-of-scope tables, grids and stacked forms, and a pointer to `FormColumns` and `FormColumnLayout` as the only way to build such rows.
  Also correct the **Controls** bullet on dialogs, which says Settings is 380 px wide: Settings now grows from its 440 px minimum to its visible page's comfortable width. Search `doc/` for "380" and "440" next to Settings and fix any other copy of the width.

**Notes.**
- `FormColumns` is `internal sealed partial`, and so is any other class that derives from a Godot type (rule 17). `FormPair`, `LabelMeasure` and `FieldWidths` are plain `internal` C# types.
- `_GetMinimumSize` and the sort both call one private `Solve(float? available)` that builds the `FormInput`, so that the two never disagree.
- Keep `FormColumns.cs` under 300 lines. If the measuring and the placing do not fit, the measuring belongs in `LabelMeasure` and `FieldWidths`.
- Do not log in `FormColumns`. A layout pass is not an event.

**Checks.**

```powershell
dotnet build
dotnet test AgentWars.Guardrails.Tests
python tools/check_scene.py
```

**Done when** the build has no warnings, the guardrails pass, and the load check shows the ready line with no error or warning line.

## Phase 3: Settings, This Computer and About

**Goal.** Both pages build their rows with `FormColumns`.

**Files.** `Chrome/SettingsRows.cs`, `Chrome/ThisComputerPage.cs`, `Chrome/AboutPage.cs`, `doc/ux/settings.md`.

**Steps.**
1. Change `SettingsRows.AddRow` to `AddRow(FormColumns form, string text, Control control, FieldKind kind)`. It adds the pair, then a wide divider rule (the `ColorRect` it adds today). Keep `Heading`, and add headings with `form.AddWide`.
2. Each page holds one `FormColumns { RowMinHeight = 34 }` as a child, and adds its rows to it. The Settings dialog has no fixed page width: its panel has a 440 px minimum (`SettingsDialog._Ready`) and sits in a `CenterContainer`, so it grows to the visible page's comfortable width. Keep that minimum.
3. Kinds:
   - This computer: the Rotation, Chime and Double chime toggles are `Check`. Rotation speed, Window, Relief exaggeration and Map palette are `List`. Volume is `Other`.
   - About: Version and Godot are `Value`, now left-aligned (remove `HorizontalAlignment.Right` from `AboutPage.Value`), and the Open button of the log folder is `Button`. The log sentence under it is a wide row.
4. Remove the fixed `CustomMinimumSize` 120 px of the lists in `ThisComputerPage`, because the kind width now comes from the widest item. Remove `SettingsRows.AddRow`'s `ShrinkCenter` on the control, because the form places it.
5. `doc/ux/settings.md`: describe the column layout of both tabs, and add a Known Deviation that the reference puts the control at the row's right edge, while here the controls start in one column (the user's rule for label and control columns).

**Checks.** Build, `AgentWars.Guardrails.Tests`, `python tools/check_scene.py`.

## Phase 4: Settings, the Match Tab

**Goal.** The Match tab is one form, two pairs per row, so its columns line up across every section.

**Files.** `Chrome/MatchOptionsPage.cs`, `doc/ux/settings.md`.

**Steps.**
1. Build one `FormColumns { PairsPerRow = 2 }` for the whole body. `Part(section)` adds the section's divider, spacer and title as wide rows, then each list row with `AddPair(label, list, FieldKind.List)`. After the lists come the section's check rows, each with `AddSelfLabelled`, one per row. The FORCES section's two read-only rows are lists today (`ListOf` with one item); keep them as they are.
2. Keep the marked label's `Selection` color, the names of every control, the tips, and the scroll position code. The scroll container now holds the form.
3. `Rebuild` sets the scroll's minimum height from `body.GetCombinedMinimumSize().Y` before the scroll is in the tree, which a form cannot answer (it returns zero outside the tree). Add the scroll to the page first, then set its minimum height, or set it in a deferred call. The later `settings-match` picture shows whether the scroll is as tall as its content.
4. Lists are rebuilt with the page, so no `Refit` is needed here. `Show(model)` rebuilds whenever a row changes (`Same` compares every row), so this holds.
5. `doc/ux/settings.md`: say that the tab's columns line up across its sections, that the check rows stand one per row in the control column, and that the dialog grows to fit the widest items. Add the Known Deviation where the reference's columns differ by section or its checks stand in a row of four (`.new-game-checks`).

**Checks.** Build, `AgentWars.Guardrails.Tests`, `python tools/check_scene.py`.

## Phase 5: The Game Options Popover

**Goal.** The popover's body is one form, two pairs per row, from Nickname down to the Other checks.

**Files.** `Chrome/GameOptionsPopover.cs`, `doc/ux/new-game-dialog.md`, and possibly a new `Chrome/GameOptionsSections.cs` (see step 5).

**Steps.**
1. One `FormColumns { PairsPerRow = 2 }`. Nickname is `AddPair(label, _nickname, FieldKind.Text)` followed by `EndRow()`. Fit the field with `FieldWidths.Fit(_nickname, "Commander Wolfe")`, a typical name of 15 characters (the most is 16, `Nicknames.MaxLength`), and keep its `MaxLength`. The nickname's bottom margin of 10 px becomes a wide spacer row.
2. Victory, Rules and Agreements each add their section title and rule as wide rows (from `Part`), then their pairs, in the order the grids add them today: Rule, Turn limit, AI-only battles, Beat limit; the four bonuses; the five agreement kinds. Every list is `List`.
3. The Other section's four checks (Fog of war, Sight cues, AI-to-AI messages, Auto-start AI) are self-labelled, one per row, after the section's title.
4. `_soloOnly` keeps hiding the AI-only battles and Beat limit labels and lists, and Auto-start AI. `ForLobby` hides `_nickname` (its label follows it), and `_nicknameRow` goes away. `Sync` refills the Turn limit and Beat limit lists: call `Refit()` after it refills them.
5. The popover grows past its 400 px when its widest lists need room: "Most city hexes at turn limit" sets the width of every list in the first pair column. Keep `PopoverWidth` as the minimum, and in `Toggle` compute `left` from `Size.X` after `ResetSize()`, not from `PopoverWidth`. The form's `ViewportMargin` keeps it inside the window.
6. The file must stay at or under 600 lines. If it would grow past that, move the section builders (`Victory`, `Rules`, `Level`, `Agreements`, `Other`) into a new `internal static class GameOptionsSections` that takes the form and the callbacks. Do not pack lines to fit.
7. `doc/ux/new-game-dialog.md`: describe the aligned columns of Game Options, which the multiplayer lobby reuses. The reference already uses two pairs per row. Record Known Deviations where the result differs from it: the shared column widths across sections, the width that grows past 400 px to fit the widest items, and the Other checks one per row where the reference puts four in a row.

**Checks.** Build, `AgentWars.Guardrails.Tests`, `python tools/check_scene.py`.

## Phase 6: The Commander Popover

**Goal.** The popover's labeled rows are one form, one pair per row, with left-aligned labels. The popover shows on the new-game screen and, through `MatchCommanderSettings`, during a match: both use this class.

**Files.** `Chrome/CommanderPopover.cs`, `Chrome/CommanderPopoverParts.cs`, `Chrome/CommanderModelPicker.cs` (the refill event), `doc/ux/opponent-tab-commander.md`.

**Steps.**
1. Replace the grid of `Fields` and the lines of `Choices` and `DoctrineRow` with one `FormColumns`. The rows are:
   1. Nickname: `Text`. Fit it with `FieldWidths.Fit(_nickname, "Commander Wolfe")`.
   2. API key: `Text`. Fit it with the eight bullets of `Dots`, which is what the field shows while a key is kept. Being the same kind in the same column, the two fields share the larger width (User row), which the nickname sets.
   3. The key's note, `_keyNote`, as a note row.
   4. Model: `Other`, the `modelLine` with `AlignTo = _picker.Model`. The refresh button stays inside `modelLine`. OpenRouter's list holds hundreds of labels such as "Provider: Model name [$12.50/M, reasoning]", which arrive after the popover opens. Do not let them size the popover: fit the list's `CustomMinimumSize.X` to a typical label, "OpenAI: GPT-4o [$12.50/M]", in the list's font plus its own minimum width, as a text field is fitted. Longer labels clip, as they do today.
   5. The model status, `_modelStatus`, as a note row.
   6. Reasoning: `List`.
   7. Provider: `List`.
   8. Doctrine: `List`.
   9. The doctrine's description, `_doctrineText`, as a note row.
2. Remove `FieldLabel`'s right alignment, its fixed 70 px width, `Pair` and `WithNote`, once nothing uses them. Keep `Field` and `Note`. `Note`'s 120 px minimum width goes, because a note row takes the form's width.
3. The model list is refilled when the models arrive, and the reasoning list when the model changes (`FillModels`, `FillEfforts`). The model list's width is fixed, so only the reasoning list needs `Refit()` after each refill. `FillEfforts` runs from `FillModels` and when a model is chosen, inside the picker, so give the picker an event that `FillEfforts` raises after it refills, and have the popover call `Refit()` on it.
4. The popover grows past its 380 px when its rows need room. Keep `PopoverWidth` as the minimum, and in `Place` compute `left` from `Size.X`, not from `PopoverWidth`.
5. `doc/ux/opponent-tab-commander.md`: Known Deviations. The reference puts Reasoning and Provider on one line and the doctrine's description beside its list, with right-aligned labels. Here each has its own row, with left-aligned labels in one column and the notes under their fields (the user's rule for label and control columns).

**Checks.** Build, `AgentWars.Guardrails.Tests`, `python tools/check_scene.py`.

## Phase 7: The Lobby's Setup Column

**Goal.** The rows of Forces and Game options in the multiplayer lobby's setup column line up.

**Files.** `Chrome/NetworkSetupColumn.cs`, `doc/ux/network-lobby.md`.

**Steps.**
1. `Rebuild` keeps the map tabs (`LobbyMapTabs.Add`, which takes the `VBoxContainer`) at the top of `_content`, and then adds one `FormColumns { FillsParent = true }` (one pair per row) that holds everything from the Map row down: the Map row when the map cannot be changed, the sides line, the Forces block (the Caps heading and its rows, or the `LobbyForces.Build` block), the unit strip, the Game options heading and rows, the stand-in row, the defaults note and the Edit game options button. Everything that is not a pair is a wide row. Replace `Row` with a method that adds a pair: the label keeps its muted color and tip, the NEW tag becomes the pair's `Tag`, and the rule under the row is a wide row.
2. `FillsParent` matters here: the setup column's width comes from `NetworkLobbyColumns` (`NetworkLobbyScreen.Arrange`), and the scroll container's horizontal scrolling is off, so a form that asked for its comfortable width would push the column wider than the lobby gives it.
3. Kinds: a drop-down is `List`, a check box is `Check`, the stand-in commander button is `Button`, and a read-only value is `Value`. `ValueLabel` becomes left-aligned, and no longer wraps, `ExpandFill`, `Right` or 90 px wide. Remove the drop-down's fixed 150 px and `ExpandFill`, the check box's `ShrinkEnd`, and the stand-in button's `ExpandFill`.
4. The column is rebuilt whenever its signature changes (`Show`), and each rebuild makes new lists, so no `Refit` is needed.
5. `doc/ux/network-lobby.md`: describe the aligned columns, and record a Known Deviation if the reference or the mockup that the document follows puts the values at the right edge.

**Checks.** Build, `AgentWars.Guardrails.Tests`, `python tools/check_scene.py`.

## Phase 8: The Seat Dialog of a Saved Match

**Goal.** The seat rows of `LoadSavedDialog` line up, with labels that wrap.

**Files.** `Chrome/LoadSavedDialog.cs`, `doc/ux/save-and-load.md`.

**Steps.**
1. `_rows` becomes a `FormColumns` (one pair per row), cleared and filled again in `ShowRows`. Each seat adds `AddPair(new Label { Text = row.Label }, picker, FieldKind.List)` with `Lead = badge`.
2. Remove the label's 220 px and `ExpandFill`, and the picker's 170 px width. Keep the picker's 32 px height, its name `LoadSeat<n>`, and its handler.
3. Clear the old rows with `FormColumns.Clear()` in place of the two loops that free `_rows`' children today (`ShowRows` and `ShowProblem`).
4. `doc/ux/save-and-load.md`: describe the aligned seat rows.

**Checks.** Build, `AgentWars.Guardrails.Tests`, `python tools/check_scene.py`.

## Phase 9: Parsing `panel=`

**Goal.** `MapLaunchOptions` parses `panel=` and reports its problems, as the Design's table says, with tests. Nothing opens a dialog yet.

**Files.**
- New: `AgentWars.Presentation/Map/LaunchPanel.cs` (the enum: `None`, `SettingsComputer`, `SettingsAbout`, `SettingsMatch`, `GameOptions`, `Commander`, `LobbyOptions`, `LoadSeats`), and `AgentWars.Presentation/Map/LaunchPanels.cs` (`TryFind(string name, out LaunchPanel panel)`, `Name(LaunchPanel panel)`, `SampleSeats`, `SampleWasHuman` and `SampleSubtitle`).
- `AgentWars.Presentation/Map/MapLaunchOptions.cs`: a `LaunchPanel Panel { get; init; }`, a `case "panel":` beside `case "palette":`, the clash checks where the other clashes are checked, and the new-game screen for the five panels that open over it (see the Design). Keep the file under 600 lines. Put the checks in `LaunchPanels.Problems(MapLaunchOptions options, IReadOnlySet<string> given)`, which returns the corrected options and the problems, and call it once from `Parse`, so that the file grows by a few lines only.
- `AgentWars.Presentation.Tests/Map/MapLaunchOptionsTests.cs`: one test for a good name in mixed case with `screenshot=` alone, which also asserts `NewGameScreenRequested` and not `OpensMapProof`; one for an unknown name; one for `panel=` with no `screenshot=`; and one for a clash, such as `game-options` with `match=`. A clash and a bad name leave `Panel` as `None` and add one problem sentence.

**Checks.**

```powershell
dotnet build
dotnet test AgentWars.Presentation.Tests --filter "FullyQualifiedName~MapLaunchOptionsTests"
dotnet test AgentWars.Guardrails.Tests
```

## Phase 10: Opening the Named Dialog for `screenshot=`

**Goal.** With `panel=`, `MapScreenshot` opens the dialog, lets it settle, and then saves the picture.

**Files.** `AgentWars.Godot/MapScreenshot.cs`, a new `AgentWars.Godot/LaunchPanelOpener.cs`, `Chrome/SettingsDialog.cs`, `AgentWars.Godot/Play/GameClient.cs` (one changed line, no new line), and `AGENTS.md`.

**Steps.**
1. `SettingsDialog`: an internal `OpenAt(SettingsPage page)`. `SettingsPage` is the dialog's private `Page` enum made internal and renamed, with the same three members. Move the opening steps of `Toggle` (raise `Opened`, which `MatchOptionsEditor` listens to, and `ScrollToTop`) into one private method that both `Toggle` and `OpenAt` call, then `Choose(page)` and show the dialog.
2. `LaunchPanelOpener` is a plain class with `bool CanTry(SceneTree tree)` and `bool TryOpen(SceneTree tree)`. `CanTry` is true once the screen the panel opens from is shown: the new-game screen (`Lobby`) with its maps listed, the drawn match for `settings-match`, or the network lobby (`NetworkLobby`) for `lobby-options`. `TryOpen` returns true once the panel is open. It finds nodes by name with `tree.Root.FindChild(name, true, false)` (owned false, because these nodes are made in code), or with `FindChildren` and an `is` filter for a C# type:
   - Settings: the `SettingsDialog` to use. Two exist, both named `Settings`: the client's under `InterfaceRoot`, and the match's in `MatchChrome`. Take the match's when a match is drawn and the client's otherwise, by filtering `FindChildren("Settings", "", true, false)` with `is SettingsDialog` and checking which one has a visible parent.
   - Game Options: press `GameOptionsButton`, the new-game screen's button (`LobbyForces` names it).
   - Commander: press the first visible button of the new-game screen whose name starts with `Commander` and whose row is an AI side (`LobbyCommanders.ButtonFor` names them `Commander` plus the row's number; with seat 1 human, that is `Commander2`).
   - Lobby options: the setup column's card, `SetupCard` (`NetworkSetupColumn` itself is not a node), visible and holding at least one row of the form. Nothing is pressed.
   - Load seats: add a new `LoadSavedDialog` under `InterfaceRoot`, never under the tree's root, which has no chrome theme, and call `ShowSolo(LaunchPanels.SampleSubtitle, LaunchPanels.SampleSeats, LaunchPanels.SampleWasHuman)`.

   To press a button, emit its `Pressed` signal with `button.EmitSignal(BaseButton.SignalName.Pressed)`.
3. `MapScreenshot`: a new `LaunchPanel Panel { get; set; }`. When it is not `None`:
   - It is ready when `TryOpen` has returned true, and not by `IsReady`. `IsReady` waits for a match that a `host=on` lobby never starts, so it must not gate `lobby-options`. `settings-match` waits for the drawn match through `CanTry`.
   - Then the usual settle frames run, and the picture is saved.
   - If the panel cannot be opened within 1,800 frames after `CanTry` first turns true, it logs an error naming the panel and exits with 1. This is a limit that only catches a hang, and it starts only once the screen is shown, so a slow map read does not count against it.
4. `GameClient.cs` line 248: add `Panel = _options.Panel` to the existing `MapScreenshot` initializer on the same line. Add no new line, because the file is at 599 lines.
5. `AGENTS.md`: add `panel` to the table under **Running the Map**, with its names, what each needs, that it is a picture tool that needs `screenshot=`, and that the five panels over the new-game screen need no `sides=`. Say too that with `panel=lobby-options` the picture no longer waits for a match, unlike the `host=on` note elsewhere in the file (change no other line). Change no other line of `AGENTS.md`.

**Checks.** Build, `AgentWars.Guardrails.Tests`, `python tools/check_scene.py`. Do not run a screenshot in this phase.

---

## How a Later Stage Proves the Layout

The implementation phases check with the model's unit tests, the build, the guardrails and the load check. A later stage ("Try the feature", or "Final review and full tests") proves the layout with pictures of each named dialog.

Every run sets `APPDATA` and `LOCALAPPDATA` to scratch folders, and writes its pictures and match files to a scratch folder, never to the repository:

```powershell
$SCRATCH = "<a new scratch folder>"
$env:APPDATA = "$SCRATCH/appdata"; $env:LOCALAPPDATA = "$SCRATCH/localappdata"
& $env:GODOT_PATH --path AgentWars.Godot -- panel=settings-computer screenshot=$SCRATCH/settings-computer.png
& $env:GODOT_PATH --path AgentWars.Godot -- panel=settings-about screenshot=$SCRATCH/settings-about.png
& $env:GODOT_PATH --path AgentWars.Godot -- match=western_europe sides=3 battles=off matches=$SCRATCH/matches panel=settings-match screenshot=$SCRATCH/settings-match.png
& $env:GODOT_PATH --path AgentWars.Godot -- sides=3 panel=game-options screenshot=$SCRATCH/game-options.png
& $env:GODOT_PATH --path AgentWars.Godot -- sides=3 panel=commander screenshot=$SCRATCH/commander.png
& $env:GODOT_PATH --path AgentWars.Godot -- host=on network=this-computer matches=$SCRATCH/matches panel=lobby-options screenshot=$SCRATCH/lobby-options.png
& $env:GODOT_PATH --path AgentWars.Godot -- sides=3 panel=load-seats screenshot=$SCRATCH/load-seats.png
```

Check each run's output for `ERROR:` and `WARNING:` lines, and check that its exit code is 0. Then look at each picture against the rule:

- The labels start at one x and the controls start at one x, across every section of the dialog.
- Controls of one kind are all one width, as wide as the widest item.
- Labels are left-aligned, and their first lines are level with the controls' text.
- No label wraps past its control's height while the controls still have room to give.
- The widest item of each list shows whole, and the Game Options and commander popovers sit inside the window, under their buttons.
- The lobby's setup column keeps the width the lobby gives it.

The pictures do not show the in-match commander popover, the in-match Match tab of a networked match (its PLAYERS section) or the lobby's read-only rows of a joined player. Open one of each by hand if the run has time, or say in the report that they were not seen.

Hand the pictures to the user with the final report.

## Report

Each run's report lists the phases it finished, the files it changed, the decisions log rows it added, and every check it ran with its result. It also names the documents it updated, or says that it checked them and none needed a change. Say plainly when a check could not run, such as when Godot is missing.
