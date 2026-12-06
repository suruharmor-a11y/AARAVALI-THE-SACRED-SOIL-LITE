# Unity source foundation added

The working branch contains an initial online Battle Royale source foundation under `Assets`:

## Runtime systems
- Unity Services initialization; client builds use anonymous Authentication sign-in, while Dedicated Server builds use server-side UGS initialization.
- Relay-backed Lobby create, quick-join, invite-code join, heartbeat, match-start metadata, host-disconnect cleanup and leave handling. Player-hosted Relay rooms are intentionally capped at 16.
- Dedicated Server build bootstrap using Rocket Science Multiplay Hosting allocation/deallocation events, server query protocol updates, server-side connection approval and a 60-player connection cap.
- Online Lobby UI controller for create, quick join, invite-code join, leave and status display.
- Server-write-only replicated player kills, placement, alive and team state.
- Server-authoritative health, armor, elimination and alive-state synchronization.
- Server-authoritative CharacterController movement driven by owner-submitted, rate-limited mobile joystick/look/jump input.
- Owner-local third-person follow camera with touch-look input and collision avoidance.
- UGUI virtual joystick and touch-look pointer handlers for mobile movement and camera control.
- Server-authoritative three-weapon loadout (Assault Rifle, SMG, Sniper Rifle), weapon switching, per-weapon magazine/reserve ammo, hitscan fire and reload.
- Server-side spawn assignment using authored spawn points or a fallback radius.
- Match waiting/countdown/in-progress/finished state, per-player elimination placement and winner tracking.
- Shrinking safe zone with horizontal distance checks, fractional damage accumulation and throttled radius replication.
- Server-validated one-use ammo, armor and health pickups.
- Replicated TMP HUD presenter for match, alive count, countdown, winner, health, armor, ammo and kills.
- Mobile UI button bridges for fire, reload and loot pickup.

## Unity Editor tooling
- `Aaravali/Build Online Main Menu` creates the persistent NetworkManager/UnityTransport root, services and Relay managers, a registered capsule player prefab with CharacterController/movement/camera components, EventSystem and a working create/quick-join/invite-code/leave menu.
- `Aaravali/Build Mobile Gameplay HUD` creates a portrait HUD with weapon/ammo/health/match status, virtual joystick, touch-look surface and persistent fire/reload/pickup/jump/weapon-switch button callbacks.
- `Aaravali/Generate Aravalli Greybox World` creates a procedural 1.2 km terrain, village blockout, rock outcrops, dirt-road blockout, 60 spawn markers, ammo/armor/health loot prefabs and 36 placed scene pickups, plus scene NetworkObjects for spawn, zone and match managers. It is a greybox, not final art.
- `Aaravali/Build Android Development APK` builds a development-only ARM64 APK when Android Build Support is installed.
- `Aaravali/Build Linux Dedicated Server` builds a headless Linux server target for Rocket Science Multiplay when Linux Dedicated Server Build Support is installed.
- `Aaravali/Validate Active Scene Setup` audits the active scene's NetworkManager, transport, player prefab components and gameplay managers.

## Integration still required
1. Open with the Unity version recorded in `ProjectSettings/ProjectVersion.txt` and restore packages.
2. Open `01_MainMenu`, run `Aaravali > Build Online Main Menu`, then save the scene. This creates the single persistent NetworkManager/UnityTransport root, player prefab and online room UI.
3. Open `03_BattleRoyale_Aravalli`, run `Aaravali > Generate Aravalli Greybox World`, then save the scene. Do not create another NetworkManager in the gameplay scene.
4. Inspect the generated scene NetworkObjects, spawn transforms, safe-zone radius and loot placements; tune them for the finished map.
5. Run `Aaravali > Build Mobile Gameplay HUD` in the gameplay scene and save it. Inspect its layout and test the joystick, touch-look, jump, fire, reload and pickup controls on a phone.
6. Verify that creating a host room from the menu loads the gameplay scene through NGO scene management and that clients joining from the menu synchronize into it.
7. Configure Unity Dashboard project linkage, Authentication, Lobby, Relay, Matchmaker Cloud Code and Rocket Science Multiplay.
8. Deploy a Linux Dedicated Server build and configure the Rocket Science Multiplay fleet and Matchmaker Cloud Code allocation flow.
9. Replace greybox geometry with final Aravalli art; add final player models/animation, weapons, audio, settings, optimization and Android signing.
10. Run the Editor build menus only after the generated scenes and prefabs are saved. The Android menu creates a development APK, not a store-signed release; configure a private keystore for release signing.
11. Verify server readiness/deallocation, two-device joins and a 60-client load test. Source support exists, but deployment and load testing remain unverified.

## Verification boundary

Python source validation and source-contract tests are static checks only. They do not compile C# against Unity packages or simulate gameplay. No Unity Editor compile, complete playable scene, Android APK, two-device service test, dedicated-server deployment or 60-client load test is claimed by this branch yet.
