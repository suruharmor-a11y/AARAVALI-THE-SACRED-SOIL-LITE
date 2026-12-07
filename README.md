# ARAVALI: THE SACRED SOIL – Lite

Unity 6 online Battle Royale project — evolving source foundation.

## Multiplayer security

Server-authoritative combat, movement, vehicles, loot, doors, match state and Cloud Code secret handling are documented in [Docs/SECURITY_HARDENING.md](Docs/SECURITY_HARDENING.md). Direct dedicated-server DTLS certificate setup is documented in [Docs/DEDICATED_SERVER_DTLS_SETUP.md](Docs/DEDICATED_SERVER_DTLS_SETUP.md). This is source-level hardening, not a claim of commercial anti-cheat or verified production security.

## Current verified repository state

- Default branch: `main`.
- Working branch: `feature/unity6-online-foundation`.
- Runtime source currently includes Unity Services authentication bootstrap, Relay Lobby create/quick-join/invite-code join, replicated player state, health/armor/elimination, server-authoritative player movement, Assault Rifle/SMG/Sniper Rifle loadout and switching, hitscan combat/reload, health/armor/ammo loot pickup, squad-aware spawn assignment (15 four-player clusters), a server-enforced 60-player squad cap, match countdown/winner/placement tracking, three server-authoritative Jal/Zameen/Jungle capture objectives with contested capture and hold scoring, and a match-gated shrinking safe zone with a server-replicated drifting center, visible client-side boundary ring and fractional damage accumulation. Online Lobby UI controller, TMP-based replicated HUD presenter, server-authoritative player movement, owner-local TPS/FPP camera with free-look and smooth optic zoom, per-scope camera/ADS/gyro sensitivity, gyroscope modes, server-authoritative sprint/crouch/prone/peek movement, tap/hold dual-side fire, reload, weapon switch, loot and door interaction, three-slot draggable HUD customization, a north-up tactical minimap with local-player and squad-colored Jal/Zameen/Jungle objective markers, an on-demand minimap camera, RAM-tier Android quality/frame-rate defaults, and network vehicle enter/exit/drive controls are included as source and Editor generation logic. An Editor menu validator audits the active scene and player prefab setup.
- Three minimal scene bootstrap files and Unity project metadata/build settings are present. The One-Click generator now authors and validates all three scenes: the Main Menu with Relay and optional direct IPv4 controls, a shared pre-match Lobby with host-only Start Battle/Leave actions, and the Battle Royale scene with a 60-point squad spawn array, safe zone, scene-synchronized loot, three network vehicles, doors, Mewar/Aravalli landmark markers, HUD and minimap wiring. These Editor-generated assets still require Unity Editor execution and compile/device validation; the source generator itself has not yet been run in this environment.
- Static validation and gameplay source-contract tests run in GitHub Actions. These tests inspect source contracts; they are not a Unity Editor compile or PlayMode simulation.
- Relay-hosted rooms remain capped at 16 players. A separate Rocket Science dedicated-server bootstrap, Unity Matchmaker ticket client and Cloud Code allocator module now form the source path for a 60-player queue; fleet deployment, Cloud Code configuration and 60-client load testing are not yet verified.

## Master scope and gap audit

See [Docs/MASTER_SCOPE_GAP_AUDIT.md](Docs/MASTER_SCOPE_GAP_AUDIT.md) for the feature-by-feature status against the FINAL MASTER GAME DESIGN, the Lite playable acceptance gates, Full Version expansion scope, and honest progress-reporting rules.

## Unity build and device test runbook

See [Docs/UNITY6_BUILD_AND_TWO_DEVICE_TEST_RUNBOOK.md](Docs/UNITY6_BUILD_AND_TWO_DEVICE_TEST_RUNBOOK.md) for local Unity setup, Android APK build, Linux dedicated-server build, GitHub Actions steps, two-phone smoke testing, and staged 60-client acceptance gates.

Manual build workflows (both require the repository Actions secret `UNITY_LICENSE`):
- Android development APK: [Aaravali Unity 6 Android Build](.github/workflows/unity-android-build.yml)
- Linux dedicated server: [Aaravali Unity 6 Linux Dedicated Server Build](.github/workflows/unity-linux-server-build.yml)

## Editor scene builders

**One-click setup:** after Unity has imported packages, open any scene and run `Aaravali > ONE-CLICK: Generate And Save Lite Scenes`. This ensures all three required scenes (Main Menu, Lobby, Battle Royale) are enabled in Build Settings, creates the online menu and persistent NetworkManager/player prefab in `01_MainMenu`, then generates and saves the 1.2 km Aravalli greybox, mission sites, wildlife, loot, spawn zones, NetworkObjects and mobile HUD in `03_BattleRoyale_Aravalli`. It imports and checks the required scene assets before reporting setup success. The Lobby scene is generated as a shared pre-match flow. Relay rooms and direct-IP hosts load it first; the host then synchronizes the Battle Royale scene to connected clients.

For manual setup, the individual commands remain available:
1. `Aaravali > Build Online Main Menu` in `01_MainMenu`.
2. `Aaravali > Generate Aravalli Greybox World` in `03_BattleRoyale_Aravalli`.
3. `Aaravali > Build Mobile Gameplay HUD` in the gameplay scene.

Generated terrain, landmarks, trees and wildlife are lightweight greybox prototypes, not final art or an accurate 1:1 geographic survey. Do not create a second NetworkManager in the gameplay scene; the menu scene's network root is intended to persist.

The map is a greybox foundation, not final art or a finished production map.

## Required Unity integration

Open with Unity `6000.0.28f1`, restore packages, inspect Console errors, and configure:
- Inspect the generated NetworkManager, UnityTransport, player NetworkObject prefab and NetworkTransform; assign any project-specific settings.
- PlayerHealthArmorSystem, PlayerStateSync, PlayerCombatSystem, NetworkPlayerMovement, ThirdPersonCameraRig, CharacterController, MobilePlayerMovementInput and MobileCombatInput on the player prefab.
- OnlineLobbyUI fields/buttons for create, quick join, invite-code join and leave; BattleRoyaleHUD labels; MobileVirtualJoystick and MobileTouchLookArea pointer handlers; MobileStanceInputRouter sprint/auto-sprint/crouch/prone/peek/free-look buttons; MobileAimInput and AimSensitivityPanel optic and gyro settings; MobileFireButtonInput tap/hold firing; MobileHudLayoutManager drag/scale/opacity and three layout slots; MobileVehicleInput enter/exit/drive controls; MobileInteractInput doors; MobileCombatInput reload/weapon switch; and MobileLootPickupInput pickup.
- BattleRoyaleSpawnManager, BattleRoyaleZoneController, MatchStateManager and the three MissionObjectiveController sites on server-owned scene NetworkObjects.
- Authored spawn transforms, collision layers, weapon presentation/input, map geometry, lighting and gameplay UI.
- Unity Dashboard project linkage, Rocket Science fleet/build configuration, the `AARAVALI_BR_60` Matchmaker queue and server deployment. Add these Unity Cloud Code secrets in the same project/environment before deploying the allocator module: `ROCKET_SCIENCE_MULTIPLAY_API_KEY`, `ROCKET_SCIENCE_MULTIPLAY_FLEET_ID`, `ROCKET_SCIENCE_MULTIPLAY_BUILD_CONFIG_ID` (positive integer), and `ROCKET_SCIENCE_MULTIPLAY_REGION_ID`. Project and environment IDs are read from the Cloud Code execution context.

Build menus: `Aaravali > Build Android Development APK` creates a debug/development ARM64 APK; `Aaravali > Build Linux Dedicated Server` creates a headless server build. Both require the matching Unity Hub build modules and a successful Unity compile. The Android output is not a signed store release.

Then run Unity compilation, PlayMode tests, two-device Relay/direct-IP tests, and Android release signing.

Local batchmode commands (Unity 6000.0.28f1 required): `bash Tools/build_unity_android.sh` and `bash Tools/build_unity_linux_server.sh`. Set `UNITY_EDITOR` to the Unity Editor executable first. Direct IPv4 is a same-LAN development smoke-test path only; it uses unencrypted UDP. Prefer Relay for internet play.

## Release status

No production Android APK, deployed dedicated-server fleet, complete map/prefab/UI integration, two-device multiplayer test, or 60-client load-test result is present in this repository. Do not treat source-contract CI success as release approval.

See:
- `Docs/UNITY_ASSETS_ADDED.md`
- `Docs/REMAINING_RELEASE_WORK.md`
- `Docs/NETWORK_TEST_CHECKLIST.md`
- `Docs/FINAL_ACCEPTANCE_MATRIX.md`
