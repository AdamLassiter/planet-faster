# PlanetFaster

A BepInEx 5 mod that makes large late-game Planet Crafter worlds run faster without changing how the game behaves.
Only the host needs it for the optimisations. It changes no network messages and no save data.

| Setting | What it does |
| --- | --- |
| `RangeSearch` | Auto-crafters and optimizers on planets you aren't on search a per-planet list instead of every object in the save |
| `ItemDestruction` | Finds the inventory holding a destroyed item through an index instead of scanning every inventory |
| `DroneStations` | Makes a drone's attempt to dock at a full station cheap |
| `SoloNetworkSync` | Skips position sync while nobody else is connected, and catches up before a player joins. Not yet tested with a second player, so turn it off before hosting anyone |
| `Logistics` | Looks up suppliers by item instead of scanning all of them for each demand |
| `ObjectHiding` | Runs the ray checks that hide buildings behind others as one batch on all cores while you move. Off by default: buildings were reported disappearing too close by, cause not found yet |
| `AutoCrafters` | Auto-crafters stop searching once they have their ingredients, and remember which inventories each building has |
| `OptimizerUpdates` | Machine optimizers search once per update instead of once per fuse, share what they find with their neighbours, and restart each machine's timer and the energy update once. Mostly shortens world loading |
| `VehicleWake` | Removes the freeze when you come near a parked vehicle |
| `Autosave` | Autosaves only pause the game to copy the world. The file is written in the background, and replaces the last save once it is complete. Saves you start yourself stay as they are |

## Graphics

In the `[Graphics]` section, for your own screen only. The numbers are multiples of the current quality level, so 1 is vanilla.

| Setting | Default | What it does |
| --- | --- | --- |
| `QualityChange` | on | Fix: after changing the graphics quality in a loaded world, the game slides back to the old level's detail distance, so objects vanish close by |
| `DetailDistance` | 1 | How far away objects keep their detail. Costs FPS |
| `ShadowDistance` | 1 | How far away shadows are drawn. Costs FPS, and near shadows get a little softer |
| `SharperTextures` | off | Keeps more full-size textures in graphics memory, and filters textures seen at an angle as sharply as possible |

## Tweaks

These change the game, so all of them are **off by default**. They are in the `[Tweaks]` section and apply after a restart.

| Setting | What it does |
| --- | --- |
| `RecyclerFuses` | Production fuses in machine optimizers also speed up T2 recycling machines. Recyclers follow the same rules as other machines, so one can take a fuse place that a drill or extractor had |
| `DroneCargoIcons` | Shows the item each drone is carrying in front of it on the map. `DroneCargoIconSize` scales the icons |
| `DeconstructDroneStations` | A drone station with drones inside can be deconstructed while the planet has another one. Each station has its own inventory, so its drones fly out first instead of being destroyed |
| `SpinningParts` | Fans, rotors and other spinning parts stand still while they are outside the picture |
| `PickBuilding` | The middle mouse button (`PickBuildingKey`) on a building starts placing the same one. The copy gets its recipe and logistics settings. Normal costs and unlocks apply. Aimed at no building, the button still switches to the third person view |
| `PinnedHotbar` | Pinned buildings get the number keys 1 to 9 instead of emotes. Pressing one starts placing that building |
| `CopyLogistics` | Ctrl+C and Ctrl+V in a container's window copy its demand, supply and priority to another container |
| `ItemsInRange` | The auto-crafter window lists the items in range with their amounts instead of the containers, ingredients first and red if there are too few |
| `BottleneckFinder` | Overview window: which auto-crafters stand still and why, which demanded items nobody supplies, and where drones are short |
| `FindItem` | Overview window: search for an item, see how many each planet has, and mark every container that holds some |
| `ProductionRates` | Overview window: items made and used per minute, and when they run out |
| `PlaceNames` | Shows the name of a place the first time you come there after loading a world, on every planet and moon of the game. Names are those of the [community wiki](https://planet-crafter.fandom.com); Magnetaris isn't covered there, so its names are based on the game's own files. English only |

`OverviewKey` (F6) opens the overview window. `SpinningParts`, `PickBuilding`, `PinnedHotbar`, `CopyLogistics` and `PlaceNames` work for
every player who has the mod. The others need to know what containers hold, which only the host's game does. For
`RecyclerFuses` and `DeconstructDroneStations` only the host's settings count. `RecyclerFuses` doesn't work together with mods
that replace the optimizer code.

## Code layout

- `src/Patches`: the performance patches. Same results as vanilla, on by default except `ObjectHiding`.
- `src/Tweaks`: the changes to the game, off by default.
- `src/Support`: the indexes, caches and searches the patches use.
- `src/Features.cs`: lists every patch and tweak with the game methods it relies on. `src/Feature.cs` checks and applies them.
- `tests`: run in the game's own Mono runtime, without starting the game.

## Settings

Settings are in `BepInEx\config\planetfaster.cfg` and apply within about two seconds of saving the file.
`CheckMode` runs the vanilla and fast versions together, uses the vanilla result and logs any difference to
`BepInEx\LogOutput.log`. It is slower than vanilla, so use it only for testing. It does not cover `SoloNetworkSync`,
the timer and energy parts of `OptimizerUpdates`, or the small parts of a save (all but objects and inventories).

## Build

`.\build.ps1 -Mod PlanetFaster` in the folder above builds the mod and runs the tests in the game's own Mono runtime (needs Python and the .NET 8 SDK).
Adding `-Install` also copies the mod into the game; close the game first.

## After a game update

If the land itself changed, `python tools\place-names.py <game folder>` writes the places for `PlaceNames` again (needs UnityPy and numpy).

Each optimisation stores fingerprints of the game methods it relies on. If one changed, that optimisation turns itself
off and logs a warning. Review the changed method, then run `tests\record.ps1 -GameDir <game folder>` and rebuild.
