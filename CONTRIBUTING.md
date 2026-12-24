# Contributing to FrostBound

## During development

Write English commits following [Conventional Commits 1.0.0](https://www.conventionalcommits.org/en/v1.0.0/). Use a scope when helpful, as in `fix(launcher): preserve settings during repair`. Mark breaking changes with `!` or a `BREAKING CHANGE:` footer and explain the migration.

Keep versions unchanged. Add a concise bullet to [the changelog](CHANGELOG.md) under the affected product's Unreleased section. Group related commits into one outcome. Describe what changed for players or server hosts. Record shared changes for each affected product.

Use Features, Fixes, Improvements, Performance, Breaking Changes, Removed, Security and Maintenance as applicable. Include migration steps for incompatible changes.

## Steam update alerts

On the default branch, **Watch The Long Dark updates** checks the public Steam branch twice an hour via SteamCMD API. Run it manually from Actions to check sooner. Enable GitHub Issues and allow the workflow to write issues. Set the STEAM_DISCORD_WEBHOOK Actions secret to a Discord channel webhook. Select test_discord on manual dispatch to send a test without creating an issue. Keep the bot delivery comment so the watcher can distinguish delivered alerts from failed attempts.

Build 27218006 is the initial observation. Each other build gets one review issue. Keep the hidden first line of the issue body when editing so closed reviews stay deduplicated. API failures fail the job. The watcher never changes player access, versions or releases.

## Pull requests and automated checks

Create a branch from the latest `main` and open a pull request. Use Conventional Commits for every non-merge commit and the PR title. The title becomes the squash commit subject. Keep the branch current. The repository owner can merge a PR after the required checks pass without a second reviewer.

- Windows CI builds the mod, launcher and installers. It runs offline network, Steam, relay, upgrade, repair and uninstall checks.
- CodeQL scans C#, JavaScript, Python and GitHub Actions. Gitleaks checks secrets. Dependabot proposes NuGet and GitHub Actions updates in separate PRs.
- The **Commit and changelog checks** workflow shows both Unreleased sections in the **Categorized changelog** job summary. Download the `changelog-draft` artifact or run `node .github/scripts/quality.mjs changelog` to generate `Output/CHANGELOG.md` locally with a full checkout and tags.

Use `mod`, `launcher` or `shared` scopes to explicitly route a bullet. Other scopes use changed paths. Changes confined to repository infrastructure appear under both products. Use `feat`, `fix`, `perf`, `refactor`, `security`, `remove`, `docs` or `revert` for specific categories. Other types go under Maintenance. Breaking changes take priority. Handwritten notes take precedence over matching generated bullets.

The draft compares first-parent history against the nearest reachable product tag on that history (`v*` for the mod and `setup-v*` for the launcher). Before the first release, the root import is covered by the handwritten notes. Keep source tags aligned with published builds. Review draft entries before publication, especially reverts and related changes. Generation does not commit files, change versions, create tags or publish releases.

Run `node --test .github/scripts/quality.test.mjs` and `node .github/scripts/quality.mjs check` locally with Node.js 22 or newer and an up-to-date `origin/main`.

## Preparing a requested release

1. Identify the previous published build of the same product and its source revision. Compare that revision through the release candidate against the pending bullets. Include changes made before changelog tracking began. Check the actual diff for reversions, duplicates and omissions. If the baseline is unknown, flag it before claiming complete coverage.
2. Choose one version for the full set of changes. Track the mod and launcher independently. Under [Semantic Versioning](https://semver.org/), use major for incompatible public API changes after 1.0, minor for compatible features and patch for compatible fixes. During 0.x alpha, advance the minor for new features or incompatible changes and highlight compatibility breaks. Use patch for compatible fixes. Increment the alpha counter only for another requested preview of the same target.
3. Draft the release notes in `Packaging/Release.md` for the mod or `Packaging/LauncherRelease.md` for the launcher. Include the previous and new versions, category headings and one bullet per change. Omit empty categories and keep installation instructions separate. Verify the notes against the tested build.
4. Publish only when requested. After publication, archive the released bullets under a dated version heading in CHANGELOG.md and retain a fresh Unreleased section. Leave pending changes for other builds intact.

Use **FrostBound Mod vX.Y.Z-alpha.N** and **FrostBound Launcher vX.Y.Z-alpha.N** as release titles. Keep descriptions focused on categorized changes. Installation instructions belong in the README.

Publish both prereleases in `Legion64/FrostBound`. The mod tag triggers the full installer workflow. For the launcher, run Windows CI manually on the approved revision and attach both tested files from the launcher artifact to the same `setup-vX.Y.Z-alpha.N` prerelease. Preserve the names `FrostBound-Setup.exe` and `FrostBound-Launcher.exe` and verify both SHA-256 digests before announcing the release.
