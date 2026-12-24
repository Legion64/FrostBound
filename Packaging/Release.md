# FrostBound 0.1.0-alpha.1

First alpha baseline for The Long Dark 2.61 on Steam, Windows x64.

### Features

- Host a Survival world for up to eight players. Browse public or password-protected Steam lobbies and join by room code.
- Use Steam Datagram Relay for remote play and optional voice. The host owns the save.
- Show the multiplayer region and player count to Steam friends without exposing lobby credentials.
- Press **Tab** for players and **Insert** for room details and the verified relay count.

### Fixes

- Opening room details no longer triggers the F8 screenshot shortcut.
- The installer backs up and removes the standalone Relay Probe to avoid loading it alongside the mod.

### Security

- Each host session now has its own connection key. Run the same build on every computer because the Steam room handshake changed.

### Installation

Back up saves before testing. For legacy builds older than 1.0.7, save outdoors first because interior identifiers changed. Use the full alpha installer to migrate from legacy 1.x builds.

For manual installation, run the full EXE and select `tld.exe` in your Steam game folder. The installer includes MelonLoader, dependencies, mod data, and both FrostBound DLLs. All players should use the same release.

Open Survival > FrostBound > Host to choose public or password-protected access. Join lists active worlds. Each lobby supports eight players including the host. No configuration file is required. Direct connections share network addresses with peers. Replaced files and legacy SkyCoop DLLs are backed up under `FrostBound-Backups`. The installer is unsigned.

### Controls

- **Enter** opens chat or sends a message. **Esc** cancels.
- Type **TP player name** to teleport. Use **Up / Down** to select a suggestion and **Tab** to complete it.

Two-player gameplay testing is still pending.

FrostBound is an independent fork of [SkyCoop](https://github.com/Filigrani/SkyCoop) by Filigrani and REDcat.
