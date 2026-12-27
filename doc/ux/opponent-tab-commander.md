# Commander Popover

The Commanders tab of the console, with Start or Stop and one card for each AI commander, and the popover under an AI row's commander button on the new-game screen: nickname, API key, model, reasoning, provider and doctrine, with a copy button. The reference's document of the tab is [opponent-tab-commander.md](https://github.com/michael-kitchin/agent-wars/blob/v3.10.3/doc/ux/opponent-tab-commander.md). A card's summary button opens the same popover during a match. The tool groups and the activity log of the tab are in [opponent-tab-tool-groups.md](opponent-tab-tool-groups.md) and [ai-activity-log.md](ai-activity-log.md).

## Purpose

Let the player give each AI side a model and a key, and a nickname and a doctrine, before a match starts.

## Availability

The popover is on the [new-game screen](new-game-dialog.md), under the commander button of every AI row. A human row has no commander button. Over a running match the same screen opens, and so does the popover. During a match no popover edits a commander yet.

The tab is shown while the console's Command tab is selected and the console is open, in every match. Under it sit the [tool groups](opponent-tab-tool-groups.md) and the [activity log](ai-activity-log.md). While observing it is the tab that is selected while the console is folded, because Orders is off.

## Information Displayed

### The Commanders Tab

- **Start or Stop and a sentence.** The button is 46 px high and reads "Start" while planning is off and "Stop" while it is on. The sentence reads "Planning is on for all {n} commanders." while the button reads Stop, and "Planning is off." otherwise. {n} counts the AI sides still in the match, at least one, as the reference counts them. The button is off, with the tip "Turn planning on or off for every commander. Give at least one commander an API key and a model first.", until a seat that still plays is led by a model: a model-led seat always has a key, because the host leads a seat by a model only when it has one. While it can be pressed, the tip reads "Turn planning on or off for every commander. On can hold Ready while a commander is planning; off cancels a plan that is still running."
- **The list.** The heading "Commanders" with "cost this match" at its right, then one card for each AI seat in seat order: the seat's colour as a dot, its name in bold (cut with an ellipsis when narrow, and the full name is the tip), the seat's cost at the right as "$0.00", and under the name a status chip. The chip reads "Planning {m:ss}", "Ready", "Standing orders", "Timed out", "Out, turn {N}", or "Built-in". A timed-out card adds "No reply in {m:ss} of {m:ss} on turn {N}. Its standing orders ran instead." A knocked-out card is dimmed. The built-in commander's card shows no cost. The clock of a planning card counts from the true start of the consultation and moves four times a second without new nodes.
- **The status line** in the console's footer is in [console.md](console.md).
- **The summary button.** Under the status chip each card has an outlined 30 px button with the words of the new-game row: the model's name, the reasoning effort when set, and the doctrine, or "Select Model". It opens the popover of [The Popover](#the-popover), titled "{name} commander" and without the copy button, and a second press closes it. The button is off for a seat that is out. Each field applies when it is left: a new model, reasoning or provider replaces that seat's model and restarts its planning, a new key alone is used from the seat's next consultation and cancels nothing, as in the reference, and a doctrine or nickname only describes the seat and cancels nothing. Typing a key or choosing a model in the last missing field makes the seat plan when planning is on. The other seats go on while one is changed. A change also updates what the next game starts with: the commanders of the last game, and for the first AI side the key file, which an emptied key field forgets. A change to a seat that already posted its orders for the turn counts from the next turn.

### The Popover

- **The commander button** spans its row under the home and randomize buttons: 30 px high, the button floor of [../ui-style-guide.md](../ui-style-guide.md) (Controls), where the reference's is 28 px, an outlined box, 12.5 px type, centered. It reads "Select Model" when the row has no model, and otherwise the model's name without its provider prefix, the reasoning effort when one is set, and the doctrine, joined with a dot. It never shows the key.
- **The popover** is at least 380 px wide and grows when its rows need more room, up to the window's width less 64 px, with a title "{row name} commander" ("Opponent 1 commander", "Side 1 commander" while observing) and a close button. Its fields and buttons are 30 px high. The labels are left-aligned in one column, and the fields start in another, with Nickname and API key one width and the lists another. A label's first line is level with the text of its field. The order is Nickname, API key (its note under it), Model with its refresh button (the line about loading under it), Reasoning, Provider and Doctrine each on its own row, the doctrine's description under its list, and the copy button. The model list is as wide as a typical label, and longer ones clip.
- **Nickname** fills the form's control column, as the API key field and the Reasoning, Provider and Doctrine lists do. It takes 16 characters, is cleaned as the match cleans it, and starts as the home's short name. It goes back to the short name when the row's home changes, and when the rows are built again. Leaving the field or pressing Enter keeps it. A name that only repeats the short name is stored as none.
- **API key** is a secret field with its context menu and drag turned off, so the key cannot be copied out of it. It shows eight dots for a key that is there. Under it one line says where the key is kept: "Saved encrypted for your Windows account." or "Kept in memory only." A text that the key type refuses shows "That is not a usable key." and is not kept. Opening the model list keeps a key that was just typed, as leaving the field does, so a new player's list loads at once. The text and the refusal are never logged. The field's undo history is cleared after each entry, so Ctrl+Z cannot bring the typed text back.
- **Model** lists "— Select model —" and every model of the shared list, with its price and reasoning levels as the reference labels them. The refresh button loads the list again with the row's key. One line under the list says "Loading models…", "Models: {error}" (the error never holds the key), "No models were listed.", or "No API key set." when the row has none.
- **Reasoning** offers the levels of the chosen model. It is disabled with fewer than two, and reads "Model default" when there are none. Choosing the model's default level stores no override.
- **Provider** offers Highest Throughput, Lowest Price, Lowest Latency and Priority Service (Nitro). **Doctrine** offers Aggressive, Balanced, Cautious and Random, with the description of the choice.
- **Copy** is the button at the foot. On the first AI row it reads "Copy from Last Game (Opponent 1)", or "No previous game" and disabled until a match was started on this computer. On a later AI row it reads "Copy from Opponent 1" and so on, with "Side" while observing. It copies the key, model, reasoning, provider and doctrine and leaves the row's nickname.

## Inputs and Responses

### The Commanders Tab

- Choosing Random during a match keeps the doctrine the seat drew. The draw is made once, at the start, as in the reference, which keeps the draw already stored.

- Start turns planning on for every model-led seat, so that each plans from its next consultation, and folds the console with the Command tab still selected. Stop turns planning off, cancels every running model call and leaves the console as it is. The turn still resolves, and a cancelled call stores no orders. Both ask the host, which owns the switch, and the tab reads the host's answer on the next frame, so a press never blocks a frame.
- A match that starts with a model-led seat and planning on shows the button as Stop at once, with the console folded, because the console starts folded.
- **A loaded match starts with planning off and opens on this tab,** as in the reference, so a remembered key calls no model by itself. The cards show the stored models, and the button reads Start. Without a remembered key, the built-in commander plays the AI sides ([../save-files.md](../save-files.md), Who Leads the AI Seats After a Load).

### The Popover, Mouse

- A press on the commander button opens the popover under it, or above it when there is no room below. A press on the same button again, the close button, Escape or a press outside closes it.
- Each change is applied at once, and the row's button follows. A key is applied when the field is left or Enter is pressed.
- **The model list loads on a worker** when a row first has a key, including the remembered key, and again with the refresh button. Every popover shares the list. A request that comes while one runs waits and then loads with its own key.
- **Add another opponent** copies the key, model, reasoning, provider and doctrine of the AI row above and leaves the nickname to the new home. Remove drops the last row and its key. A new map, a new region or the Observe box builds the rows again, and then only the first AI row has a key, the remembered one.
- **Start** asks first when an AI side has no model or no key: "No models set", "{n} of {m} AI sides have no model or key. The built-in commander plays them. Start anyway?", with Start and Cancel. A side with both a key and a model is led by that model, and the others by the built-in commander. With a human row and a second question over a running match, the commander question comes first.

### The Popover, Keyboard

- Enter in the key or nickname field keeps it. Escape closes the popover. While a field has focus the map's keys do nothing.

## States

- **Start off:** no seat that plays has a model. The button reads Start and the sentence "Planning is off."
- **Planning off:** a model could plan. Start is on and the sentence reads "Planning is off." Every led seat shows "Standing orders".
- **Planning on:** the button reads Stop. A seat that plans shows its clock, and one that has answered shows "Ready".
- **Observing:** the subtitle reads "{n} sides, observing" and the tab is selected while the console is folded.

- **No key:** the field is empty, the note is empty, and the model list loads only after a key is given.
- **Key:** the field shows dots and the note says where it is kept.
- **Refused text:** the note says so, and the row keeps its earlier key or none.
- **Loading, failed, empty list:** the line under the model list.

## Invariants

- **The key is never anywhere but the client and the host.** It is in no document, tip, summary, log line, error text, screenshot, match file or message of the protocol. The presentation project has no type with a member that can hold one, and a test proves it. A second test proves that no type reachable from a message holds one.
- **The remembered key** is the first AI row's, saved encrypted for the Windows user with `KeyFile`, or kept in memory only where the system cannot encrypt. It is written, or forgotten when that row has none, only when a match has started from this screen. Typing or clearing a key and leaving without a start changes nothing on disk. The `match=` option starts with whatever it has and never touches the file.
- **The commanders of the last game** (models, efforts, providers, doctrines and nicknames, no key) are kept in the settings file at the same moment.
- A seat without a key or a model is played by the built-in commander, as before.

## Strategic and Tactical Differences

None. The tab shows the world match's commanders, and a tactical consultation adds no line to it.

## Several Humans

The controls on this tab work in a solo match, for an observer of this computer's own match, and for the host player of a hosted match, who also reads the activity log: the user decided that the keys, the log and the commander controls belong to the host only. The host player changes a model, a key or the doctrine where a solo player can, and pauses planning, from the same popover as in the lobby ([network-lobby.md](network-lobby.md)), which starts from what the lobby chose. The keys stay in the host player's process. A guest sees read-only cards with each commander's model, state and cost, and never a key or the log.

## Related Documents

- [new-game-dialog.md](new-game-dialog.md)
- [settings.md](settings.md)
- [control-tooltips.md](control-tooltips.md)

## Known Deviations

- **Reasoning and Provider each have a row, and the doctrine's description is under its list.** The reference puts Reasoning and Provider on one line and the description beside the Doctrine list, with right-aligned labels. Here the labels are left-aligned in one column and every field stands in another, so consecutive rows line up, and the popover grows past the reference's fixed 380 px when its rows need more room (the user's rule for label and control columns, [../ui-style-guide.md](../ui-style-guide.md)).
- **The reference logs the model list's failures in the AI activity log.** Here the popover shows one line under the list, and the log does not get them.
- **The question at Start is reworded.** The reference asks "Start the game with no models set?" only when no side has a model. Here a side with no model or no key is played by the built-in commander, so the question counts the sides. Its buttons read Start and Cancel, where the reference's read Yes and No under the note "This means no model calls will be made during the game.", which is not true here while one side has a model.
- **A change waits for the next turn once the seat has posted its orders.** The reference starts planning after the player's playback ends, so a change made while a card shows "Planning" restarts it. The host here starts the consultation at once, because several humans share a match, so the cards show "Planning" only after the playback while their clock counts from the true start.
- **Stop stays pressable while planning is on, even when no side could plan.** The reference disables the button then and turns planning off itself. Here the host owns the switch and turns it off when the last side with a model goes, so the button only follows it.
- **The built-in commander is new.** The reference has no such commander: a side without a model lets its units follow their standing orders. Here the built-in scripted commander plays such a side, and the question at Start says so, by the user's decision of December 14, 2026. Its card reads "Built-in" and shows no cost, and Start does not count it.
- **The seat's colour is the card's dot,** as the top bar's side badges are. The reference's cards have the same dot.
- **A status before the first view waits.** The host reports each commander's state before any view arrives, so the tab keeps the latest report of a seat that no view has named, and a view makes its card.
- **The key is kept in `commander-key.bin`,** not in the reference's secret store, and only on Windows ([../architecture-v1.md](../architecture-v1.md)).

## Open Questions

None.

## Code Entry Points

`CommandersModel`, `CommanderCard`, `CommanderReport`, `CommanderChoice`, `CommanderTexts`, `CommanderCopy`, `ModelChoices`, `StartQuestion`, `KeyMemoryRule` and `LastGameCommanders` in `AgentWars.Presentation/Commanders`, with `LobbyModel` and `LobbyKeyRows<TKey>` in `AgentWars.Presentation/Lobby`, and `PopoverPlacement` and `PopoverClosing` in `AgentWars.Presentation/Panels`. `CommanderPopover`, `CommanderModelPicker`, `CommanderPopoverParts`, `PopoverChrome`, `LobbyCommanders`, `LobbySideRow`, `CommandersTab`, `CommanderCardRow` and `ConsoleStatusLine` in `AgentWars.Godot/Chrome`, and `MatchCommanders` in `AgentWars.Godot/Play`. `CommanderKeys`, `ModelList`, `CommanderDesk` and `StartQuestions` in `AgentWars.Godot/Play`. `CommanderSetup`, `CommanderStatus`, `CommanderNews`, `ModelShelf` and `SeatLeads` in `AgentWars.Host/Commanders`, and `KeyFile` in `AgentWars.Host/Keys`.
