# Documentation Pictures

This tool makes the pictures of the README and the how-to-play guide by running the Godot client, so anyone can make them again. Every picture comes from a scratch profile and scripted commanders. Nothing is read from a player's own folders, and no model, key or recording of a real match is used.

## How a Shot Is Made

1. The tool makes the inputs that the shot needs (a scripted match file, sample battles, a sample match with a fleet, an armor unit and a missile placed, a winter sample match with damaged and decorated units, sample recordings) once per run in the scratch folder.
2. It starts the client with `--resolution WxH`, fresh `APPDATA` and `LOCALAPPDATA` folders for each shot, a `matches=` folder in the scratch folder for a shot that loads, starts or hosts a match (the client's default matches folder does not follow `LOCALAPPDATA`), the shot's launch options, `screenshot=<scratch png>` and `docshot=<name>`.
3. The client's `docshot=` option puts the presentation into the named state through the same methods that a player's input calls, waits until it has settled, saves the whole window and writes `<picture>.json` beside it with the crop rectangle in window pixels.
4. The tool crops at 100% scale and writes the PNG into `doc/media`. The rectangle comes from the client's own controls, so a layout change never silently cuts a picture.

## The Manifest

`shots.json` has one entry for each picture:

| Key | Meaning |
|---|---|
| `file` | The PNG's name in `doc/media`, unique |
| `size` | The reference's size. Exact for `full` and `transparent`, a target for `crop` |
| `kind` | `full` (the whole window), `crop` (a control) or `transparent` (a node on a transparent background) |
| `window` | The window size of a crop or a transparent shot. It defaults to `size`, and a full picture may not have another one |
| `docshot` | The name that `docshot=` takes, or an empty name for a picture of the map proof, such as a close view of weather. An empty name passes no `docshot=`, needs `kind` `full` and no input, and the tool writes the sidecar itself with no crop |
| `inputs` | The inputs to make first: `western-europe-match`, `observed-match`, `sample-battles`, `sample-orders`, `sample-service` or `sample-recordings` |
| `options` | More launch options for the client |
| `padding` | Pixels to grow a crop by, stopping at the window |

## Running It

```powershell
$env:GODOT_PATH = [Environment]::GetEnvironmentVariable('GODOT_PATH', 'User')
dotnet build
python -m tools.doc_shots --list
python -m tools.doc_shots --scratch <folder outside the repository> [--only title-screen.png,global-preview.png] [--output <folder>]
python -m unittest tools.tests.test_doc_shots tools.tests.test_doc_media
```

`--output` defaults to `doc/media`. The scratch folder is required and is refused when it lies inside the repository. The tool exits with 1 and names the shot when Godot's output holds an error, when no picture or crop rectangle appears, when a full or transparent picture has the wrong size, or when a crop lies outside the window. It prints file names only, never a path under a profile.

A borderless window of the asked size is made by the client, because the development screen's work area is 1040 pixels high and a titled window cannot show a 1,036 pixel picture.

## How the Guide Follows the Reference

The how-to-play guide follows the Electron game's guide section by section, and describes the port.

### Pictures the Guide Still Lacks

The Electron game's guide shows some pictures that the port's guide lacks, each for a reason that this tool can't get past yet:

- **Beat 8 of a battle.** The battles that scripted commanders fight end quiet, with no dice to show, and a battle that a person fights needs a person's orders.
- **The commanders' words window.** Scripted commanders write no words. For the same reason the stance and agreement strips of the Charts stay empty and have no pictures.
- **A march ordered in a battle.** The battle movement pictures show the preview of a route that the pointer rests on, in a saved battle between two sides.

### Pictures From a Placed Match

A fresh match has no ship that carries ground units, no enemy in range at the start and no missile. The sealift, second ranged-attack and missile launch pictures come from a saved match that a test writes, with those units placed near the first side's home and fog of war off. The pictures show what the client draws for those units. The tool orders the launch before it takes the missile picture, so that the dotted line shows.

### Pictures From a Placed Winter Match

A fresh match has only whole, Green units, in the month it starts. The pictures of the port's own sections on damage, ranks and weather attrition come from a saved match that `SampleServiceMatchTests` writes: turn 30 of a Western Europe match in January, with fog of war off, step losses on and every bonus at Default. Near the first side's home it places three lone armor units and a stack of three, each whole, with one step lost and with two, an Old Guard armor unit and a Veteran mercenary air unit with service records, and two armor units in snow, one Green and one Veteran. The doc shots find these units by the ordinals of their IDs, which the test and `DamageDocShots` and `TipDocShots` in the client share.

The update picture presses Start and Ready, and the scripted commanders play the turn. The test tries seeds until that turn damages a unit of the first side in a fight, repairs one in its home city and wears one down in snow, and stores the first such seed, so the update names all three.

### Parts the Guide Leaves Out and Adds

Some parts of the Electron game's guide are left out because the port doesn't have them: the video condenser, the `recordings` folder written at the end of a match, the legend's menu of map themes, and the note that a second copy of the game brings the first one's window forward.

The port's own parts are the camera, up to six sides, a key for each commander on the new-game screen, the built-in commander, Network Play, and Recordings of the Electron Game.

## Before You Commit a Picture

Open it and check that it shows no path, profile or user folder, machine name or real person's name. Panels that show a path, such as the About tab's log folder, stay out of the pictures.
