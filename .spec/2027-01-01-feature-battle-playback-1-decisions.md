# Decisions: Add support for unified playback through battles

| Stage | Source | Decision | Reason |
|-------|--------|----------|--------|
| Write the plan | User | Only the Godot port changes, and the Electron game stays as it is. | User choice |
| Write the plan | User | A recording of the Electron game gets the same playback through its battles as far as its data allows, and where that is not possible a battle shows only as part of its strategic turn. | The user wants the same experience where it can be recreated. |
| Write the plan | User | Playback recreates stepping through a complete recording of the match, with the strategic turns and the battles that the user or users actually saw. | The user named this as the overall goal of the feature. |
| Write the plan | User | A side's playback holds every battle that the side could see, whether its player watched it or not, through that side's own fog, and a battle it could not see is neither shown nor counted. | User choice |
| Write the plan | User | Playback that already shows every side, as for a finished match or a knocked-out player who may see every side, holds every battle of the match. | User choice |
| Write the plan | User | Steps follow the order on screen: a battle picked after Ready comes before the new turn's map, and a battle started from a map marker comes after that turn's map. | User choice |
| Write the plan | User | A battle's opening position counts as a beat, so 30 turns with battles of 10 and 20 beats give 60 steps. | User choice |
| Write the plan | User | Playback opened inside a live battle shows the whole history, leaving returns to the battle with its draft orders, and a battle that ends meanwhile does not close playback. | User choice |
| Write the plan | User | The live battle's camera glide runs in both directions for Play, the buttons, the keys and a typed step, and dragging the slider or Reduce motion switches maps without it. | User choice |
| Write the plan | User | The playback panel says step, while the top bar still says turn and the battle header still says beat. | User choice |
| Write the plan | User | Players with the preview version and players with the new version cannot join each other's games. | User choice |
| Write the plan | User | Only the host can replay a finished network match, as today. | User choice |
| Write the plan | Agent (opus) | Playback follows the seat, so a person who takes over a seat sees that seat's whole history. | The match file records what each seat could see, not which person held it. |
| Write the plan | Agent (opus) | The map after a battle started from a map marker is not a step of its own and shows as the start of the next turn's playback. | Each turn counts once, which the user's total of 60 needs. |
| Write the plan | Agent (opus) | Letting go of the slider on a step of another map runs the camera glide. | The drag itself has to be fast, and the glide then shows where the step lies. |
| Write the plan | Agent (opus) | Play shows a battle's last beat before it returns to the world map. | No recorded position follows the last beat, so it would otherwise never be seen. |
| Write the plan | Agent (opus) | On a beat the charts end at the battle's turn, no sight lines show, and the result screen shows only on the last step. | Charts and sight lines are kept by turn, and the result belongs to the end of the match. |
| Write the plan | Agent (opus) | The end of the match or of the connection still closes a playback that the host serves. | The host answers no more requests then, as today. |
| Write the plan | Agent (opus) | The option recording-turn= keeps naming a turn. | Existing commands and scripts keep working. |
| Write the plan | Agent (opus) | A battle of an Electron recording that is damaged or does not fit the map is left out whole, and its turn shows as today. | A recording must not be refused because of its battle data, and half a battle would mislead. |
| Write the plan | Agent (opus) | The extra frame that Electron writes after a battle's last beat counts as a beat only when the battle was exited or still open. | For a fought-out battle it shows the result of a beat that is already counted. |
| Write the plan | Agent (opus) | Playback opens on the newest turn from the world map, and on the beat on screen inside a battle. | The first picture then matches the map that the player was looking at. |
| Write the plan | Agent (opus) | The dice and movement that lead into a step play only during Play, while buttons, keys and typed steps show it at once after the glide. | This is how playback works today. |
| Write the plan | Agent (opus) | Playback uses its own battle scene and only hides the live one. | The live battle's draft orders, camera and selection then stay untouched. |
| Write the plan | Agent (opus) | A seat that does not fight in a battle gets exactly the beats during which it could see the battle's hex. | The user's answer limits playback to what the side could see, and sight can change during a battle. |
| Write the plan | Agent (opus) | A request for a hidden step gets the same refusal as one for an unknown step. | A different sentence would reveal that a battle took place. |
| Write the plan | Agent (opus) | Only the protocol number rises, to 7, and the game's version number stays. | The protocol number alone makes both versions refuse each other, and a release raises the version by its own procedure. |
| Review the plan | Agent (opus) | The host keeps its own record of which side saw which beat and makes it for all sides at once, apart from any request. | Reading hidden beats on request would be slow, would hold up saves, and its length would tell a side how much it is not shown. |
| Review the plan | Agent (opus) | A beat whose sight is not known, because its stored frame cannot be read, counts as not seen by a side. | An error must hide a beat rather than reveal one. |
| Review the plan | Agent (opus) | The client still sends a player's draft orders when a beat's time runs out during playback. | The user wants the drafts kept, and today they are lost in that case. |
| Review the plan | Agent (opus) | The work on one playback over a match and the work on reading Electron battles are each split into parts that build and work on their own. | Either one is too large for one run to finish and check. |
| Review the plan | Agent (opus) | Old sub-unit IDs in Electron recordings are not converted, and a battle that holds one is left out. | Electron dropped that form before it began to record matches, so no recording should have it. |
| Review the plan | Agent (opus) | The sight lines of a turn show in that turn's playback also when it leads into a battle, which reverses the earlier choice of no sight lines on a beat for that one case. | The live game shows them with the turn's dice, before the battle opens. |
| Review the plan | Agent (opus) | Over a finished match, playback opens on the last step instead of the newest turn. | The result shows there, and the last step can be a battle's beat. |
| Review the plan | Agent (opus) | The list of steps is read once when playback opens, so steps added meanwhile show the next time. | The count and the slider then stay still while the player uses them. |
| Review the plan | Agent (opus) | The client and the host accept at most 10,000 steps in one list. | A longer list would not fit one message when many steps are beats. |
| Review the plan | Agent (opus) | A loaded match completes that record before it serves any player, so loading one with many battles takes a few seconds longer. | A wait during playback would otherwise show how much was fought out of a side's sight. |
| Review the plan | Agent (sonnet) | The list of steps goes as runs of turns and beats, with limits of 10,000 runs and 100,000 steps, which replaces the limit of 10,000 steps. | A long match with many battles could pass 10,000 steps and then lose playback altogether. |
| Review the plan | Agent (sonnet) | A history past those limits is refused with a sentence of its own and is never cut short. | The panel calls the list the whole history, so a shorter one would mislead. |
| Review the plan | Agent (sonnet) | The record of who saw which beat covers only people's seats and reads a stored frame only for a battle that one of them did not fight. | No other seat can ask for playback, and a solo match should not load slower for nothing. |
| Review the plan | Agent (sonnet) | The old beat replay leaves the client in the same change that makes playback inside a battle use the new history. | The battle screen's parts that it uses change there, and keeping it would keep dead code building in between. |
| Implement the plan | Agent (sonnet) | A battle that ended on beat N adds N steps, and one still open adds one more for the beat that its board shows. | The user's example counts a battle of 10 beats as 10 steps, and the opening position is beat 1. |
| Implement the plan | Agent (sonnet) | The end of a battle that a player left carries no reason, so the reason on a step is optional. | The host records no reason when a party leaves. |
| Complete the plan | Agent (sonnet) | A past beat is handed to its scene with its world view and the births of that view together. | The flags on the units come from the births, which the world view does not hold. |
| Complete the plan | Agent (sonnet) | A past battle whose scene cannot be shown ends playing and goes back to the last step that was shown, with the step failure toast. | The count must name what is on screen, and a retry would fail the same way. |
| Complete the plan | Agent (sonnet) | The finished history sample turns battle offers off before its last Ready, and the host fault behind it is reported and not fixed here. | A last turn that waits for offer answers ends the match before its results are written, which is outside this feature. |
