# Map editor

Shows the moon in Unity and lets you change it. Only the author needs it; players only need the mod.

## Start

Run `.\LockedMoon\editor\editor.ps1` from the repository's folder. It needs Unity 6000.3 with a licence, and Python the first time, to copy the look of the game's models from the installed game.
Then press **Load the moon** in the Locked Moon window (menu **Locked Moon > Open window**).

Run it again after the mod's code has changed, so that Unity gets the new shape of the moon. Close Unity first.

## What you can do

- **Ground:** select "Ground (sculpt me)" in the Hierarchy and use the brushes in the Inspector. Things on the ground move up and down with it.
- **Things:** move, turn, resize, copy and delete rocks, ice, lamps, signs, buildings, walls, boxes and notes. Beacons can't be copied.
- **Add** rocks, buildings, lamps, blue and golden boxes, notes, signs and walls from the window. New boxes, notes, signs and lamps have settings there too.
- **Show** Lowgate and the regions, the mine, caves, limbs, wrecks, water, ore, and where something is built in Chill-1. These can be seen but not changed.

Containers and buttons for the endings are not shown, so that they can't be lost.

## Saving

**Save** (or Ctrl+S) writes only the differences to `LockedMoon/map`: `ground.bin` and `things.txt`. The version before is kept beside each as `.before`.
They become part of the mod with the next build. **Save and check** builds and runs the tests: they say if a road is blocked, a lake would run out, or the ground buries something that is built. **Save, check and install** also puts the mod into the game, if the game is closed.

- The ground may sink below what is built in Chill-1, but not bury it. If the check complains, press **Lower the ground where it buries what is built in Chill-1** and save, or raise the buildings in the save and the heights in `tests/built.txt`.
- Lava and nitrogen sink to their new shore if you lower it.
- Changes lie on top of the calculated moon, so they survive new versions. If a later version no longer has a thing you changed, the check names it.
- Everybody in a multiplayer game needs the same build.
- A box you add gets a number that is never used again, because saves remember opened boxes by it. Don't edit the `next` line in `things.txt`.

## Files that stay on this computer

`Assets/Game~` holds models and pictures from the game. Never publish them. Git ignores them.

## Checking the editor itself

`Unity.exe -batchmode -projectPath LockedMoon\editor -executeMethod LockedMoon.Editor.SelfTest.Run` changes, saves and loads a moon in a temporary folder.

## Buildings from other places of the game

Lowgate, the wrecks and the harbour use buildings and ships that `src/Stock.cs` names. After adding one there, run `editor.ps1 -Models` to see it here. To check that all notes and chests can be reached, set `LOCKEDMOON_PLACES` to an empty folder, run the tests, and then `python tools/walk.py <that folder> Assets/Game~`.
