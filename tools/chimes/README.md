# Chimes

Builds the two sounds of the client with the Python standard library, so no outside sound file is needed.

## What It Makes

- `AgentWars.Godot/Assets/Sounds/ready.wav`: one soft tone of about 0.6 seconds, played when Ready becomes usable.
- `AgentWars.Godot/Assets/Sounds/match_over.wav`: the same tone twice, the second a fourth higher, played when the match ends.

Both are 16-bit mono at 44,100 Hz. The sounds are self-made and need no notice.

## When to Run It

Only when the sounds change. `--check` compares the committed files with a fresh build and allows one step of difference per sample, because `math.sin` can differ in its last bit between systems.

```powershell
python -m tools.chimes.build
python -m tools.chimes.build --check
```
