# Commander Popover

The popover under an AI row's commander button on the new-game screen: nickname, API key, model, reasoning, provider and doctrine, with a copy button. The Commanders tab of the console, with Start and Stop and the cards, is not built yet. The reference's document of that tab is [opponent-tab-commander.md](https://github.com/michael-kitchin/agent-wars/blob/v3.10.3/doc/ux/opponent-tab-commander.md), and this document grows into its counterpart.

## Purpose

Let the player give each AI side a model and a key, and a nickname and a doctrine, before a match starts.

## Availability

On the [new-game screen](new-game-dialog.md), under the commander button of every AI row. A human row has no commander button. Over a running match the same screen opens, and so does the popover. During a match no popover edits a commander yet.

## Information Displayed

- **The commander button** spans its row under the home and randomize buttons: 28 px high, an outlined box, 12.5 px type, centered. It reads "Select Model" when the row has no model, and otherwise the model's name without its provider prefix, the reasoning effort when one is set, and the doctrine, joined with a dot. It never shows the key.
- **The popover** is 380 px wide, with a title "{row name} commander" ("Opponent 1 commander", "Side 1 commander" while observing) and a close button. Its fields and buttons are 30 px high. The labels are right-aligned and each as wide as "Reasoning". The order is Nickname, API key, Model with its refresh button, Reasoning and Provider on one line (half each), Doctrine with its description beside it, and the copy button.
- **Nickname** takes 16 characters, is cleaned as the match cleans it, and starts as the home's short name. It goes back to the short name when the row's home changes, and when the rows are built again. Leaving the field or pressing Enter keeps it. A name that only repeats the short name is stored as none.
- **API key** is a secret field with its context menu and drag turned off, so the key cannot be copied out of it. It shows eight dots for a key that is there. Under it one line says where the key is kept: "Saved encrypted for your Windows account." or "Kept in memory only." A text that the key type refuses shows "That is not a usable key." and is not kept. The text and the refusal are never logged. The field's undo history is cleared after each entry, so Ctrl+Z cannot bring the typed text back.
- **Model** lists "— Select model —" and every model of the shared list, with its price and reasoning levels as the reference labels them. The refresh button loads the list again with the row's key. One line under the list says "Loading models…", "Models: {error}" (the error never holds the key), "No models were listed.", or "No API key set." when the row has none.
- **Reasoning** offers the levels of the chosen model. It is disabled with fewer than two, and reads "Model default" when there are none. Choosing the model's default level stores no override.
- **Provider** offers Highest Throughput, Lowest Price, Lowest Latency and Priority Service (Nitro). **Doctrine** offers Aggressive, Balanced, Cautious and Random, with the description of the choice.
- **Copy** is the button at the foot. On the first AI row it reads "Copy from Last Game (Opponent 1)", or "No previous game" and disabled until a match was started on this computer. On a later AI row it reads "Copy from Opponent 1" and so on, with "Side" while observing. It copies the key, model, reasoning, provider and doctrine and leaves the row's nickname.

## Inputs and Responses

### Mouse

- A press on the commander button opens the popover under it, or above it when there is no room below. A press on the same button again, the close button, Escape or a press outside closes it.
- Each change is applied at once, and the row's button follows. A key is applied when the field is left or Enter is pressed.
- **The model list loads on a worker** when a row first has a key, including the remembered key, and again with the refresh button. Every popover shares the list. A request that comes while one runs waits and then loads with its own key.
- **Add another opponent** copies the key, model, reasoning, provider and doctrine of the AI row above and leaves the nickname to the new home. Remove drops the last row and its key. A new map, a new region or the Observe box builds the rows again, and then only the first AI row has a key, the remembered one.
- **Start** asks first when an AI side has no model or no key: "No models set", "{n} of {m} AI sides have no model or key. The built-in commander plays them. Start anyway?", with Start and Cancel. A side with both a key and a model is led by that model, and the others by the built-in commander. With a human row and a second question over a running match, the commander question comes first.

### Keyboard

- Enter in the key or nickname field keeps it. Escape closes the popover. While a field has focus the map's keys do nothing.

## States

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

None. Tactical battles are not ported.

## Several Humans

Only the host's player has this screen. The host seat is the only one that sets keys and models, and no other player ever sees a key ([../multiplayer-v1.md](../multiplayer-v1.md)).

## Related Documents

- [new-game-dialog.md](new-game-dialog.md)
- [settings.md](settings.md)
- [control-tooltips.md](control-tooltips.md)

## Known Deviations

- **The reference logs the model list's failures in the AI activity log.** That log is not built yet, so the popover shows one line under the list.
- **The question at Start is reworded.** The reference asks "Start the game with no models set?" only when no side has a model. Here a side with no model or no key is played by the built-in commander, so the question counts the sides.
- **Provider and Reasoning show cut-off words** in their half of the popover ("Highest Th"). The list in full is one click away, and the label is the same width as the reference's.
- **No change during a match.** The Commanders tab, Start and Stop, the cards and the popover during a match are not built yet.
- **The key is kept in `commander-key.bin`,** not in the reference's secret store, and only on Windows ([../architecture-v1.md](../architecture-v1.md)).

## Open Questions

None.

## Code Entry Points

`CommanderChoice`, `CommanderTexts`, `CommanderCopy`, `ModelChoices`, `StartQuestion`, `KeyMemoryRule` and `LastGameCommanders` in `AgentWars.Presentation/Commanders`, with `LobbyModel` in `AgentWars.Presentation/Lobby`. `CommanderPopover`, `LobbyCommanders` and `LobbySideRow` in `AgentWars.Godot/Chrome`. `CommanderKeys`, `ModelList`, `CommanderDesk` and `StartQuestions` in `AgentWars.Godot/Play`. `CommanderSetup`, `ModelShelf` and `SeatLeads` in `AgentWars.Host/Commanders`, and `KeyFile` in `AgentWars.Host/Keys`.
