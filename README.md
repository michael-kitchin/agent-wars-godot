# Agent Wars (Godot Port)

A Godot 4.7 .NET port of [Agent Wars](https://github.com/michael-kitchin/agent-wars), a turn-based grand strategy game on a real-Earth hex map where opponents are large language models. The port keeps the game's rules and AI, adds multiplayer from the ground up, and moves the client to Godot with C#.

**Status:** early build. The solution and a console program exist. The map packs and their loader, the pipelines, the hex geometry, the terrain cover rules, the match state with its opening units, the home loss, knockout and win rules, movement, standing orders, fog of war, control, production, fortifications, credits and mercenaries are ported, and the host plays them for human and AI seats on any map. Combat, air power and weather are ported too, and units fight. Cargo orders and Neutral's transports are ported too. The AI's prompts, tools, replies and consultation loop are ported, and a model can lead an AI seat when the console names one and the environment holds a key, or when the player gives the side a key and a model on the new-game screen. No automated test calls a real model. Messages, stances and agreements are ported too: players and AI commanders write to each other, model-led commanders talk before their orders, and they make agreements within limits that the host seat can change. The Godot client shows what the commanders say, and players write to other sides from its chat panel. Tactical battles are ported too, with the talks and truces inside them: the host plays them for human and AI seats, and a model can lead an AI party. An observer of a match between AI sides watches the battles that the host offers on the same tilted map, with a battle header, the force bar, each beat's dice and a result, when the new-game screen or the console turns AI-only battles on. A player fights a battle from the list that Ready offers or from a marker on a contested hex, with every kind of order, its cargo edits, the hex tips, a report of each beat and a summary at the end, and the game then presses Ready for the player. A match with a human seat offers those battles by default, and the game menu's Offer tactical battles switches the list off; an observed match starts with AI-only battles off. The host writes every match it hosts to a file, with a history of each step, and loads one: the console's `--load` and the client's `load=` open a saved match and play it on, with a seat turned over to the AI or given back, and the client keeps the newest five automatic saves. The multiplayer lobby also opens a saved match. The game menu's Save game… copies the running match to a file, and Load game…, on the game menu and the new-game screen, opens a saved match in solo play from a list of the newest ones or with Browse…, and a file that Save game… wrote always as a copy. The host player of a match between computers loads one from the game menu too, which ends that match for everyone and opens the saved match in a new lobby. The title screen offers Continue, the newest unfinished saved match, and Load game. P and the game menu's Playback… step back through the turns of the running match, as the seat saw them, and inside a battle through its beats, and replay a finished match from its file on the computer that hosted it.

The Godot client opens on a title screen, leads from it to a new-game screen, and plays a match in its own process. It draws the map as raised terrain from the seat's view, with territory borders, unit coins, marks and a minimap, and the coastline, national and state borders, roads, railways and place and city names. A human can give every kind of order, and loads and lands units from the stack callout, sets build queues on the map and hires mercenaries there. Each resolved turn is summed up in a toast and in the Reports tab. The console's Orders, Reports and Command tabs are built, with the commanders' cards and activity log on Command, and its Build and Forces tabs list every build queue and unit of the seat, and its Players tab, built for a match between computers, is shown disabled in solo play. People play one match together over a network: one hosts and opens the lobby, the others join by address, and every seat is a peer whether a person or an AI commander plays it. The host's New match brings the same people back to a lobby after a match. The minimap has its tabs, a legend and the weather, tech and production layers. Hovering a hex shows its facts, and the Settings dialog holds the match's options and the options of this computer. What the AI commanders say shows in a window and is kept in Reports, and the host records every side's statistics each turn. The charts dialog, on the C key, shows them as line charts with the AI commanders' stances, agreements and postures turn by turn. Each resolved turn plays back with its dice, and an all-AI match can be observed. A finished match shows its result on the new-game screen, with every side's place, status, commander and cost. Scripted commanders play the AI seats that have no model or key, and a side that has both is led by its model. The interface follows the reference's, and each element document in `doc/ux/` lists what still differs and why. The map has terrain hints and urban blocks, ground materials, shallow water with a glint and waves, softer shadows with ambient occlusion and a faint haze, and a camera that glides. Coins have a lit rim and raised unit symbols, marks and lost coins move, and flights, strikes and missiles arc.

The client also opens recordings of the Electron game and replays them turn by turn on the same map, with the sight lines, the charts and the result of a finished match. It cannot continue an Electron match.

The client also keeps a proof of the 3D map, which draws any of the 24 maps with sample units and can open a battle on one hex.

The Electron build (3.10.3) remains the live game.

Start with [doc/README.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/README.md). The plan is [doc/devleopment-plan-godot-v2.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/devleopment-plan-godot-v2.md).

## Install

The downloads are on the [releases page](https://github.com/michael-kitchin/agent-wars-godot/releases). Each release has one archive for each platform, and `SHA256SUMS.txt`, which lists all of them. The game is not signed yet, so Windows and macOS warn about an unknown publisher.

### Install on Windows

1. Unzip the download anywhere and start `AgentWars.exe`.
2. Windows shows "Unknown publisher", and SmartScreen may say it protected your PC. Choose More info, then Run anyway.
3. To check the download, run `Get-FileHash -Algorithm SHA256 <the zip>` in PowerShell and compare the result with the line for the zip in `SHA256SUMS.txt`.

### Install on Linux

The Linux download is a `.tar.gz` for 64-bit x86 machines. It was built and started in a clean Ubuntu 24.04 container with no display. A person has not yet tested it on a desktop, so please [report](https://github.com/michael-kitchin/agent-wars-godot/issues) what you find.

1. Install what the game needs. On Ubuntu 24.04 that is two libraries and a graphics driver with Vulkan support. Other distributions have packages of the same kind.

   ```sh
   sudo apt install libicu74 libfontconfig1 mesa-vulkan-drivers
   ```

2. Check the download: `sha256sum --check --ignore-missing SHA256SUMS.txt`, in the folder that holds both files.
3. Unpack it with `tar -xzf <the archive>` and start `./AgentWars.x86_64` in the new folder. The program and the host program are already executable.

A model key that you type is kept in memory only on Linux, so type it again each time you start the game.

### Install on macOS

The macOS download is a universal build, an app in a zip. It has been exported but never started, because no Mac was available to test it, and it is not notarized. It waits for a test on a real Mac and for signing, so there may be a problem that nothing has shown yet. If you want to try it, unzip it, remove the quarantine mark from the folder with `xattr -dr com.apple.quarantine <the unpacked folder>`, and open `Agent Wars.app`. [doc/dedicated-host.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/dedicated-host.md) has the steps for its host program.

### Models and Keys

Each AI commander is led by a language model that you pay for through [OpenRouter](https://openrouter.ai). Make an account there, create a key, and type it into the commander's settings on the new-game screen, with the model you want. A side with no model or no key is played by a built-in commander that makes no model calls, so you can play without a key. A key that you type is saved encrypted for your Windows account on Windows. The game never writes a key to its log or to a match file.

### How to Play

[doc/how-to-play.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/how-to-play.md) is the player's guide, from the new-game screen to the end of a match. The game's menu entry How to play and the Help button on the top bar open it in your browser.

## Preview

The first download is the preview, `0.1.0-preview.1`. It is playable but not polished. The rules passed their parity check against the Electron game on December 19, 2026 ([the evidence](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/parity-gate.md)), and the port, as built from this code, has fixed that game's own bugs. The preview download may still have them, and the next download does not. You can start a match on any of the 24 maps, play with friends over a network, fight tactical battles, watch an all-AI match, save and load a match, replay it, and open a recording of the Electron game. On the wide global view the Production layer is a little slower than the rest of the map. The plan is in [doc/devleopment-plan-godot-v2.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/devleopment-plan-godot-v2.md).

## Play With Friends

Two to six sides can play one match over a network, each led by a person or by an AI commander. One player hosts, and the match runs on that player's computer. Everyone needs the same version of the game. Only the host needs a model key, and only when a model leads a side.

**To host:**

1. On the title screen, choose Host multiplayer. Pick the map and the options, and set each seat to Human, AI or Closed.
2. Press Open to players. Choose a password, keep the port at 47800 unless you need another, and confirm. Nobody can join before you do this. The window then lists your computer's addresses on your own network.
3. Give your friends the address, the port and the password.
4. Press Start game when every Human seat has a player and each player has picked a home.

**To join:** choose Join multiplayer, type your name, the host's address and the password, take a seat, and pick a home.

**The firewall.** The first time you open the game to players, Windows may ask whether it may use the network. Allow it on private networks for a game at home. On Linux, open the TCP port in your firewall tool. Friends on the same network need nothing else.

**Over the internet.** Your router must pass the port on to your computer. Look for "port forwarding" in the router's settings, and forward TCP port 47800, or the one you chose. Then give your friends your public address, which the router's status page usually shows. The game doesn't set this up for you, and it has no relay and no matchmaking.

**The password.** Choose a long one that you use nowhere else, and tell it only to the people you invite. Without one, anyone who can reach your computer can join, and your friends can't tell whether they reached your computer or somebody else's. The connection is encrypted either way.

**When someone drops or leaves,** the seat is kept for them, and they can come back with Rejoin on the join screen. Meanwhile the side follows its standing orders. The host can choose other rules in the lobby, such as pausing to ask or a turn timer.

**When the host leaves,** the match ends for everyone. The game saves every turn, so the host can open it again later: choose Host multiplayer, then Load saved match, and let everyone join again. During a match, the host can also choose Load game… in the game menu, which ends the match for everyone and opens the saved match's lobby. After a finished match, New match takes the same people back to the lobby.

**A host with no player.** If you're used to a command line, you can also host with no window and no player, on a machine that stays on. Every download holds the program and a guide to it: `DEDICATED-HOST.md` beside the game, with a sample settings file, `dedicated-host.json`. The same guide is [doc/dedicated-host.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/dedicated-host.md) on GitHub.

## Reporting and Building

**Reporting a problem.** Open Settings, choose About and press Open log folder. On Windows the folder is `%APPDATA%\Godot\app_userdata\Agent Wars\logs`. Attach `godot.log` to a GitHub issue or an email. When the problem was in an earlier run, also attach the newest older `godot*.log`, because each start begins a new `godot.log`. A person who runs the host program (`local`, `host` or `dedicated`) attaches the newest `host-*.log` from `%LOCALAPPDATA%\AgentWars\logs` on Windows, or the file that `--logs` names; the program prints its path at the start. The log never holds a key or a message, and the game's own lines show your home folder as `~`. The game sends nothing anywhere.

**Saved matches.** The game writes every match to a file as it plays, in `%LOCALAPPDATA%\AgentWars\matches` on Windows. Open one with Continue or Load game on the title screen, with Load game… in the game menu, with Host multiplayer and Load saved match, or from a command line with `AgentWars.exe -- "load=<match file>"`. A match file holds what every side did and said, so share one only with people who may read all of it.

**Building from source.** [AGENTS.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/AGENTS.md) lists the commands, from `dotnet build` to the checks, and the setup of Godot 4.7.2 (mono). The owner's steps for publishing are in [doc/release-checklist.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/release-checklist.md).

**The Electron game.** Its [README](https://github.com/michael-kitchin/agent-wars/blob/v3.10.3/README.md) and play documents at tag `v3.10.3` describe the rules and the interface that this port follows.

**Data.** The terrain is derived from EarthEnv land cover, which allows non-commercial use only. See [License](https://github.com/michael-kitchin/agent-wars-godot/blob/main/README.md#license).

## License

Source code written for this port is under the [MIT license](LICENSE). Data terms, including the non-commercial term on the EarthEnv land cover the terrain is derived from, are described in [doc/licensing-and-data-v1.md](https://github.com/michael-kitchin/agent-wars-godot/blob/main/doc/licensing-and-data-v1.md). The packages that ship, and the datasets behind the map packs, are listed in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
