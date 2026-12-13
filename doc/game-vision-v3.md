# Game Vision Document

*Version 3.0, December 2026. The Godot port's product intent, adapted from the reference build's `game-vision-v2.md` (its internal version 3.1, August 2026), with implementation facts brought up to 3.10.3.*

This is the product intent document. **Where a roster, number, cap or phase claim here disagrees with [combat-rules-v4.md](combat-rules-v4.md), the combat rules win, and until the port passes parity, the reference build wins over both** ([README.md](README.md)).

---

## What I'm Building

A turn-based grand strategy wargame on a real-Earth hex map, where every side, human or AI, plays through the same fog of war, the same incomplete picture and the same simultaneous turn resolution. AI sides are commanded by large language models through OpenRouter, using player-provided API keys. In the port, several people can play in the same match, against each other and against AI commanders.

The game plays like Axis & Allies at its core: a small, diverse unit mix, straightforward economics, and decisions driven by geography rather than spreadsheet optimization. It does so on a detailed global or regional map derived from real geospatial data, with fog of war that makes every side's view subjective and incomplete. Think "Axis & Allies meets Diplomacy, with a software referee."

This version of the game is a port. The Electron build (3.10.3) is complete and playable, and it remains the live game until this one beats it. The port keeps the game's rules and its AI and changes three things: the engine (Godot with C#), who can play (multiplayer from the ground up), and how the map looks (a tilted 3D map).

## Why Port It

- **More people can play.** The Electron build has one human seat. Multiplayer lets friends play one match together, with or without AI commanders.
- **The map can look better.** The Electron map is a flat Leaflet map. The Godot map is a tilted, relief-shaded campaign map. The visual pass tests whether playtesters and viewers find it clearly better.
- **The port is the lesson.** A spec-driven, agent-executed port of a large application into a new language and runtime, checked against the working original, is the modernization problem many organizations have. Agent Wars has been a learning vehicle from the start; this is its next lesson.

## What Makes This Different

**LLM-powered opponents.** Every AI side reasons through a suite of deterministic tool services: querying what it can see, assessing terrain, estimating combat, issuing orders. The model handles strategy and the tools handle precision. Players choose the model behind each AI side and pay through their own OpenRouter key, so no server infrastructure is needed and players control the cost and quality of their opponents. In a networked match, the host pays for every AI side.

**Commanders that talk.** AI commanders send short messages, keep private stances, make and break private agreements, and broadcast propaganda to their own people. In a multiplayer match, people talk to each other and to the commanders through the same chat panel. Agreements are never enforced by the engine. Only one side wins.

**Two-level command: strategic and tactical.** The map works at two scales on Uber's H3 hierarchical hex grid. The strategic level is where you commit forces, manage the economy and set the war plan: H3 resolution 1 on the global map, or 2 or 3 on one of 23 regional maps. A tactical battle zooms three resolutions finer into one contested hex plus three rings of neighbors, and the rest of the map waits. Battles are optional: fight them, or let the engine resolve with strategic dice.

**Subjective fog of war.** With fog on, no side sees the true state of the board. Each side sees what its units can see, and last-known enemy positions fade. AI sides get only their own view through the same services. In the port, the host sends each player only their own view, so fog holds even against a modified client.

**WEGO simultaneous resolution.** Every side issues orders, then all orders resolve at once. This planning-and-anticipation rhythm suits LLM reasoning: commit to a plan on incomplete information, like a real commander. It also suits networked play: nobody waits for anyone's moves to play out, only for everyone to be ready.

**Land, sea and air, plus a missile.** Infantry and armor hold and break ground, naval units control the sea and carry troops, air units strike, scout and carry infantry from their bases, and a missile destroys production from across the map. Fortifications, credits and mercenaries round out the economy.

## The Map

**Strategic level.** The global map has about 842 hexes, each roughly the size of Ukraine. Each of the 23 regional maps has 242 to 608 hexes at resolution 2 or 3. Terrain comes from real land cover and topography, cities come from real urban areas, and weather follows real monthly climate. Production comes from city cells, so the economy follows the real geography of cities.

**Tactical level.** A battle shows the contested hex's 343 child cells (286 under one of H3's pentagons) plus three rings of neighboring cells, three resolutions finer. Terrain matters here: mountain passes, river valleys, coastal approaches, forests, roads and rails.

**Presentation.** The Electron build draws a flat map over a self-hosted hillshade. The port uses a tilted 3D map with exaggerated relief, light terrain details and coin-like unit tokens, chosen in its UI design phase (December 11, 2026). A proof of that map was built and tested in G2.4, before the rest of the client, and the user accepted it on December 12, 2026. The target is a stylized campaign map in the spirit of a Total War campaign map, not Total War fidelity.

## Unit Roster: Design Approach

The roster process carries over unchanged:

1. **Start from the hex scale.** What formation operates at this resolution, and what moves through one hex in one turn?
2. **Define roles before stats.** Each type must do something no other type does.
3. **Ensure asymmetric matchups.** Every type has a matchup where it is strong and one where it is vulnerable.
4. **Keep it LLM-legible.** A few types with obvious trade-offs produce better AI reasoning than many types with subtle differences.
5. **Expand only through playtesting.** Never add a type because it seems like it should exist.

| Unit | Role |
|---|---|
| Infantry | Cheap; holds ground and cities |
| Armor | Breaks through; fires into an adjacent hex |
| Naval | Controls the sea, bombards coasts, carries ground units |
| Air | Strikes and scouts from airports, carries and drops infantry, destroys infrastructure |
| Missile | Built once, never moves, destroys production at long range, then is gone |

Stats, costs, caps and build rules are in [combat-rules-v4.md](combat-rules-v4.md). In a tactical battle, each strategic unit splits into sub-units of the same type.

## The Interface

The interface stays map-first: a top bar, a console docked on the right with tabs, a selection panel on the map, and a chat panel, as in the Electron build's docked-console layout. Interaction is mouse-driven with keyboard accelerators. Panels are collapsible and subordinate to the map. One interaction mode is active at a time, and Escape always returns to the base map.

The port adds the surfaces multiplayer needs: hosting and joining a match, claiming a seat, seeing who is still planning, and human-to-human messages ([multiplayer-v1.md](multiplayer-v1.md)).

Dense data UI is Godot's weakest area compared with the web, and it is the port's largest risk. That is why UI design is its own phase, on paper, before any client code ([devleopment-plan-godot-v2.md](devleopment-plan-godot-v2.md)).

## Who This Is For

Strategy wargame players frustrated by scripted AI opponents that cheat instead of think. The audience skews older, technical and patient: people who play Hearts of Iron IV, Strategic Command, Unity of Command or Combat Mission and wish the AI were smarter. They value transparency in game systems and find "bring your own AI" intriguing rather than intimidating.

The port adds a second audience: small groups of friends who want one long match together, with AI commanders filling the empty seats, or with no AI at all. And it keeps a third: people who watch AI commanders fight on YouTube and at talks. More on fit in [market-fit-v1.md](market-fit-v1.md).

## Multiplayer

Any mix of human and AI sides, from two up to the map's maximum (six on the global map, three to six on a regional map), including matches with only humans or only AIs. A single-player match is a match with one human side. The host owns the match and pays for its AI commanders. The first release supports LAN and direct connection. Matchmaking, relays and asynchronous turn exchange come later, if at all. The design is in [multiplayer-v1.md](multiplayer-v1.md).

## How I'm Building It

Godot 4.7 .NET with C# for all production code. The rules engine is a C# library with no Godot dependency, tested headless. H3 through pocketken.H3. SQLite for persistence. OpenRouter for every model call. The generated map, terrain, weather and naming packs, and the Python pipelines that build them, carry over from the Electron build. Architecture: [architecture-v1.md](architecture-v1.md).

Development is agentic, as before: Cursor, a four-prompt cycle of plan, audit, implement and audit, and no hand-authored production code. The Electron build is the reference. Its documents are the input, and its recordings check the result.

## How I'm Shipping It

Free builds on GitHub, source included, under the MIT license, for Windows, Linux and macOS. The Windows and macOS builds are signed. A playable preview comes out before the full release ([devleopment-plan-godot-v2.md](devleopment-plan-godot-v2.md), The Preview Release). A free Steam build follows the full release. No monetization is planned. The terrain derived from EarthEnv consensus land cover is under a non-commercial license, so a paid build of any kind waits on permission from its authors or on replacement data ([licensing-and-data-v1.md](licensing-and-data-v1.md)).

## What Success Looks Like

- The Godot build replaces the Electron build as the live game: same rules, same AI, playable by more than one person.
- Three people outside the project install it and finish a networked match with AI commanders.
- The port's method (documents as input, recordings as the check, agents as the implementers) is measured and written up, whether or not every phase finishes.

Everything else, including more maps, alliances and matchmaking, is expansion on that foundation.

## Development Approach

The phases are in [devleopment-plan-godot-v2.md](devleopment-plan-godot-v2.md): the groundwork, then three steps. The first ports the core to parity, the second proves the map alongside it, and the third builds the client, tactical battles, networked multiplayer, a limited visual pass and the release. Every review point leaves something that runs, and is a safe place to stop.
