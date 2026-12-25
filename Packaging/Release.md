## Mod · 0.1.2-alpha.1 → 0.2.0-alpha.1

### Breaking Changes

- Multiplayer packets have changed. Hosts and guests must all update to 0.2.0-alpha.1 before playing together.

### Features

- Invite friends from the Steam friends list. Accepting an invite opens the correct lobby, including when launching the game. Passwords still apply.
- FrostBound follows the game language for menus, server browsing, player lists, chat commands, settings and in-game notices in English, Turkish, German, Russian and French. Other languages fall back to English.
- Browse Steam servers on a snowy Join screen with access filters, player counts, estimated Steam Relay ping to each host and room codes, or enter a code directly.

### Improvements

- Go straight to survival difficulty selection when hosting a new game.
- Scroll through servers in one list with the count at the bottom right. Only visible rows update their ping estimates. Mouse and keyboard selection share a white highlight.

### Fixes

- Sandbox now starts in PvE and honors the PvP setting. Only the room owner can toggle friendly fire during play.
- Restored light snow and selection highlights, blended the treeline into the server panel and made the empty browser more compact.
- Fixed a crash when the server browser started drawing snow after a lobby search.
- Save and close the server and Steam lobby when the host disconnects to the main menu.

### Removed

- Removed squads, squad radio, competitive modes, scoreboards, poker, the map editor, talking fish attacks and gift rewards. Proximity voice, spectator controls and flare gun cases remain available.
- Restricted development commands for spawning items and exporting game data to debug builds.

### Maintenance

- Added offline tests for Steam invite callbacks, lobby selection, expired invites and password-protected joins.
- Windows CI now measures how often integration, localization, relay, packaging and repository tests catch deliberate faults.

## Launcher · 0.1.2-alpha.1 → 0.2.0-alpha.1

### Maintenance

- Bundle the updated mod in both the installed and portable launchers.

- Windows CI checks that launcher tests catch deliberate faults in package selection, relay status, updates and removal.
