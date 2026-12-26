---
name: frostbound-visual-checks
description: "Run FrostBound visual tests with two silent local The Long Dark clients. Use for in-game verification of this session's changes, reproducing a co-op visual bug, or reviewing two-player captures (görsel test, iki client ile kontrol)."
---

# FrostBound visual checks

Turn the current conversation into observable checks, run them in the working tree, and inspect the rendered evidence yourself. Use the repository root for shell commands. For a request confined to planning or reviewing an existing run, stay within that scope.

## Identify what to test

1. Read the user's latest scope, earlier bug descriptions, screenshots, intended fixes and work actually completed in this session. Drop cancelled ideas. Include relevant changes already committed during the session.
2. Check `git status --short`, `git diff HEAD -- <relevant paths>` and the contents of relevant new files. The checkout may include unrelated work. Use the conversation to decide what belongs. When context is sparse, infer a small set from the visible changes and state the assumption. Ask for a target only if none can be inferred and the user hasn't requested the standard suite.
3. Briefly list the planned checks in the user's language. For each, identify the actor, the action or transition, what the other client should see, and what would prove a regression. Include cleanup or reversal when relevant. For example, A lights a flare, B sees sparks at the raised tip with none at the knees, then B sees the light disappear when A puts it away.

## Choose and run the scenario

Read [the runner guide](../../../VisualChecks/README.md), [the current poses](../../../VisualChecks/Scenario.cs) and the relevant capture code. Map each target to an actual action, camera and piece of evidence.

- Use the stock run for covered cases. It sends held gear over loopback and checks saving and shutdown. A pose after settling cannot prove a transient animation. The player camera omits screen-space UI. Loopback does not exercise Steam Relay or inventory input.
- For missing actions, views or timing, follow [session-specific scenarios](references/session-scenarios.md) to prepare a temporary test before launching. Exercise the changed path. A passing stock run cannot establish an unrelated result.
- Batch related cases into one launch when possible. Keep both clients on the private desktop with audio silenced and isolated profiles. Leave the user's running game, desktop, input, master volume and installed files alone. Keep GPU rendering enabled.

Use 64-bit Windows PowerShell in the interactive Steam session with a supported game, current MelonLoader cache, .NET 10 desktop runtime and SDK, and about 10 GB of temporary space. Use the runner's existing machine defaults or its documented arguments. If the sandbox cannot access the interactive desktop, request the necessary execution permission for this command.

```powershell
powershell.exe -NoProfile -NonInteractive -ExecutionPolicy Bypass -File .\VisualChecks\Run.ps1
```

For a custom run, append `-ChecksSource "$case"`. Record the exact folder printed after `Visual check results in` and the process exit code. Allow the build, copies, game timeout and cleanup to finish. On failure inspect that run's logs, address test setup issues and retry only when something relevant changed. Respect any user limit on launches. If the environment blocks play, report the blocker. `-SelfTest` builds the tools and runs synthetic controls. `-Verify <run-directory>` only rechecks saved images. Neither provides fresh gameplay evidence.

## Review both clients

- Read `result.json` and any errors in `host.log`, `A/probe.log`, `B/probe.log` and the relevant loader or player logs. Check that both clients were alive, saved, exited cleanly, stayed silent and left focus, console files and normal saves untouched. Distinguish a recorded zero peak from missing audio samples.
- Open the relevant PNGs with the image viewer. In `A/<label>.png` A observes B. In `B/<label>.png` B observes A. Inspect the matching `player-<label>.png` when captured. Compare before, during and after in the same run. Check the specific pose, alignment, lighting, clipping and residual effects implicated by the session. Use logs to confirm whose action and which state the image shows.
- Judge each target separately. Mark **PASS** with observed evidence, **FAIL** for a reproduced defect, **INCONCLUSIVE** for ambiguous or missing views, or **BLOCKED** for an action that could not run. A bad image can fail a green runner. A good image cannot erase a crash, failed save, or other runner error. Keep unexercised paths explicit.
- Report the overall run status, each target's expected and observed behavior, affected side and links to the decisive frames, `index.html` and `result.json` when available. For a fresh custom run, save a short `review.md` next to the report linking the case source and key images so another session can recover the scope. Leave the runner's verdict intact. Keep raw logs local.
