## Mod · 0.2.0-alpha.1 → 0.3.0-alpha.1

Use the same build on every PC. Back up your saves before playing.

### Features

- Name a world once and choose a new server name each time you host it. Existing saves and characters stay tied to the world.

### Fixes

- Keep the camera still while browsing servers with a mouse or gamepad.
- Skip the repeated sandbox naming prompt for joining players.
- Show other players' lit matches, flares, torches, lanterns and flashlights, including special variants and both flashlight beams. Restore the light and aim when entering a region.
- Light up the front glass of other players' flashlights on both low and high beam.
- Hang other players' lanterns upright from the raised handle and soften the light on nearby snow.
- Align weapons, tools, flashlights and small items with other players' hands. Keep bows between both hands and carry rabbits by a hind foot.
- Raise the arm and animate the grip when another player holds an item. Keep the flashlight pointed in their viewing direction.
- Keep other players' skin inside jackets, long sleeves and gloves when they bend their arms or draw a bow.
- Keep baseball caps and rabbitskin hats in place when other players raise their arms.
- Lower the empty bow to the left hip and relax the other hand between shots.
- Keep flare and torch flames at the burning tip when looking up or down. Show other players striking a match and shielding its flame with their other hand.
- Keep smoke and sparks at another player's raised flare or torch instead of spawning them beside their legs.
- Remove the orange glow from other players' unlit and extinguished torches.
- Leave the stove door slightly open while another player uses it and close it fully when they leave, even if the opening animation is still playing.
- Charge fatigue for the time spent breaking down items without compounding the cost every frame.
- Restore normal screen brightness after tearing down curtains or finishing other work during accelerated time.
- Clear the dimmed screen after breaking down an object while another player stays idle.
- Let players use unoccupied tables and other furniture, including in separate instances of the same building.
- Return to the correct outdoor region and entrance after teleporting to a player inside a building, including instanced cabins.
- Keep the game paused during scene loading while the player and camera are being replaced.
- Pick up Steam invites with the game running and wait for startup screens to finish before joining. During play, accepted invites wait until you return to the main menu.
- Close FrostBound's Steam connections before the game shuts down Steam to prevent crashes on exit. Avoid a missing mission error when returning to the main menu from multiplayer Survival.

### Improvements

- Show other players nocking arrows, drawing the bow, aiming, relaxing the string and releasing a shot.
- Show the room code and Steam Relay status only when you press Insert.

### Maintenance

- Windows CI can now finish release builds while mutation tests run separately.
- Check for regressions in match ignition, bow release, cabin exits and the glow of extinguished torches.
- Use a consistent jacket for the automated avatar check so random starting clothes cannot cause a false failure.
- Add a silent local two-player visual check for held lights, saving and shutdown. Windows CI builds the check and tests the image rules offline.
- Add a local preview room with a playable window and a second game that repeats match strikes or holds equipment on command. Switch between night and day to compare lighting. Both games use temporary saves.
- Capture either player's camera in a live preview room and give the playable character a charged flashlight to compare both views.
- Preview weapons, tools, small items and rabbits on the second player in the local test room.
- Let the preview actor equip a bow and shoot real arrows across the test area.
- Add a project skill that turns session changes into two-player visual checks and reviews both clients' screenshots. One-off scenarios run separately from the shared suite.

## Launcher · 0.2.0-alpha.1 → 0.3.0-alpha.1

### Maintenance

- Bundle FrostBound 0.3.0-alpha.1 in both the installed and portable launchers.
- Windows CI can now upload tested launcher and setup packages while mutation tests run separately.

## Testing scope

Two game clients ran locally over loopback. Steam invites and Relay routing between separate accounts have not been tested live for this alpha.
