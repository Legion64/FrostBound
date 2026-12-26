# Session-specific scenarios

Use this path when the current suite cannot demonstrate a requested behavior. Prepare one editable copy from the repository root in Windows PowerShell.

```powershell
$case = powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File .\.agents\skills\frostbound-visual-checks\scripts\New-VisualCase.ps1
if ($LASTEXITCODE -ne 0) { throw 'Could not prepare the visual case' }
$case
```

Keep the printed absolute path across shell calls. Edit only the copied check sources under `Output/VisualChecks/Cases/<id>`. The launcher still reads the mod, server, assets and local settings from the project. Keep the temporary scenario with the evidence for reproduction. Promote it to the shared suite only when asked.

## Match the action to the evidence

- **Held gear.** Edit `Scenario.cs` in the copy. Every `Pose` needs a unique filename-safe label because it also names the peer acknowledgement. Check the gear ID, variant and expected grip in the current client source. For instance, insert `new("stowed-flare", "", 0, "None", true),` right after `flare-on` to see whether the effect disappears on unequip. Both clients will record the remote avatar and the player camera. Keep each existing off/on pair adjacent. `Runner/Frames.cs` uses the last variant 0 as the reference and derives the rule from the label prefix. New labels need explicit review even if no pixel rule fires.
- **Motion.** `Probe/VisualProbe.cs` normally waits for at least 15 frames and one simulated second. For a brief strike, lift or turn, capture the relevant event or animation phase with unique labels while it happens. Keep the settled view as a control. Record the phase and remote ID with `Profile.Log`.
- **Other interactions.** Trace the real action in the current client and its server and receiver handlers. Add a bounded phase in `Probe/VisualProbe.cs` after both players are ready and before completion. Drive the action on one role, wait for the other to receive it, capture the result, undo the action and check recovery. Use `Profile.Signal` and `PeerReady` with distinct markers to keep the sender from advancing too early. For example, to test a stove, meet at the same accessible stove, capture it closed, have A use it, inspect the door on B, then have A leave and verify closure. Do not set the observed door angle directly.
- **Additional views.** `Probe/Capture.cs` frames the remote actor and asserts held-light state. For a world object, frame the object and reuse the render-to-texture path with separate labels. For UI, verify that the target layer is actually present in the captured frame. For each extra image, check its existence on the expected side and inspect it directly. The default gallery and report enumerate the stock pose list. Register extra evidence where appropriate or link the individual PNGs.

Retain the private desktop, loopback, profile and audio safeguards, save/quit lifecycle, timeouts and existing failure checks. If an action requires real Steam peers or a view the probe cannot render safely, identify exactly what is unverified. Never relax a threshold to make a new scenario pass.

## Run the copy

Use the original launcher. Pass the same source directory for a later `-Verify` of these images. After modifying the probe or runner, `-SelfTest` can catch build errors before a full launch.

```powershell
powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File .\VisualChecks\Run.ps1 -ChecksSource "$case"
```

Match the new labels against the fresh run's client logs and PNGs before reporting results. Link `../Cases/<id>/Scenario.cs` and any other customized source from the run's `review.md`. For a later review, use that link to identify the case. Running the default verifier on a custom capture can silently skip extra frames.
