## Mod · 0.1.1-alpha.1 → 0.1.2-alpha.1

### Performance

- Reduce startup time and temporary memory allocations by reusing matching Harmony delegate types.
- Load the main asset bundle while startup patches are being installed.
- Reduce the delay when quitting the game by skipping unnecessary patch removal after Unity confirms shutdown.

### Fixes

- Prevent cursor flicker while the host uses the Tab player list.
- Load the correct cabin when teleporting while preserving its shared door identity.
- Sync the arrival position after a scene change without waiting for the player to move.
- Show lit red and blue flares on other players.
- Restore held-item poses on other players.
- Show a countdown and progress bar when breaking down objects in multiplayer.

### Maintenance

- Add offline tests for teleports, held gear, flare lighting, breakdown progress and the Tab cursor.
- Run offline multiplayer scenarios in Windows CI, including contested pickups, reconnections, shared sleep and packet loss.

## Launcher · 0.1.1-alpha.1 → 0.1.2-alpha.1

### Maintenance

- Bundle the updated mod in both the installed and portable launchers.
