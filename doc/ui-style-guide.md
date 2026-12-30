# UI Style Guide

*Version 0.3, December 2026. Its values are those of the reference at tag `v3.10.3`: the `:root` variables of `static/shellChrome.css`, the other style sheets in `static/`, and `src/renderer/core/constants.ts`. Only what six seats, the 3D map and Godot need is different.*

This guide holds the colors, type and control rules that every screen of the Godot client shares. The element documents in `ux/` say what each screen shows. This one says what it looks like. When the two disagree about behavior, the element document wins. When they disagree about a color, this guide wins.

The interface matches the reference's, and [ux-specification.md](ux-specification.md) (The Interface Matches the Reference) holds that rule and the order of the sources. When a value here differs from the reference without a reason under Known Deviations, the reference is right.

---

## Character

The client reads as a professional operations view, not a toy.

- **Map first.** The map is the workspace. Panels, bars and popups serve it and never cover more of it than they need.
- **Dense but organized.** Strategy players read a lot of numbers. Group them in panels with a clear hierarchy.
- **Restraint.** Muted chrome, one sans-serif family, and bold color only where it carries a meaning: a seat, a selection, an attack.
- **Color never carries a meaning alone.** Every color has a second cue: a number, a shape, a dash pattern or a ring. The seat colors below are close to other colors in two places, and the rules for those places are written down under Seat Colors.

---

## Building the Chrome in Godot

- One `Theme` resource, built in code by `ChromeTheme` from the values in this guide. No control sets its own colors, fonts or margins, except a seat badge, which takes its seat's color.
- Build a panel box with `ChromeTheme.PanelBox`, give one box to several states of a control with `ChromeTheme.SetBoxes`, and give a dialog button its padded face and hover boxes with `ChromeTheme.PaddedButton`. Make a label with its own size, color or semibold face with `ChromeLabels.Make`, or `ChromeLabels.Muted` for a caption or note. A screen does not write its own `StyleBoxFlat` or label overrides for a case they cover.
- A popover anchored to a control, such as the commander popover and the game options popover, takes its frame, title bar, place and closing test from `PopoverChrome`. The rules behind the place and the closing test are `PopoverPlacement` and `PopoverClosing` in `AgentWars.Presentation/Panels`: centered under the anchor, above it when there is no room below, 12 px inside the window, and closed by Escape or by a press outside both the popover and its anchor.
- Panels are `PanelContainer` nodes with a `StyleBoxFlat`. Borders are 1 px, in the steel blue below. Every panel, popup, dialog, menu, toast and tooltip has 6 px corners (`ChromeMetrics.PanelRadius`). Small parts inside them keep their own: 2 px on buttons and fields, 4 px on Ready and 10 px on chips. Docked bars are square.
- All interface sits on `CanvasLayer` nodes above the map. Popups share one popup layer. The map is its own viewport and draws nothing of the interface.
- A panel stops mouse input (`MouseFilter.Stop`), so a click on it never reaches the map. A label or an icon that only shows something ignores the mouse.
- Type is the operating system's own interface font, as `system-ui` is in the reference: Segoe UI on Windows, and Godot's `SystemFont` finds it. Nothing is bundled for it. Monospace is only for technical text, such as the AI activity log. Map names use Noto Sans, which ships with the client ([licensing-and-data-v1.md](licensing-and-data-v1.md)).

### Type Sizes

| Text | Size |
|---|---|
| Body, buttons, fields | 13 px |
| Second lines of rows, toasts, popups, chips, the console's subtitle | 12 px |
| The top bar's second line, the selection panel's hint, and small uppercase group headings | 11 px |
| Uppercase section titles of the new-game panel, and the readouts' captions | 10.5 px and 10 px |
| Tab labels on the rail and under the minimap | 9 px |
| Side names in the top bar, the date, the readouts' numbers, and Start game (semibold) | 14 px |
| The console's title and the new-game panel's message (semibold) | 15 px |
| Ready (semibold) | 16 px |

### Label and Control Columns

Wherever a dialog, popover or panel has more than one consecutive row of labeled controls (text fields, lists, check boxes, sliders), the labels and the controls stand in orderly, aligned columns. The user's rule comes before the reference's layout, and each element document records any difference under its Known Deviations. Like controls are one width within their form: every drop-down list of a form is as wide as its other lists, in both columns of a two-pair form, and the same holds for text fields and sliders. In a form of one pair per row, a text field and a drop-down list fill their control column, so that every field ends where the widest row ends (`FormColumnLayout`). In a form of two pairs per row a list keeps the width that the lists share, so the lists of both columns stay alike. A single-column form in a wider dialog can also hand its spare width to its lists (`FormLayoutRules.ListsFillRoom`), as the saved-match seat picker does.

- Each control column is as wide as its widest item, so a list shows its longest entry whole.
- Controls of the same kind in one column share one width, the largest of that kind. A label column may take width back from them when a label would wrap to more lines than its control is tall, and a control never shrinks below 70 percent of its width.
- Labels are left-aligned and wrap as needed. A label's first line sits level with the text inside its control, so a one-line label reads as centered beside a taller field.
- A check box or radio button that carries its own text is its own label: nothing follows it, such as the word On, and it has no label column. These boxes stand in paired columns, two to a row, each left-aligned in its column. The second column lines up with the form's own second column, or with its control column in a form of one pair per row, and moves right only when a first box is wider. A lone last box stands in the first column. In the match options (the Settings Match tab and Game Options) a long box label wraps inside its column, with its box level with the first line, and never widens the form. Put the boxes of a section after its lists. The one exception is the multiplayer lobby's setup column, which the screen keeps narrow so that the invitation and chat column stays open: its two message options stand one per row, each in the first column ([ux/network-lobby.md](ux/network-lobby.md)).
- A scroll bar never covers a control in a dialog or popover: the dialog grows wider or its layout becomes more compact. A form that may scroll sits in a `FormScroll`, which keeps the bar's width and a gap beside the form only while the form scrolls, so its dialog is wider by that much then and has equal margins otherwise. Where the parent sets the width, the form always keeps that room. Never put a form in a bare `ScrollContainer`.
- A text field gets a fixed width that its screen chooses from what the field typically holds, not from its maximum length.
- A read-only value is left-aligned in the control column, keeps to one line, and may use the whole column before it ends in an ellipsis.
- A form of two pairs per row, such as Game Options, lines its columns up across every section, with the section titles as full-width rows. A note under a field runs from the control column to the form's right edge.
- A dialog or popover takes its form's comfortable width, at most the window's width less 64 px. When the window is resized, every form measures itself again: in a narrower window its controls shrink and its labels wrap, and in a wider one they take their room back. A form in a column whose width its screen sets, such as the multiplayer lobby's setup column, fits that width instead.
- Not covered: tables whose rows already line up in columns, rows of other controls with no label column, single labeled rows, and forms that put the caption above each field, such as the Join screen.

`FormColumns` and `FormScroll` in `AgentWars.Godot/Chrome/Forms`, and `FormColumnLayout` and `FormCheckColumns` in `AgentWars.Presentation/Forms`, are the only way to build such rows: the container measures and places, and the model decides every width and offset. Do not add another row builder.

---

## Interface Colors

| Role | Value | Notes |
|---|---|---|
| Panel, popup, toast | `#1b2838` (`--chrome-bg`) | Console, selection panel, stack callout, Settings, dialogs, toast |
| Top bar and console footer | `#121b27` | Deeper than a panel, so the bar reads as a frame |
| Rail background | `#141f2d` | The console's tab rail |
| Divider | `#243246` | Inside the bar and the rail |
| Battle header | `#17141F`, border `#4A3247` | The top bar while a battle is on screen. The force bar uses each seat's Bar color, and the beats left turn crimson (`#B91C1C`) from five on |
| Raised face | `#243044` | Chips, and a map-mode tab that is on |
| Border | `#5a7090` | The edge of a panel, popup, dialog, dice chip and the minimap's camera outline |
| Text | `#f4f6f8` | Off-white body |
| Muted text | `#b7c4d4` | Secondary lines |
| Disabled text | `#8aa0b8` | Also the status dot while commanders are off |
| Error | `#f0a8a8` | Error text on navy surfaces, and the border of an error toast. The toast's own text is the normal text color |
| Button face | `#115e59` | Every button, with white text |
| Button border, accent edge | `#7dcec8` | Also the focus outline, the mark of the selected tab, and the status dot while commanders are ready |
| Button hover | `#3a6a8f` | |
| Button disabled | `#3b5654`, with `#b5c9c7` text and a `#6b8a87` border | Also a toggle that is off and an unselected tab of a popup. Its hover is `#46625f` |
| Field | `#d4efec`, with `#0b3b37` text and a `#0f766e` border | Text fields, dropdowns and checkboxes are light, so they read as editable. Placeholder text is `#456864` |
| Field disabled | `#9fb8b5`, with `#243e3c` text and a `#6b8a87` border | |
| Planning | `#f0b4c8` | The status dot while a commander plans |
| Orders ready | `#86efac` | The check on a side's chip |
| Selection gold | `#f2c14e` | The ring under a selected stack. A selected order row has a 12% tint of it and a 7 px gold dot |
| Attack crimson | `#B91C1C` | Ranged attacks, strikes, launches, and the reach outline |
| Order-line casing | `#ffffff` at 80% | The outline under every order line |
| Mixed stack | `#b0b0b0` with a `#222222` symbol | A hex with more than one owner |
| Combat mark | `#F5C400` with outline `#8A6D00` | A lightning bolt on a hex where a fight took place, during playback |
| Loss mark | `#E53935` with outline `#8E1C1A` | An X on a hex where a unit was lost, during playback |
| Dice chip | `#1b2838` at 92% | A hit is `#86efac` and a miss is `#8aa0b8` |
| Airplane glyph | `#E8EEF6` with outline `#1A1F28` | A hex with an airport |
| Anchor glyph | `#6EB6F0` with the airplane's dark outline `#1A1F28`, at the user's request | A hex with a seaport |
| City disk | `#F5CC00` with a translucent black rim | A city cell of the close view |

Every button looks the same, whatever it does. A disabled control keeps its place and says why in its tip once tips exist.

---

## Seat Colors

Six seats, each with three shades: **Map** colors territory borders, pieces and lines. **Bar** colors the seat's chip and force bars, and is brighter so it reads on the dark bar. **Text** colors the seat's name on a navy surface.

| Seat | Map | Bar | Text |
|---|---|---|---|
| 1 | `#115E59` | `#1B8A82` | `#7DCEC8` |
| 2 | `#9D174D` | `#B02A62` | `#F0B4C8` |
| 3 | `#C2410C` | `#EA580C` | `#FDBA74` |
| 4 | `#2563EB` | `#3B82F6` | `#A9C1F5` |
| 5 | `#6B21A8` | `#8B3FD1` | `#D3B4F0` |
| 6 | `#CA8A04` | `#E0A416` | `#FDE08A` |

Neutral, the side of units that nobody plays: map `#141414`, hex outline `#1F1F1F`, bar `#9CA3AF`, text `#D9D9D9`.

The user chose the map colors of seats 5 and 6 on December 13, 2026. The bar and text shades of those two were derived from them, so the interface has a lighter shade of each.

### Crack Colors

The cracks on the disk of a damaged unit are `#080C0E` with a thin edge of `#BDB7A4` on one side, so that they read on a dark side color. They fade with the piece.

### Chart Colors

The charts dialog colors stances, postures and agreement levels, and takes seat colors from the table above.

| Kind | Value | Color |
|---|---|---|
| Stance | hostile | `#E24B4A` |
| Stance | wary | `#EF9F27` |
| Stance | neutral | `#9AA5A3` |
| Stance | cordial | `#5DCAA5` |
| Stance | friendly | `#7FB93A` |
| Posture | overland | `#C08A4E` |
| Posture | maritime | `#4BA3E3` |
| Posture | strangle | `#B07CD8` |
| Posture | blitz | `#F2C14E` |
| Agreements | one, two, three or more active | `#4F6F99`, `#7D9CC4`, `#B3C9E6` |

### Where Two Colors Come Close

- **Seat 3 and attack crimson.** Seat 3's orange sits near the crimson of attack lines. Attack lines therefore also differ by dash pattern and arrowhead. Every order line has the same pale casing, so the casing does not tell them apart.
- **Seat 6 and selection gold.** Seat 6's gold sits near the selection gold. A selection is therefore also a ring on the ground and a bold row, never only a color.

---

## The Numbered Seat Flag and the Origin Flag

The client has two kinds of flag, and they are different things.

- The **numbered seat flag** is a small block in the seat's map color with the seat's number in bold white. It is the reference's opponent badge, the size of a country flag: 1.125 by 0.75 times the text size, with the digit at 0.65 times. It stands beside every seat name: in the top bar, the lobby, the stack callout, the selection panel and the end-of-match dialog. Where only plain text is possible, the number follows the name, as in "Human (2)".
- The **origin flag** is the picture of a country or subdivision that a unit was born in. It stands beside a unit's name in the stack callout and the selection panel. It carries no seat meaning. A unit of seat 2 born in France shows the French flag, and the numbered seat flag appears beside the seat's name, not beside the unit.

Origin flags come from one generated picture (built by `tools/flag_atlas`). A code with no picture shows a neutral placeholder.

---

## Map Colors

The terrain palette (the default is Fewer, with Classic, Calm, Standard, Topographic, Nautical and Night as the Map palette setting), hex edges and relief are described in [ux-specification.md](ux-specification.md), Map Look. Territory, exploration, pieces, marks and the colors of the sea are in [ux/map-surface.md](ux/map-surface.md), and order lines in [ux/map-overlays.md](ux/map-overlays.md).

A color that tells something about a seat or a selection is never lit by the sun, so it shows on the screen as it is in this guide.

---

## Controls

- **Buttons** have 13 px text with 6.4 px of padding above and below and 12 px at the sides, and are one size per row. Every button, an icon button or a close cross included, is at least 30 by 30 px, the size of the new-game screen's randomize button. `ChromeMetrics.ButtonSide` holds the value and `ButtonFloor` keeps it for every `Button` and `OptionButton` that enters the scene tree. The buttons of the unit and build pop-ups (the stack callout and the build, hire and multi-build pop-ups, in `ButtonFloor.PopupGroup`) have two thirds of that floor, 20 by 20 px (`ChromeMetrics.PopupButtonSide`), at the user's request (December 24, 2026). The chat panel's tabs, which are not `Button` nodes, take the same 30 px height. Check boxes, check buttons, radio buttons and the markers drawn on the map (the build and hire badges and the battle magnifiers, in `ButtonFloor.FreeGroup`) are not buttons here and keep their own size. Element documents give this floor as a reference to this rule and do not repeat it. Focus shows as a 1 px outline in the accent edge color. A button that opens a popup shows no arrow unless a menu follows.
- **Checkboxes** are small light teal boxes, 0.85 times the base size, with a dark check. A toggle button shows its state by its face and by a mark or a sign, never by color alone.
- **Dropdowns** are light fields with a chevron.
- **Dialogs** are centered over a 50% black backdrop, at least 300 px wide, with 12 px of padding on all four sides and 12 px between blocks (`ChromeMetrics.FrameInset` and `FrameGap`). The title is 18 px semibold, the text 14 px and centered, and it takes its own width, at least 300 px and at most 640 px or what the visible map leaves (`DialogTextWidth`), so a sentence wraps only when it must, and the buttons have 8 px by 16 px of padding. Settings is at least 440 px wide, grows to the width of its visible page, and sits over a 55% backdrop, and a click on the backdrop closes it.
- **Frames** of every dialog, popover and panel pad 12 px on each side with 12 px between their blocks, and a compact map popup (stack callout, build and hire popup, legend, toasts, message window, selection panel) pads 8 px with 8 px between blocks (`CompactInset` and `CompactGap`). A form's rows and a table's cells keep their own spacing inside a frame.
- **Panels** can fold. A folded panel leaves a handle so that it can come back, and a fold never loses what was typed or chosen in it.
- **Tips** appear one second after the pointer rests on a control ([ux/control-tooltips.md](ux/control-tooltips.md)).
- **Bars and spinners** show machine work. A bar is 12 px high on a dark track with an accent-colored fill (`ChromeColors.Accent` on `Divider`, with a `Border` outline), and shows when the work can take 10 seconds or more. It turns into a flowing stripe, 30 percent of its width, when progress cannot be measured or has not moved for 5 seconds. A spinner is a ring with a bright quarter that turns, 16 px in a button or a row and 32 px in a panel, and shows when work with no bar takes more than 2 seconds. Under reduced motion the stripe and the ring do not flow or turn: the bar or ring pulses its opacity slowly in place. A bar or spinner that stands for work in an area sits in the middle of that area, across and up and down: the visible map for work of the map (`WorkPlacement`), and the whole map area under the top bar for the new-game screen's map, which the setup panel only floats over. An inline spinner stays beside its control and is centered on that control's line. The rule is `ProgressLook`, the drawing is `WorkBar` and `WorkSpinner`, and [ux/notifications-and-feedback.md](ux/notifications-and-feedback.md) says which work gets which.

---

## Layout

- The top bar is fixed at the top and 44 px high. The console docks on the right, with 340 px of content and a 56 px rail, and is folded when a match starts. Ready sits at its foot.
- Floating panels sit 12 px in from the edges of the map beside the console. The minimap is at the top left and 280 px wide, the selection panel at the bottom left, the map scale at the middle of the bottom edge, and the chat panel and the map toast at the bottom right. A commander's messages show in a band at the top. The new-game panel sits at the top left and is 432 px wide.
- Panels leave as much of the map free as they can, and each can fold.
- A popup closes on a press outside it and on Escape. Popups never stack.

---

## Application Guidelines

- **Turn and phase clarity.** The player always sees whose turn it is, which phase it is, and what the match is waiting on. The Ready button's label and second line carry this. See [ux/modes-and-transitions.md](ux/modes-and-transitions.md).
- **Fog and uncertainty.** What a seat cannot see is shown as not seen. An enemy last seen somewhere keeps a muted marker. Nothing the seat cannot know is drawn.
- **AI transparency.** An AI seat is named and numbered like any other. Its commander is a scripted stand-in until the model commanders arrive.
- **Error feedback.** A refused order says why, once, in the map toast. See [ux/notifications-and-feedback.md](ux/notifications-and-feedback.md).

---

## Known Deviations

Differences from the reference that stay, with their reasons:

- **Six seats.** The reference has four. The user chose the colors of seats 5 and 6.
- **The numbered flag** stands beside every seat name, human or AI, where the reference uses a dot or numbers only the AI opponents. The user chose this, because names may repeat.
- **Padding.** The reference pads its frames from 8 to 32 px. One value of 12 px for frames and 8 px for compact popups replaces them, at the user's request for consistent and minimal borders.
- **Button size.** The reference draws some buttons at 18 px (its compact square and close buttons). Every button is at least 30 by 30 px here, at the user's request, so the remove button beside Randomize is as large as Randomize. The unit and build pop-ups' buttons are at least 20 by 20 px, also at the user's request.
- **Side names** in the top bar are 14 px, where the reference has 13.5 px, because Godot's font sizes are whole pixels.
- **The map's** own differences, the darker water among them, are listed in [ux/map-surface.md](ux/map-surface.md).

---

## Related Documents

- [ux-specification.md](ux-specification.md)
- [licensing-and-data-v1.md](licensing-and-data-v1.md), for the flag pictures
