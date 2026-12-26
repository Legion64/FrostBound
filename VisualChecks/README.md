# Local two-player visual checks

## Interactive preview

Run `./VisualChecks/Run.ps1 -Live` in an interactive Steam session to open a separate playable window with the current mod. A second copy runs silently on a private desktop. Both copies use temporary profiles and join a two-player loopback server automatically. The installed game can stay open. The preview does not connect to that game or publish a Steam lobby. Allow about 10 GB of temporary space and enough memory for both extra clients.

The viewer starts facing the actor in LakeRegion at 01:00. The preview keeps the time of day fixed so you can compare lighting at the same spot. Walk around the actor to inspect its grip and lighting. Both games are muted. The actor sends normal held-item updates without consuming inventory. It starts by striking a match every 6.5 seconds. Use a second PowerShell window in the repository root to change the demonstration.

| Command | Result |
| --- | --- |
| `./VisualChecks/Control.ps1 night` | Switch to 01:00 without changing the held item |
| `./VisualChecks/Control.ps1 day` | Switch to noon without changing the held item |
| `./VisualChecks/Control.ps1 match` | Repeat the strike with 1.5 seconds unlit and 5 seconds lit |
| `./VisualChecks/Control.ps1 hold` | Strike once and keep the flame visible |
| `./VisualChecks/Control.ps1 bow-shot` | Turn sideways, equip a bow, draw, aim and fire one arrow |
| `./VisualChecks/Control.ps1 bow-loop` | Repeat the shot up to eight times. Use `empty` to stop |
| `./VisualChecks/Control.ps1 match-off` | Hold the unlit match and box |
| `./VisualChecks/Control.ps1 empty` | Put the item away |
| `./VisualChecks/Control.ps1 status` | Check the latest server observations |
| `./VisualChecks/Control.ps1 screenshot` | Save the background player's current camera view as a 1920 × 1080 PNG and print the path |
| `./VisualChecks/Control.ps1 viewer-shot` | Save the playable window's main camera to the run's `A` folder |
| `./VisualChecks/Control.ps1 give-flashlight` | At night, start an aurora for both players, equip a flashlight on the playable character, recharge it and switch it on. Repeat to recharge it |
| `./VisualChecks/Control.ps1 stop` | Close the preview and release the temporary profiles |

The other pose labels in `Scenario.cs` also work, including `flare-on`, `torch-on`, `lantern-on` and `flashlight-high`. To select a specific session, append `-Run` and the run folder name. Press F10 in the playable window after meeting the actor to end the session. Keep the runner open until it exits. The live session keeps local logs under `Output/VisualChecks` and does not create an automated pass or fail report.

For close-up grip checks, use `Control.ps1 day` followed by `Control.ps1 bow`, `Control.ps1 scrap-knife` or `Control.ps1 rabbit`. Use `Control.ps1 empty` to check that the model disappears.

After both players meet, use `screenshot` to capture the background game's main camera without changing the current pose. Images stay in the run's `B` folder. Both camera commands exclude screen-space UI. Most poses send held gear to the viewer without equipping a first-person item on the actor. The two shooting commands use a real bow and arrows from the actor's temporary inventory. The actor cancels the shot if the viewer stands in the firing line. To compare a real inventory flashlight on both sides, send `empty`, then `give-flashlight`. Once equipped, the viewer controls the flashlight and normal gameplay sends its state to the background player.

## Automated checks

From the repository root in 64-bit Windows PowerShell, run

```powershell
./VisualChecks/Run.ps1
```

Use the supported Windows Steam build of The Long Dark and the .NET 10 SDK with its desktop runtime. Sign in to Steam, launch FrostBound normally once to populate MelonLoader's interop cache, then close the game. Allow about 10 GB free in the Windows temporary directory for two disposable copies. The runner refuses to start if a game is already running or its interop cache is stale.

The test uses Unity [batch mode](https://docs.unity3d.com/6000.0/Documentation/Manual/PlayerCommandLineArguments.html) with Direct3D 11 on a separate, non-input [Windows desktop](https://learn.microsoft.com/en-us/windows/win32/winstation/desktops). Both clients run below normal priority with a 30 FPS target. They need an interactive Steam session and a working GPU. Graphics-free mode cannot render these checks. CPU, GPU, disk and memory use may still be noticeable. No window activation, keyboard or mouse automation is needed.

If Steam lives elsewhere, pass `-Game 'D:\SteamLibrary\steamapps\common\TheLongDark'`. Use `-DotNet` for a specific SDK host and `-Packages` for a populated offline NuGet cache. Optional machine defaults are the `dotnet` and `packages` string properties in ignored `Output/VisualChecks/local.json`. Command-line options take precedence.

In Codex, use [`$frostbound-visual-checks`](../.agents/skills/frostbound-visual-checks/SKILL.md) to choose checks from the current conversation, run both clients and inspect the resulting frames. For a [one-off scenario](../.agents/skills/frostbound-visual-checks/references/session-scenarios.md), `-ChecksSource` selects a trusted copy of `Scenario.cs`, `Probe` and `Runner` for play, `-SelfTest` or `-Verify`. The mod and server still build from this checkout.

## Reading a run

The automated session sends a red ski jacket to each observer so the avatar color check works with any starting outfit. This leaves the inventory and interactive preview unchanged.

Open `Output/VisualChecks/<run>/index.html` for both views, or `result.json` for the verdict, process exits, mute samples, save checks and pixel counts. Each client records 13 observer frames and five renders from the player camera. The latter exclude screen-space UI. Compare `torch-off`, `torch-on` and `torch-out` to check that the halo disappears. Probe, loader, Unity and server logs stay local. They can contain local paths and player details. Review them before sharing.

A full run returns zero only after both players reach LakeRegion alive, send and receive each state, save, return to the main menu with the Steam invite listener active and quit cleanly with it released. A timeout or crash fails the run even when all PNGs exist. The runner compares the names, modification times and SHA-256 hashes of normal Survival and ServerSaves files, plus the console log and history, before and after the run.

```powershell
# Recheck the latest run's PNGs without starting the game or changing the report.
$run = Get-ChildItem ./Output/VisualChecks -Directory -Filter '20*' |
    Sort-Object Name -Descending | Select-Object -First 1
./VisualChecks/Run.ps1 -Verify $run.FullName

# Build both tools and test the pixel rules offline, as in Windows CI.
./VisualChecks/Run.ps1 -SelfTest
```

The real-game check is opt-in. A local pre-push hook can run `powershell.exe -NoProfile -File ./VisualChecks/Run.ps1` and propagate its exit code. No hooks are installed automatically. A successful image recheck only covers the PNGs. It cannot override a failed shutdown or a failed save in the original report.

## What the check exercises

- The runner builds the current source in a temporary folder and starts the real FrostBound server on loopback. A current-user-only pipe passes the ephemeral session key to each client. No Steam lobby is published. This does not test Steam Relay, invitations between accounts, inventory input or fuel consumption.
- A test-only MelonLoader probe checks the run directory, private desktop and graphics device before joining. It redirects the game profiles, skips console history I/O and silences Unity and Wwise. Windows also mutes audio sessions belonging to the two launched PIDs. The system master volume and other apps are left alone.
- Unity never presents the end-of-frame save thumbnail in batch mode. The probe cancels only that thumbnail in the temporary profiles. The normal asynchronous save, disconnect and shutdown paths must finish.
- Both clients send gear through `ClientSend.SendHoldingGear`. They wait for the remote variant, a live animator and a second of simulation before capturing. Both must finish the same pose before advancing. The probe checks grip and light state, including both flashlight ranges.
- The runner checks dimensions, image contrast and the test avatar. Paired frames measure flare core, torch glow, misplaced particles, match flame and lantern lighting. Thresholds depend on the fixed camera, meeting point and default outfit. Inspect both sides before adjusting them in `Runner/Frames.cs`. New states belong in `Scenario.cs`.
- The probe is built and copied only into temporary game directories. A Windows job closes any remaining test processes if the runner fails. The script removes its marked working folder after the run. The installed game, mod packages and release versions are left untouched.
