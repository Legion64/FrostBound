### ❄️ Survival co-op

- Host a Survival world for up to eight players. The host keeps the save between sessions.
- Browse public and password-protected Steam lobbies or join friends with a room code.
- See who’s online with **Tab** and check room details and relay connections with **Insert**.

### 📡 Steam networking

- Route remote connections through Steam Datagram Relay and use optional voice chat.
- Share the region and player count through Steam Rich Presence without exposing lobby credentials.
- Update LiteNetLib to 2.1.6 across the client, server and full installer.

### 🔐 Security and compatibility

- Generate a unique connection key for each session and share it only with admitted players.
- **Breaking change** — The new Steam room protocol requires everyone in the lobby to use the same mod build. Older clients cannot join.

### 🛠️ Fixes

- Opening room details no longer triggers an F8 screenshot.
- Upgrades back up and remove the obsolete Relay Probe and legacy SkyCoop files.
