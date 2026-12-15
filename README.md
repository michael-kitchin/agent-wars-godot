# Agent Wars (Godot Port)

A Godot 4.7 .NET port of [Agent Wars](https://github.com/michael-kitchin/agent-wars), a turn-based grand strategy game on a real-Earth hex map where opponents are large language models. The port keeps the game's rules and AI, adds multiplayer from the ground up, and moves the client to Godot with C#.

**Status:** early build. The solution and a console program exist. The map packs and their loader, the pipelines, the hex geometry, the terrain cover rules, the match state with its opening units, the home loss, knockout and win rules, movement, standing orders, fog of war, control, production, fortifications, credits and mercenaries are ported, and the host plays them for human and AI seats on any map. Combat, air power and weather are ported too, and units fight. Cargo orders and Neutral's transports are ported too. The AI's prompts, tools, replies and consultation loop are ported, and a model can lead an AI seat when the console names one and the environment holds a key, or when the player gives the side a key and a model on the new-game screen. No automated test calls a real model. Messages, stances and agreements are ported too: players and AI commanders write to each other, model-led commanders talk before their orders, and they make agreements within limits that the host seat can change. The Godot client shows what the commanders say, but has no chat panel for writing yet. Tactical battles, and the talks and truces inside them, are not ported yet. The host writes every match it hosts to a file, but cannot load one yet.

The Godot client opens on a title screen, leads from it to a new-game screen, and plays a match in its own process. It draws the map as raised terrain from the seat's view, with territory borders, unit coins, marks and a minimap. A human can give every kind of order, and loads and lands units from the stack callout, sets build queues on the map and hires mercenaries there. Each resolved turn is summed up in a toast and in the Reports tab. The console's Orders, Reports and Command tabs are built, with the commanders' cards and activity log on Command, and its Build, Players and Forces tabs are shown disabled. The minimap has its tabs, a legend and the weather, tech and production layers. Hovering a hex shows its facts, and the Settings dialog holds the match's options and the options of this computer. What the AI commanders say shows in a window and is kept in Reports, and the client keeps the history of their agreements, stances and postures for the charts milestone. Each resolved turn plays back with its dice, and an all-AI match can be observed. Scripted commanders play the AI seats that have no model or key, and a side that has both is led by its model. The interface follows the reference's, and each element document in `doc/ux/` lists what still differs and why.

The client also opens recordings of the Electron game and replays them turn by turn on the same map, with the sight lines and the result of a finished match. It cannot continue an Electron match.

The client also keeps a proof of the 3D map, which draws any of the 24 maps with sample units and can open a battle on one hex.

The Electron build (3.10.3) remains the live game.

Start with [doc/README.md](doc/README.md). The plan is [doc/devleopment-plan-godot-v2.md](doc/devleopment-plan-godot-v2.md).

## License

Source code written for this port is under the [MIT license](LICENSE). Data terms, including the non-commercial term on the EarthEnv land cover the terrain is derived from, are described in [doc/licensing-and-data-v1.md](doc/licensing-and-data-v1.md). The packages that ship, and the datasets behind the map packs, are listed in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
