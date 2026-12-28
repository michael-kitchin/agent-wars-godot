# Documentation Pictures

This tool makes the pictures of the README and the how-to-play guide by running the Godot client, so anyone can make them again. Every picture comes from a scratch profile and scripted commanders. Nothing is read from a player's own folders, and no model, key or recording of a real match is used.

## How a Shot Is Made

1. The tool makes the inputs that the shot needs (a scripted match file, sample battles, a sample match with a fleet, an armor unit and a missile placed, sample recordings) once per run in the scratch folder.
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
| `inputs` | The inputs to make first: `western-europe-match`, `observed-match`, `sample-battles`, `sample-orders` or `sample-recordings` |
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

## Before You Commit a Picture

Open it and check that it shows no path, profile or user folder, machine name or real person's name. Panels that show a path, such as the About tab's log folder, stay out of the pictures.
