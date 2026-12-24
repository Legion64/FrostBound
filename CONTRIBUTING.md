# Contributing to FrostBound

## During development

Write English commits following [Conventional Commits 1.0.0](https://www.conventionalcommits.org/en/v1.0.0/). Use a scope when helpful, as in `fix(launcher): preserve settings during repair`. Mark breaking changes with `!` or a `BREAKING CHANGE:` footer and explain the migration.

Keep versions unchanged. Add a concise bullet to [the changelog](CHANGELOG.md) under the affected product's Unreleased section. Group related commits into one outcome. Describe what changed for players or server hosts. Record shared changes for each affected product.

Use Features, Fixes, Improvements, Performance, Breaking Changes, Removed, Security and Maintenance as applicable. Include migration steps for incompatible changes.

## Preparing a requested release

1. Identify the previous published build of the same product and its source revision. Compare that revision through the release candidate against the pending bullets. Include changes made before changelog tracking began. Check the actual diff for reversions, duplicates and omissions. If the baseline is unknown, flag it before claiming complete coverage.
2. Choose one version for the full set of changes. Track the mod and launcher independently. Under [Semantic Versioning](https://semver.org/), use major for incompatible public API changes after 1.0, minor for compatible features and patch for compatible fixes. During 0.x alpha, advance the minor for new features or incompatible changes and highlight compatibility breaks. Use patch for compatible fixes. Increment the alpha counter only for another requested preview of the same target.
3. Draft the release notes in `Packaging/Release.md` for the mod or `Packaging/LauncherRelease.md` for the launcher. Include the previous and new versions, category headings and one bullet per change. Omit empty categories and keep installation instructions separate. Verify the notes against the tested build.
4. Publish only when requested. After publication, archive the released bullets under a dated version heading in CHANGELOG.md and retain a fresh Unreleased section. Leave pending changes for other builds intact.
