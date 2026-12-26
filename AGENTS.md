# FrostBound

## Agent workflow

- Treat `main` and its checkout as read-only. Use them only for research, inspection or review that leaves files unchanged. Never edit, stage, commit, stash or clean there. Never update local or remote `main` or merge a PR into it.
- Before making any change, including fixes, tests, docs and configuration, run `git worktree list` and `git fetch origin main`. Give each independent task its own branch and linked worktree outside the main checkout with `git worktree add --no-track -b <branch> <path> origin/main`. Reuse an existing task worktree only when continuing that same task.
- Verify the worktree path and branch with `git rev-parse --show-toplevel` and `git branch --show-current`. Run all edits, builds, tests and commits there. Leave other worktrees and their pending changes untouched.
- Run the relevant checks, push only the task branch and open a PR targeting `main` from that branch. For follow-up changes, update the same PR. Verify the PR includes the latest commit and return its link. Leave merging to the repository owner.
- If worktree setup, push or PR creation is blocked, preserve the work and report the blocker. A local commit or pushed branch alone does not complete the task.

## Versions and release notes

- Follow [CONTRIBUTING.md](CONTRIBUTING.md) for commits, versioning and release notes.
- Keep the current mod and launcher versions unchanged during feature work, fixes, builds, tests and commits. This includes prerelease counters, installer metadata and version tags.
- Skip CHANGELOG.md for changes limited to internal agent workflows. For other changes, record categorized bullets under the appropriate Unreleased heading. Preserve other pending entries and existing release notes.
- Change versions only when the user explicitly requests versioning or release preparation. Publish only on explicit request. Pushing a mod version tag triggers publication.
