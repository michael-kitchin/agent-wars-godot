# Map Weather Effects: Visual Spec

## Purpose

This document describes how extreme weather should look on the map in the Godot client. Three weather types get effects: **rain**, **snow**, and **heat**. Mild weather has no effect and looks exactly as the map looks today.

On the strategic map, weather is shown hex by hex. In a tactical battle, one weather covers the whole battle map.

This is a visual spec. It says what the player should see. It does not say which scenes, nodes, shaders, or classes to use. A code-level spec will be written from this one.

This document builds on `2026-12-26-strategic-map-hovering-pieces-visual-spec.md`. Read that one first, and build it first: the cloud heights here depend on pieces that hover. The words piece, tab, stalk, build panel, `R`, and `E` mean the same here as they do there.

## How To Read This Document

Read the whole document before changing anything. Then open every image under Supporting Media. Falling rain, falling snow, and heat shimmer move, so they cannot be judged from still images. Use the interactive mockup or the reference source for those.

Five rules apply everywhere:

- **Weather effects never change the rules.** Which hex has which weather, and what that weather does to movement and attacks, is decided by the game as it is today. This work only draws it.
- **Information beats atmosphere.** Unit pieces, tabs, build panels, hex borders, and ownership colors must stay as readable in bad weather as in good weather. Where an effect would hide one of them, this document says how to prevent that. If you find a case it does not cover, keep the information readable and list the case in your summary.
- **The weather icons stay.** The existing weather icons, and the option that turns them on and off, are unchanged. The effects are added alongside them and do not depend on that option.
- **Effects are cosmetic and local.** They never change game state, saves, or what other players see. Their motion runs on the display's own clock, so it keeps moving while the player is planning, and it is not part of turn playback.
- **Numbers are starting points.** Opacities, speeds, and sizes were tuned in a mockup. Match the images first and treat the numbers as the way to get there. Put each one in a named constant.

## Supporting Media

All paths are relative to this file. The media folder is `2026-12-27-strategic-map-weather-effects-media/`.

| File | What It Shows |
|---|---|
| `no-weather-seven-hexes.png` | The map with no weather, for comparison. |
| `strategic-seven-hexes.png` | Rain (left), snow (upper right), and mild hexes at full strength. Start here. |
| `strategic-heat-seven-hexes.png` | The same area shifted south. Heat hexes are at the bottom left and have a warmer, yellower cast. |
| `strategic-medium.png` | Medium zoom. Ground effects are still clear. Clouds are thinner. Nothing is falling. |
| `strategic-whole-map.png` | Whole-map zoom. Ground effects are still readable as regions. Clouds are faint. |
| `closeup-rain.png` | Rain hexes close up: fog under the pieces, darker glossy ground, rain streaks, panels clear of the fog. |
| `closeup-snow.png` | Snow hexes close up: snow on level ground and ridge tops, bare steep slopes, snow at the rim of a piece, flakes. |
| `battle-rain.png`, `battle-snow.png`, `battle-heat.png` | One weather over the whole map, as in a battle. The strategic map stands in for a battle map. |
| `reference/three-js-weather-study.js` | The mockup source for every effect. |
| `reference/three-js-weather-study-main.js` | The rest of the mockup. Only its `draw` function and the `ink` texture in `paintTerrain` matter here. |

The interactive mockup is at https://claude.ai/artifact/Jf1b54GkkNQsKGvwrszBaD. It needs the project owner's sign-in. Its buttons include options that were rejected. The chosen ones are "Ground stays visible + heat cast" and "Clouds under pieces".

The mockup is three.js, not Godot. Use it for shapes, numbers, and motion only, and do not port its structure. In `three-js-weather-study.js`, `patch` holds the ground and model treatments, the `clouds` block holds the cloud decks, `rain` and `snow` hold the falling particles, `post` holds the heat shimmer, and `update` holds the zoom rule. Ignore the `rule === 'yours'` branch and the `clouds === 'over'` and `clouds === 'off'` options.

## Terms

- **Weather hex:** a hex whose current weather is rain, snow, or heat.
- **Ground treatment:** what a weather type does to the look of the terrain surface and of models standing in the hex.
- **Cloud deck:** a thin, patchy, see-through layer of cloud or fog hanging just above the ground of rain and snow hexes.
- **Falling particles:** visible rain streaks or snowflakes.
- **Heat cast:** a warm, bleached tint on the ground of heat hexes.
- **Heat shimmer:** a small moving distortion of the picture over heat hexes.
- **Hexes across:** how many hexes fit across the width of the view at the current zoom. It is the width of the visible ground at the point the camera looks at, divided by the width of one hex.
- **Model:** any 3D object standing on the map: pieces, tabs, stalks, feet, build panels and their posts, and any other 3D object the build draws on the terrain, such as trees or city blocks.
- **Weather area:** a group of neighboring weather hexes that share the same weather.

## When Effects Are Shown

- The owner has confirmed this rule: effects are shown when the match uses the weather rule (the weather bonus is on). When the match has the weather rule off, no weather effect is drawn anywhere, because weather then has no meaning in play.
- Each hex shows the effect for its current weather, the same weather its weather icon would show.
- Effects do not depend on the weather icon option. With the icons off, the effects still show.
- When a hex's weather changes, its effects change with it. No transition is required.
- A model takes the treatment of the hex it is over. A piece that moves from a rain hex into a mild hex stops looking wet as it crosses the border.

## What Each Weather Looks Like

| Weather | Ground Treatment | Cloud Deck | Falling Particles | Other |
|---|---|---|---|---|
| Rain | Darker and glossy, on terrain and models | Dark gray, like fog | Rain streaks | None |
| Snow | Near-white snow on level surfaces and ridge tops, on terrain and models | Pale, near white | Snowflakes | None |
| Heat | Warm, bleached cast on terrain only | None | None | Heat shimmer |
| Mild | None | None | None | None |

## Ground Treatment

The ground treatment is the main signal. It tells the player which hexes have which weather at every zoom level, so it stays strong when zoomed out. See Strength By Zoom.

On the strategic map, the treatment covers exactly the weather hex and stops at the hex border. A soft edge a few percent of a hex wide is fine. Two neighboring hexes with the same weather join with no visible seam.

### Rain

- **Terrain:** the surface color is darkened to about two thirds of its normal brightness. The surface becomes glossy: it shows highlights from the sun and a faint cool gray sheen that is strongest on surfaces seen at a shallow angle.
- **Models:** the same, but milder. Colors darken to about 80% of normal and the surface becomes glossy.
- Water hexes in rain darken and gloss the same way as land.

The request was for "slightly reflective". At the game's camera angle there is little for the ground to reflect, so the effect reads mainly as darker and glossier. Do not add mirror reflections of pieces.

### Snow

- **Color:** near white with a slight blue tint, about `#F1F6FC`, lit by the scene like any other surface.
- **Where it settles on terrain:** on ground that is level or gently sloped, and on the tops of ridges and peaks. Ground within about 20 degrees of level is covered. Ground steeper than about 37 degrees stays bare, so the terrain's own colors show through on steep sides. Between those, the snow breaks up in an irregular, natural-looking edge.
- **Coverage:** at full strength, snow hides about 85% of the terrain color where it settles. A hint of what is beneath stays visible.
- **Water:** snow does not settle on water.
- **Models:** snow settles only on surfaces that face up, in irregular patches. On a face that carries a symbol or a number (the top face of a piece and the top of a tab), snow gathers only at the rim, outside and over the cream ring, and leaves the symbol or number clear. The leaning face of a build panel gets no snow. Its top edge may.

Measure slope on the terrain as it is drawn, after relief exaggeration.

### Heat

- **Terrain:** a warm, bleached cast. Reds are raised by about 10%, blues are lowered by about 20%, and a small amount of warm yellow is added. The result is drier and yellower than normal ground. See the bottom left of `strategic-heat-seven-hexes.png`.
- **Models:** unchanged.
- **Water:** receives the same cast.

### Borders And Ownership Stay On Top

Hex borders, side-colored borders, and the ownership tint are drawn over the ground treatment, at full strength. Snow in particular must never hide them. In `closeup-snow.png` the teal borders run across the snow unchanged.

Other things drawn on the ground today, such as roads, place names, infrastructure icons, and order lines, follow the same rule.

## Cloud Decks

Rain and snow hexes get a cloud deck. Heat and mild hexes do not. See `closeup-rain.png`.

### Height

The cloud deck hangs **below** the hovering pieces and above the ground:

- It is made of two thin sheets, one at `1.15 R` above the terrain and one at `1.45 R`.
- The underside of a piece is `1.6 R` above the terrain, so every piece and every tab is above the cloud. Only stalks, feet, and ground shadows are inside it.
- The sheets follow the terrain height smoothly. They do not have steps at hex borders. High peaks may poke through.

### Look

- **Patchy, not solid.** Each sheet is an irregular pattern of cloud and gaps, with soft edges. Roughly half the area of a sheet is clear at any moment. The patches are about half a hex to one hex wide.
- **See-through.** At full strength the lower sheet is at most about 50% opaque and the upper sheet at most about 40%. Snow clouds are about 30% thinner than rain clouds, because white cloud over white snow hides more than it seems to.
- **Rain color:** dark blue-gray, about `#7C818E`.
- **Snow color:** near white, about `#F7F9FD`.
- **Unlit.** The sheets have one flat color with slight light and dark variation from the cloud pattern. They do not cast or receive shadows.
- **Slow drift.** The pattern drifts steadily in one direction at about `0.1 R` per second. The two sheets use different patterns. Drift counts as animation. See Strength By Zoom.
- **Stays in its hexes.** The cloud fades out over the last fifth of a hex before the border of the weather area, so it does not spill into neighboring mild hexes. Between two hexes that both have cloud there is no fade and no seam.

### What The Cloud Must Never Dim

The cloud deck may haze the ground, stalks, feet, and ground shadows. It must not haze anything the player reads or acts on. Draw each of these as if the cloud were not there, at full color and contrast:

- **Build panels and their posts.** A panel stands inside the cloud deck. See `closeup-rain.png`: the panels are crisp while the ground around them is hazed.
- **Pieces and tabs.** They are normally above the cloud. On steep terrain the cloud can rise higher than the underside of a piece. The piece is still drawn unhazed.
- **Order lines, range outlines, selection and hover highlights, combat marks, and any other overlay that shows the player's orders or choices.**
- **The weather icons and other status icons.**

In the mockup this is done for build panels by drawing them after the cloud sheets.

## Falling Particles

Rain hexes show falling rain. Snow hexes show falling snow. Both appear only at the closest zoom levels. See Strength By Zoom.

Particles fall only inside their own hexes, in a column from about `3.5 R` above the terrain down to the terrain. They fall past the pieces and in front of build panels. That is expected. They are thin enough not to hide anything.

### Rain

- Thin, straight streaks, about `0.5 R` long and one pixel wide, slanted about 9 degrees from vertical, all in the same direction.
- Pale blue-white, about 60% opaque at the upper end, fading to about 20% at the lower end.
- Fast: about `8 R` per second.
- About 45 streaks in the air over each hex.

### Snow

- Small soft round flakes, between `0.06 R` and `0.10 R` across, never smaller than about 1.5 pixels.
- White, about 90% opaque at the center with a soft edge.
- Slow: about `0.5 R` per second downward, with a gentle side-to-side sway of about `0.13 R`.
- About 70 flakes in the air over each hex.

## Heat Shimmer

Heat hexes show a mild, moving distortion, like air over a hot road. It appears only at the closest zoom levels.

- It is a small sideways wobble of the picture that travels upward. At full strength the picture shifts by at most about 0.25% of the view height sideways, and less than half of that vertically.
- The waves are about one ninth of the view height apart and rise at about half a wave per second.
- It applies to the part of the map view where heat-hex ground is on screen, and it fades out toward the border of the heat area. A piece or panel drawn in front of that ground wobbles with it. That is accepted.
- It applies to the map view only. Interface panels, tooltips, and anything else outside the map are never distorted.
- It must stay subtle. Text on build panels and symbols on pieces in a heat hex must remain easy to read. If they do not, reduce the strength.

If the shimmer cannot be built within the visual budget, leave it out. The heat cast alone is enough to show heat.

## Strength By Zoom

The effects are balanced by zoom so the map stays playable.

### The Zoom Measure

Let `H` be hexes across at the current zoom. Let `Hmax` be hexes across when zoomed all the way out on the current map. Then:

`k = ln(Hmax / H) / ln(Hmax / 7)`, limited to the range 0 to 1.

`k` is 1 when seven hexes or fewer fit across the view, and 0 at whole-map zoom.

If `Hmax` is 7 or less, as it may be on a small battle map, the formula does not work. In that case `k` is 1 at every zoom.

Hexes across depends on the width of the window, so a wider window reaches full strength at a slightly closer zoom. That is accepted.

### Strength Of Each Effect

| Effect | Strength | At Whole-Map Zoom | At Medium Zoom | At Seven Hexes Or Fewer |
|---|---|---|---|---|
| Ground treatment: wet, snow, heat cast | `0.75 + 0.25 × k` | 75% | About 87% | 100% |
| Cloud decks | `0.15 + 0.85 × k` | 15% | About 55% | 100% |
| Falling particles, heat shimmer, cloud drift | 0 below `k = 0.86`, rising evenly to 1 at `k = 1` | Off | Off | On |

"Strength" scales the visible amount of the effect: how much the ground darkens, how much snow covers, how opaque the cloud is, how opaque the particles are, how far the shimmer moves the picture.

With `Hmax` of 20, animation begins to fade in at about 8 hexes across and is at full strength at 7.

The strengths change smoothly as the player zooms. Nothing pops in or out.

Compare `strategic-whole-map.png`, `strategic-medium.png`, and `strategic-seven-hexes.png`.

## Tactical Battles

In a tactical battle, the battle's single weather applies to the whole battle map. See `battle-rain.png`, `battle-snow.png`, and `battle-heat.png`.

- The ground treatment, cloud deck, falling particles, and heat shimmer are the same as on the strategic map, applied to every hex.
- There are no weather borders inside a battle map.
- The same zoom rule applies, with `H` and `Hmax` measured in battle hexes on the battle map. On a battle map small enough that `Hmax` is 7 or less, every effect is at full strength at every zoom.
- The battle's weather is whatever the game already uses for that battle. If the battle's weather is mild, or the match has the weather rule off, the battle map has no effects.
- Heights given in `R` use the battle map's own piece radius.

The battle images were made on the strategic map because the mockup has no battle map. Use them for the look of each weather, not for scale.

## What Must Not Change

- Which hexes have which weather, and when it changes.
- The effect of weather on movement, attacks, or anything else in the rules.
- The weather icons and their on and off option.
- The shape, size, color, and position of pieces, tabs, and build panels, apart from the wet, snow, and shimmer treatments described here.
- Hex borders, ownership colors, and everything else drawn on the ground.
- What clicking or hovering does. Cloud, particles, and shimmer never block or receive clicks.

## Acceptance Checks

Check each of these in the running game. Compare with the named image.

1. A rain hex has darker, glossier ground than a mild hex beside it. (`closeup-rain.png`)
2. A snow hex has near-white level ground and ridge tops, with steep slopes still showing terrain color. (`closeup-snow.png`)
3. A heat hex has a warmer, yellower cast than a mild hex beside it. (`strategic-heat-seven-hexes.png`)
4. A mild hex looks exactly as it does with weather turned off. (`no-weather-seven-hexes.png`)
5. Each treatment stops at the border of its hex.
6. Hex borders and ownership colors are fully visible on snow.
7. Snow does not settle on water.
8. A piece in a snow hex has snow at the rim of its top face and its symbol is clear. A piece in a rain hex is slightly darker and glossy.
9. Rain and snow hexes have a patchy cloud deck. Heat and mild hexes have none.
10. Every piece and tab is above the cloud deck and is not hazed by it.
11. Build panels in a cloud deck are as crisp as panels in mild hexes.
12. Cloud does not spill into neighboring mild hexes.
13. An order line or selection highlight that crosses a cloud deck is as clear as one in a mild hex.
14. At seven hexes across or fewer, rain falls in rain hexes, snow falls in snow hexes, heat hexes shimmer, and clouds drift.
15. At medium and whole-map zoom, nothing is falling, shimmering, or drifting.
16. At whole-map zoom, the regions of rain, snow, and heat can still be told apart by their ground treatment. (`strategic-whole-map.png`)
17. Zooming in and out changes the strengths smoothly.
18. Panel text and piece symbols in a shimmering heat hex are easy to read.
19. In a tactical battle, the battle's weather covers the whole map with no borders.
20. The weather icons still appear when their option is on.
21. Clicking a piece or a panel through rain, snow, or cloud works as before.
22. In a match with the weather rule off, no weather effect appears on any map.
23. With the weather icon option off, the effects still show.

## Assumptions To Confirm

These choices were made while writing this document and were not all discussed. Confirm or change them when writing the code-level spec.

- **Build panels and order overlays ignore the fog.** The owner chose clouds under the pieces. In that position the fog dims build panels and anything drawn on the ground, so this document draws panels and order overlays over the fog. The alternative is a thinner or lower deck.
- **Snow on symbol faces is rim only.** The request was for snow on all model surfaces. Full cover hides unit symbols, so this document limits it.
- **Rain reads as darker and glossier, not mirrored.** See Ground Treatment.
- **Heat has a static cast as well as shimmer.** The owner chose this. Shimmer may be dropped if it costs too much.
- **Battles use the same zoom rule in battle hexes.** The request said whole-map for battles and did not say how zoom applies.
- **Weather over water.** This document gives water the wet and heat treatments, the cloud decks, and falling particles, but no snow cover. The reference game classifies weather on ocean hexes.
- **Facts about today's weather display** (four weather states, icons tied to the weather rule and to a map option) come from the reference game, not from the Godot build. Check them against the build.
- **Weather changes are not animated.** When a hex's weather changes between turns, this document does not ask for a transition. A short cross-fade is the natural next step.
- **No performance budget is set here.** Particle counts and the full-screen shimmer pass were chosen for looks. Reduce counts first if the frame rate suffers.
- **No option to turn the effects off.** One setting that disables clouds, particles, and shimmer while keeping the ground treatment would be cheap and may be wanted.

## Value Reference

| Item | Value |
|---|---|
| Full-strength zoom | 7 hexes across or fewer, or every zoom when `Hmax` is 7 or less |
| Ground treatment strength | `0.75 + 0.25 × k` |
| Cloud deck strength | `0.15 + 0.85 × k` |
| Animation strength | `(k − 0.86) / 0.14`, limited to 0 to 1 |
| Rain: terrain brightness | About 66% of normal |
| Rain: model brightness | About 80% of normal |
| Snow color | About `#F1F6FC` |
| Snow: fully covered slope | Within about 20 degrees of level |
| Snow: bare slope | Steeper than about 37 degrees |
| Snow: greatest cover on terrain | About 85% |
| Heat cast | Red +10%, blue −20%, plus a little warm yellow |
| Cloud sheet heights above terrain | `1.15 R` and `1.45 R` |
| Cloud sheet greatest opacity | About 50% lower sheet, 40% upper sheet; snow clouds 30% thinner |
| Cloud colors | Rain about `#7C818E`, snow about `#F7F9FD` |
| Cloud patch size | Half a hex to one hex |
| Cloud drift | About `0.1 R` per second |
| Cloud fade at the weather border | The last fifth of a hex |
| Particle column height | About `3.5 R` |
| Rain streak | `0.5 R` long, 9 degrees from vertical, `8 R` per second, about 45 per hex, 60% opaque at the top to 20% at the bottom |
| Snowflake | `0.06 R` to `0.10 R` across, `0.5 R` per second, sway `0.13 R`, about 70 per hex |
| Heat shimmer greatest shift | About 0.25% of view height sideways |
| Heat shimmer wave spacing and speed | About one ninth of view height, half a wave per second |
