# FrostBound Launcher 0.1.0-alpha.1

First alpha baseline for The Long Dark 2.61 on Steam, Windows x64.

### Features

- Install, repair or update the mod and check launcher updates independently. Downloads are verified against their SHA-256 digest.
- Check Steam Relay readiness at startup, after selecting a game folder and on demand. A failed check still allows local play.
- Uninstall the mod offline with dated backups. Preserve saves, settings and shared dependencies.

### Fixes

- Ignore legacy stable 1.x releases when checking for alpha updates.
- Compare alpha numbers numerically and display the full version for both products.

### Installation

Close any older launcher and run the alpha setup manually. Until a mod alpha is published, use the local full installer.

Run the attached **FrostBound-Setup.exe** to install the launcher for your Windows account. Search for **FrostBound** in Start to open it. When you uninstall from Windows Settings, you can also remove the mod if the launcher detects it. Choose **No** to keep the mod or **Cancel** to stop the entire uninstall. Silent uninstalls keep the mod. The installer is unsigned. The launcher requires .NET Framework 4.8 or later.

1. Close the game and back up your saves. Open the launcher and select `tld.exe` if prompted. It remembers your selection.
2. Choose **Install** or **Update** and confirm the game folder. The launcher downloads the latest alpha full installer from this repository and checks its SHA-256 digest before installation.
3. Choose **Play** to start the game with Steam running.

Open the launcher again to check for updates. **Repair** reinstalls the current public version. Replaced files are backed up under `FrostBound-Backups`. Existing room configuration and saves are preserved. Newer local builds are protected against downgrades.

The launcher has its own version number. All players should use the same **mod** version. [Latest full installer and mod release notes](https://github.com/Legion64/FrostBound-Releases/releases)

FrostBound is an independent fork of [SkyCoop](https://github.com/Filigrani/SkyCoop) by Filigrani and REDcat.
