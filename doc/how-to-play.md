# How to Play

This guide covers a match, from the new-game screen to the end. Downloading the game and setting up each opponent's OpenRouter key are under [Install](../README.md#install) in the README. The full rules are in [combat-rules-v4.md](combat-rules-v4.md).

**Start:** [What This Is](#what-this-is) · [Setting Up a Match](#setting-up-a-match) · [The Screen](#the-screen) · [Your First Turn](#your-first-turn)

**Play:** [Moving](#moving) · [Attacking](#attacking) · [Building and Paying](#building-and-paying) · [Battles](#battles) · [Talking to Commanders](#talking-to-commanders) · [Managing Commanders](#managing-commanders) · [Reading the Game](#reading-the-game) · [Agent-Only Games](#agent-only-games) · [Playing With Friends](#playing-with-friends) · [Saving and Loading](#saving-and-loading) · [Recordings of the Electron Game](#recordings-of-the-electron-game)

**Reference:** [Units at a Glance](#units-at-a-glance) · [How a Turn Resolves](#how-a-turn-resolves) · [Winning and Losing](#winning-and-losing) · [Bonuses and Weather](#bonuses-and-weather) · [Battle Terrain and Roads](#battle-terrain-and-roads) · [Controls and Shortcuts](#controls-and-shortcuts) · [Things That May Surprise You](#things-that-may-surprise-you) · [About This Guide](#about-this-guide)

## What This Is

Agent Wars is a WEGO game ("we go"), where no side can see what the others are planning. For each turn, every side gives combat, movement, and production orders at the same time, based on partial, subjective views of the battlefield. Once everyone is ready, the game carries out those orders together and works out what happened (think: "Axis & Allies" meets "Diplomacy", with a software referee).

Your opponents are AI commanders. Each one is played by a language model that you choose and pay for, or, when you give a side no model, by a built-in commander that follows standing orders. This is the Godot port of the Electron game Agent Wars, and it plays the same game on a 3D map: the map is raised terrain that you look at from above and at a tilt, and you can turn it.

You win by being the last side standing. A side is knocked out when other sides and Neutral together hold its home, when it holds no city anywhere, or when its home has no cities left. There's an optional turn limit, and the details are in [Winning and Losing](#winning-and-losing).

Agent Wars focuses more on geospatial features than on nationality. Players start with home regions made up of real-world countries, provinces, or states, but those are mostly labels. What really matters is on the ground: the size and placement of cities, and how terrain and coastlines shape what players can do. Unit origins, terrain familiarity, technology levels, and weather still matter, but not as much.

## Setting Up a Match

The new-game screen opens when you choose New game on the title screen. It has three sections, Map, Sides, and Forces, and a Game Options button under them. The map shows behind it, so you can see the homes that you pick.

### Map

The Map section has two tabs. **Global** is the whole world, and **Regional** is one of 23 maps drawn from UN subregions. A regional map has a Region list with a button that picks a random region. Only the maps that are installed show, and the download holds all 24.

| | Global game | Regional game |
| --- | --- | --- |
| Map | The whole world, 842 strategic hexes | One of 23 maps, with 242 to 608 strategic hexes |
| Homes | Each side picks a different UN subregion. | Each side picks a different group of countries, provinces, or states, grouped by production capacity. |
| Sides | Two to six | Three to six, set by the map |
| Unit scale | WW2-style field armies, air wings, and naval fleets | WW2-style divisions, air groups, and naval task forces |
| Turn length | One month | One week |
| Weather changes | Every turn | Roughly every four turns |
| Prices | As in [Units at a Glance](#units-at-a-glance) | Each map sets its own, shown in the Forces section. |

If you're new to Agent Wars, start with a regional game. It's smaller and faster, so it's a better place to learn.

### Sides

A match has at least two sides. The most it can have depends on the map: six on the global map, and from three to six on a regional map. The caption above the rows says how many sides are in play out of the most that the map takes, and each side needs its own home. A home that another row holds can't be picked again, and its name in the list says which row has it.

The first row is you. Each other row is an AI opponent, with a button under the row that opens its commander settings. **Add another opponent** adds a row, and the remove button on the last opponent's row takes it away.

| Setting | What it does |
| --- | --- |
| Nickname | The name the match shows for that side, up to 16 characters. It starts as the side's short home name. |
| API key | The OpenRouter key this commander bills. Each commander has its own. The field hides the key, and the line under it says where the key is kept. |
| Model | The language model that plays this side. The list shows each model's price per million tokens, and its refresh button loads the list again with this row's key. |
| Reasoning | How hard the model thinks. Higher is slower and costs more. It offers only the levels that the chosen model allows. |
| Provider | Which OpenRouter host serves the model: Highest Throughput (the default), Lowest Price, Lowest Latency, or Priority Service (Nitro). |
| Doctrine | How much risk the commander accepts. **Aggressive** attacks early, accepts losses, and strikes cities it doesn't plan to hold. **Balanced** uses speed and surprise, attacks weak points, and avoids the enemy's strengths. **Cautious** guards its home, fights only at an advantage, and grows its forces before attacking. **Random** draws one of those and reveals it when the match ends. |

A key that you type is kept encrypted for your Windows account on Windows. On Linux and macOS it is kept in memory only, so type it again in each session. The game never writes a key to its log or to a match file.

The popover's last button copies another row's settings. In the first opponent's settings it reads **Copy from Last Game** and fills the row from the game you played last. In a later row it copies the row above it, and **Add another opponent** does that for you. A copy keeps the opponent's own nickname.

A side that has no model or no key is played by the built-in commander. When you press Start with such a side, the game asks "No models set" and says how many sides the built-in commander will play. A side with both a key and a model is led by its model.

**Observe only** gives every side an AI commander, and is covered in [Agent-Only Games](#agent-only-games).

### Forces

- **Game size:** Small, Default, or Large. Default doubles each side's unit caps, and Large triples them. The map and the starting forces stay the same.
- **Starting month:** the month the match starts in, which sets the first turn's weather. The button beside it picks a random month.
- **Unit row:** each unit type's cap and price on the chosen map. The `Advanced tech: ⚒N+ hexes` line is the city size that builds Advanced units (see [Bonuses and Weather](#bonuses-and-weather)).

### Game Options

| Option | Choices |
| ------ | ------- |
| Nickname | Your name in the match, up to 16 characters. It starts as Human and stays on this computer. |
| Victory | **Deathmatch** (the default) has no turn limit. **Most city hexes at turn limit** lasts 20, 30, 40, 50, or 100 turns. |
| AI-only battles and Beat limit | How battles between two AI sides play out while you're watching. They start at None. See [Agent-Only Games](#agent-only-games). |
| Origin, tech, terrain, and weather bonuses | Off, Default, or High. See [Bonuses and Weather](#bonuses-and-weather). |
| Agreements | For each kind of [agreement](#agreements), how many other sides an AI commander may hold it with at once. **Off** means none, **Exclusive** one, **Default** all but one, and **Unlimited** all of them. Exclusive and Default also keep only one deal of that kind with each side, and act as Off while only one other side is left. A joint action always needs two other sides. |
| Fog of war | On by default. With it off, everyone sees everything. |
| Sight cues | Lines showing what each AI commander could see when it planned. Only while you're watching, and only with fog of war on. |
| AI-to-AI messages | On by default. Commanders send messages to each other and to you, and make [agreements](#agreements). Untick it and they still exchange messages with you, but not with each other, and no one makes agreements: the five agreement choices are unavailable. Commanders always write [propaganda](#propaganda) for their own people. |
| Auto-start AI | Turns opponent planning on when the match starts. Untick it to start with planning off. |

Click **Start game**. If an opponent has no model or no key, the game asks whether to start anyway, and the built-in commander then plays that side and makes no model calls.

### Changing Settings Mid-Match

The **Settings** button on the top bar opens a dialog whose first tab, Match, shows the match's options. While you plan a turn on the world map, you can change the victory rule, the turn limit (no earlier than the current turn), AI-only battles, Beat limit, Sight cues, AI-to-AI messages, the four bonuses, and the five agreement choices. The change takes effect from the next turn's resolution. Turning AI-to-AI messages off stops the messages between commanders and ends agreements, but you can still message the commanders, and the chat panel and any message you had staged stay. Earlier messages and agreements are kept, and they come back when you tick it again. A change to an agreement choice takes effect at once: the game ends the deals it no longer allows. Game size, Starting month, Fog of war, Nickname, and Auto-start AI stay as they are. To change a commander's model mid-match, use the [Command tab](#managing-commanders).

In a match between computers only the host seat can change these options, and everyone else sees them locked. That tab also has the options that only such a match has, which [Playing With Friends](#playing-with-friends) describes. The dialog's second tab, This computer, holds the options of your own computer: the camera's rotation and its speed, the sound, the window, the relief and the map palette.

## The Screen

| # | Area | Where | What it's for |
| --- | --- | --- | --- |
| 1 | Top bar | Top | The game menu (top left), the sides, View as, your production (`⚒N/turn`), credits (`¤N`), forces against caps, your home and enemy homes held (or, with a turn limit, your city hexes and your place), the date and turn, Settings, and Help. Rest the pointer on your own name to count your units. |
| 2 | Map | Center | Strategic hexes drawn as raised terrain. Your units show in your side's color. Zoom in for build markers, battle markers, and finer place names. |
| 3 | Minimap | Top left | Where you're looking. The button on its upper-left corner tucks the whole minimap away (and brings it back), and the one on its lower-left corner shows the map-mode buttons (see [Reading the Game](#tooltips-map-modes-and-the-legend)). |
| 4 | Commanders' words | Top, left of the console | What each AI commander said and planned this turn, one tab per commander. It opens when words arrive and closes after 24 seconds. |
| 5 | Selection panel | Bottom left | The selected units, a hint for your next double-click, and the reticle for attacks. The chevron shows details. |
| 6 | Chat panel | Bottom right | Write to a commander, and read every message in the match. See [Talking to Commanders](#talking-to-commanders). |
| 7 | Map toast | Bottom right | Turn reports and errors. The chat panel hides while it shows. |
| 8 | Console | Right | Tabs on its rail: **Orders** (what you've queued), **Reports** (every report and message this match), **Command** (the commanders), **Build** (every build queue you own), **Players** (the people of a match between computers, greyed out in solo play) and **Forces** (every unit you own). Click the selected tab to fold the console away. |
| 9 | Ready | Bottom of the console | Ends your planning. The line above it says whether the commanders are still planning. |

### The Camera

The map is a 3D view that you can move and turn.

- **Pan:** drag the map, or press W, A, S, D or the arrow keys.
- **Zoom:** the wheel zooms toward the pointer. The `+` and `-` keys zoom on the middle of the view.
- **Turn:** press Q or E. Settings, on the This computer tab, turns this off or changes its speed.
- **Reset:** Home glides the camera back to the view that the match opened with.
- **Zoom to a box:** Shift-drag draws a box, and the camera glides to it when you let go. Escape cancels the box.
- **Hex codes:** hold T to hide the terrain's fill and show the hex codes, the tech icons, and every production label.

The tilt is fixed. The camera glides, so a key or a wheel step takes a moment to arrive.

## Your First Turn

You can play all you want with the AI off, and it's a great way to get used to the controls without burning tokens. On the new-game screen, pick **Regional** with two sides, and give the opponent no model. In Game Options, untick **Auto-start AI**, then click **Start game**. The opponent won't make model calls, so you can try everything for free. **Start** on the [Command tab](#managing-commanders) turns planning on whenever you like, and it needs a model and a key on at least one side.

1. **Find your units.** Your home is outlined, and your units are the tokens in it. Your own home hexes are always visible through fog.
2. **Select one.** Click a lone unit's token to select it. A stack opens a list where you pick units, or **+ All**.
3. **Move it.** Point at a hex. A line shows the fastest path, solid for this turn and dashed beyond. Double-click to order the move. It's listed on the console's Orders tab.
4. **Queue a build.** Zoom in until build markers appear on your cities. Click one, add a row with **+**, and pick Infantry.
5. **Press Ready.** The turn plays back: missiles, air, fire, movement, then combat. You can pan, zoom, and read tooltips while it plays.
6. **Read the report.** The map toast at the lower right says what was lost, taken, built, and hired. The Reports tab keeps a copy.

Once you've got the hang of it, start a real match with a model on each opponent.

## Moving

### Selecting Units

- **Click** a lone unit's token to select it. A click on a stack opens a list of its units: click **+** to select a unit, or **+ All** to select all of yours.
- **Shift-click** selects several. It toggles one unit, and in the list it adds or removes units and keeps the list open. While Shift is held the list shows **- All** beside **+ All**.
- **Selected units** get a gold ring.
- **The selection panel** at the map's bottom-left names the hex and the selection, with a hint for what a double-click does next. Its **×** clears the selection, and so does a right-click on the map. Click the chevron at its left edge to show the hex's terrain and each selected unit's orders.

In a match of three or more sides, the list shows another side's units as "{side} · {unit}" with that side's numbered flag.

### Planning a Move

Select units, then point at a destination hex. The game picks the fastest route for you. Double-click to create the movement orders. Right-click clears the selection and the preview. Orders are listed on the console's Orders tab.

- **Reach:** infantry moves 1 hex a turn, and armor and naval move 2. Armor stops when it enters a rugged, arctic, or city hex. Naval stays on water and coast. On a regional map, straits and canals such as Gibraltar, Suez, and Panama are coastal hexes, so ships can pass through them.
- **Marches:** a destination beyond this turn's reach becomes a march that continues on later turns.
- **The Orders tab** lists each order with its target hex code and distance, such as "→ E5 · 1h". Click a row to select that unit again.
- **One of each:** a unit can have one movement order and one ranged order a turn.

### Cancelling Orders

Click the **×** at the end of an order's row on the Orders tab, or on the unit's row in the selection panel. Other orders stay. A new move order for the same unit replaces its old one.

### Sealift

Land units can't cross water on their own, so ships are the way between landmasses. Each naval unit has 4 cargo slots: infantry takes 1 and armor takes 2, so it carries 4 infantry, 2 armor, or 1 armor and 2 infantry. Click a stack that holds a naval unit and land units in a coastal or seaport hex, and its list has a Transport tab for loading and unloading.

1. **Load:** put the land units and the ship in the same coastal hex, land seaport with water beside it, or water seaport you control. Open the hex's stack list and pick units in the ship's four slot lists. An armor unit fills its slot and the next one, which shows that armor and can't be changed. Picking a unit for a slot replaces what was there, and a load the ship can't fit is refused. Slot changes happen at once, not at Ready.
2. **Move:** select the ship and double-click a destination. The cargo goes with it, and can't be selected or given orders until it's unloaded.
3. **Unload:** press the slot's **-** button, or set it to **(none)**, on a coastal, wetland, or land-seaport hex, or at a water seaport you control.

Cargo can fight in melee on a coastal hex but can't fire, and on open water it's only cargo. If the ship dies, its cargo dies with it.

### Airlift and Air Drops

Each air unit carries up to 2 infantry units, in two slots, and no armor. Load them from the stack list on the air unit's hex.

- **Ferry:** with only air units selected, double-click one of your intact airports. The route can hop through other airports you control in one turn, each hop within 4 hexes. Infantry aboard arrives with it.
- **Drop:** click the button immediately left of the reticle, then double-click a land hex within strike range. Every infantry unit aboard lands there and the air unit returns to its airport.
- **Unload:** on the hex the air unit occupies, from the same stack list.
- **Risk:** infantry aboard never fights. All of it dies if its air unit is destroyed, whether by a shot, a battle, losing its airport, or a ferry with nowhere to land. A drop is fired on with dice: each enemy that can fire at air rolls a d20 against its hit number until one hits, and the infantry land only when all miss.

## Attacking

Every attack starts the same way: select the units, click the reticle in the selection panel, then double-click a target. A single click does nothing, and a double-click on an illegal target shows an error and keeps you aiming. To stop aiming, click the reticle again, click the panel's **×**, or right-click the map. Escape doesn't stop aiming.

- **Reach** is a crimson dashed outline that moves. The outline ignores line of sight, so in a battle a mountain between shooter and target can still block armor and naval. Pointing at a valid target draws a crimson line from each shooter. For ranged fire, a tip gives the odds after a second.
- **Invalid targets** get a tip that says why.
- **A greyed reticle** means the selection can't fire, and pointing at it says why. Mixing air with other types does that, and so does infantry on the strategic map.
- **Return fire** is automatic. Your units fire only when you aim them.

### Ranged Fire

Armor fires 1 hex and naval fires 2 on the strategic map. Infantry fires only in battles. Strikes and ranged fire resolve before anyone moves, so they land where you aimed.

An explored enemy hex with no units is still a legal target while it has a [fortification](#fortifications), and it doesn't fire back.

An order to fire at a hex that you can't see is accepted, and it does nothing when the hex is empty. You get the same answer whether or not a unit stands there, so you can't find hidden units by trying orders.

### Air Strikes

Select an air unit or stack, click the reticle, and pick a target type from the list beside it. Then double-click a hex to order the strike.

Air units sit at an airport and don't march. Each turn an air unit does one thing: a strike, a drop, or a ferry. It strikes up to 3 hexes from its base and returns the same turn, and it sees 3 hexes around its base. A strike hits on 10 or less on a d20 (50%), before cover and bonuses.

| Target | A hit | Shooting back at the striker |
| --- | --- | --- |
| **Enemy Units** | Removes one unit, or one of the holder's fortifications first. | Armor, naval, and air units based there shoot back, and any hit destroys the striker. Strategic infantry can't. |
| **Production** | Destroys 9 city cells (or the map's own number on a regional map), lowering that hex's production for good. | 15% |
| **Airports** | Wrecks one airport cell and destroys every air unit based there. | 35% |
| **Seaports** | Wrecks one seaport cell. Ships are unaffected. | 15% |

- **Fortified cells** lose only their fortification and stay intact.
- **Shooting back** happens whether or not the strike hits.
- **For good:** destroyed cities, airports, and seaports never rebuild. You can bomb your own.
- **Losing a base:** an air unit dies if an enemy ground unit takes its airport hex, or a strike wrecks that hex's airport.

### Ballistic Missiles

Select only missiles, then click the reticle. Double-click an explored hex in range. The dotted line shows the launch.

A missile is built at an Advanced city. It never moves, sees nothing, and launches once, at any explored hex in range, including its own. Every city, airport, and seaport cell in the target hex is destroyed on a d20 roll of 10 or less, and a fortified cell loses only its fortification. Air units based at a destroyed airport die. Other units are unharmed. A spent missile isn't counted as a combat loss. Missiles can't launch in a battle.

## Building and Paying

### Production

Zoom in until the production capacity (⚒︎) becomes a button, then click it to open the build popup. The choices depend on the hex's city cells, airports, and seaports.

- **Income:** each hex earns one production point a turn for each intact city cell in it.
- **Build markers:** zoom in about five wheel steps, or press `+` five times, to see build markers on hexes that can build, and Hire markers on hexes where you can hire but can't build. Click one to open its Build Queue or hiring. The console's Build tab lists the same hexes, and its cards open the same popup after the camera glides there.
- **Queueing:** use **+** to add a row (a unit, a fortification, or Credits), then set a count. **Keep building** repeats the last row once the queue is done.
- **Several hexes:** Shift-click more build markers to give them all one queue. A hex that can't build a type skips it.
- **Spawning:** points build up toward the next item, and a unit appears at its hex once the points cover its cost.
- **Idle hexes save nothing:** points build up only in hexes with a queue or Keep building on.
- **Where you can build:** in your home, or on a hex that holds one of your units or fortifications at the end of the turn. Elsewhere the queue pauses and its points are discarded. A paused queue says why in the popup.
- **Only legal choices:** the list offers only what that hex can build. Ships need a seaport with water beside it. Air needs an airport. Missiles need an Advanced city.
- **Bombing hurts:** destroyed city cells lower income for the rest of the match.
- **Neutral borders:** on a regional map, hexes on the neutral border produce nothing, and you can't fortify them or raise mercenaries there.

Costs, city-cell minimums, and caps are in [Units at a Glance](#units-at-a-glance).

### Fortifications

A fortification soaks a hit that would have removed one of the holder's units. Queue **Fortification** in a city's build popup. Each one fortifies one intact city cell, at infantry's price, and the queue pauses when every cell is fortified. Fortified city cells show as ticks along the hex's edges, in the holder's color. More ticks mean more of the hex is fortified.

- **Hits:** a hit on the holder's units removes a fortification instead, until none remain. The hex can't change hands while any fortification remains.
- **Siege:** a fortified hex that had no melee this turn, and holds units of exactly one side besides its controller, is besieged. Each of those units rolls its attack once, and each hit strips one fortification.
- **Strikes and missiles** on a fortified cell remove the fortification and leave the cell.
- **Building:** a queue can spend on a hex you fortified, the same as on a hex with your units.
- **Battles:** you can't march onto a cell the other side fortified, and its defenders start on fortified cells.

### Credits and Hiring

Credits (`¤`) pay for mercenaries. Your treasury starts at 0 and only you see it. Buy credits with a **Credits** row in a build queue: each one costs that map's infantry price and adds ¤20.

1. Open a city's build popup, or a Hire marker on a hex where you can hire but can't build.
2. Open the Hire tab.
3. Pick a type and a count, then click Hire.

Credits (¤) sit beside Production (⚒︎) in the top bar. With mercenaries, upkeep is added as + ¤N/turn.

- **Raise:** on an explored hex outside other sides' homes that holds no units or fortifications but yours. A hex can raise up to twice its city cells in production points, at that map's unit prices.
- **Rehire:** a Neutral unit you can see, except one aboard a ship, one carrying cargo, or one in a hex another side has fortified. You can't see who is aboard a ship, so an order for a unit that turns out to be aboard one is accepted and its fee is refunded in full when the turn resolves.
- **Never:** missiles are never hired, and there's no hiring in a battle.
- **The fee** comes out of the treasury when you place the order. Removing the order, or a count that doesn't fill, returns it. Prices are on the mercenary row of [Units at a Glance](#units-at-a-glance).
- **Upkeep** is charged every turn and shows in the top bar as `¤N + ¤M/turn`. The readout changes color when the balance is below this turn's upkeep.
- **Desertion:** if this turn's upkeep is more than the treasury holds, after production adds any Credits, random mercenaries desert to Neutral. A mercenary aboard a ship that isn't a mercenary doesn't desert, and its upkeep is forgiven. A mercenary ship that deserts takes its whole cargo with it.
- **Dismiss:** click **Dismiss** on your mercenary, in the expanded selection panel, then **Confirm**. It becomes Neutral at once and drops out of this turn's upkeep. The fee isn't returned, but you can rehire it later. A loaded mercenary ship takes its cargo with it. Dismiss is refused for a mercenary aboard a ship, and when it would let Neutral take enough of your home or cities to knock you out.
- **On the map:** a mercenary token shows `¤` at its center.

## Battles

### Fighting or Ignoring

When your units and those of one AI side end a turn in the same hex, the **Tactical Battles** list shows the battles you can fight yourself. Pick one and click **Fight**, and your units break into sub-units and the map zooms in. Click **Ignore** (or press Escape, or click outside the list), and every battle is settled with dice on the world map. A hex with three sides in it always resolves on the world map, and the list names it under "Resolve on the world map this turn". To stop being asked, untick **Offer tactical battles** in the game menu. Then Ready settles every battle as Ignore does.

You can also start a battle while you plan. Zoom in until the build markers show, and a magnifier marker shows on each hex that holds your units and those of exactly one other side. Click it to start or resume a battle there. A marker works whether or not Offer tactical battles is ticked, and you can start one battle this way each turn. While you fight it, the AI commanders' orders for the turn are withdrawn, and they plan again after the battle.

A battle you fight takes place inside one strategic turn. Every side sets the strategic game aside for that turn, and units elsewhere keep following their existing orders. So you have to choose where to focus your attention.

You win a battle by destroying the other side's units, or you can leave at any time with **Exit Battle**. Each strategic unit with half or more of its sub-units left returns to the strategic map. To keep things simple, there's no lasting battle damage. When a side is wiped out, a window says who won and shows a summary of the beats fought and the sub-units each side lost and destroyed. Press **Exit Battle** to go back to the world map, and the game presses Ready for you once the AI sides have finished planning. After the header's **Exit Battle** you get a toast and an entry in Reports instead.

An ignored or abandoned battle can go on for more turns. Its hex keeps its magnifier marker, and you can click it to join or rejoin.

### How Battles Are Different

- **Scale:** the battlefield is the contested hex split into much smaller cells, plus three rings of neighboring cells. Sub-units are WW2-style regiments, squadrons, and naval task groups.
- **Beats:** each Ready resolves one beat: air strikes, ranged fire, movement, then melee. The top bar becomes a battle header that names the hex and the beat. A march's line is solid for this beat and dashed for the beats after it.
- **Deployment:** units start on the edge of the hex they entered from. Missiles take their birth cell first, then the controller's other units start on its [fortified](#fortifications) city cells, one each. Nobody starts on a cell the other side fortified.
- **No fog and no production** while a battle runs. The date and weather stay fixed.
- **Terrain and roads** matter a lot more. Forest, cities, and mountains change movement and reach, and roads and rail speed movement up. See [Battle Terrain and Roads](#battle-terrain-and-roads).
- **Infrastructure:** ranged fire can target a city, airport, seaport, road, or rail cell on the battle hex, and a hit turns it to rubble for good. A ranged kill on one of those cells rubbles it too. Rubbled city cells lower the hex's production afterward, and a rubbled airport can take the air units based there with it. See [Battle Terrain and Roads](#battle-terrain-and-roads) for fortified cells.
- **Your orders:** you give orders as on the world map. The Orders tab, the panels, the tooltips with odds, the cargo tab and the T key all work on the battle's cells, and a toast and a Reports entry tagged "B" and the beat's number report each beat. A boarding that a beat makes impossible is dropped, and you see that only in the units' cells.
- **Missiles and hiring:** missiles can't launch, and no one can hire, in a battle.

The full battle rules are in [combat-rules-v4.md](combat-rules-v4.md) §12.
