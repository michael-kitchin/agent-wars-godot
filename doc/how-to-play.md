# How to Play

This guide covers a match, from the new-game screen to the end. Downloading the game and setting up each opponent's OpenRouter key are under [Install](../README.md#install) in the README. The full rules are in [combat-rules-v4.md](combat-rules-v4.md).

**Start:** [What This Is](#what-this-is) · [Setting Up a Match](#setting-up-a-match) · [The Screen](#the-screen) · [Your First Turn](#your-first-turn)

**Play:** [Moving](#moving) · [Attacking](#attacking) · [Damage and Repair](#damage-and-repair) · [Service and Ranks](#service-and-ranks) · [Building and Paying](#building-and-paying) · [Battles](#battles) · [Talking to Commanders](#talking-to-commanders) · [Managing Commanders](#managing-commanders) · [Reading the Game](#reading-the-game) · [Weather](#weather) · [Agent-Only Games](#agent-only-games) · [Network Play](#network-play) · [Saving and Loading](#saving-and-loading) · [Recordings of the Electron Game](#recordings-of-the-electron-game)

**Reference:** [Units at a Glance](#units-at-a-glance) · [How a Turn Resolves](#how-a-turn-resolves) · [Winning and Losing](#winning-and-losing) · [Bonuses and Weather](#bonuses-and-weather) · [Battle Terrain and Roads](#battle-terrain-and-roads) · [Controls and Shortcuts](#controls-and-shortcuts) · [Things That May Surprise You](#things-that-may-surprise-you)

## What This Is

Agent Wars is a WEGO game ("we go"), where no side can see what the others are planning. For each turn, every side gives combat, movement, and production orders at the same time, based on partial, subjective views of the battlefield. Once everyone is ready, the game carries out those orders together and works out what happened (think: "Axis & Allies" meets "Diplomacy", with a software referee).

Your opponents are AI commanders. Each one is played by a language model that you choose and pay for, or, when you give a side no model, by a built-in commander that follows standing orders. The map is 3D: raised terrain that you look at from above and at a tilt, and you can turn it.

You win by being the last side standing. A side is knocked out when other sides and Neutral together hold its home, when it holds no city anywhere, or when its home has no cities left. There's an optional turn limit, and the details are in [Winning and Losing](#winning-and-losing).

Agent Wars focuses more on geospatial features than on nationality. Players start with home regions made up of real-world countries, provinces, or states, but those are mostly labels. What really matters is on the ground: the size and placement of cities, and how terrain and coastlines decide what players can do. Unit origins, terrain familiarity, technology levels, and weather still matter, but not as much.

## Setting Up a Match

The new-game screen opens when you choose New game on the title screen. It has three sections, Map, Sides, and Forces, and a Game Options button under them. The map shows behind it, so you can see the homes that you pick.

### Map

The Map section has two tabs. **Global** is the whole world, and **Regional** is one of 23 maps drawn from UN subregions. A regional map has a Region list with a button that picks a random region.

![The new global game: the Global tab is open, and each side picks a home region from its list. The buttons beside the lists pick at random.](media/global-preview.png)

![The new regional game: the Regional tab is open with Western Europe chosen, and each side picks its home from the map's groups of countries.](media/regional-preview.png)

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

![A row with no model: Select Model opens the commander's settings.](media/no-model-button.png)

![The commander settings popover of an opponent's row, with its key, model, reasoning, provider and doctrine.](media/model-popover.png)

| Setting | What it does |
| --- | --- |
| Nickname | The name the match shows for that side, up to 16 characters. It starts as the side's short home name. |
| API key | The OpenRouter key this commander bills. Each commander has its own. The field hides the key, and the line under it says where the key is kept. |
| Model | The language model that plays this side. The list shows each model's price per million tokens, and its refresh button loads the list again with this row's key. |
| Reasoning | How hard the model thinks. Higher is slower and costs more. It offers only the levels that the chosen model allows. |
| Provider | Which OpenRouter host serves the model: Highest Throughput (the default), Lowest Price, Lowest Latency, or Priority Service (Nitro). |
| Doctrine | How much risk the commander accepts. **Aggressive** attacks early, accepts losses, and strikes cities it doesn't plan to hold. **Balanced** uses speed and surprise, attacks weak points, and avoids the enemy's strengths. **Cautious** guards its home, fights only at an advantage, and grows its forces before attacking. **Random** draws one of those and reveals it when the match ends. |

On Windows, the first AI side's key is saved encrypted for your Windows account. Keys for other sides last until you close the game, and so does every key on Linux and macOS, so type those again in each session. The game never writes a key to its log or to a match file.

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
| AI-only battles and Beat limit | How battles between two AI sides play out while you're watching. They start at Default. See [Agent-Only Games](#agent-only-games). |
| Origin, tech, terrain, and weather bonuses | Off, Default, or High. See [Bonuses and Weather](#bonuses-and-weather). |
| Agreements | For each kind of [agreement](#agreements), how many other sides an AI commander may hold it with at once. **Off** means none, **Exclusive** one, **Default** all but one, and **Unlimited** all of them. Exclusive and Default also keep only one deal of that kind with each side, and act as Off while only one other side is left. A joint action always needs two other sides. |
| Fog of war | On by default. With it off, everyone sees everything. |
| Sight cues | Lines showing what each AI commander could see when it planned. Only while you're watching, and only with fog of war on. |
| AI-to-AI messages | On by default. Commanders send messages to each other and to you, and make [agreements](#agreements). Untick it and they still exchange messages with you, but not with each other, and no one makes agreements: the five agreement choices are unavailable. Commanders always write [propaganda](#propaganda) for their own people. |
| Auto-start AI | Turns opponent planning on when the match starts. Untick it to start with planning off. |
| Step losses | On by default. Most units take two or three hits to destroy, cost more, and can be repaired in a city. Weather can also wear down infantry and armor. See [Damage and Repair](#damage-and-repair). |

Click **Start game**. If an opponent has no model or no key, the game asks whether to start anyway, and the built-in commander plays that side.

![The Start game button at the bottom of the new-game screen.](media/start-game-button.png)

### Changing Settings Mid-Match

The **Settings** button on the top bar opens a dialog whose first tab, Match, shows the match's options. While you plan a turn on the world map, you can change the victory rule, the turn limit (no earlier than the current turn), AI-only battles, Beat limit, Sight cues, AI-to-AI messages, the four bonuses, and the five agreement choices. The change takes effect from the next turn's resolution. Turning AI-to-AI messages off stops the messages between commanders and ends agreements, but you can still message the commanders, and the chat panel and any message you'd staged stay. Earlier messages and agreements are kept, and they come back when you tick it again. A change to an agreement choice takes effect at once: the game ends the deals it no longer allows. Game size, Starting month, Fog of war, Step losses, Nickname, and Auto-start AI stay as they are. To change a commander's model mid-match, use the [Command tab](#managing-commanders).

In a match between computers only the host seat can change these options, and everyone else sees them locked. That tab also has the options that only such a match has, which [Network Play](#network-play) describes. The dialog's second tab, Settings, holds the options of your own computer: the camera's rotation and its speed, the sound, the window, the relief, the map palette, reduced motion, and a box for each of the map's visual effects. Each change applies at once, also during a match.

## The Screen

| # | Area | Where | What it's for |
| --- | --- | --- | --- |
| 1 | Top bar | Top | The game menu (top left), the sides, View as, your production (`⚒N/turn`), credits (`¤N`), forces against caps, your home and enemy homes held (or, with a turn limit, your city hexes and your place), the date and turn, Settings, and Help. Rest the pointer on your own name to count your units. |
| 2 | Map | Center | Strategic hexes drawn as raised terrain. Your units show in your side's color. Build panels stand on the hexes that produce. Zoom in for battle markers and finer place names. |
| 3 | Minimap | Top left | Where you're looking. The button on its upper-left corner tucks the whole minimap away (and brings it back), and the one on its lower-left corner shows the map-mode buttons (see [Reading the Game](#tooltips-map-modes-and-the-legend)). |
| 4 | Commanders' words | Top, left of the console | What each AI commander said and planned this turn, one tab per commander. It opens when words arrive and closes after 24 seconds. |
| 5 | Selection panel | Bottom left | The selected units, a hint for your next double-click, and the reticle for attacks. The chevron shows details. |
| 6 | Chat panel | Bottom right | Write to a commander, and read every message in the match. See [Talking to Commanders](#talking-to-commanders). |
| 7 | Map toast | Bottom right | Turn reports and errors. The chat panel hides while it shows. |
| 8 | Console | Right | Tabs on its rail: **Orders** (what you've queued), **Reports** (every report and message this match), **Command** (the commanders), **Build** (every build queue you own), **Players** (the people of a match between computers, greyed out in solo play) and **Forces** (every unit you own). Click the selected tab to fold the console away. |
| 9 | Ready | Bottom of the console | Ends your planning. The line above it says whether the commanders are still planning. |

### What the Map Shows You

Some of the map's effects tell you something, and some are only for looks. Each has a box under MAP EFFECTS on the Settings tab that turns it off, named in bold here:

- **Border glow:** each side's color glows inward from the edges of its territory, so you can see where one side ends and the next begins.
- **Out of sight dimming:** with fog of war on, hexes that you have explored but cannot see now are darker and grayer, so you know that what you last saw there may have changed. Hexes you have never seen keep their pale, dotted look.
- **Front lines:** where units of different sides stand in neighboring hexes, a neon line lights the edge between them, on the world map and in battles.
- **Seasonal light:** the light follows the season of the place in the middle of the view: cool in winter and amber in autumn, so January in Australia looks like summer. It is only a look and changes no rule; the weather has [rules of its own](#weather).
- **Miniature look:** when the camera tilts, the top of the map is a little out of focus, like a photo of a model. Streets, units and names stay sharp.
- **Smoke:** smoke rises from a fallen city, and cinders glow in its rubble (see below).

The map lays a street grid where a city's buildings can stand and fills nearly every square of it with a block, with taller blocks and stepped tops in the densest parts. The tallest carry slow pulsing lights in the color of whoever holds the hex.

A city that has fallen lies in rubble with glowing cinders, and smoke rises from it for the rest of the match. The smoke shows from a little farther out than the close view inward, and on a battle's map from a middle zoom inward. The Smoke box turns off both the smoke and the cinders.

As you zoom out, neighboring blocks and heaps are drawn as larger ones, with their lights and smoke, so a distant city still reads as a city. Battle maps do not merge them.

### The Camera

The map is a 3D view that you can move and turn.

- **Pan:** drag the map, or press W, A, S, D or the arrow keys.
- **Zoom:** the wheel zooms toward the pointer. The `+` and `-` keys zoom on the middle of the view.
- **Turn:** press Q or E. The Settings dialog, on its Settings tab, turns this off or changes its speed.
- **Reset:** Home glides the camera back to the view that the match opened with.
- **Zoom to a box:** Shift-drag draws a box, and the camera glides to it when you let go. Escape cancels the box.
- **Hex codes:** hold T to hide the terrain's fill and show the hex codes, the tech icons, and the production panel of every hex.

No setting changes the tilt: the camera looks at an angle up close and straight down at the widest views. The camera glides, so a key or a wheel step takes a moment to arrive.

## Your First Turn

You can play all you want with the AI off, and it's a great way to get used to the controls without burning tokens. On the new-game screen, pick **Regional** with two sides, and give the opponent no model. In Game Options, untick **Auto-start AI**, then click **Start game**. The opponent won't make model calls, so you can try everything for free. **Start** on the [Command tab](#managing-commanders) turns planning on whenever you like, and it needs a model and a key on at least one side.

1. **Find your units.** Your home is outlined, and your units are the pieces in it. Your own home hexes are always visible through fog.
2. **Select one.** Click a lone unit's piece to select it. A stack opens a list where you pick units, or **+ All**.
3. **Move it.** Point at a hex. A line shows the fastest path, solid for this turn and dashed beyond. Double-click to order the move. It's listed on the console's Orders tab.
4. **Queue a build.** Click the panel on one of your cities, add a row with **+**, and pick Infantry.
5. **Press Ready.** The turn plays back: missiles, air, fire, movement, then combat. You can pan, zoom, and read tooltips while it plays.
6. **Read the report.** The map toast at the lower right says what was lost, damaged, taken, built, and hired. The Reports tab keeps a copy.

![The end-of-turn update at the lower right of the map: a damaged unit of yours, a damaged enemy unit that you saw being hit, and a battle you could not see.](media/status-popup.png)

Once you've got the hang of it, start a real match with a model on each opponent.

## Moving

### Selecting Units

- **Click** a lone unit's piece to select it. A click on a stack opens a list of its units: click **+** to select a unit, or **+ All** to select all of yours.
- **Shift-click** selects several. It toggles one unit, and in the list it adds or removes units and keeps the list open. While Shift is held the list shows **- All** beside **+ All**.
- **Selected units** get a gold ring.
- **The selection panel** at the map's bottom-left names the hex and the selection, with a hint for what a double-click does next. Its **×** clears the selection, and so does a right-click on the map. Click the chevron at its left edge to show the hex's terrain and each selected unit's orders.

| | |
| --- | --- |
| ![Click a lone unit to select it, or a stack to open its list. In the list, click + to select a unit, or + All to select all of yours.](media/stack-select-1.png) | ![Shift-click to select several. In the list, + and - add and remove units, and + All and - All take all of them.](media/stack-select-2.png) |


In a match of three or more sides, the list shows another side's units as "{side} · {unit}" with that side's numbered flag.

### Planning a Move

Select units, then point at a destination hex. The game picks the fastest route for you. Double-click to create the movement orders. Right-click clears the selection and the preview. Orders are listed on the console's Orders tab.

| | |
| --- | --- |
| ![Step 1: select units, then point at a destination hex. The game picks the fastest route and draws it as a ribbon.](media/movement-planning-1.png) | ![Step 2: double-click to create the movement orders. They're listed on the console's Orders tab, on the right.](media/movement-planning-2.png) |


- **Reach:** infantry moves 1 hex a turn, and armor and naval move 2. Armor stops when it enters a rugged, arctic, or city hex. Naval stays on water and coast. On a regional map, straits and canals such as Gibraltar, Suez, and Panama are coastal hexes, so ships can pass through them.
- **Marches:** a destination beyond this turn's reach becomes a march that continues on later turns.
- **The Orders tab** lists each order with its target hex code and distance, such as "→ E5 · 1h". Click a row to select that unit again.
- **One of each:** a unit can have one movement order and one ranged order a turn.

### Cancelling Orders

Click the **×** at the end of an order's row on the Orders tab, or on the unit's row in the selection panel. Other orders stay. A new move order for the same unit replaces its old one.

### Sealift

![Select a stack with a ship and ground units in a coastal hex, open its Transport tab, then load and unload units from the slot lists.](media/sealift.png)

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
- **Risk:** infantry aboard never fights. All of it dies if its air unit is destroyed, whether by a shot, a battle, losing its airport, or a ferry with nowhere to land. Each enemy at the drop hex that can fire at air rolls a d20 against its hit number, and each hit [damages](#damage-and-repair) the air unit. If it survives, the infantry land whole.

## Attacking

Every attack starts the same way: select the units, click the reticle in the selection panel, then double-click a target. A single click does nothing, and a double-click on an illegal target shows an error and keeps you aiming. To stop aiming, click the reticle again, click the panel's **×**, or right-click the map. Escape doesn't stop aiming.

| | |
| --- | --- |
| ![Step 1: select a unit or stack, then click the reticle in the selection panel, at the map's bottom left.](media/ranged-attack-1.png) | ![Step 2: point at a visible target to see the odds, then double-click to order the attack.](media/ranged-attack-2.png) |

- **Reach** is a crimson dashed outline that moves. The outline ignores line of sight, so in a battle a mountain between shooter and target can still block armor and naval. Pointing at a valid target draws a crimson line from each shooter. For ranged fire, a tip gives the odds after a second.
- **Invalid targets** get a tip that says why.
- **A greyed reticle** means the selection can't fire, and pointing at it says why. Mixing air with other types does that, and so does infantry on the strategic map.
- **Return fire** is automatic. Your units fire only when you aim them.
- **A hit** damages a unit, and enough of them destroy it. The odds count the hits a target has left. See [Damage and Repair](#damage-and-repair).

### Ranged Fire

Armor fires 1 hex and naval fires 2 on the strategic map. Infantry fires only in battles. Strikes and ranged fire resolve before anyone moves, so they land where you aimed.

An explored enemy hex with no units is still a legal target while it has a [fortification](#fortifications), and it doesn't fire back.

An order to fire at a hex that you can't see is accepted, and it does nothing when the hex is empty. You get the same answer whether or not a unit stands there, so you can't find hidden units by trying orders.

### Air Strikes

Select an air unit or stack, click the reticle, and pick a target type from the list beside it. Then double-click a hex to order the strike.

![Select an air unit or stack, click the reticle, and pick a target type from the list beside it. Then double-click a hex to order the strike.](media/air-strike.png)

Air units sit at an airport and don't march. Each turn an air unit does one thing: a strike, a drop, or a ferry. It strikes up to 3 hexes from its base and returns the same turn, and it sees 3 hexes around its base. A strike hits on 10 or less on a d20 (50%), before cover and bonuses.

| Target | A hit | Shooting back at the striker |
| --- | --- | --- |
| **Enemy Units** | Damages one unit, or removes one of the holder's fortifications first. | Armor, naval, and air units based there each shoot back. Strategic infantry can't. |
| **Production** | Destroys 9 city cells (or the map's own number on a regional map), lowering that hex's production for good. | 15% |
| **Airports** | Wrecks one airport cell and destroys every air unit based there. | 35% |
| **Seaports** | Wrecks one seaport cell. Ships are unaffected. | 15% |

- **Fortified cells** lose only their fortification and stay intact.
- **Shooting back** happens whether or not the strike hits. Each hit damages the striker, and an air unit is destroyed by its second.
- **For good:** destroyed cities, airports, and seaports never rebuild. You can bomb your own.
- **Losing a base:** an air unit dies if an enemy ground unit takes its airport hex, or a strike wrecks that hex's airport.

### Ballistic Missiles

Select only missiles, then click the reticle. Double-click an explored hex in range. The dotted line shows the launch.

![Select only missiles, then click the reticle. Double-click an explored hex in range. The dotted line shows the launch.](media/missile-launch.png)

A missile is built at an Advanced city. It never moves, sees nothing, and launches once, at any explored hex in range, including its own. Every city, airport, and seaport cell in the target hex is destroyed on a d20 roll of 10 or less, and a fortified cell loses only its fortification. Air units based at a destroyed airport die. Other units are unharmed. A spent missile isn't counted as a combat loss. Missiles can't launch in a battle.

## Damage and Repair

Most units take more than one hit to destroy. Each hit takes one step off a unit, and losing the last one destroys it. A damaged unit moves, sees, carries, and rolls the same as a whole one, so it's still dangerous, but its units in a [battle](#units-in-battles) start as damaged as it is.

This is the **Step losses** option, which is on by default. With it off, one hit destroys any unit, units cost less, and there's no damage to see or repair.

| | Infantry | Armor | Naval | Air | Missile |
| --- | --- | --- | --- | --- | --- |
| Hits to destroy | 2 | 3 | 3 | 2 | 1 |
| Repair price per step, global map | ⚒︎15 | ⚒︎27 | ⚒︎50 | ⚒︎45 | None |

### Seeing Damage

![Three armor pieces: a whole one, one with a few short cracks, and one with deep cracks and a chipped rim.](media/damage-map-pieces.png)

*Whole, damaged, and one hit from destruction.*

- **On the map:** a damaged unit's piece is cracked. A few short cracks mean it can take another hit. Deep cracks and a chipped rim mean the next hit destroys it, and in a stack, that disk sits askew unless it's on top.
- **In the stack list:** a green check marks a whole unit. A damaged unit has one cross for one step lost and two for two. The cross is yellow while the unit can take another hit, and red when the next hit destroys it.
- **In the unit tip:** the Strength line shows the hits left, such as 2/3, and the repair price if the unit is yours. In a battle the tip names the unit in the battle that you point at, such as 1st Infantry (02), the Strength line is that one's, and there's no repair price.
- **On the Forces tab:** your damaged units show their hits left after their names.
- **In reports:** each side's section lists its units that were damaged or worn by weather, and Updates lists your repaired units. Each line counts a type with more than three units, such as "5x Infantry".

| *Damage marks in the stack list.* | *The Strength line of a damaged unit's tip.* |
| --- | --- |
| ![A stack list with three armor units: a green check after the first name, one yellow cross after the second, and two red crosses after the third.](media/damage-stack-list.png) | ![An armor unit's tip, whose Strength line reads 2/3 with one yellow cross and a repair price of 80 points.](media/damage-unit-tip.png) |

![The end-of-turn update, which lists damaged, repaired and worn units.](media/damage-report.png)

### Who Takes a Hit

- **Fortifications go first:** a [fortification](#fortifications) soaks a hit on the holder's units before any of them is damaged.
- **Weakest defense next:** hits go to the units with the lowest defense, as in [How a Turn Resolves](#how-a-turn-resolves).
- **Hits spread out:** among units of that type, the one with the most hits left takes the next hit. A stack of three whole infantry units can take three hits without losing any of them.
- **Cargo is safe** while its carrier survives. If the carrier is destroyed, its cargo goes with it.
- **Some losses skip the steps:** an air unit that loses its airport is destroyed, however many hits it has left.

### Repair

A damaged unit regains one step at the end of the turn when it's in one of your cities. You don't give an order for it.

- **Where:** a hex you control with at least one intact city cell and no units but yours. Naval needs a seaport there, and air needs an airport. Units on a neutral border hex, or aboard a ship or an air unit, aren't repaired.
- **Price:** a unit's price divided by its hits. The table has the global map's prices, and a regional map's follow its own.
- **Who pays:** the hex does, from its points for the turn and any it has saved. Repair comes before building, so a queue there can take longer than the popup says.
- **Several units:** the most damaged is repaired first, then the next, for as long as the hex can pay.
- **Neutral units** are never repaired. Damage stays with a unit that deserts or is rehired.

Pulling a damaged unit back to a city is usually cheaper than losing it: a step of armor costs a third of a new unit.

## Service and Ranks

Every unit except a missile keeps a record of what it has done, and earns a rank by surviving fights under fire. To read it, rest the pointer on the unit's flag, in the stack list or anywhere else it appears. The **Service** section is at the end of the tip.

| Rank | Fights under fire | What it gives |
| --- | --- | --- |
| Green | 0 or 1 | Nothing |
| Seasoned | 2 to 4 | Nothing |
| Veteran | 5 to 9 | Infantry and armor lose no steps to the [weather](#weather-attrition). |
| Old Guard | 10 or more | Infantry and armor lose no steps to the weather, and a unit of any type is repaired at half price. |

- **What counts:** being shot at (return fire included), melee, being in a hex when an air strike targets its units, and flying a strike or drop against units that can shoot back. A unit earns at most one a turn, and a whole battle counts as one.
- **What doesn't:** sieges, missile strikes, and fire from a city, airport, or seaport itself.
- **No bonus to rolls:** a rank never changes a hit number, and its benefits need Step losses on.
- **It stays with the unit:** a mercenary that deserts keeps its rank and record when it's rehired. A destroyed unit's record is gone.

### Reading a Service Record

The tip shows only the rows that a unit has something for.

| *An Old Guard armor unit.* | *A Veteran air unit, hired as a mercenary.* |
| --- | --- |
| ![The tip of an Old Guard armor unit, with its rank, benefits, record, farthest distance and honors.](media/service-old-guard-armor.png) | ![The tip of a Veteran air unit, with its rank, record, sorties, where it was hired and its honors.](media/service-veteran-air.png) |

| Row | What it shows |
| --- | --- |
| Rank | The rank and time served, such as "Veteran · 8 months" (weeks on a regional map). |
| Benefit | What the rank gives. |
| Record | Fights, kills, and hits taken. Every surviving unit on the side that destroyed an enemy with fire or in melee gets the kill. An air strike's kill goes to the air unit that flew it. |
| Farthest | Infantry and armor: the farthest it has been from its birthplace, in hexes. |
| Drops | Infantry: air drops it landed from. |
| Sealift | Naval: units it has landed. |
| Sorties | Air: strikes and drops flown, and city cells destroyed. |
| Hired | Mercenaries: where it was raised, or that it was hired from Neutral, and how many sides it has served. |
| Honors | Infantry, armor, and air: named cities it helped take, or bombed. The newest three show, with a count of the rest. |

You can read only your own units' records during a match. Once it ends, or when you only watch, you can read every side's. If you're knocked out of a network game and keep watching, you can't read any while another person is still playing.

## Building and Paying

### Production

Click the production panel (⚒︎) of one of your hexes to open the build popup. The choices depend on the hex's city cells, airports, and seaports.

![The build popup of an Advanced city, with a missile and a Credits item queued. Production is spent a turn at a time, so this queue takes four turns.](media/unit-building.png)

- **Income:** each hex earns one production point a turn for each intact city cell in it.
- **Build panels:** each hex that produces has a panel showing its points. A panel in your color opens the Build Queue or hiring when you click it, at any zoom; a black one only informs. The console's Build tab lists the same hexes, and its cards open the same popup after the camera glides there.
- **Queueing:** use **+** to add a row (a unit, a fortification, or Credits), then set a count. **Keep building** repeats the last row once the queue is done.
- **Several hexes:** Shift-click more build panels to give them all one queue. A hex that can't build a type skips it.
- **Spawning:** points build up toward the next item, and a unit appears at its hex once the points cover its cost.
- **Idle hexes save nothing:** points build up only in hexes with a queue or Keep building on.
- **Where you can build:** in your home, or on a hex that holds one of your units or fortifications at the end of the turn. Elsewhere the queue pauses and its points are discarded. A paused queue says why in the popup.
- **Only legal choices:** the list offers only what that hex can build. Ships need a seaport with water beside it. Air needs an airport. Missiles need an Advanced city.
- **Repairs come first:** a damaged unit in the hex is [repaired](#repair) from the same points before the queue gets them.
- **Bombing hurts:** destroyed city cells lower income for the rest of the match.
- **Neutral borders:** on a regional map, hexes on the neutral border produce nothing, and you can't fortify them or raise mercenaries there.

Costs, city-cell minimums, and caps are in [Units at a Glance](#units-at-a-glance).

### Fortifications

A fortification soaks a hit on one of the holder's units. Queue **Fortification** in a city's build popup. Each one fortifies one intact city cell, and the queue pauses when every cell is fortified. A fortified hex shows a wall around it, built of gray stone with the holder's color on top. The more of the hex that is fortified, the more wall it has: corner bastions first, then a low wall that joins them, then taller bastions, then a taller wall.

![A hex whose queue has fortified it, with low gray stone bastions at its corners, topped in the holder's color.](media/fortification-map.png)

- **Hits:** a hit on the holder's units removes a fortification instead, until none remain. The hex can't change hands while any fortification remains.
- **Siege:** a fortified hex that had no melee this turn, and holds units of exactly one side besides its controller, is besieged. Each of those units rolls its attack once, and each hit strips one fortification.
- **Strikes and missiles** on a fortified cell remove the fortification and leave the cell.
- **Building:** a queue can spend on a hex you fortified, the same as on a hex with your units.
- **Battles:** you can't march onto a cell the other side fortified, and its defenders start on fortified cells.

### Credits and Hiring

Credits (`¤`) pay for mercenaries. Your treasury starts at 0 and only you see it. Buy credits with a **Credits** row in a build queue: each one costs the same as a fortification and adds ¤20.

1. Open a city's build popup, or a Hire marker on a hex where you can hire but can't build.
2. Open the Hire tab.
3. Pick a type and a count, then click Hire.

Credits (¤) sit beside Production (⚒︎) in the top bar. With mercenaries, upkeep is added as + ¤N/turn.

| | |
| --- | --- |
| ![The Hire tab of a city's build popup, with one raise in the Hire Queue.](media/hire-panel.png) | ![Credits (¤) sit beside Production (⚒︎) in the top bar. With a mercenary, the upkeep is added as + ¤N/turn.](media/credits-topbar.png) |

- **Raise:** on an explored hex outside other sides' homes that holds no units or fortifications but yours. A hex can raise up to three times its city cells in production points each turn, at that map's unit prices (twice with Step losses off).
- **Rehire:** a Neutral unit you can see, except one aboard a ship, one carrying cargo, or one in a hex another side has fortified. You can't see who's aboard a ship, so an order for a unit that turns out to be aboard one is accepted and its fee is refunded in full when the turn resolves.
- **Never:** missiles are never hired, and there's no hiring in a battle.
- **The fee** comes out of the treasury when you place the order. Removing the order, or a count that doesn't fill, returns it. Prices are on the mercenary row of [Units at a Glance](#units-at-a-glance).
- **Upkeep** is charged every turn and shows in the top bar as `¤N + ¤M/turn`. The readout changes color when the balance is below this turn's upkeep.
- **Desertion:** if this turn's upkeep is more than the treasury holds, after production adds any Credits, random mercenaries desert to Neutral. A mercenary aboard a ship that isn't a mercenary doesn't desert, and its upkeep is forgiven. A mercenary ship that deserts takes its whole cargo with it.
- **Dismiss:** click **Dismiss** on your mercenary, in the expanded selection panel, then **Confirm**. It becomes Neutral at once and drops out of this turn's upkeep. The fee isn't returned, but you can rehire it later. A loaded mercenary ship takes its cargo with it. Dismiss is refused for a mercenary aboard a ship, and when it'd let Neutral take enough of your home or cities to knock you out.
- **On the map:** a piece that holds a mercenary shows `¤` on a small tab at its bottom.

## Battles

### Fighting or Ignoring

When your units and those of one AI side end a turn in the same hex, the **Tactical Battles** list shows the battles you can fight yourself. Pick one and click **Fight**, and your units break into sub-units and the map zooms in. Click **Ignore** (or press Escape, or click outside the list), and every battle is settled with dice on the world map. A hex with three sides in it always resolves on the world map, and the list names it under "Resolve on the world map this turn". To stop being asked, untick **Offer tactical battles** in the game menu. Then Ready settles every battle as Ignore does.

![The Tactical Battles dialog: pick a battle and click Fight to run it by hand, or Ignore to leave the outcome to the dice.](media/tactical-battle-dialog.png)

You can also start a battle while you plan. Zoom in about five wheel steps, and a magnifier marker shows on each hex that holds your units and those of exactly one other side. Click it to start or resume a battle there. A marker works whether or not Offer tactical battles is ticked, and you can start one battle this way each turn. While you fight it, the AI commanders' orders for the turn are withdrawn, and they plan again after the battle.

A battle you fight takes place inside one strategic turn. Every side sets the strategic game aside for that turn, and units elsewhere keep following their existing orders. So you have to choose where to focus your attention.

You win a battle by destroying the other side's units, or you can leave at any time with **Exit Battle**. A unit with any sub-units left returns to the strategic map, [damaged](#units-in-battles) to match the hits its sub-units lost. With Step losses off, it needs half or more of them left, and returns whole. When a side is wiped out, a window says who won and shows a summary of the beats fought and the sub-units each side lost and destroyed. Press **Exit Battle** to go back to the world map, and the game presses Ready for you once the AI sides have finished planning. After the header's **Exit Battle** you get a toast and an entry in Reports instead.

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

## Talking to Commanders

You can send any AI commander a message, and they send messages to you and to each other. A message is up to 280 characters, from one side to one other side. Nothing in the game enforces it, so a promise, a threat, or an offer is only as good as whoever made it (think: "Diplomacy"). Untick **AI-to-AI messages** in [Game Options](#game-options) to stop the messages between commanders, and agreements with them. You can still message the commanders, and they still reply.

![The whole screen with the chat panel open at the map's bottom right, and a conversation in its history.](media/messages-whole-screen.png)

The chat panel at the map's bottom right is where you write. Each commander's messages and strategy for this turn show in the commanders' words window at the top of the map.

### Sending a Message

1. In the chat panel, pick the tab of a side. There's one tab for every other side, with its numbered flag and a count of the lines you haven't read. A match with more than one person also has a **Public** tab, which only people read.
2. Type, and press Enter or click the arrow. Shift+Enter starts a new line.
3. The draft waits above the field, under the note "Sent when the turn resolves.", until you press **Ready**, or commit a battle beat, and then it's sent. **Edit** (the pencil) brings it back into the field, and **×** discards it.
4. Replies come on a later turn. Click the chevron at the panel's left to show the history, grouped by turn.

![Step 1: pick a side, and type the message.](media/messages-typing.png)

![Step 2: after Enter or the arrow, the draft waits above the field until you press Ready.](media/messages-sent.png)

![Step 3: the chevron expands the history, by turn.](media/messages-history.png)

The panel opens folded, and its size lasts until you close the game. Drag the grip at its top-left corner to resize it. The field is disabled for a side that's out of the match, and it hides while the box "Start the next turn when every commander is ready" is ticked.

### What a Commander Does With It

- **It reads it next time it plans.** An unread message makes that commander plan on its next turn, even when it otherwise wouldn't have (see [Managing Commanders](#managing-commanders)).
- **It sees only its own mail.** A commander reads the messages it sent and the ones sent to it, never your messages to another side. No commander sees the Public tab.
- **It talks before it acts.** Before a commander plans its orders, it may write to other sides and update how it sees them. In a battle, only two AI commanders fighting each other talk.
- **It weighs deeds over words.** Each commander keeps a private stance toward every other side (hostile, wary, neutral, cordial, or friendly), with trust and threat scores from 0 to 4. The game shows it a record of the units each side destroyed, and tells it to judge a side more by that than by what it says. A friendly message while your armor rolls over its cities won't get you far. A stance is never an alliance, and neither is an [agreement](#agreements).

### Agreements

Commanders can also make deals, with each other or with you. When a commander believes it has agreed to something, it writes it down in a private record that only it can read, and it sees that record every time it plans.

- **Five kinds:** non-aggression, a ceasefire in place, a no-entry zone (up to 6 hexes), joint action against a third side, and information sharing.
- **No handshake:** each commander records a deal as proposed or active as it sees fit, so two sides' records can disagree. One side may think there's a ceasefire while the other thinks there isn't.
- **Short-lived:** a deal lasts at most 10 turns, and a commander keeps at most 5 open with any one side. A deal with a side that's been knocked out lapses.
- **Limits:** a match can limit or turn off each kind in [Game Options](#game-options). Under Exclusive and Default, a newer deal of a kind with a side replaces the older one. A commander is told its limits, and which deals they left out. The game ends the deals a changed setting or a knockout no longer allows. It checks again when you open or load a match still being played.
- **Keep or break:** whenever a commander plans its orders, it can decide to keep or break each active deal. It sees the game's record of losses both ways since the deal began, so a side that says one thing and does another gets noticed.
- **Never enforced:** no order is blocked or changed because of an agreement. A commander is told when its units share a hex with a partner in an active non-aggression or ceasefire deal, and the game won't aim its own campaigns or operations at that partner. A deal doesn't hold fire by itself: a commander that wants its units to stop firing on their own at a side has to say so in its orders.
- **Made on the world map:** battles don't make or change agreements. In a battle between two AI commanders, each can read its own deals with the other.
- **You don't keep a record.** To make a deal with a commander, write to it. If it agrees, it records the deal with you on its side, and whether it keeps it is up to it.
- **Watching them:** you can't open a commander's record, but the [Charts](#charts) show every commander's agreements turn by turn.

### Propaganda

Every turn, and every beat of a battle, each AI commander also writes a short broadcast to its own people, up to 280 characters, in a voice that fits its home nation and stays the same from turn to turn. Each broadcast is meant to say something new about what just happened, not repeat the last one. It's propaganda, not a report: a commander shows its people the war as it wants them to see it, and every other AI commander can read it. A commander sees its own last three broadcasts and the last three of each rival, so it can keep its persona and notice what others claim. In a battle, it sees the broadcasts of the side it is fighting, when that side is an AI commander.

You see a broadcast in the commander's tab of the commanders' words window, above the message lines, and in the Reports tab. Propaganda is written whether AI-to-AI messages is ticked or not.

### Reading Messages

- **The commanders' words window,** at the top of the map and left of the console, has a tab for each AI side. A tab is off until its commander says something. It holds the commander's [propaganda](#propaganda), the messages it sent, then its strategy. The window opens when words arrive, once the turn has played back, and closes after 24 seconds or with its close button.
- **The chat history,** under the chat panel's chevron, lists the lines of the chosen tab by turn. The tab of a side holds every line that side wrote or received, so a line between two AI sides shows in both of their tabs.
- **The Reports tab** keeps a copy of what each commander sent, and its **Show reports from** list narrows them to one sender.
- **The Charts** show how each commander regards each side, with trust and threat, its stance turn by turn, and its agreements. See [Charts](#charts).
- **Side codes:** commanders often name sides by short codes (`h1` for you, `a1` to `a4` for the AI sides). The chat panel, the words window, and the Reports tab show those codes as names in messages and strategies. Rest the pointer on changed text to see what was actually written.

## Managing Commanders

The console's **Command** tab (its header reads Commanders) is where you run the opponents during a match.

![The Command tab, with Start or Stop, the commander cards, the tool groups, and the activity log.](media/command-tab.png)

- **Start or Stop** turns opponent planning on or off for every commander that a model leads. With planning off, the commanders make no model calls, and every side plays on its standing orders. The button stays off until at least one side that still plays has a model and a key. Start folds the console, and the Command tab stays selected.
- **A card per commander** shows its status (Planning with a timer, Ready, Standing orders, Timed out, Out, or Built-in), and what it has cost this match. Its summary button opens the commander's settings, where you can change its key, model, reasoning, provider, doctrine or nickname. Changing the model, the reasoning, or the provider stops that commander's current plan and starts it again. A new key is used from the commander's next consultation, and a new doctrine or nickname cancels nothing.
- **The built-in commander:** a side with no model or no key shows Built-in, with no cost on its card.
- **Waiting:** while commanders plan, the line above Ready reads **Commanders planning**, and Ready shows **AI:**, a timer, and `(xN)` for how many are still planning. You can keep giving orders while you wait. Only Ready waits for them.
- **Stop** during a plan stops it. If the turn hasn't resolved yet, Ready can resolve it without those orders.
- **Not every turn:** with **Events** on (the default) in the tool groups, a commander is consulted when something it's watching happens, when it has an unread message, and at least every five turns. In between, its standing orders run. Turn Events off to consult every commander every turn, at more cost.
- **Campaigns and postures:** with the Orders tool group on, each commander's ground units work toward one enemy city at a time, its campaign. When fewer than half of them can march there, the game gathers them at a port and ships them across the sea, and later landings reinforce the first. A commander that calls a crossing off gets no new crossing to that city for 10 turns. Each commander also names a posture every turn, overland, maritime, strangle, or blitz, that sets what it builds and which operations it runs, and keeps a new one for at least 6 turns. The [Charts](#charts) show each commander's posture turn by turn.
- **Tool groups** are the tools a commander's model may use: Precomputation, Planning, Assessment, Estimation, Memory, Orders, and Production, with Events beside them. The number on each is how many times the commanders used the group in their present consultation. Leave them at their defaults unless you're experimenting. [ai-tools.md](ai-tools.md) describes each.
- **The activity log** at the bottom records each consult, retry, and error. Its filter shows one commander's lines.
- **After a load,** planning starts off, so a remembered key calls no model by itself. Press Start when you want the commanders back.

## Reading the Game

### Turn Reports

After Ready, the map toast and the Reports tab give each side a section when it lost a visible unit, had a unit damaged or worn by weather, lost hexes, was hit by a missile you could see, or lost fortifications. A report names the side that took a hex only when you know who holds it after the turn, and names every loss of yours and the side that caused it, but never an attacker you couldn't see. **Updates** lists which of your units were repaired, what you fortified, credits added, mercenaries hired or deserted, hire orders that couldn't be filled, and queues that paused, naming each hex by its code. The Reports tab keeps everything from this match, newest first, with unread entries marked by a dot.

### Tooltips, Map Modes, and the Legend

- **Hex tooltips:** rest the pointer on a hex for its place name, control, production, tech, features, terrain, weather, and effects.
- **Unit tooltips:** rest the pointer anywhere on a unit's row in the stack list, on a piece that stands alone, or on a unit's flag elsewhere, for its strength and the bonuses it was born with. It works the same in a battle. Your own units' tips end with their [service record](#service-and-ranks).
- **Hold T** to hide terrain fill and show hex codes and tech icons.
- **Map modes:** click the toggle on the minimap's lower-left corner to show the buttons under it. **Weather** shows the weather icon of every hex (off by default), **Tech** each hex's tech tier, **Control** who holds each hex (on by default), **Production** a production panel on every hex, and **Legend** the terrain key. The legend shows the colors of the map palette in force. The Map palette setting of the Settings tab chooses the palette, and a new pick recolors the map at once.
- **An enemy you lose sight of** stays at its last known hex as a faded piece for two turns, then it's gone.

### Charts

Press **C**, or tick **Charts…** in the game menu, to see how the match is going. Press **C** again, press Escape, or click outside to close it. The charts show every side and every turn the host sent you, and no AI commander ever sees them. Another person's numbers show only when the match ends.

![The charts in a four-side game: relationships at the top, then the stance, agreement and posture strips, then the line charts.](media/charts-whole-screen.png)

- **Relationships:** a card for each side the commanders report on, headed "How they see you" for yours. Each line is one commander's view: its color is the stance, its width is trust, and a dashed line is a report more than three turns old. The table under it adds threat, the hexes that commander took from that side in the last five turns, and when it last reported. Use it to see who's turning on whom.

  ![How the other three commanders see Player 1, before any of them has reported a stance.](media/charts-relationship.png)
- **Stance:** pick a side from **How they see** to see each commander's stance toward it, turn by turn. A solid cell was reported that turn, and a faded one carries an earlier report forward. Hovering a turn lists each commander's stance.
- **Agreements:** a row for each AI commander, and a cell for each turn with the number of active [agreements](#agreements) it held. **Kind** narrows it to one kind of deal, and **With** to deals with one side. The legend under the strip explains the marks:
  - **A dashed edge** means there's at least one proposal.
  - **Red hatching and !** mean a breach that turn: the commander destroyed the other side's units on the world map with ranged fire, air strikes, or missiles, or decided to break the deal. Melee and battle losses don't count, because the game can't tell who started them.
  - **An amber corner** means another AI commander doesn't record a matching deal of the same kind. Deals with you never get one, since you don't keep a record.
  - **Hovering a cell** lists each deal's terms, zone, decisions, and intent, and whether the other side records it too.
- **Posture:** a row for each AI commander, and a cell for each turn, colored by its posture. A solid color means the posture's main activity ran that turn (a land assault, a sea operation, a missile launch, or an air operation), and a light color means it didn't. A colored outline means the commander is on the default, overland, without having named a posture. A gray outline means the turn wasn't recorded, or the commander is out.
- **Line charts:** built units, mercenary units, hexes held, production per turn, stored production points, credits, upkeep, units lost per turn, and model cost so far. Built and mercenary units can show one unit type.

  ![Line charts of every turn: built units, mercenary units, hexes held and production, scrolled down from the top of the dialog.](media/charts-line-graphs-zoomed-out.png)

Hover a chart for each side's value at that turn. Scroll over a chart to zoom the turns, drag to move along it, and double-click to show the newest turns again. Until the first turn has been played the charts say "No turns have been recorded yet."

### Replay

Press **P**, or tick **Playback…** in the game menu, to look back at the match so far. Replay holds one history of the world map's turns and the battles' beats, in the order in which they showed on your screen. Each stop in it is a step.

A panel at the map's bottom-left steps back and forward, jumps to the first or last step with the double arrows, and its chevron shows a slider and a field for jumping to any step. **Play** runs every step's movement and combat up to the present. The toggle beside the chevron keeps the map fitted to the units at every step. Drag the dotted grip in the panel's upper-right corner to move the panel out of the way. Press **P** again or Escape to return.

![Replaying an earlier step of a match. The panel is at the map's bottom left.](media/playback-whole-screen.png)

| | |
| --- | --- |
| ![Expanded: type a step number, or drag the slider, to jump to it. The buttons rewind, step back, step forward, play, and fast forward.](media/playback-expanded.png) | ![Collapsed, on the last step: there's nothing ahead, so Step forward, Play, and Fast forward are off.](media/playback-last-turn.png) |

A step of a turn shows the map as you saw it then, and a step of a beat shows that battle on its own tilted map, with that step's update and messages. Between the two, and from one battle to the next, the camera glides. Dragging the slider switches maps at once, as Reduce motion does. A battle that you couldn't see isn't in your history or its count. After the match, or while you're watching, replay shows every side and every battle.

On the map, **P** opens your newest turn. If you've already fought a battle from a map marker in that turn, the battle's beats come after it, so step forward to see them.

Replay changes nothing. While it's on, Ready and map clicks do nothing, and a turn that resolves meanwhile waits until you leave. It's refused while a turn is resolving, and says so. An update or message window that was open when you pressed **P** doesn't come back when you leave, but you can still read it in the Reports tab. Those that arrive during replay show once you leave.

Inside a battle, **P** opens the same history on the beat on screen, so you can go back to earlier turns and battles. Leaving returns you to the battle with your drafted orders as they were. Your orders are still sent when the beat's time runs out, and a battle that ends meanwhile doesn't close replay.

The [Charts](#charts) can stay open over replay. They show the match as it stood on the turn of the step you're viewing, and follow the slider. On the result screen, **P** opens the last step, and a finished match that you saved and loaded again replays the same way.

## Agent-Only Games

You can also sit back and let the LLMs fight it out among themselves. It's a good way to compare models, to eavesdrop on what they say to each other, and to watch them make (and break) deals.

### Setting One Up

1. On the new-game screen, tick **Observe only: an AI commander plays every side**. Every row becomes an AI side with its own commander.
2. Give each side a key, a model, and a doctrine. **Add another side** copies the settings of the row above.
3. In Game Options, set **AI-only battles**. It picks one battle between AI sides to fight out beat by beat on the battle map, while the others resolve on the world map. **Default** picks the one where the sides are closest in numbers, **Unbalanced** the least equal one, and **Random** any one. A new match starts with **Default**, and **None** leaves every battle on the world map. **Beat limit** (20, 30, 40, 50, or 100 beats, 30 by default, or Unlimited) caps how long one of those battles runs.
4. Leave **Sight cues** on to start each turn's playback with lines showing what each commander could see when it planned. They need fog of war, so the box is unavailable while Fog of war is off.

Every side's commander makes its own model calls on its own key, so a four-way match costs four commanders' worth of tokens (and you're paying for all of them). The Command tab shows each one's cost as it goes. A side with no model or no key is played by the built-in commander instead, at no cost.

A battle between AI sides is offered only on a hex that holds the units of exactly two AI sides and nobody else, so a match can play many turns before its first one. You watch it on the same map, with a battle header, a force bar, each beat's dice, and a result window with an Ok button. A beat that costs a side something shows a toast and a Reports entry tagged "B" and the beat's number.

### Watching

The next turn waits until you click **Ready**, or tick **Start the next turn when every commander is ready**, above Ready. While that box is ticked, the chat panel hides, and the camera fits the units you can see, with three hexes of ground around them, at the start of each turn.

![An observed match, with the sides along the top bar, View as on all sides with no fog, each side's territory glowing in its color, and Ready at the bottom right.](media/match-opener.png)

*Turn 13 of a four-side match over Western Europe.*

| To | Do this |
| --- | --- |
| Look through one side's fog | Pick that side from **View as**, in the top bar. |
| See every side, with no fog | Pick **All sides, no fog** from View as. |
| Count a side's units | Rest the pointer on its name in the top bar. |
| Read the diplomacy | Untick **Start the next turn when every commander is ready**, then open the chat panel's history. It's read-only while you watch. |
| See how the sides regard each other, and what they've agreed to | Open the [Charts](#charts). |
| Look back | Use [Replay](#replay). |

### After the Match

The result screen names the winner, such as "Japan wins.", and lists every side and what its model cost. The match's whole history is in its match file, which the game wrote as the match ran (see [Saving and Loading](#saving-and-loading)). Press **P** to replay it.

![The result of an agent-only match on Western Europe, with every side's place, status and commander.](media/first-end-game.png)

## Network Play

People play one match together over a network: one person hosts, the others join by address, and every seat is a peer, whether a person or an AI commander plays it.

![The lobby of a hosted match, with its seats, the map and the match options.](media/network-lobby.png)

- **Host:** choose **Host multiplayer** on the title screen. The lobby opens with its door shut. Pick the map, the seats and the match options, then press **Open to players…**, which asks for a port (47800 to start with) and a password.
- **Join:** choose **Join multiplayer**, type your name, the host's address (with `:port` when it isn't 47800) and the password if there is one, and press **Join lobby**. Joining needs no OpenRouter key: the host's computer runs the match and every AI seat. Everyone needs the same version of the game.
- **Seats:** each seat is a person, an AI commander, or open. People pick a seat and a home, and the host sets the AI seats. The player in control starts the match once every seat is filled.
- **A password:** set a long one that you use nowhere else, and tell it only to the people you invite. It keeps strangers out, and it tells your friends that they reached your computer. The connection is encrypted with or without a password.
- **Reaching the host:** allow the game through the firewall on the port. Friends outside your own network need that TCP port forwarded on your router to your computer, and your public address.
- **Dropping and rejoining:** a player who drops keeps the seat. By default the seat's standing orders play on, and the host can instead pause the match and decide. The same player rejoins from **Join multiplayer**, where Recent games lists the host with a Rejoin button.
- **Options for several people:** the Match tab of Settings holds the turn timer (off, or 2, 3, 5, 10 or 15 minutes), what happens when a player drops, whether the match pauses when someone disconnects, whether battles between two people are offered, and what a knocked-out player sees. Only the host seat changes them, and everyone else sees them locked.
- **Messages:** the chat panel has a Public tab that only people read, and the Players tab of the console lists the people of the match.
- **A host with no player:** the host program can run with no window and no seat of its own, on a machine that stays on, such as a home server. It waits in a lobby for people to join. [dedicated-host.md](dedicated-host.md) says where the program is in each download, how to start it, and how to keep keys and the password out of its settings file. Every download holds a copy of that guide as `DEDICATED-HOST.md`.

## Saving and Loading

The game writes every match to a file as it plays, so there's nothing to save by hand and a closed game loses nothing. **Continue** on the title screen opens the newest unfinished match.

Save game… and Load game… are in the game menu, under the button at the top left. Load game… is also on the title screen and on the new-game screen's top bar.

| | |
| --- | --- |
| ![Save game… and Load game… are in the game menu, under the button at the top left.](media/save-load-menu.png) | ![Loading over a match in progress asks first.](media/load-confirm.png) |


- **Saving:** Save game… copies the running match to a file of your choosing, with the suggested name "Western Europe turn 5.agentwars" (the map and turn, and "battle turn T" added in a battle). You can save whenever you're giving orders, including in a battle, but not while a turn or beat resolves. A finished match can be saved too, to load and replay later. In a match between computers only the host can save.
- **Loading:** Load game… lists the eight newest saved matches, with the map, the turn, when it was saved and who played. **Browse…** opens a file from anywhere. If a match is still going, the game asks before replacing it. A loaded match opens with the console on its Command tab, and the AI commanders wait until you press Start.
- **Who plays:** a saved match with more than one human seat asks which seat you play, and the AI plays the other human seats. A load starts with planning off, and Start on the Command tab turns the commanders back on. The multiplayer lobby's Load saved match opens one for several people.
- **Autosaves:** the game saves at the start of every turn, and every beat in a battle, and keeps the last five in an `autosaves` folder inside the matches folder. Open one with Load game….
- **Where the files are:** the matches folder is `AgentWars/matches` under your local application data folder, which is `%LOCALAPPDATA%\AgentWars\matches` on Windows and `~/.local/share/AgentWars/matches` on Linux. The first file of a match is the match itself, and a file you save with Save game… is a copy.
- **Keys and versions:** a match file holds no API keys. Load a match with the version of Agent Wars that saved it.
- **New game** from the menu leaves the current match running. Close the screen to go back to it.

## Recordings of the Electron Game

The game also opens recordings of the Electron game and replays them on the same map, their turns and the beats of their battles in one history. Choose **Watch a recording** on the title screen, or **Watch a recording…** on the new-game screen, and pick an `.agentwars` file that the Electron game wrote.

![Turn 5 of a recorded match, with the Close recording button above the replay panel.](media/recording-replay.png)

- **What you see:** the map and the battles as the match played, with the sight lines that show which units saw which, the charts with the C key, and the result of a finished match.
- **Controls:** the replay panel is the same as for your own matches. It has a Close recording button above it, and the recording opens on its last step.
- **Watch only:** a recording is for watching. To play, start a new match.
- **A file that can't be read** says why on the loading screen, with a Back button.

## Units at a Glance

Each piece, on the global map and across the 23 regional maps. In a regional game the price, the city-cell minimum and the missile's range are the chosen map's own, which the Forces section shows.

| | Unit | Global game | Regional game |
| --- | --- | --- | --- |
| ![Infantry token](media/token-infantry.png) | **Infantry** Attack 3, defense 7, cap 12 | Field armies, ⚒︎30, 1+ city cells. Moves 1 hex. Melee only. | Divisions, ⚒︎12–90, 1+ city cells. Moves 1 hex. Melee only. |
| ![Armor token](media/token-armor.png) | **Armor** Attack 10, defense 7, cap 8 | Field armies, ⚒︎80, 2+ city cells. Moves 2 hexes. Fires 1 hex. | Divisions, ⚒︎32–240, 2–7 city cells. Moves 2 hexes. Fires 1 hex. |
| ![Naval token](media/token-naval.png) | **Naval** Attack 7, defense 7, cap 8 | Fleets, ⚒︎150, 10+ city cells and a seaport on the water. Moves 2 hexes, water and coast. Fires 2 hexes. Carries 4 infantry, 2 armor, or 1 armor and 2 infantry. | Task forces, ⚒︎60–450, 5–31 city cells and a seaport on the water. Moves 2 hexes, water and coast. Fires 2 hexes. Carries the same. |
| ![Air token](media/token-air.png) | **Air** Attack 10, defense 3, cap 6 | Air wings, ⚒︎90, 5+ city cells and an airport. Ferries through owned airports, 4 hexes per hop. Strikes 3 hexes from base. Carries 2 infantry. | Air groups, ⚒︎36–270, 3–17 city cells and an airport. Ferries and strikes the same. Carries 2 infantry. |
| ![Missile token](media/token-missile.png) | **Missile** Never rolls, hit last, cap 2 | ⚒︎200, 21+ city cells (Advanced). Doesn't move. Launches once, 12 hexes. | ⚒︎80–600, 6–59 city cells (Advanced). Doesn't move. Launches once, 5–14 hexes. |
| ![Mercenary token](media/token-mercenary.png) | **Mercenary** Any type but missile, no cap | Raise: ⚒︎ unit price plus one turn of upkeep. Rehire: two turns of upkeep. The fee is paid when ordered and returned if removed or unfilled. Upkeep: ¤8 infantry, ¤20 armor, ¤23 air, ¤38 naval. | The same credits, with ⚒︎ at that map's unit price. |
| ![Fortification token](media/token-fortification.png) | **Fortification** Soaks one hit on the holder's units, no cap | ⚒︎20 per city cell. Needs an intact city cell. | ⚒︎8–60 per city cell. |
| | **Credits** (¤) Pay mercenaries, no cap | ⚒︎20 buys ¤20. | ⚒︎8–60 buys ¤20. |

- **With Step losses off,** units cost less: on the global map, infantry ⚒︎20, armor ⚒︎40, naval ⚒︎100, and air ⚒︎60, with upkeep of ¤5, ¤10, ¤25, and ¤15. Missiles, fortifications, and Credits cost the same either way.
- **Caps:** the caps above are per side in a Small game. Default doubles them, and Large triples them. Mercenaries, fortifications, and Credits don't count.
- **Hit numbers:** attack and defense are d20 hit numbers. 3 hits 15% of the time, 7 hits 35%, and 10 hits 50%.
- **Hits to destroy:** armor and naval take 3, infantry and air 2, and a missile 1. See [Damage and Repair](#damage-and-repair).
- **Regional maps:** those ranges run from the cheapest map to the dearest. The new-game screen shows the chosen map's own prices and Advanced size, and [region-vs-region.md](region-vs-region.md) lists every map's.
- **Advanced mercenaries:** with the tech bonus on, a mercenary born in an Advanced city costs about twice the upkeep: infantry ¤15, armor ¤40, air ¤45, naval ¤75.

### Units in Battles

Each unit splits into sub-units that keep its attack and defense, and reach and speed change.

| | Infantry | Armor | Naval | Air |
| --- | --- | --- | --- | --- |
| Sub-units in a battle | 8 | 4 | 4 | 3 |
| Fire reach, strategic map | None | 1 hex | 2 hexes | 3 hexes from base |
| Fire reach, battle | 2 cells | 5 cells | 10 cells | Anywhere on the battlefield |
| Movement, strategic map | 1 hex | 2 hexes | 2 hexes | Doesn't march |
| Movement points per beat | 2 | 4 | 3 | Doesn't march |
| Shoots back at air strikes | Battles only | Yes | Yes | Yes |

A missile becomes one sub-unit that doesn't move or fire.

A damaged unit brings all its sub-units, each with the hits the unit has left. A sub-unit takes as many hits as its unit (infantry 2, armor 3, naval 3, air 2, missile 1), fights at full strength while it stands, and isn't repaired during the battle. When the battle ends, the hits left on all of a unit's surviving sub-units are added up, and they set the unit's own hits left, never more than it came in with:

| Hits left after | Infantry | Armor and naval | Air |
| --- | --- | --- | --- |
| 3 | | 10 to 12 | |
| 2 | 9 to 16 | 7 to 9 | 5 or 6 |
| 1 | 1 to 8 | 1 to 6 | 1 to 4 |

## How a Turn Resolves

Every side gives orders for the same turn, and the engine resolves them together, always in this order:

1. Missile launches
2. Air strikes, then air drops
3. Ranged fire
4. Movement
5. Melee
6. A [siege](#fortifications) of each fortified hex that had no melee and holds units of only one side, not its controller
7. [Weather attrition](#weather-attrition)
8. [Repair](#repair)
9. Production
10. Mercenary pay and hiring
11. Knockouts

- **Melee** happens wherever enemy units share a hex after movement. An air unit on that hex fights there. Infantry it carries doesn't.
- **Ferries** come after ground movement. A drop is earlier, with the air strikes.
- **No slipping past:** enemy units ordered into each other's hexes don't swap. A roll picks one of the two hexes. The units there stay put, the units heading in arrive, and they fight.
- **Rolls:** each unit rolls one d20 and hits on a roll at or under its hit number. A roll of 18 to 20 always misses.
- **Hits** take one step off a unit, and the last step destroys it (see [Damage and Repair](#damage-and-repair)). In a fortified hex, a fortification goes first.
- **Who's hit first:** a side's lowest-defense units are hit first, so air (defense 3) goes before the rest. Ties go infantry, then armor, then naval. A missile is hit last. Among units of one type, the one with the most hits left goes first.
- **Attack or defense** in melee is random each turn. Moving in doesn't make you the attacker.
- **Still together:** enemies sharing a hex after melee fight again next turn.
- **The dice are the host's:** one computer owns the match and rolls every die, so no player's computer decides an outcome.

## Winning and Losing

Agent Wars is a last-side-standing game, more or less. The full rules are in [combat-rules-v4.md](combat-rules-v4.md) §14 and [region-vs-region.md](region-vs-region.md).

### Knockouts

At the end of each turn, a side is knocked out when any of these is true:

- Other sides and Neutral together hold at least 80% of its home's original city cells on the global map, or 90% on a regional map.
- It holds no city hex anywhere.
- Its own home has no cities left.

A home hex counts as lost when another side or Neutral holds it. A hex nobody holds counts for no one, so two homes that share hexes don't knock each other out on turn 1. Bombing doesn't lower that target. A home that started with no city cells is lost when every hex of it is held by other sides or Neutral. The notice says "Other sides and Neutral hold 80% of its home's cities" (90% on a regional map), and names the side holding the most of it. The new-game screen's first homes never pick Antarctica, Micronesia or Polynesia, whose hexes hold no city cell, because a side that starts there is knocked out at the end of the first turn.

A knocked-out side's land and units become neutral. Losing every unit isn't a knockout by itself, and a side with no units left can still build.

### How a Match Ends

| Rule | The match ends when | Winner |
| --- | --- | --- |
| Deathmatch (the default) | One side is left | That side |
| Most city hexes at turn limit | One side is left, or the turn limit has passed | The last side, or the remaining side holding the most city hexes |

- **Everyone out at once:** when every remaining side would be knocked out on the same turn, none of them is. The match ends there, and the side holding the most city hexes wins.
- **Ties:** when several sides tie for the most city hexes, no side wins.
- **Commanders see the standings:** whenever a commander talks or plans on the world map, it's shown every side still in the match ranked by city hexes held, and its own place, even with fog of war on. In a turn-limit match it also reads which turn it is, when the match ends, and who'd win if it ended now.

### The Result Screen

When a match ends, the new-game screen opens over it with the result. Its header and the lines under it name the last turn played.

| When | The header says |
| --- | --- |
| You played a seat | Your place, such as "You placed 2nd of 4." |
| You only watched, and one side won | The winner, such as "Japan wins." |
| Several sides share first place | "No side won." |

Under the header, a line says how the match ended, and each side has a row with its place, its status (Winner, Out on turn N, or its city hexes), its commander, and what its model cost. The last line is the whole match's model cost. The panel's button reads **New game**. Playback… and P replay the finished match.

### If You're Knocked Out

The other commanders keep going. A dialog titled "You're out" says who knocked you out and where you placed, with two choices:

- **Leave** ends the match and returns you to the new-game screen.
- **Watch the rest** keeps the match going with no fog, and the next turn starts on its own once every commander is ready. The controls are under [Watching](#watching).

## Bonuses and Weather

| *Bonuses of an armor unit.* | *Bonuses of an infantry unit.* |
| --- | --- |
| ![Bonuses tip of an armor unit](media/unit-bonuses-armored.png) | ![Bonuses tip of an infantry unit](media/unit-origin.png) |

Rest the pointer on a unit's flag to see the bonuses it was born with: its date of birth, whether it's a mercenary, and a row for each bonus that's on and that its birth has a fact for. Each bonus is Off, Default, or High in Game Options.

| Bonus | Default | High | When it counts |
| --- | --- | --- | --- |
| Origin | +2 to rolls | +4 to rolls | Rolls in the unit's birth country, on the strategic map and in battles. On a regional map, its birth province or other origin area. |
| Terrain | +2 to rolls | +4 to rolls | Battle rolls on the unit's birth terrain, and one step into terrain it's otherwise barred from (see [Battle Terrain and Roads](#battle-terrain-and-roads)). |
| Tech | +2 to attack | +2 to attack and defense | Rolls by an Advanced unit, one born in a city at or above the map's tech cutoff (21 city cells on the global map). |

- **No stacking:** a unit that qualifies for origin and terrain adds only the larger amount.
- **Tech is fixed:** it comes from the birth city's original size, and doesn't change when the unit moves or the city is bombed. Big cities build better units, so where you build matters as much as how much.

### Weather

Each hex has a monthly climate of mild, rain, snow, or heat, and the map's weather icons show this month's (the **Weather** map mode on the minimap shows them on every hex). The map shows it too: ground under rain darkens and shines, snow settles on flat and gently sloped ground, and heat bleaches it. Clouds hang over rain and snow and thicken as you come closer, and at the closest views rain and snow fall and hot ground shimmers. Each of those moving effects has its own box under MAP EFFECTS on the Settings tab.

![Rain, snow and heat side by side on Western Europe, with clouds over the rain and snow.](media/weather-mixed.png)

| *Rain up close: the ground darkens and rain falls under the clouds.* | *Snow up close: snow settles on the slopes and flakes fall.* | *Heat up close: the ground bleaches, and shimmers when it moves.* |
| --- | --- | --- |
| ![Rain falling over England at the closest view.](media/weather-rain-close.png) | ![Snow falling over the Alps at the closest view.](media/weather-snow-close.png) | ![Heat over Provence at the closest view.](media/weather-heat-close.png) |

The rest of this section is the rules. A unit gets up to two weather tags, for conditions its birth hex has at least 3 months a year. Mild is never a tag. While the weather bonus is on, a unit without the matching tag pays these penalties. Each attack cut shows Default, with High in parentheses.

| Unit type | Rain | Snow | Heat |
| --- | --- | --- | --- |
| Infantry | In a battle, open ground costs 2 to enter. | In a battle, open ground costs 2 to enter. | None |
| Armor | Slowed | Slowed, and -3 ranged attack (-5) | -3 ranged attack (-5), and slowed at High |
| Naval | Slowed at High | Slowed | None |
| Air | -3 to a strike (-5) | -3 to a strike (-5) | -3 to a strike (-5) |

Open ground is plains, desert, wetlands, arctic, or coastal. A slowed unit moves 1 hex on the strategic map. In a battle its budget is 2 points at Default or 1 at High, and no higher than the budget for the cell it starts on. An air unit pays its penalty once, when its base or its target has weather it isn't tagged for. Air ferry hops into snow are 2 hexes for an untagged unit.

### Weather Attrition

Weather also wears units down. At the end of each turn, infantry and armor in rain, snow, or heat that they don't have the tag for can lose one step. It needs both Step losses and the weather bonus on. You can [change the weather bonus](#changing-settings-mid-match) during a match, and the level in force when the turn resolves sets the odds.

| Weather bonus | Global game, each month | Regional game, each week |
| --- | --- | --- |
| Default | 50% | 10% |
| High | 100% | 25% |

- **It never destroys a unit.** A unit with one hit left is safe from the weather, but not from the enemy.
- **Shelter:** a city that your side controls protects every unit in it, if it's big enough to build ships (10 intact city cells on the global map). It doesn't need a seaport.
- **Rank:** [Veteran and Old Guard](#service-and-ranks) units never lose a step to weather.
- **Never at risk:** naval units, air units, missiles, Neutral units, and units aboard a ship or an air unit.
- **Before you press Ready:** the hex tip's Attrition line gives the odds, and the stack list puts a weather icon beside each of your units at risk.

| *The odds in the hex tip.* | *The weather icon marks a unit at risk.* |
| --- | --- |
| ![A hex tip in snow, whose Attrition line reads 10% for infantry and armor without a snow bonus.](media/weather-attrition-hex-tip.png) | ![A stack list with two armor units in snow: a snow icon marks the one at risk, and the Veteran has none.](media/weather-attrition-stack-list.png) |

The full bonus rules are in [combat-rules-v4.md](combat-rules-v4.md) §4.9.

## Battle Terrain and Roads

In a battle, cell terrain changes how a unit moves and how far it can fire.

| Cell terrain | Cost to enter | Budget at the start of a beat | Reach and line of sight |
| --- | --- | --- | --- |
| Forest | Infantry and armor pay 2 points. | Armor's budget is 2. | Infantry or armor firing from it reaches 1 cell. |
| Urban or rubble | Rubble costs 2 points off a road or rail. | Infantry and armor have a budget of 1. | Infantry or armor firing from it reaches 1 cell. |
| Mountain | Infantry pays 2 points. Armor can't enter. | None | Armor and naval shots that cross it are blocked. Infantry shots and air strikes pass. |
| Wetlands or arctic | Armor can't enter. | None | No change |

![A unit's move preview through forest, solid for this beat and dashed after it](media/terrain-bonus-movement.png)

- **Terrain-bonus step:** with the terrain bonus on, armor born on mountains, wetlands, or arctic terrain can enter one such cell it's otherwise barred from, and naval born on wetlands can do the same into wetlands. It stops there for that beat.
- **Open water:** infantry and armor can't enter sea cells, even inside a coastal hex. Ships can. A battle that's already open keeps the terrain it started with.
- **Fortified cells:** you can't march onto a cell the other side fortified, and hovering it says **Blocked: Fortified**. A cell whose fortification is removed during a beat stays blocked until the next beat. You can leave a cell you fortified.
- **Hits on fortified cells:** a shot at a fortified city, airport, seaport, road, or rail cell removes the fortification instead, and the cell stays what it was. The first hit on the controller's units standing on a fortified cell also removes the fortification instead, and the unit survives.
- **Outer rings:** the three rings of neighboring cells slow movement and give cover, and shots there don't damage anything. A fortified cell in the outer rings blocks movement and is never hit.

| | Road | Rail |
| --- | --- | --- |
| Cost to enter a cell | Half a point | A third of a point |
| Infantry cells per beat, at full budget | 4 | 6 |
| Armor cells per beat, at full budget | 8 | 12 |

| *A march along a road.* | *A march along a railway.* |
| --- | --- |
| ![A move preview along a road](media/tactical-road-movement.png) | ![A move preview along a railway](media/tactical-rail-movement.png) |

- **Battles only:** strategic movement ignores roads and rail.
- **Any terrain:** the price holds through forest and mountains, so armor can cross mountains along a road. A unit can leave a line only onto terrain it could enter anyway.
- **Weather** raises infantry's cost on open ground, but not on road or rail.
- **Rubble:** a rubbled road cell costs 1 point and no longer carries armor through terrain it can't enter.
- **Deployment:** roads and rail can let units start on cells they couldn't otherwise enter.
- **Naval units** ignore roads and rail.

Movement planning picks the fastest route on its own and uses road and rail together.

## Controls and Shortcuts

| To | Do this |
| --- | --- |
| Pan | Drag, or use WASD or the arrow keys. |
| Zoom | Mouse wheel (toward the pointer), or `=`, `+`, and `-`. |
| Zoom to an area | Shift-drag a box. Escape cancels it. |
| Turn the camera | Q and E. |
| Reset the camera | Home. |
| Select | Click a unit. Shift-click to add or remove units. |
| Clear the selection | Right-click the map, or click the selection panel's **×**. |
| Move, ferry, or attack | Double-click the destination or target. |
| Aim an attack | Click the reticle in the selection panel. |
| Cancel an order | Click its **×** on the Orders tab. |
| Select the next idle unit | N |
| Show hex codes and tech | Hold T. |
| Open the charts | C |
| Replay past turns | P |
| Close a popup, the charts, or replay | Escape closes one thing for each press. |
| Send a message | Enter in the chat field. Shift+Enter starts a new line. |
| End your turn | Ready |

Map keys do nothing while you're typing in a field. The full input map is in [ux/input-map.md](ux/input-map.md).

## Things That May Surprise You

- **You pay for the opponent:** every model call bills the OpenRouter account of that commander's key. The built-in commander costs nothing.
- **The opponent nearly always shoots:** each enemy unit that can fire picks a legal target on its own, unless its commander told it to hold fire, or listed your side as one its units don't fire at on their own. A commander can still order an attack on a listed side, and its units still fire back. On the world map, a hex that also holds a side it hasn't listed can still be picked.
- **Your units wait for orders:** they fire only when you aim them, apart from return fire. There are no defend or hold-fire orders for you.
- **Fog fades:** an enemy you lose sight of stays at its last known spot for 2 turns, then disappears.
- **Homes show through fog:** home outlines are drawn through fog, and your own home hexes are always visible.
- **Playback blocks orders:** while a turn plays back, you can pan, zoom, and read tooltips, but not give orders.
- **A queue can pause:** a queue outside your home with no units or fortifications of yours keeps its rows, but its map label shows ∞t. A queue whose next unit is at your cap waits too, and says `Queue paused: unit cap reached.`
- **A shared hex fights:** a deserter or a dismissed mercenary left beside your units, or a Neutral unit you rehire into a hex that holds another side, fights at the next resolution.
- **A damaged unit hits as hard as a whole one:** on the world map and in battles, damage changes how long a unit lasts, not how it fights. See [Damage and Repair](#damage-and-repair).
- **Weather wears units down:** infantry and armor left out in weather they weren't born to can lose a step each turn. See [Weather Attrition](#weather-attrition).
- **Land-locked ports:** a seaport with no water or coast in or next to its hex can't build ships. Its tooltip reads Seaports (no sea access).
