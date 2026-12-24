# Shot List: Documentation Pictures

The pictures of the README and the how-to-play guide that the doc-shots driver (`python -m tools.doc_shots`) makes. Every entry of `tools/doc_shots/shots.json` is made by a staged client state (`docshot=`). This list says what exists and what does not.

## Made

All of these are in `doc/media` and named by a document:

- Screens and setup: `title-screen`, `global-preview`, `regional-preview`, `no-model-button`, `model-popover`, `start-game-button`, `network-lobby`, `first-end-game`, `load-confirm`.
- Match chrome: `command-tab`, `ready-done-open`, `save-load-menu`, `match-opener`, `status-popup`.
- Orders on the map: `stack-select-1`, `stack-select-2`, `movement-planning-1`, `movement-planning-2`, `ranged-attack-1`, `ranged-attack-2`, `air-strike`, `sealift`, `missile-launch`, `global-fleet-crossing`.
- Economy: `unit-building`, `fortification-map`, `hire-panel`, `credits-topbar`, and the seven `token-*` pictures.
- Tips: `unit-bonuses-armored`, `unit-origin`.
- Messages: `messages-whole-screen`, `messages-typing`, `messages-sent`, `messages-history`.
- Charts and playback: `charts-whole-screen`, `charts-relationship`, `charts-line-graphs-zoomed-out`, `playback-whole-screen`, `playback-expanded`, `playback-last-turn`, `recording-replay`.
- Battles: `tactical-battle-dialog`, `terrain-bonus-movement`, `tactical-road-movement`, `tactical-rail-movement`.

## How the Last Four Were Staged

- `global-fleet-crossing`: `match=global sides=3 seed=7`, fog on. The scene walks the sea outward from the human seat's fleet, takes the farthest hex that open water reaches in as few steps as the grid allows, hovers it, double-clicks it, then selects the fleet again.
- `sealift`, `ranged-attack-2`, `missile-launch`: a saved match from `SampleOrderMatchTests` (`AGENT_WARS_SAMPLE_ORDERS`), loaded with `load=`. It has fog of war off and places a ship with two infantry, an armor unit next to an enemy and a missile with a target in range near seat 1's first unit. `sealift` loads one infantry unit through the slot list and opens the next list. `ranged-attack-2` hovers the enemy for the odds tip. `missile-launch` orders the launch with a double-click, then picks the missile and aims it again.

## Not Made, and Why

| File | Reason |
|---|---|
| `message-popup.png` | Scripted commanders write no words, so no commander message shows. |
| `charts-stance-strip-w-popup.png`, `charts-agreements-strip-w-popup.png` | Scripted commanders record no stances or agreements, so the strips are empty. |
| `battle-beat.png` | Battles of scripted commanders end quiet with no dice, and a battle that a person fights needs a person's orders. |

## Crop Sizes That Differ From the Reference

Crop sizes are targets only. The pictures that came out at another size:

| File | Made | Reference |
|---|---|---|
| `unit-bonuses-armored.png` | 168×120 plus padding | 304×249 |
| `unit-origin.png` | 168×120 plus padding | 273×255 |
| `terrain-bonus-movement.png` | 262×365 | 457×474 |
| `tactical-road-movement.png` | 366×252 | 256×296 |
| `tactical-rail-movement.png` | 351×279 | 346×303 |
| `sealift.png` | 343×294 | 305×314 |
| `ranged-attack-2.png` | 480×320 | 512×298 |
| `missile-launch.png` | 480×463 | 492×301 |

## Open Items

- The `[MK: …]` markers in the README and the guide are the owner's to fill.
- Client fault, logged and not fixed: an `ObjectDisposedException` in `BattleWatchTips.Candidate` (line 91) when a battle ends while the pointer rests on the map.
- The strategic aim draws no crimson line from the shooter to the hovered target before the order is given, though the guide says it does. `ranged-attack-2` shows the odds tip and the reach outline, and the order's line only after a double-click.
