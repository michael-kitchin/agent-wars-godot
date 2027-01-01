# Vendored Notices

This folder holds the license and notice files of what a build ships but does not compile from this repository. `tools/export_client.py` copies the whole folder into every export as `licenses/`, and a guardrail check and the export itself fail when a folder here is for another version than the one shipped.

| Folder | Files | Source |
|---|---|---|
| `godot-4.8.0/` | `COPYRIGHT.txt`, `LICENSE.txt` | The Godot repository at tag `4.8-stable`, unchanged |
| `dotnet-runtime-10.0.16/` | `THIRD-PARTY-NOTICES.TXT`, `LICENSE.TXT` | The NuGet package `microsoft.netcore.app.runtime.win-x64` version 10.0.16, which is the runtime the Windows export ships, unchanged. The packs of `linux-x64`, `osx-x64` and `osx-arm64` hold the same two files, equal when line endings are ignored, so every platform's export carries this one folder |

Git keeps these files' line endings as they are (`.gitattributes`). When the Godot version or the runtime version changes, replace the folder with one for the new version and remove the old one.
