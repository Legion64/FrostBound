# FrostBound changelog

## Mod — Unreleased

## Mod — [0.3.0-alpha.1](https://github.com/Legion64/FrostBound/releases/tag/frostbound-v0.3.0-alpha.1) — 2026-12-26

### Features

- Name a world once and choose a new server name each time you host it. Existing saves and characters stay tied to the world.

### Fixes

- Keep the camera still while browsing servers with a mouse or gamepad.
- Skip the repeated sandbox naming prompt for joining players.
- Show other players' lit matches, flares, torches, lanterns and flashlights, including special variants and both flashlight beams. Restore the light and aim when entering a region.
- Light up the front glass of other players' flashlights on both low and high beam.
- Hang other players' lanterns upright from the raised handle and soften the light on nearby snow.
- Align weapons, tools, flashlights and small items with other players' hands. Keep bows between both hands and carry rabbits by a hind foot.
- Raise the arm and animate the grip when another player holds an item. Keep the flashlight pointed in their viewing direction.
- Keep other players' skin inside jackets, long sleeves and gloves when they bend their arms or draw a bow.
- Keep baseball caps and rabbitskin hats in place when other players raise their arms.
- Lower the empty bow to the left hip and relax the other hand between shots.
- Keep flare and torch flames at the burning tip when looking up or down. Show other players striking a match and shielding its flame with their other hand.
- Keep smoke and sparks at another player's raised flare or torch instead of spawning them beside their legs.
- Remove the orange glow from other players' unlit and extinguished torches.
- Leave the stove door slightly open while another player uses it and close it fully when they leave, even if the opening animation is still playing.
- Charge fatigue for the time spent breaking down items without compounding the cost every frame.
- Restore normal screen brightness after tearing down curtains or finishing other work during accelerated time.
- Clear the dimmed screen after breaking down an object while another player stays idle.
- Let players use unoccupied tables and other furniture, including in separate instances of the same building.
- Return to the correct outdoor region and entrance after teleporting to a player inside a building, including instanced cabins.
- Keep the game paused during scene loading while the player and camera are being replaced.
- Pick up Steam invites with the game running and wait for startup screens to finish before joining. During play, accepted invites wait until you return to the main menu.
- Close FrostBound's Steam connections before the game shuts down Steam to prevent crashes on exit. Avoid a missing mission error when returning to the main menu from multiplayer Survival.

### Improvements

- Show other players nocking arrows, drawing the bow, aiming, relaxing the string and releasing a shot.
- Show the room code and Steam Relay status only when you press Insert.

### Maintenance

- Windows CI can now finish release builds while mutation tests run separately.
- Check for regressions in match ignition, bow release, cabin exits and the glow of extinguished torches.
- Use a consistent jacket for the automated avatar check so random starting clothes cannot cause a false failure.
- Add a silent local two-player visual check for held lights, saving and shutdown. Windows CI builds the check and tests the image rules offline.
- Add a local preview room with a playable window and a second game that repeats match strikes or holds equipment on command. Switch between night and day to compare lighting. Both games use temporary saves.
- Capture either player's camera in a live preview room and give the playable character a charged flashlight to compare both views.
- Preview weapons, tools, small items and rabbits on the second player in the local test room.
- Let the preview actor equip a bow and shoot real arrows across the test area.
- Add a project skill that turns session changes into two-player visual checks and reviews both clients' screenshots. One-off scenarios run separately from the shared suite.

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

## Launcher — [0.3.0-alpha.1](https://github.com/Legion64/FrostBound/releases/tag/frostbound-v0.3.0-alpha.1) — 2026-12-26

### Maintenance

- Bundle FrostBound 0.3.0-alpha.1 in both the installed and portable launchers.
- Windows CI can now upload tested launcher and setup packages while mutation tests run separately.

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
