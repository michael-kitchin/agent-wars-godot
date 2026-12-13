# Decisions: Milestone G4.1 in doc/devleopment-plan-godot-v2.md

| Stage | Source | Decision | Reason |
|-------|--------|----------|--------|
| Write the plan | User | The final stack callout, selection panel and command bar are built now instead of a temporary play strip. | User choice |
| Write the plan | User | The host gets a small observer role now, with a view of all sides or one seat's view at a time, allowed only when no human is still playing, and it waits for the observer's request for the next turn. | User choice |
| Write the plan | User | Turn playback shows every stage, dice included, from a separate playback message that the host sends to each seat with only what that seat may know. | User choice |
| Write the plan | User | Playback shows only the visible part of an enemy move, so a unit appears from or fades into the fog at the visible end and the hidden hex is never sent. | User choice |
| Write the plan | User | Loading a map shows a screen with the map's name, the current step, a progress indicator and Cancel, and this work also tries to speed up the global terrain build. | User choice |
| Write the plan | User | Seats 5 and 6 are purple `#6B21A8` and gold `#CA8A04`, and seats 1 to 4 keep teal, rose, orange and blue. | User choice |
| Write the plan | User | The map draws only the details that orders need: city, airport and seaport marks, fortification ticks, damage, and a minimap with its camera outline and collapse button. | User choice |
| Write the plan | User | Production labels, weather and tech icons, the minimap's tabs and the legend move to the console and panels work, and place names, borders, roads and rails move to the short visual pass before the preview. | User choice |
| Write the plan | User | Marches go to the host at once as standing orders, while ranged attacks, strikes, ferries, drops and launches stay drafts until Ready. | User choice |
| Write the plan | User | Boarding and landing wait for the sealift and airlift work, and the air drop mode is built and tested now although real matches cannot use it until units can board. | User choice |
| Write the plan | User | A seat's own units carry one optional new field, their birth hex, so the client can show the right range in bad weather. | User choice |
| Write the plan | User | Matches started in the client play until someone wins, use scripted commanders until the AI is ported, and write a match file. | User choice |
| Write the plan | User | The client plays one human seat until networked multiplayer, while matches with several humans still run in the host and its tests. | User choice |
| Write the plan | User | The map proof's launch options for screenshots and measurements stay, and its test panel goes away. | User choice |
| Write the plan | User | The UX documents come first: the style guide, the five shared documents, and those for the map surface, map overlays, minimap and resolution playback. | User choice |
| Write the plan | User | The new-game screen is built in its final form with only the map, two to six sides, each side's home with a randomize button, Observe only and Start, and the title screen, game options, AI settings and keys, and map preview come later. | User choice |
| Write the plan | User | Every visible unit, enemies included, shows its origin flag in the stack callout and selection panel, which adds a seat view field for enemy units. | User choice |
| Write the plan | User | Ready and the queued orders go in the final console frame with a working Orders tab, and the other tabs show as disabled. | User choice |
| Write the plan | User | Turn playback has no skip or pause, as in the reference. | User choice |
| Write the plan | User | Observe's automatic next turn is a checkbox in the console footer that is off at first, "View as" is in the top bar, and "Watch the rest" turns the checkbox on. | User choice |
| Write the plan | User | The top bar shows only the side chips with their status, "View as", the date and turn, and Settings. | User choice |
| Write the plan | User | The Settings button opens the final Settings dialog with only the relief exaggeration control. | User choice |
| Write the plan | User | Refused orders show in the final map toast, and turn summaries, the Reports tab, hex tooltips and the Bonuses tooltip come later. | User choice |
| Write the plan | User | A short dialog ends a match with the winner's name and New game, a knocked-out player gets "Watch the rest" or "Leave", and the full results screen comes later. | User choice |
| Write the plan | User | The stack callout's Transport tab waits for the sealift and airlift work. | User choice |
| Write the plan | User | The development plan records the interface pieces that move into this work from the console and panels work. | User choice |
| Write the plan | Agent (opus) | The host sends one origin code per visible unit, the subdivision code or else the country code, and never an enemy's birth hex or area name. | A birth hex tells a player more than the flag shows. |
| Write the plan | Agent (opus) | A seat's own units carry the same origin code besides their birth hex. | The birth area inside a hex is picked with the match seed, so the client cannot work out the flag from the birth hex. |
| Write the plan | Agent (opus) | The flags ship as one generated picture with all country flags and only the subdivision flags that the map packs use. | The reference's flag files take about 80 MB, and most of them can never appear. |
| Write the plan | Agent (opus) | Both flag sets get a notices section and a notices check, and the country set's section says that its source has no license file. | The licensing document lists that gap as a known weak spot that carries over, and does not ask for a new decision. |
| Write the plan | Agent (opus) | Additions to existing view, host and combat types are optional init properties, single lines or new files. | The sealift and airlift work changes the same types on another branch. |
| Write the plan | Agent (opus) | Playback data is sent as its own message and never saved in a match file or on the turn report. | The turn report is stored, so adding to it would change the save format. |
| Write the plan | Agent (opus) | Each end of an enemy move is judged by what the seat saw at that time, the start before the turn and the end after it. | A hex that comes into sight after the turn must not reveal who stood there before. |
| Write the plan | Agent (opus) | When the origin of enemy fire or of an air strike is hidden, the playback message leaves out the origin, the attacker and its owner. | The combat report does not tell a seat who fired from the fog unless it lost something. |
| Write the plan | Agent (opus) | The client pairs a view with its playback by turn number. | A new view can overtake the playback message when it replaces an older unsent view. |
| Write the plan | Agent (opus) | Observers get the playback of every side, or that of the seat they look at. | Playback must match the view that is on the screen. |
| Write the plan | Agent (opus) | A match can be created to wait for an observer, and only the client's own matches use it. | The console host must keep finishing AI matches by itself, while a knocked-out player needs time to choose. |
| Write the plan | Agent (opus) | The first step of the terrain speed-up is to optimize the core and presentation projects in Debug builds. | A trial showed that the same code runs about three and a half times as fast when optimized. |
| Write the plan | Agent (opus) | The terrain speed-up stands alone, tries at most two more changes, and keeps one only when the output is identical byte for byte. | The user wants it bounded and unable to block other work. |
| Write the plan | Agent (opus) | Two-character hex codes are ported into the core. | The selection panel and Orders tab need them now, and the AI prompts need the same codes later. |
| Write the plan | Agent (opus) | Order checks in the client run the core's own rules on a state rebuilt from the seat's view. | A second copy of the rules in the client could disagree with the host. |
| Write the plan | Agent (opus) | Seat 5 uses `#8B3FD1` for bars and `#D3B4F0` for text, and seat 6 uses `#E0A416` and `#FDE08A`. | The user chose the map colors, and the interface also needs a lighter bar and text shade of each. |
| Write the plan | Agent (opus) | The selection panel shows the hex code but not the name of the place until hex tooltips are built. | The text that names a place belongs to the hex tooltips, which come with the console and panels work. |
| Write the plan | Agent (opus) | The two chimes move to the console and panels work. | They belong to notifications, and the milestone's scope does not name them. |
| Write the plan | Agent (opus) | Sight cue lines are left out of playback. | The reference draws them only for observers of matches with that option, and the host has no match options yet. |
| Write the plan | Agent (opus) | The client opens on the new-game screen, and the map proof opens only through its launch options. | The title screen comes later, and the screenshot and measuring tools still need the map proof. |
| Write the plan | Agent (opus) | The UX documents for the panels, console, top bar and new-game screen are also written before their code. | The development plan asks for each element's document before its screen is built. |
| Review the plan | Agent (opus) | The origin of enemy fire and flights is judged only by what the seat saw before the turn, not after it. | Fire and flights start before anybody moves, so a hex that comes into sight later would reveal who had stood there. |
| Review the plan | Agent (opus) | The attack die of a hidden air strike and a seat's own return fire at a hidden attacker are not sent, and hidden shots at one hex are sent as one row. | The die names the striker's owner, the return fire names the attacker's hex, and the number of rows would tell how many fired. |
| Review the plan | Agent (opus) | Shots are played back as one line per pair of hexes, with a mark when only air units fired. | The reference draws one line per pair, and dashes the return fire of air units. |
| Review the plan | Agent (opus) | A loss after the last combat step is shown with melee, and units that desert or change owner switch after the last stage. | The engine removes air units without a base after combat, and no stage covered these cases. |
| Review the plan | Agent (opus) | The final message tells an observer whose view it holds, in two optional fields. | The host can move an observer back to every side in the last turn, and the client could not know. |
| Review the plan | Agent (opus) | When the watched seat is knocked out, the screen changes to every side without playing that turn back. | The board before and the playback would belong to different viewers. |
| Review the plan | Agent (opus) | An air unit holds one draft at a time among strike, ferry and drop, and the newest one wins. | The host refuses a whole Ready when one unit has two of them. |
| Review the plan | Agent (opus) | The test of the client's order checks compares march assignments with their routes instead of single moves. | The client gives marches only as standing orders, and the single-move check reads damage that a seat may not know. |
| Review the plan | Agent (opus) | The new-game screen lists only the maps whose data is installed. | An exported client carries two maps by default. |
| Review the plan | Agent (opus) | The rules on what a playback and an observer may see go into the multiplayer document together with their code. | That document describes what the host does, and the documentation rules say to update it when the code lands. |
| Review the plan | Agent (sonnet) | Every phase that adds C# types now runs the guardrail tests in its own checks, and the lobby work lists the local match start as something it needs first. | The working rules require the guardrail run for such phases, but most of them left it out, and the lobby model reads the map summaries that the local match work adds. |
| Review the plan | Agent (sonnet) | The ready-button model takes a small record of its own instead of the host's seat status, and the minimap painter returns plain bytes. | The presentation project cannot see host types, and an engine image made on a worker thread needs the engine gate. |
| Implement the plan | Agent (sonnet) | The shared UX documents keep the reference's heading set, with Several Humans added, and link to element documents by name in backticks until those are written. | The element documents arrive in a later commit, and links to missing files would fail the link check. |
| Implement the plan | Agent (sonnet) | The map toast keeps the reference's 24-second lifetime. | The reference sets it as `TOAST_DURATION_MS`, and no user decision changes it. |
