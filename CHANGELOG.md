# FrostBound changelog

## Mod — Unreleased

## Mod — [0.1.0-alpha.1](https://github.com/Legion64/FrostBound/releases/tag/v0.1.0-alpha.1) — 2026-12-24

### Improvements

- Simplify GitHub release titles and group changes by category.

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

## Launcher — [0.1.0-alpha.1](https://github.com/Legion64/FrostBound/releases/tag/setup-v0.1.0-alpha.1) — 2026-12-24

### Maintenance

- Flag new public Steam builds on GitHub and Discord without blocking play.
- Add the launcher logo to the README and separate launcher build instructions from player setup.
- Automate Windows tests, security scans, commit checks and changelog drafts.

### Features

- Choose between the Windows setup and a standalone launcher EXE that stays portable when updated.
- Check Steam Relay status and manage independent mod and launcher updates.
- Back up files and preserve shared dependencies during offline removal.

### Fixes

- Compare alpha builds numerically and exclude legacy stable packages.
- Check and download both products from Legion64/FrostBound and distinguish an empty release list from a connection failure.
