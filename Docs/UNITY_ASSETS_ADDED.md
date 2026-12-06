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
- `Aaravali/Generate Aravalli Greybox World` creates a procedural 1.2 km terrain, village blockout, rock outcrops, dirt-road blockout, 60 spawn markers, registered ammo/armor/health loot prefabs and 36 scattered loot pickups, NetworkManager/UnityTransport, a registered capsule player prefab with CharacterController, movement and camera scripts, and scene NetworkObjects for spawn, zone and match managers. It is a greybox, not final art.
- `Aaravali/Validate Active Scene Setup` audits the active scene's NetworkManager, transport, player prefab components and gameplay managers.

## Integration still required
1. Open with the Unity version recorded in `ProjectSettings/ProjectVersion.txt` and restore packages.
2. Create and configure a NetworkManager with UnityTransport, a registered player NetworkObject prefab and server-authoritative NetworkTransform.
3. The world generator creates a capsule player prefab with NetworkObject, NetworkTransform, CharacterController, health/armor, player state, combat and mobile input components. Inspect it and add final character art/animation/camera.
4. The world generator creates scene NetworkObjects for MatchStateManager, BattleRoyaleZoneController and BattleRoyaleSpawnManager, and assigns 60 spawn transforms. Inspect their serialized values and tune them to the final map.
5. Create networked loot prefabs with NetworkObject, collider and WorldLootPickup; register them for spawning.
6. Build the online menu Canvas and assign fields/buttons to OnlineLobbyUI; build the gameplay Canvas and assign TMP labels to BattleRoyaleHUD; wire joystick/look/jump/fire/reload/pickup controls to the mobile input bridge methods.
7. Configure Unity Dashboard project linkage, Authentication, Lobby and Relay; perform two-device tests.
8. Author the complete Aravalli map, player visuals/animation, weapons, loot distribution, audio, menus, settings, touch movement/aim, Android build and optimization.
9. Link the Unity project to a Multiplay fleet/build configuration, deploy a Linux Dedicated Server build, configure Matchmaker allocations and verify server readiness, deallocation and two-device joins. The source bootstrap is present, but deployment and load testing remain unverified.

## Verification boundary

Python source validation and source-contract tests are static checks only. They do not compile C# against Unity packages or simulate gameplay. No Unity Editor compile, complete playable scene, Android APK, two-device service test, dedicated-server deployment or 60-client load test is claimed by this branch yet.
