# PlanetFaster

A BepInEx 5 mod that makes large late-game Planet Crafter worlds run faster without changing how the game behaves.
Only the host needs it. It changes no network messages and no save data.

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

## Tweaks

These change the game, so all of them are **off by default**. They are in the `[Tweaks]` section and apply after a restart.

| Setting | What it does |
| --- | --- |
| `RecyclerFuses` | Production fuses in machine optimizers also speed up T2 recycling machines. Recyclers follow the same rules as other machines, so one can take a fuse place that a drill or extractor had |
| `DroneCargoIcons` | Shows the item each drone is carrying in front of it on the map. `DroneCargoIconSize` scales the icons |
| `DeconstructDroneStations` | A drone station with drones inside can be deconstructed while the planet has another one. Each station has its own inventory, so its drones fly out first instead of being destroyed |

Only the host's settings count, and the icons are only drawn for the host. `RecyclerFuses` doesn't work together with mods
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
or the timer and energy parts of `OptimizerUpdates`.

## Build

`.\build.ps1` builds the mod and runs the tests in the game's own Mono runtime (needs Python and the .NET 8 SDK).
`.\build.ps1 -Install` also copies the mod into the game; close the game first.

## After a game update

Each optimisation stores fingerprints of the game methods it relies on. If one changed, that optimisation turns itself
off and logs a warning. Review the changed method, then run `tests\record.ps1 -GameDir <game folder>` and rebuild.
