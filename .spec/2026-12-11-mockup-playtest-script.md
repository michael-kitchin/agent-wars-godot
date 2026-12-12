# Mockup Playtest Script

**Question:** Can someone shown the mockups say how they would play a full turn, without explanation?

**Who:** Two people, one at a time, who haven't seen the mockups. Someone who plays strategy games but not Agent Wars is the best fit. Allow 30 minutes each.

## Set Up

- Open these boards from [mockups](mockups/) full screen: [3](mockups/03-strategic-turn.png), [8](mockups/08-build-tab.png), [7](mockups/07-turn-states-banners-dialogs.png) and [4](mockups/04-live-battle.png).
- On board 7, zoom in until only the "Battle at (P5) Plains" dialog shows. The rest of that board has captions that give away the answers.
- Take notes, or ask before recording.

## Say This First

> This is a picture of a strategy game, so nothing is clickable. You're the green side, and it's your turn. I'll ask what you would do. Point at things and think out loud. I'm testing the screen, not you. Ignore the yellow NEW tags. I can't answer questions until the end.

## Ask These

Don't name a button or explain a term. If they get stuck, ask "What would you try?" once, then move on.

| # | Board | Ask | They pass if they say |
|---|---|---|---|
| 1 | 3 | What's going on here? What's yours? | Green pieces are theirs, and other colors are other players |
| 2 | 3 | What have you already decided this turn? | The Orders list and the arrows are their moves and attack, not yet carried out |
| 3 | 3 | Send the three infantry somewhere else. How? | Select the stack, then choose a destination |
| 4 | 3 | Start building a new unit. Where do you go? | The Build tab, or a city on the map |
| 5 | 8 | Now have Chicago build something else. How? | Change or add a row in Chicago's queue |
| 6 | 3 | Suggest a truce to Corsair only. How? | Corsair's tab in Dispatches, not Public |
| 7 | 3 | You're finished. What do you do, and what happens next? | Press Ready, then the turn resolves when everyone is ready or the timer runs out |
| 8 | 7 | This appears. What are your choices? | Fight the battle themselves, or let dice decide |
| 9 | 4 | You chose to fight. What do you do here, and how does it end? | Give orders, press Ready beat, and repeat. They can also leave with Exit battle |

Then ask them to describe one whole turn from start to finish in their own words, with board 3 showing.

**Watch question 3 closely.** Under the current specification, the control is a double-click on the destination, and nothing on board 3 says so. The board also shows Move, Attack, Embark and Hold buttons that the specification doesn't describe. Write down exactly what they try first: a button, a double-click, a drag or a right-click. The answer helps decide whether the buttons stay.

## Ask at the End

1. What was the most confusing thing on the screen?
2. Was anything on the map hard to see or tell apart?
3. What did you expect to find that wasn't there?

## Score It

Mark each question **Yes** (unprompted), **Nudge** (after "What would you try?") or **No**.

| Person | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | Whole turn |
|---|---|---|---|---|---|---|---|---|---|---|
| A | | | | | | | | | | |
| B | | | | | | | | | | |

- **The hypothesis holds** if both people describe the whole turn (give orders, press Ready, see it resolve) and neither has a No on questions 3, 7 or 8.
- **Fix the design and test again** if both people miss the same question.
- **Note it and continue** if only one person misses a question other than those three.

Two people can show a layout problem but can't prove there isn't one. Record the result under G1.2 in the [development plan](../doc/devleopment-plan-godot-v2.md), and any design change in the [UX specification](../doc/ux-specification.md).
