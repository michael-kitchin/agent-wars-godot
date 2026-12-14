# Flag Atlas

Builds the one picture that holds every unit origin flag, and its index.

## What It Makes

- `AgentWars.Godot/Assets/Flags/flags.png`: every country flag and each subdivision flag that a regional map pack names, each drawn to fit a 60 by 40 pixel box, with a placeholder flag first.
- `AgentWars.Presentation/Style/flags.json`: the box size, the number of columns and the code of each box in order. `FlagAtlas` reads it.

The reference holds about 2,080 flag files, about 80 MB. The pictures here are far smaller, and the SVG files are never copied into this repository.

## When to Run It

Only when the codes in the map packs or the reference tag change. A normal build, the tests and the pull request checks do not run it.

```powershell
$env:GODOT_PATH = [Environment]::GetEnvironmentVariable('GODOT_PATH', 'User')
python -m tools.flag_atlas.build --reference ../agent-wars-public
```

It reads the flag files with `git archive` at tag `v3.10.3` into a temporary folder and removes it afterwards. The drawing runs in Godot, headless, in a temporary project outside the repository. It fails and writes nothing if a flag cannot be drawn or comes out blank.

## Notices

The country flags come from hampusborgos/country-flags and the subdivision flags from iso3166-flags. Both have sections in `THIRD-PARTY-NOTICES.md`.
