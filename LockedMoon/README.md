# LockedMoon

Adds a moon to The Planet Crafter. It never turns: the west always faces the sun and burns, the east never does and freezes.
You land in the strip of twilight between them. This is an early version.

**Use a separate save.** Once a save has been to the moon, it doesn't load without this mod.
The shape of the ground will still change between versions, which can bury buildings or leave them hanging.
In multiplayer, everyone needs the mod.

## Trying it

- **Start there:** make a new game and choose "Locked Moon" as the planet.
- **Fly there:** only saves with "moon" in their name offer it as a rocket destination.
  `AllSaves` in `BepInEx\config\lockedmoon.cfg` offers it everywhere.

## Hot and cold

- The strip of twilight is 680 m wide and safe. Beyond it, a gauge fills, faster the further you go. When it is full, you take damage.
- **West, heat:** only direct sunlight burns. Hills, crater walls and buildings give shade.
- **East, cold:** it is cold everywhere except near a working heater. The reach is 10 m for the first heater and 30 m for the best, and 8 m for a fireplace.
- Being inside protects from the heat but not from the cold: a base in the east needs heaters with power. You can build anywhere.
- Common ore lies in the twilight, with a little ice at its cold edge and a little aluminium.
- **West:** iridium, sulfur and more aluminium from the edge on, and uranium from 600 m out.
- **East:** ice and cobalt from the edge on, osmium from 600 m out, and zeolite from 900 m out.

The loose ore lies in patches. It has to be mined, as on other planets, and only mined pieces are stored in the save.

## Finding your way

- The land is plateaus with valleys between them. The valleys lead from place to place, and most cliffs have a slope somewhere that you can walk up.
- Lamps stand along the roads: orange for the day crew, blue for the night crew, white for everybody. Signs stand where roads meet.
- Each station and engine has a blinking beacon on the heights near it.
- Ten camps lie beside the roads, and six lookouts on the heights. All have a chest.

## Places

- **Lowgate**, about 290 m east and 335 m south of the landing place: a mining town made of the company bases that the game has on Selenea, with a mine behind it. A steel door in the mine opens at 2B, and the way further down at 35B and 500B. It is neither hot nor cold inside.
- **The Glass Forest**, 1,290 m west: black glass where lightning struck. It gives shade.
- **The Held Sea**, 1,140 m east and 470 m south: a sea frozen almost to its bed. Three rough tunnels lead down through the ice from the harbour and the far shore to the ships and the freight below; signs show where. The ice is gone at 500B, except for one block.
- **The Ribs**, 1,100 m south, over the Long Valley.
- **The Quiet**, 1,235 m north.
- **The Nursery**, 210 m west and 675 m north: two glasshouses where nothing would grow.
- **The Organ**, 560 m west and 590 m north: a stair of basalt columns with pipes behind it. Sometimes it can be heard.
- **The Terraces**, 1,135 m west and 270 m north: white basins down a slope, dry at first.
- **The Listeners**, 780 m east and 255 m north: thirteen dishes that all point the same way, for now.
- **The Lantern Field**, 985 m east and 1,070 m north: lights on stalks.
- **The Moorings**, 1,475 m south: cables, anchors, and what they hold.

Signs at the nearest road show the way to these, except to The Lantern Field, which nobody built.

## Off the roads

- **Wrecks:** five ships lie where they came down, with what is left of a camp beside each. Four of them, and the survey ship, are large enough to walk through. Their best boxes are at the far end.
- **Caves and side valleys:** 24 of them open off the valleys. 15 are closed at first, by ice, fallen rock or something else, and open one after the other from 2M to 2.5T.
- **Blue and golden boxes:** about 120 blue ones, among rocks, ice and glass, under arches, in wrecks and caves. The golden ones are indoors, at the ends of caves, or behind things that hide them.
- **Lava** fills the bottom of the West Chasm. It has a crust you can walk on at 500B. **Liquid nitrogen** lies in the Frost Mere, east of the landing place, until 35B, and later in the East Chasm. Both hurt at once, whatever suit you wear.
- Once its limb has gone, risen ground tied together by tendrils leads over the West Chasm, and upwards.

## Coolers and burners

- **Ice Cooler:** keeps you safe from the heat within 14 m (T2 30 m, T3 44 m). **Sulfur Burner:** keeps you safe from the cold within 20 m (T2 45 m, T3 64 m).
- They need no power. One piece of ice or sulfur lasts one minute, and there is room for 12 (T2 20, T3 30). Drones can refill them.
- The screen shows the minutes left. When the supplies are gone, they work for another half a minute with a shorter reach.
- They only use supplies while someone is on the moon.

## The sleeper

- Three dark ridges lie across the moon. As its own terraformation index grows they let go, at 2M, 150M and 35B, and each leaves a chasm.
- **Stillglass** lies in the chasms. T3 suits, T2 and T3 coolers and burners, and still cells need it.
- The strip without danger grows with the stages. From 150M there is floating ground to build on.
- Its thinner limbs lie over the land from the start and leave one by one, between about 20B and 2.5T.
- Aim at a limb, a closed cave, a shut door in the mine or ice that will go, and the game shows the index at which that happens, as it does for ice elsewhere.
- The ground changes colour, ice shrinks, steam breaks out of cracks and lights appear over the dark side as the index grows, a little at a time.
- Whoever warms the sleeper in a chasm gets a path across it.
- An earlier crew left buildings, chests and logs. The logs tell you what can be done in the end. `STORY.md` has the whole story and gives everything away.
- Still cells can be made from 50B with fusion cells and pulsar quartz found in boxes. The game only lets you craft pulsar quartz from 175B.
- There are three endings. Each is final for that save, and the first two can only be started by the host.

## Water and plants

- Two lakes begin to fill at 150M and a third at 2B. Algae and plankton machines need them, and so does one of the endings.
- A lake or sea never fills if something is already built where it would be.
- Moss and plants spread from 2B and trees from 750B. They make way for buildings.
- Three seas form in the ten minutes after an ending.
- Seeds for a first garden lie in the keeper's hut, on the cold side.

## What lies and moves around you

- **On the ground:** stones, black shards and sulfur in the west, frost in the east, dry stalks between them. Frost and stalks go with the stages. Glowing caps, puddles, grass, ferns and flowers come. All of it makes way for what you build, and `GroundCover` in the settings (0 to 1) makes it less or turns it off.
- **In the air:** ash and whirls of dust in the west until it rains, glitter in the east, glowing motes, later pollen, butterflies and bees. From The Eye on something glides overhead.
- **Beside the limbs** grow fine hairs. They notice you, and nothing more.
- **Beside the roads** lies what people left, and a line of poles that isn't whole any more. On the heights between the roads there are ten small scenes, some of them with a note.

## Suits

Heat suits and cold suits are gear, made at a craft station and worn in the equipment slots. One of each can be worn at the same time.

| Level | Gauge fills | Unlocked at terraformation index |
|---|---|---|
| 1 | 60% more slowly | 0 |
| 2 | 85% more slowly | 175,000 |
| 3 | 95% more slowly | 5,000,000 |

The index is the moon's own. The first level needs only ore from the twilight. The others need ore from the opposite side.

## How it works

The mod contains no game files. It loads the game's own Selenea scene, keeps the sky, borders, textures and one piece of
ground, removes the rest before it starts, and gives the ground a new shape.

- `src/Moon.cs`: the moon's entry in the list of planets, and which saves may go there.
- `src/Ground.cs`: the shape of the ground.
- `src/Climate.cs`: the light and the danger in each place.
- `src/Deposits.cs`: where ore and veins are.
- `src/Suits.cs`: the suits' recipes and strength. `src/Items.cs` adds them to the game.
- `src/World.cs`: builds the scene. `src/Plain.cs` adds the plain around it, `src/MapShade.cs` the light and dark on the map.
- `src/Life.cs`: the light, the heat and cold, and laying out the ore.
- `src/Patches.cs`: the changes to the game's code.

- `src/Stages.cs`, `src/Chasms.cs`, `src/Chunks.cs`, `src/Eye.cs`, `src/Waters.cs`, `src/Plants.cs`, `src/Ruins.cs`, `src/Ending.cs`, `src/Gifts.cs`, `src/Bridges.cs`: facts and maths, which the tests check.
- `src/Sleeper.cs`, `src/WaterScene.cs`, `src/PlantScene.cs`, `src/RuinScene.cs`, `src/Closing.cs`: the same things in the scene.
- `src/Choice.cs`: the host's part in the endings.
