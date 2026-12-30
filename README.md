# Planet Crafter mods

Two separate BepInEx mods for The Planet Crafter. Each has its own folder, version, tests and DLL.

| Mod | What it is | Can be removed later |
| --- | --- | --- |
| [PlanetFaster](PlanetFaster/README.md) | Makes big late-game bases run faster, with optional tweaks | Yes, at any time |
| [LockedMoon](LockedMoon/README.md) | A new moon. Early test | Not from a save that has been to the moon |

## Build

Needs Python and the .NET 8 SDK. Close the game before using `-Install`.

- `.\build.ps1` builds and tests both.
- `.\build.ps1 -Mod LockedMoon` does one of them.
- `.\build.ps1 -Install` also copies them into the game.

`Directory.Build.props` holds the settings they share, and `tools\run-tests.py` runs their tests in the game's own Mono runtime.
