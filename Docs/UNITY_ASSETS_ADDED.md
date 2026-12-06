# Unity source foundation added

The working branch contains an initial online Battle Royale source foundation under `Assets`:

## Runtime systems
- Unity Services initialization and anonymous Authentication sign-in.
- Relay-backed Lobby create, quick-join, invite-code join, heartbeat, match-start metadata, host-disconnect cleanup and leave handling. Player-hosted Relay rooms are intentionally capped at 16.
- Dedicated Server build bootstrap using Unity Multiplay Hosting allocation/deallocation events, server query protocol updates, server-side connection approval and a 60-player connection cap.
- Online Lobby UI controller for create, quick join, invite-code join, leave and status display.
- Server-write-only replicated player kills, placement, alive and team state.
- Server-authoritative health, armor, elimination and alive-state synchronization.
- Server-authoritative CharacterController movement driven by owner-submitted, rate-limited mobile joystick/look/jump input.
- Owner-local third-person follow camera with touch-look input and collision avoidance.
- UGUI virtual joystick and touch-look pointer handlers for mobile movement and camera control.
- Server-authoritative hitscan fire requests, fire-rate limiting, magazine/reserve ammo and reload.
- Server-side spawn assignment using authored spawn points or a fallback radius.
- Match waiting/countdown/in-progress/finished state, per-player elimination placement and winner tracking.
- Shrinking safe zone with horizontal distance checks, fractional damage accumulation and throttled radius replication.
- Server-validated one-use ammo, armor and health pickups.
- Replicated TMP HUD presenter for match, alive count, countdown, winner, health, armor, ammo and kills.
- Mobile UI button bridges for fire, reload and loot pickup.

## Unity Editor tooling
- `Aaravali/Build Online Main Menu` creates the persistent NetworkManager/UnityTransport root, services and Relay managers, a registered capsule player prefab with CharacterController/movement/camera components, EventSystem and a working create/quick-join/invite-code/leave menu.
- `Aaravali/Generate Aravalli Greybox World` creates a procedural 1.2 km terrain, village blockout, rock outcrops, dirt-road blockout, 60 spawn markers, registered ammo/armor/health loot prefabs and 36 scattered scene pickups, plus scene NetworkObjects for spawn, zone and match managers. It is a greybox, not final art.
- `Aaravali/Validate Active Scene Setup` audits the active scene's NetworkManager, transport, player prefab components and gameplay managers.

## Integration still required
1. Open with the Unity version recorded in `ProjectSettings/ProjectVersion.txt` and restore packages.
2. Open `01_MainMenu` and run `Aaravali > Build Online Main Menu`; save the scene. This creates the single persistent NetworkManager root and menu UI.
3. Open `03_BattleRoyale_Aravalli` and run `Aaravali > Generate Aravalli Greybox World`; save the scene. Do not add a second NetworkManager to this gameplay scene.
4. Inspect the generated player prefab and server-authoritative NetworkTransform; add final character art, animation and camera polish.
5. Inspect the generated scene NetworkObjects, spawn transforms, safe-zone radius and loot placements.
6. Build the gameplay Canvas and wire the HUD, virtual joystick, touch-look, jump, fire, reload and pickup controls.
7. Confirm the host menu scene loads the gameplay scene through NGO scene management; test clients joining from the menu.
6. Build the online menu Canvas and assign fields/buttons to OnlineLobbyUI; build the gameplay Canvas and assign TMP labels to BattleRoyaleHUD; wire joystick/look/jump/fire/reload/pickup controls to the mobile input bridge methods.
9. Deploy a Linux Dedicated Server build, configure Matchmaker allocation and perform two-device/60-client tests.
10. Replace greybox geometry with final Aravalli art; add full weapons/animation/audio, settings, optimization and Android release signing.
11. Verify server readiness/deallocation, two-device joins and 60-client capacity. The source bootstrap is present, but deployment and load testing remain unverified.

## Verification boundary

Python source validation and source-contract tests are static checks only. They do not compile C# against Unity packages or simulate gameplay. No Unity Editor compile, complete playable scene, Android APK, two-device service test, dedicated-server deployment or 60-client load test is claimed by this branch yet.
