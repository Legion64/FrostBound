### 🎒 Portable launcher

- Added **FrostBound-Launcher.exe** alongside **FrostBound-Setup.exe**. The standalone launcher runs without setup or Start menu shortcuts.
- Portable updates save a verified EXE to a folder you choose. The installed edition still updates and restarts through setup.

### 🔄 Updates and repair

- Check for mod and launcher updates independently in the public FrostBound repository.
- Verify download sizes and SHA-256 digests before applying updates.
- Repair missing files or remove the mod offline while preserving saves, settings and shared dependencies.

### 📡 Steam Relay

- Check relay readiness at startup, after a game folder change and on demand. Local play stays available if the check fails.

### 🛠️ Fixes

- Distinguish an empty release list from a failed GitHub connection.
- Compare alpha builds numerically and exclude legacy stable releases from update prompts.
