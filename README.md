<p align="center">
  <img src="Packaging/FrostboundLogo.png" alt="FrostBound" width="620">
</p>

<p align="center">
  <a href="https://github.com/Legion64/FrostBound/actions/workflows/windows.yml"><img src="https://github.com/Legion64/FrostBound/actions/workflows/windows.yml/badge.svg?branch=main" alt="Windows CI"></a>
  <a href="https://github.com/Legion64/FrostBound/actions/workflows/codeql.yml"><img src="https://github.com/Legion64/FrostBound/actions/workflows/codeql.yml/badge.svg?branch=main" alt="CodeQL"></a>
  <a href="Packaging/Release.md"><img src="https://img.shields.io/badge/The_Long_Dark-2.61-39758f?logo=steam&logoColor=white" alt="The Long Dark 2.61 on Steam"></a>
  <a href="#installation"><img src="https://img.shields.io/badge/Windows-x64-39758f" alt="Windows x64"></a>
  <a href="LICENSE"><img src="https://img.shields.io/badge/License-MIT-377662" alt="MIT license"></a>
</p>

<h2 align="center">Survive Great Bear Island together.</h2>

<p align="center">
  FrostBound brings co-op to Survival mode in <em>The Long Dark</em>.<br>
  Host a world on your PC and invite up to seven friends to share the long winter.
</p>

<p align="center">
  <a href="#installation"><strong>Installation</strong></a> ·
  <a href="#host-or-join-a-world">Host or join</a> ·
  <a href="#controls">Controls</a> ·
  <a href="https://github.com/Legion64/FrostBound/releases">Releases</a> ·
  <a href="CHANGELOG.md">Changelog</a>
</p>

## Life on Great Bear

- **Pick up where you left off.** Start a new world or load an existing save. The host keeps the save between sessions.
- **Choose your crew.** Open a public Steam lobby or set a password for friends. Everyone connects through Steam without port forwarding or a separate server.
- **Find each other in the snow.** Check who’s online, agree on a meeting spot in chat, or teleport to a teammate when you spawn far apart.

## Installation

> [!IMPORTANT]
> **Early alpha · 0.1.0-alpha.1** — Testing with two Steam accounts is still pending. Back up your saves before playing and use the same build on every PC.

You’ll need **The Long Dark 2.61** on **Steam for Windows x64**. Check [GitHub Releases](https://github.com/Legion64/FrostBound/releases) for the launcher. Both editions require .NET Framework 4.8 or later.

- [**FrostBound-Setup.exe**](https://github.com/Legion64/FrostBound/releases/download/setup-v0.1.0-alpha.1/FrostBound-Setup.exe) installs the launcher for your Windows account and adds a Start menu shortcut.
- [**FrostBound-Launcher.exe**](https://github.com/Legion64/FrostBound/releases/download/setup-v0.1.0-alpha.1/FrostBound-Launcher.exe) runs directly. Updates save a new EXE without installing the launcher.

Close the game, select `tld.exe` in the launcher and choose **Install**. Both editions remember the game folder for your Windows account. Start the game with Steam running and open **Survival → FrostBound**.

For manual installation, download the [full mod installer](https://github.com/Legion64/FrostBound/releases/download/v0.1.0-alpha.1/FrostBound-0.1.0-alpha.1-Full-Windows-x64.exe) and select `tld.exe`. The Windows packages are unsigned.

<details>
<summary>Build the full installer from source</summary>

1. Download the [source ZIP](https://github.com/Legion64/FrostBound/archive/refs/heads/main.zip) and extract it, or clone this repository.
2. Install the .NET 10 SDK. Open Windows PowerShell 5.1 in the folder containing `BUILD.txt` and run
   ```powershell
   ./Packaging/Build.ps1
   ```
3. Open `Output` and find `FrostBound-0.1.0-alpha.1-Full-Windows-x64.exe`. It includes MelonLoader, the mod and its dependencies. The installer is unsigned.
4. On each PC, close the game, run the same installer and select `tld.exe`. To find it in Steam, right-click **The Long Dark → Manage → Browse local files**.
5. Start the game with Steam running and open **Survival → FrostBound**.

</details>

<details>
<summary>Upgrading from SkyCoop or an older build?</summary>

If you’re coming from a version older than 1.0.7, save outdoors before upgrading. The full installer backs up replaced files and legacy SkyCoop DLLs under `FrostBound-Backups`. Keep a separate backup of your game saves.

</details>

## Host or join a world

| Hosting | Joining |
| --- | --- |
| Choose **Host** and select **Public** or **Password protected**. | Choose **Join** and browse the list or enter a room code. |
| Create or load a world, then share the room code with friends. | Enter the password if prompted. A room code won’t bypass it. |

Even protected lobbies show the world name, room code, access mode and player count publicly. Use a unique password. Lobby members can see each other’s Steam identities.

**Connection trouble?** Check that everyone is running the same build. Finding a lobby uses Steam Matchmaking, while remote play and optional voice require Steam Datagram Relay. If Steam can’t verify a relay path, the connection closes. Press **Insert** to inspect room and relay details.

## Controls

| Key or command | Action |
| --- | --- |
| <kbd>Tab</kbd> | Show or hide the player list when chat is closed |
| <kbd>Insert</kbd> | Show or hide room and connection details |
| <kbd>Enter</kbd> / <kbd>Esc</kbd> | Open chat or send a message / cancel |
| `TP player name` | Teleport to the named player in chat |
| <kbd>↑</kbd> <kbd>↓</kbd> / <kbd>Tab</kbd> | Select a suggested player name / complete it |

## Development

[Build guide](BUILD.txt) · [Contributing](CONTRIBUTING.md) · [Mod notes](Packaging/Release.md) · [Launcher notes](Packaging/LauncherRelease.md) · [Changelog drafts](https://github.com/Legion64/FrostBound/actions/workflows/quality.yml?query=branch%3Amain)

<details>
<summary>Build the client, server and launcher</summary>

For a code-only build, run these commands from the repository root with the .NET 10 SDK installed.

```powershell
dotnet restore FrostBoundClient
dotnet build FrostBoundClient -c Release --no-restore
```

The client and server DLLs appear in `Output/Release`. The host runs `FrostBoundServer.dll` locally over LiteNetLib loopback sockets. The Steam transport disables ICE on both ends of the connection.

To build and test the launcher, install Inno Setup and run the full installer build from [Installation](#installation) first. Then run these commands in Windows PowerShell 5.1.

```powershell
./Packaging/BuildLauncherSetup.ps1
./Packaging/TestLauncher.ps1 -Local
./Packaging/TestRelayCheck.ps1
./Packaging/TestLauncherUpdate.ps1
./Packaging/TestModRemoval.ps1
```

</details>

<details>
<summary>Work with Unity assets</summary>

Open [SkyCoopBundles](SkyCoopBundles) in Unity Hub with Unity 6000.0.60f1. Unity Package Manager resolves the Git dependencies in the [manifest](SkyCoopBundles/Packages/manifest.json) on first launch. Keep upstream asset identifiers and save keys for compatibility. Export changes to [ModAssets/Mods](ModAssets/Mods) and keep the English localization tables in sync with the packaged component.

</details>

## Credits

FrostBound is an independent fork of [SkyCoop (Sky Co-op Reborn)](https://github.com/Filigrani/SkyCoop) by **Filigrani and REDcat**, based on [revision d141b5e](https://github.com/Filigrani/SkyCoop/tree/d141b5eb59c276231cf953429e85582a6fbdf5e0). Thank you to the original developers and contributors for the multiplayer foundation, client, server and Unity project.

Copyright (c) 2021 Filigrani · [MIT license](LICENSE) · [Installer credits](Packaging/Credits.txt)
