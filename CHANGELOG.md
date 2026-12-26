# FrostBound changelog

## Mod — Unreleased

### Maintenance

- Require agents to work in separate Git worktrees and submit changes to `main` through pull requests.

## Mod — [0.2.0-alpha.1](https://github.com/Legion64/FrostBound/releases/tag/frostbound-v0.2.0-alpha.1) — 2026-12-25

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

## Mod — [0.1.2-alpha.1](https://github.com/Legion64/FrostBound/releases/tag/frostbound-v0.1.2-alpha.1) — 2026-12-25

### Performance

- Load the main asset bundle alongside startup patches and skip rebuilding patched methods when the game exits.
- Reuse matching Harmony delegate types during startup to reduce loading time and temporary memory allocations.

### Fixes

- Prevent cursor flicker while the host uses the Tab player list.
- Load the correct cabin scene when teleporting while preserving its shared door identity.
- Sync the arrival position immediately after loading a new scene, even before the player moves.
- Show lit red and blue flares and restore held-item poses on other players.
- Show a countdown and progress bar while breaking down objects in multiplayer.

### Maintenance

- Simulate cabin and region teleports, held gear, flare lighting, breakdown progress and Tab cursor behavior offline.
- Run offline multiplayer tests in Windows CI for contested pickups, reconnections, shared sleep and packet loss.

## Mod — [0.1.1-alpha.1](https://github.com/Legion64/FrostBound/releases/tag/frostbound-v0.1.1-alpha.1) — 2026-12-24

### Fixes

- Fix Steam Relay error 5003 when the host misses a connection request after a guest joins the lobby. Allow 30 seconds for the initial connection.

## Mod — [0.1.0-alpha.1](https://github.com/Legion64/FrostBound/releases/tag/frostbound-v0.1.0-alpha.1) — 2026-12-24

### Improvements

- Bundle the mod with both Windows launchers in a single GitHub release.

### Maintenance

- Update LiteNetLib to 2.1.6 in the client, server and Windows installer.
- Flag new public Steam builds on GitHub and Discord without blocking play.
- Reorganize the README around installation, Steam lobbies and in-game controls.
- Automate Windows tests, security scans, commit checks and changelog drafts.

### Features

- Host Steam lobbies, use relay transport and share Steam Rich Presence.
- Open the player list with Tab and room details with Insert.

### Fixes

- Stop packaging if the bundled network library differs from the client or server dependency.
- Avoid screenshot conflicts and remove the obsolete Relay Probe during installation.

### Security

- Generate a new connection key for each hosted session. Only admitted peers receive it.
- Remove local user paths from model files and check commits, pull requests and release builds for secrets.

### Breaking Changes

- All players must use the updated Steam room protocol. Older clients cannot join these lobbies.

## Launcher — Unreleased

### Maintenance

- Require agents to work in separate Git worktrees and submit changes to `main` through pull requests.

## Launcher — [0.2.0-alpha.1](https://github.com/Legion64/FrostBound/releases/tag/frostbound-v0.2.0-alpha.1) — 2026-12-25

### Maintenance

- Bundle the updated mod in both the installed and portable launchers.

- Windows CI checks that launcher tests catch deliberate faults in package selection, relay status, updates and removal.

## Launcher — [0.1.2-alpha.1](https://github.com/Legion64/FrostBound/releases/tag/frostbound-v0.1.2-alpha.1) — 2026-12-25

### Maintenance

- Bundle the updated mod in both the installed and portable launchers.

## Launcher — [0.1.1-alpha.1](https://github.com/Legion64/FrostBound/releases/tag/frostbound-v0.1.1-alpha.1) — 2026-12-24

### Maintenance

- Bundle the Steam Relay fix in both installed and portable launchers.

## Launcher — [0.1.0-alpha.1](https://github.com/Legion64/FrostBound/releases/tag/frostbound-v0.1.0-alpha.1) — 2026-12-24

### Maintenance

- Flag new public Steam builds on GitHub and Discord without blocking play.
- Add the launcher logo to the README and separate launcher build instructions from player setup.
- Automate Windows tests, security scans, commit checks and changelog drafts.

### Features

- Choose between the Windows setup and a standalone launcher EXE that stays portable when updated.
- Check Steam Relay status and install or repair the bundled mod offline.
- Back up files and preserve shared dependencies during offline removal.

### Fixes

- Compare alpha builds numerically and exclude legacy stable packages.
- Check Legion64/FrostBound for the matching combined Windows package and verify its SHA-256 digest.
