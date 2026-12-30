# Questions to check in the game

## 0.3.0: heat and cold suits

- [x] Do both T1 suits show up at the craft station, orange for heat and blue for cold?
  - Yes
- [x] Does wearing a suit slow its gauge?
  - Yes
- [x] Does upgrading a suit you're wearing keep it equipped?
  - Yes

## Feedback

Damage to player health once the heat/cold bar runs out should be increased.

## 0.4.0: ore balance

- [x] Do the bands feel right as you go out? West: iridium and sulfur first, then uranium. East: ice and cobalt first, then osmium, then zeolite.
  - Yes
- [x] Is ice scarce but findable in the twilight? It now lies only at the cold edge.
  - Yes
- [x] Can you make the dash for iridium and get back alive in a T1 heat suit?
  - Yes
- [x] Do the suit unlocks feel right? T2 is now at 175,000 Ti on the moon, when a new game gets the T2 craft station, and T3 at 5,000,000.
  - Yes
- [x] Do extractors placed on the moved veins find the right ore?
  - Yes

## 0.5.0: coolers and burners

- [x] Can you build the Ice Cooler and Sulfur Burner (Machines tab), and do they look like a small heater standing on a tinted crate? The picture while placing them is a plain container for now.
  - Buildable, looks like colour-tinted t1 heater in the build menu, looks like a plain container once placed. Only after moving far away and returning do they look like a colour tinted crate with a small heater. I think they would be better as T1 / T2 / T3 coolers and burners looking like T2 / T3 / T4 heaters with a colour tint (i.e. make the cooler have ice blue colours instead of the warm orange of the stock heater), both in menu and once placed, with a plain container next to them for putting resources in.
- [x] Do they accept only ice or only sulfur, and does the screen count down the minutes?
  - Yes
- [x] Do they stop the gauge, fade with a warning when empty, and still work after saving and reloading?
  - Yes
- [x] Is 6 minutes per piece right?
  - Resources in coolers and burners should last for much less time maybe 1 min per item.
- [ ] In multiplayer: do both players see the same minutes, and is the second player protected too?

## Feedback

Language in some messages is too explicit, deliberate and heavy-handed. It should be more implied like the original game messages - for example, the messages next to the engines.
Other messages are good.

## 0.6 to 0.15

Best tested in this order. Everything here is new and has only been checked by tests outside the game, so expect some of it to look wrong. If something is missing altogether, the log says which part failed.

**Before anything else**

- [x] Does your existing moon save still load, with its buildings on the ground? None of them stands where the ground changed. A new save is still better for testing.
  - Yes

**Chasms and limbs**

- [x] In the north (900 m), west (950 m) and east (1150 m) lies something like a long dark ridge. Does it look like a limb or just like a rock? Can you walk over it, and is building on it refused?
  - Can walk over it, cannot place on it, looks a bit too much like a rock and could use more of a dark purple fleshy texture instead of just plain black.
  - Stillglass is mineable from the precipice of the chasm before the creature recedes
- [x] At 2M Ti: does the northern one shake and sink, with a rumble? Is the rumble too loud or too quiet?
  - Yes, just right
- [x] Can you walk into the North Chasm from the ends, and is there blue-green stillglass at the bottom?
  - Yes

**Stages**

- [x] Do the stage names and pictures on the terraformation screen look right?
  - Yes
- [x] Do Sentinel Corp's messages arrive once each, with sensible line breaks?
  - Yes
- [ ] From 2B: do clouds and rain appear? Does the safe strip widen, on the map as well?

**Ruins**

- [x] Halfway House is about 280 m south of the landing place. Do the buildings stand properly, with walls, or are parts floating, buried or missing?
  - Yes
- [x] Can you read the small glowing tablets, and open the chests?
  - Yes, although the buildings do not have doors
- [ ] Do the walls of the Shade Road (from the Day Station to the first engine) give enough shade to walk it with a T1 suit? (Changed in 0.16, see there.)
  - It's non-obvious where this is. The ground is largely flat with no cliffs or valleys to guide the player, and as such from the day station the natural path currently would be to continue south in the twilight to the southern engine 5.

**Chunks and the eye**

- [x] At 150M: do five chunks rise from the West Chasm? Can you reach them with a jetpack, and build on them once they have stopped? Does a base there survive reloading?
  - Appropriately rachable an appear nicely, though the floating islands are untextured.
- [ ] At 35B, at the bottom of the East Chasm: does the eye open and close? Are the lids and the iris believable?
- [ ] Can you hear the beat there: one, a wait, two, a wait?

**Endings** (keep a copy of the save, because each one is final)

- [ ] The Turning: each engine needs a still cell, stillglass and super alloy, then a button at engine one.
- [ ] The Breaker: load the ship beside the Day Station, then its button.
- [ ] The Waking: tap the beat twice on the pipe at the keeper's hut, fill the containers in the West and East Chasms, then feed the sleeper. It begins four minutes later.
- [ ] After any of them: is there day and night everywhere, and is the heat and cold gone?

**Water and plants**

- [ ] At 150M: does a small lake appear about 330 m south-east of the landing place, and a larger one in the north-east (580 m east, 900 m north)? Does the surface meet the shore without a visible edge?
- [ ] Can you swim and drink there, and place an algae generator?
- [ ] From 2B: is there blue-green moss in the twilight, with small plants? Trees from 750B? Do any float or sit too deep?
- [ ] Does a plant vanish when you build on it?
- [ ] Is the frame rate still fine late in the game, with about 1,100 plants?
- [ ] After an ending: do the seas rise over ten minutes, and does moss spread over the whole moon?

**The rest of 0.14 and 0.15**

- [ ] Does the moon look half burnt, half frozen from space and in the save list?
- [ ] Does the music fit the stages? I chose the tracks by their names only.
- [ ] Do names of places appear once when you arrive?
- [ ] The survey ship lies about 1,350 m south. Can you walk through it, and does the outfit from its chest look right on you (one half orange, the other blue)?
- [ ] Do the three closing lines show after an ending, and are they easy to read?
- [ ] Is there stillglass by the pipe after you tap the beat, and by each container in the chasms once it is filled?
- [ ] After you fill the container in the West or East Chasm: does a limb come up and lie across that chasm, and can you walk over it from bank to bank? It waits if a building is in its way, and The Turning takes it away again.
- [ ] After The Waking: do limbs rise along the crater wall every few minutes?

**In multiplayer**

- [ ] Do both players see the same limbs, chunks, eye and ending? Does a player who joins late see the current state?

**Decisions for you**

- [ ] Endings now close with three lines over the darkened view, and you can keep moving. Is that enough, or should it be a full black screen like on Prime?
- [ ] Should the tree, fish, frog and butterfly of this moon get their own look when grown? For now they look like the game's.
- [ ] Chunks with a building or a player on them stay up in The Breaker, the others fall. Is that right?
- [ ] After The Turning the eye is gone, and after The Breaker it stays open and grey. Is that what you had in mind?
- [ ] A lake or sea stays dry for good if something is built in its basin when it is due. Is that right, or should it flood the base?

## 0.16: valleys, and your feedback

The ground has changed. Everything you had built still stands on the same ground. If you had saved where there is a hill now, you are lifted on top of it.

**The land**

- [ ] Do the cliffs and valleys look natural, or too regular? Are they the right height (about 45 m for the first step, 90 m for the second)?
- [ ] From the landing place, is it clear where to go? Lamps stand along the roads (orange towards the day side, blue towards the night side), signs where roads meet, and a tall blinking beacon on the heights near each station and engine.
- [ ] Can you read the signs, and do they point the right way?
- [ ] From the Day Station, does the Shade Road now feel like the obvious way to Engine 1? The cliffs give shade too. Is it still dangerous enough?
- [ ] Do rocks float, or stand in the way? Do the roadside camps and the six lookouts stand properly?
- [ ] Is it worth climbing? Each lookout has a chest.
- [ ] Is the frame rate still fine, and does the moon still load in a reasonable time?

**Your feedback**

- [ ] With a full gauge you now have about 12 seconds from full health instead of 40. Is that right?
- [ ] Coolers and burners: do T1, T2 and T3 look like the T2, T3 and T4 heaters in ice blue and sulfur yellow, with a plain container beside them, in the menu, in your hand and once placed? Does the glow go out when they are empty?
- [ ] One piece now lasts a minute. The containers hold 12, 20 and 30 pieces (ones already built keep 12). Is that enough?
- [ ] Do the limbs look like dark purple flesh?
- [ ] Is there nothing left to mine from the edge of a chasm before its limb has gone?
- [ ] Do the pods of the ruins have a door that stands open, and can you walk in?
- [ ] Are the notes at the engines and other containers better? They now only list what is missing. Is it still clear enough what to do?

## 0.17: reasons to explore

Your feedback on 0.16: everything works, but there should be more to see and find, more natural canyons, more of the creature from the start, areas that open with terraformation, and more gradual change.

The ground has changed again. It is exactly where it was under everything you had built on Chill-1 on 27 December, except under three lamps that stood on the sleeper's limb at the East Chasm. They are left in the air when the limb goes, as before.

**The land**

- [ ] Do the canyons look natural now: winding, with ledges, bays, gullies and rough floors?
- [ ] Are there enough things scattered about, or too many? Do any float, or stand in the way?
- [ ] Caves: do roofs and walls meet without gaps, inside and from above? The nearest open one is about 740 m south-east (663 m east, 339 m south).
- [ ] Is it too dark in the caves with only the purple growths for light?
- [ ] Wrecks: can you walk in where they broke, and through both halves? The nearest lies 164 m east and 413 m north.
- [ ] Do arches, cave roofs and the risen ground match the colour of the cliffs?

**Things that open**

- [ ] Do ice, rocks and flesh close the caves completely? In your save, everything that opens below 30B is open already. The next opens at 35B, about 690 m west and 240 m north.
- [ ] Is the line of text when one opens enough of a hint?
- [ ] Are the golden boxes hidden well enough, and worth finding?

**The creature**

- [ ] Does the eye now sit in its body? Do the lids fit when it opens?
- [ ] Are the limbs over the land unsettling, or just in the way?
- [ ] The way over the West Chasm: can you cross it on foot from rim to rim, and climb to the highest piece?

**Dangers**

- [ ] Lava at the bottom of the West Chasm: 18 health per second. Liquid nitrogen: 14. Too much, or too little?

**Change and sights**

- [ ] Does the ground's colour change slowly enough not to be noticed while it happens?
- [ ] Can you see the green lights in the sky over the dark side, from the twilight?
- [ ] Is the frame rate still fine, and how long does the moon take to load?

**Decision for you**

- [ ] People with a jetpack can still get over most cliffs, so only caves and side valleys are really closed. Should whole regions be closed as well?

## 0.18: map editor

I could only test it without its window: loading, moving, copying, deleting, sculpting, saving and loading again all work.

- [ ] Does the window open by itself, and is anything in it unclear?
- [ ] Is it fast enough while sculpting and moving around?
- [ ] After "Save, check and install": is a change in the game where you made it?
- [ ] Should caves, wrecks, arches or limbs be movable too?

## 0.19: Lowgate and the regions

I have seen all of it in pictures from the editor, but not in the game. In Chill-1 the steel door opens as soon as the moon passes 2B, so it should be open already; the next part opens at 35B and the last at 500B.

**Lowgate** (290 m east, 335 m south)

- [ ] Is it dark enough inside, or too dark? Does the light change smoothly when you go in and out?
- [ ] Do the walls ever show a gap or let you fall through?
- [ ] Do the soft tunnels and the last room look like flesh? Is the beat there right?
- [ ] Are the notes implied enough?
- [ ] If you save in the mine and load again, are you still in it?

**The regions**

- [ ] The Glass Forest (1,290 m west): does the ringing suit it, or does it get on your nerves?
- [ ] The Held Sea (1,140 m east, 470 m south): can you walk in under the ice from its near shore, and does it look like ice from below?
- [ ] The Ribs (1,100 m south): do they look like bones?
- [ ] The Quiet (1,235 m north): do all other sounds fade, and come back when you leave?
- [ ] Is the fog in each of them too strong, or not noticeable?
- [ ] Is the frame rate still fine, and how much longer does the moon take to load?

**Decision for you**

- [ ] Should The Glassworks and Ice Harbour grow into proper settlements like Lowgate?

## 0.20: the game's own buildings

You said that too much was built from custom parts, and that the mine's gate could not be passed on the way out. Both are changed. The wall at the gate is gone, and a test now walks every tunnel in both directions.

- [ ] Can you leave the mine again?
- [ ] Do the bases in Lowgate, the wrecks, the survey ship and Ice Harbour look like the game's own? Is any wall, window or door missing or misplaced?
- [ ] Can you get up the bunkhouse ramp and to its upper floors?
- [ ] Is it light enough inside the buildings?
- [ ] How long does the moon take to load now, and is the frame rate in Lowgate fine?

**Decisions for you**

- [x] Along the roads there were still plain broken concrete walls. Since 0.25 they are the game's own walls.
- [ ] Should the concrete front around the mine's entrance go too?

## 0.21: repairs after your tour

Everything from your two lists is changed. Heights and places below are the game's own coordinates.

- [ ] Can you walk through the gate and into the mine now (46:174:-51)? Do the pipes run on without gaps?
- [ ] Do the chairs, the walkway to the bunkhouse and the vehicles in Lowgate stand right? Do any walls still disappear from one side?
- [ ] Is it light enough inside the ships, and is it easy to get in and out? The nearest is the one near -930:120:191. The survey ship and three other wrecks have rooms as well.
- [ ] Can you find the way under the ice? It is beside the pier, with a sign and blue lamps.
- [ ] Can you see the frozen freight well enough from the pier, or only from below?
- [ ] Are the golden chests hidden well enough now, or too well? The three among rocks have moved to other groups of rocks.
- [ ] 0.21.1: the ships' corridors and doorways are cleared, and a test now asks for a way 1.2 m wide to every chest and note aboard. Is that enough room, or do they look too empty now?

## 0.22: more places, and more life

You don't need a new save. I have only seen pictures from the map editor, not the running game, so what moves, sounds and glows is untested. Places are the game's own coordinates, without the height.

- [ ] How is the frame rate while you walk, early and late? `GroundCover` in `BepInEx\config\lockedmoon.cfg` can be lowered (0 to 1). If you had to, what value felt right?
- [ ] Is there enough on the ground now, too much, or the wrong things?
- [ ] The Organ (962 : 862): can you climb it, and do you hear it? Did you find the golden chest?
- [ ] The Terraces (672 : 1433): do the basins look right dry, and later with water?
- [ ] The Nursery (1076 : 510): is the change from dead to overgrown strong enough?
- [ ] The Lantern Field (1472 : -684): do the lights come on around you and go off behind you?
- [ ] The Listeners (654 : -482), from The Eye on: did you notice what they do?
- [ ] The Moorings (-1076 : 317), before and after Loosened: does it look right?
- [ ] Do the hairs beside the limbs lean towards you, and is that creepy or silly?
- [ ] From The Eye on: do you see gliders overhead? From Breathable on: do butterflies appear near plants?

**Decision for you**

- [ ] Which of the new regions deserves more: rooms to enter, something to do, or a part in the story?

## 0.23: one story

You don't need a new save. Notes you have already read show their new text; a few are gone. `STORY.md` has the whole story, so it gives everything away.

- [ ] Do the notes read like something people left for each other?
- [ ] Is the story too clear, too vague, or about right? Only two notes come close to saying why it holds on: the one at the Ribs and the Warden marker.
- [ ] Do the longest notes fit the window (for example Wren's third at the hut, and Harrow's second at the Day Station)?
- [ ] Are there still too many? There were 98 and now there are 80.

**Decisions for you**

- [ ] There were two of these creatures, and the Ribs are the other one. That is new. Do you like it as the reason why the moon stopped?
- [ ] The aurora, the gliders, the whirls of dust and the steam have no note, because they come after everybody has left. Should Sentinel Corp mention them?

## 0.24: levels on show

- [ ] Does the sign show when you stand close and aim at the fleshy wall under Lowgate, a limb, a closed cave and ice?
- [ ] Is it in the way anywhere, for example when you walk on a limb or on the frozen sea and look down?

## 0.25: polish

You don't need a new save. I have seen it in pictures from the map editor, not in the running game. Places are metres from the landing place.

- [ ] The Held Sea (1,140 m east, 470 m south): do the tunnels look like rough ice, and can you find all three? Is the ice solid everywhere else, without gaps?
- [ ] Do the engines look like engines now? If you choose the ending in which the moon turns: do all six burn?
- [ ] Can you walk onto the broken bridge (60 m west, 820 m north)? Its floor should be see-through glass.
- [ ] The large ships: do the engines in the side and rear bays look right, or is there still an opening that leads nowhere?
- [ ] The small ships (Parcel ship, Lowgate, two under the ice) have a real cockpit behind their open doors. Is it large enough to be worth it, or should the doors be shut?
- [ ] Are the notes on the game's own screens easy to spot and to aim at?

**Decisions for you**

- [ ] Engines, strike ship and the two limbs accept things from 35B, but most of what they need can only be crafted from 175B. Until then you depend on boxes: enough for a few still cells if you explore. Is that a good reward for exploring, or should they open later?
- [ ] Between 50B and 500B only one cave opens now (150B). Should something larger happen there, such as a stage with its own message?
