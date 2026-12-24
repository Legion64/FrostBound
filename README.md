# FrostBound

[Windows CI](https://github.com/Legion64/FrostBound/actions/workflows/windows.yml) · [CodeQL](https://github.com/Legion64/FrostBound/actions/workflows/codeql.yml) · [Changelog drafts](https://github.com/Legion64/FrostBound/actions/workflows/quality.yml?query=branch%3Amain)

Play Survival mode with friends in The Long Dark 2.61 on Steam for Windows x64. Host a world on your PC, create a public or password-protected lobby, and use the player list and chat to find each other.

**Mod and launcher 0.1.0-alpha.1** · [Mod notes](Packaging/Release.md) · [Launcher notes](Packaging/LauncherRelease.md) · [Changelog](CHANGELOG.md) · [Contributing](CONTRIBUTING.md)

Build the mod and launcher locally in Windows PowerShell 5.1 with the .NET 10 SDK and Inno Setup. The launcher checks for published alpha builds independently of Steam Relay readiness. Until the first alpha is published, install the full local EXE manually.

```powershell
./Packaging/Build.ps1
./Packaging/BuildLauncherSetup.ps1
./Packaging/TestLauncher.ps1 -Local
./Packaging/TestRelayCheck.ps1
./Packaging/TestLauncherUpdate.ps1
./Packaging/TestModRemoval.ps1
```

For an approved release, use separate GitHub prereleases for the mod (`vX.Y.Z-alpha.N`) and launcher (`setup-vX.Y.Z-alpha.N`). The public repository is [FrostBound-Releases](https://github.com/Legion64/FrostBound-Releases/releases). Mirror a verified mod prerelease with `./Packaging/PublishPublic.ps1 -Tag <mod-tag>`. Attach `FrostBound-Setup.exe` to the launcher prerelease with the launcher notes. Keep both off the stable channel.

## Original project and credits

FrostBound is an independent fork of [SkyCoop (Sky Co-op Reborn)](https://github.com/Filigrani/SkyCoop), created by **Filigrani and REDcat**. The original developers and contributors built the multiplayer foundation, client, server, and Unity project. We thank them for making their work available.

This fork is based on [SkyCoop revision d141b5e](https://github.com/Filigrani/SkyCoop/tree/d141b5eb59c276231cf953429e85582a6fbdf5e0). FrostBound adds room matchmaking, teleportation, a player list, chat improvements, and a full Windows installer.

Copyright (c) 2021 Filigrani · [MIT license](LICENSE) · [Installer credits](Packaging/Credits.txt)

## Getting started

1. Close the game and back up your saves. Run the full installer and select `tld.exe` in your Steam game folder. Everyone should use the same release.
2. Open Survival > FrostBound > Host. Choose Public or Password protected, then create or load a world. Both choices list your world name. Each lobby holds eight players including the host.
3. Choose Join to browse Steam lobbies, refresh the list or enter a code. A code never bypasses the password. Use a unique lobby password.

The 0.1.0-alpha.1 build requires Steam and matching clients. Steam Matchmaking handles discovery. Remote gameplay and optional voice require Steam Datagram Relay. If Steam cannot verify a relay path, the connection closes. Two-account testing is pending. The public download may still contain an older build.

| Control | Action |
| --- | --- |
| Enter / Esc | Open chat or send a message / cancel |
| TP player name | Teleport to another player |
| Up / Down / Tab | Select and complete a player name |
| Tab | Toggle the player list when chat is closed |
| Insert | Toggle room and connection details |

## Build and test

Install the .NET 10 SDK. From the repository root, run the following commands in Windows PowerShell.

```powershell
dotnet restore FrostBoundClient
dotnet build FrostBoundClient -c Release --no-restore
```

The client and server DLLs appear in `Output/Release`. See [BUILD.txt](BUILD.txt) for dependencies, installation checks, and loopback tests.

## Windows releases

Run `./Packaging/Build.ps1` in Windows PowerShell to create the full installer. It combines the new DLLs and [mod assets](ModAssets/Mods) with MelonLoader 0.7.3, dependencies, and licenses from the original 1.0.2 runtime. The script tests clean installation, backups, migration from SkyCoop, and file integrity. It excludes private room credentials.

Only prepare versions on explicit request. Encode `X.Y.Z-alpha.N` as `X.Y.Z.N` for numeric Windows fields and retain the full string in product metadata. GitHub Actions builds and tests a full EXE for each tag and publishes it as a prerelease. A manual workflow run creates a downloadable artifact without publishing a release.

## Unity assets

Open [SkyCoopBundles](SkyCoopBundles) in Unity Hub with Unity 6000.0.60f1. Unity Package Manager resolves the Git dependencies in the [manifest](SkyCoopBundles/Packages/manifest.json) on first launch. The project retains upstream asset identifiers and save keys for compatibility. Changes in Unity do not automatically update the packaged files in `ModAssets/Mods`. Keep the English localization tables in sync with the packaged component.

## FrostBound

The host keeps the world and saves. FrostBoundServer.dll runs locally. LiteNetLib uses loopback sockets, and the Steam transport disables ICE before creating both ends of each connection. This build has no separate lobby server or port forwarding requirement.

Steam lobby members can see Steam identities. The lobby name, code, access mode and player count are public. The host checks the password before forwarding gameplay.

## Contributions

Use English for code comments, documentation, filenames, user interface text, and release notes. Preserve upstream credits and license notices.
