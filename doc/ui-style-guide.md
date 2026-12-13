# UI Style Guide

*Version 0.1, December 2026. Written for G4.1. It takes the reference's `doc/ui-style-guide.md` at tag `v3.10.3` as its source, keeps the parts that apply to the port, and restates them in Godot terms.*

This guide holds the colors, type and control rules that every screen of the Godot client shares. The element documents in `ux/` say what each screen shows. This one says what it looks like. When the two disagree about behavior, the element document wins. When they disagree about a color, this guide wins.

---

## Character

The client reads as a professional operations view, not a toy.

- **Map first.** The map is the workspace. Panels, bars and popups serve it and never cover more of it than they need.
- **Dense but organized.** Strategy players read a lot of numbers. Group them in panels with a clear hierarchy.
- **Restraint.** Muted chrome, one sans-serif family, and bold color only where it carries a meaning: a seat, a selection, an attack.
- **Colour never carries a meaning alone.** Every color has a second cue: a number, a shape, a dash pattern or a ring. The seat colors below are close to other colors in two places, and the rules for those places are written down under Seat Colors.

---

## Building the Chrome in Godot

- One `Theme` resource, built in code by `ChromeTheme` from the values in this guide. No control sets its own colors, fonts or margins, except a seat badge, which takes its seat's color.
- Panels are `PanelContainer` nodes with a `StyleBoxFlat`. Rounded corners are 4 px, borders are 1 px, and a panel's border is the muted steel blue below.
- All interface sits on `CanvasLayer` nodes above the map. Popups share one popup layer. The map is its own viewport and draws nothing of the interface.
- A panel stops mouse input (`MouseFilter.Stop`), so a click on it never reaches the map. A label or an icon that only shows something ignores the mouse.
- Type is one sans-serif family. Sizes run from 12 to 14 px for body and rows, and larger only for the turn and phase. Monospace is only for hex codes and numbers that must line up.

---

## Interface Colors

| Role | Value | Notes |
|---|---|---|
| Panel, popup, toast | `#1b2838` | Console, selection panel, stack callout, Settings, dialogs, toast |
| Top bar and console footer | `#121b27` | Deeper than a panel, so the bar reads as a frame |
| Rail background | `#141f2d` | The console's tab rail |
| Divider | `#243246` | Inside the bar and the rail |
| Border | muted steel blue, `#3a6a8f` at half strength | A panel's edge |
| Text | `#f4f6f8` | Off-white body |
| Muted text | `#b7c4d4` | Secondary lines |
| Error text | `#f0a8a8` | On navy surfaces only. An error toast also has a light-red border |
| Button face | `#115e59` | Every button, with white text |
| Button border | `#7dcec8` | |
| Button hover | `#3a6a8f` | |
| Button disabled | `#3b5654`, with `#b5c9c7` text | Also a toggle that is off and an unselected tab |
| Field | `#d4efec` | Text fields and dropdowns are light, so they read as editable |
| Selection gold | `#f2c14e` | The ring under a selected stack, and a selected row |
| Attack crimson | `#B91C1C` | Ranged attacks, strikes, launches, and the reach outline |
| Combat mark | `#F5C400` | A hex where a fight took place, during playback |
| Loss mark | `#E53935` | A hex where a unit was lost, during playback |
| Airplane glyph | `#E8EEF6` with outline `#1A1F28` | A hex with an airport |
| Anchor glyph | `#6EB6F0` with outline `#0D1F35` | A hex with a seaport |
| City disk | `#F5CC00` with a translucent black rim | A city cell of the close view |

Every button looks the same, whatever it does. A disabled control keeps its place and says why in its tip once tips exist.

---

## Seat Colors

Six seats, each with three shades: **Map** colors territory, coins and lines. **Bar** colors the seat's chip and force bars, and is brighter so it reads on the dark bar. **Text** colors the seat's name on a navy surface.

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

### Where Two Colors Come Close

- **Seat 3 and attack crimson.** Seat 3's orange sits near the crimson of attack lines. Attack lines therefore also differ by dash pattern and arrowhead, and the march and ferry lines of a seat carry a white casing that attack lines lack.
- **Seat 6 and selection gold.** Seat 6's gold sits near the selection gold. A selection is therefore also a ring on the ground and a bold row, never only a color.
- **Seat 1 and seat 2 on the minimap.** The minimap draws a coin dot with the seat's number only when a dot is too small to tell by color.

---

## The Numbered Seat Flag and the Origin Flag

The client has two kinds of flag, and they are different things.

- The **numbered seat flag** is a small block in the seat's map color with the seat's number in white. It stands beside every seat name: in the top bar, the lobby, the stack callout, the selection panel and the end-of-match dialog. Where only plain text is possible, the number follows the name, as in "Human (2)".
- The **origin flag** is the picture of a country or subdivision that a unit was born in. It stands beside a unit's name in the stack callout and the selection panel. It carries no seat meaning. A unit of seat 2 born in France shows the French flag, and the numbered seat flag appears beside the seat's name, not beside the unit.

Origin flags come from one generated picture (built by `tools/flag_atlas`). A code with no picture shows a neutral placeholder.

---

## Map Colors

The map's terrain palette, edges, fog and relief belong to the map proof and are described in [ux-specification.md](ux-specification.md), Map Look, and in the map surface element document. Territory tint uses the controlling seat's map color. Fog grays a hex and leaves its terrain readable.

---

## Controls

- **Buttons** are one size per row, with a minimum height of 28 px. A button that opens a popup shows no arrow unless a menu follows.
- **Toggles** show their state by face color and by a check mark, never by color alone.
- **Dropdowns** are light fields with a chevron.
- **Panels** can fold. A folded panel leaves a handle so that it can come back, and a fold never loses what was typed or chosen in it.
- **Tips** appear one second after the pointer rests on a control. They arrive with the control tooltips of a later milestone.

---

## Layout

- The top bar is fixed at the top. The console docks on the right with a 56 px rail, and starts folded. The selection panel sits at the bottom left, the minimap at the lower right, and the map toast in a band at the top of the map, 12 px in from its edge.
- Nothing overlaps the map unless the player opened it.
- A popup closes on a press outside it and on Escape. Popups never stack.

---

## Application Guidelines

- **Turn and phase clarity.** The player always sees whose turn it is, which phase it is, and what the match is waiting on. The Ready button's label and second line carry this. See [ux/modes-and-transitions.md](ux/modes-and-transitions.md).
- **Fog and uncertainty.** What a seat cannot see is shown as not seen. An enemy last seen somewhere keeps a muted marker. Nothing the seat cannot know is drawn.
- **AI transparency.** An AI seat is named and numbered like any other. Its commander is a scripted stand-in until the model commanders arrive.
- **Error feedback.** A refused order says why, once, in the map toast. See [ux/notifications-and-feedback.md](ux/notifications-and-feedback.md).

---

## Known Deviations

The reference has a light map theme, a battle header with its own colors, a replay panel, chat colors and an update toast. None of these exist yet. The beat-timer and battle colors will join this guide with the tactical battle work.

---

## Related Documents

- [ux-specification.md](ux-specification.md)
- [licensing-and-data-v1.md](licensing-and-data-v1.md), for the flag pictures
