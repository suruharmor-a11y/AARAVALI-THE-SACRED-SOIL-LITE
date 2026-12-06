# ARAVALI: THE SACRED SOIL – Lite

Unity 6 online Battle Royale project — evolving source foundation.

## Current verified repository state

- Default branch: `main`.
- Working branch: `feature/unity6-online-foundation`.
- Runtime source currently includes Unity Services authentication bootstrap, Relay Lobby create/quick-join/invite-code join, replicated player state, health/armor/elimination, server-authoritative player movement, Assault Rifle/SMG/Sniper Rifle loadout and switching, hitscan combat/reload, health/armor/ammo loot pickup, squad-aware spawn assignment (15 four-player clusters), a server-enforced 60-player squad cap, match countdown/winner/placement tracking, three server-authoritative Jal/Zameen/Jungle capture objectives with contested capture and hold scoring, and a match-gated shrinking safe zone with a server-replicated drifting center, visible client-side boundary ring and fractional damage accumulation. Online Lobby UI controller, TMP-based replicated HUD presenter, server-authoritative player movement, owner-local third-person camera, and mobile joystick/fire/reload/loot interaction bridges are included. An Editor menu validator audits the active scene and player prefab setup.
- Three minimal scene bootstrap files and Unity project metadata/build settings are present. The Editor builders can populate the menu and gameplay scenes with a prototype online flow, greybox world and touch HUD when run and saved in Unity; these generated assets have not yet been executed or device-tested.
- Static validation and gameplay source-contract tests run in GitHub Actions. These tests inspect source contracts; they are not a Unity Editor compile or PlayMode simulation.
- Relay-hosted rooms remain capped at 16 players. A separate Rocket Science dedicated-server bootstrap, Unity Matchmaker ticket client and Cloud Code allocator module now form the source path for a 60-player queue; fleet deployment, Cloud Code configuration and 60-client load testing are not yet verified.

## Editor scene builders

1. Open `01_MainMenu` and run `Aaravali > Build Online Main Menu`. Save the scene. This creates the persistent NetworkManager/UnityTransport root, player prefab and online Lobby UI.
2. Open `03_BattleRoyale_Aravalli` and run `Aaravali > Generate Aravalli Greybox World`. Save the scene. This creates a 1.2 km Aravalli terrain, village blocks, rock outcrops, dirt roads, named Jaisamand/Pichola/Fatehsagar/Udaisagar lake surfaces, greybox Kumbhalgarh/Chittorgarh/City Palace/Sajjangarh landmarks, low-poly forest habitat clusters, map labels, 15 squad spawn clusters (60 individual spawn slots), three Jal/Zameen/Jungle capture sites, four networked wandering/fleeing wildlife agents, 36 scene loot pickups and gameplay NetworkObjects. These are lightweight greybox prototypes, not final art or an accurate 1:1 geographic survey.
3. Run `Aaravali > Build Mobile Gameplay HUD` in the gameplay scene and save it. This creates the HUD, virtual joystick, touch-look area and mobile action buttons.
4. Do not create a second NetworkManager in the gameplay scene. The menu scene's network root persists and host room creation loads the gameplay scene through NGO.

The map is a greybox foundation, not final art or a finished production map.

## Required Unity integration

Open with Unity `6000.0.28f1`, restore packages, inspect Console errors, and configure:
- Inspect the generated NetworkManager, UnityTransport, player NetworkObject prefab and NetworkTransform; assign any project-specific settings.
- PlayerHealthArmorSystem, PlayerStateSync, PlayerCombatSystem, NetworkPlayerMovement, ThirdPersonCameraRig, CharacterController, MobilePlayerMovementInput and MobileCombatInput on the player prefab.
- OnlineLobbyUI fields/buttons for create, quick join, invite-code join and leave; BattleRoyaleHUD labels; MobileVirtualJoystick and MobileTouchLookArea pointer handlers plus jump-button callback; MobileCombatInput fire/reload buttons; and MobileLootPickupInput interaction callback.
- BattleRoyaleSpawnManager, BattleRoyaleZoneController, MatchStateManager and the three MissionObjectiveController sites on server-owned scene NetworkObjects.
- Authored spawn transforms, collision layers, weapon presentation/input, map geometry, lighting and gameplay UI.
- Unity Dashboard project linkage, Rocket Science fleet/build configuration, the Cloud Code allocator secret/configuration, `AARAVALI_BR_60` Matchmaker queue and server deployment.

Build menus: `Aaravali > Build Android Development APK` creates a debug/development ARM64 APK; `Aaravali > Build Linux Dedicated Server` creates a headless server build. Both require the matching Unity Hub build modules and a successful Unity compile. The Android output is not a signed store release.

Then run Unity compilation, PlayMode tests, two-device Relay tests, and Android release signing.

## Release status

No production Android APK, deployed dedicated-server fleet, complete map/prefab/UI integration, two-device multiplayer test, or 60-client load-test result is present in this repository. Do not treat source-contract CI success as release approval.

See:
- `Docs/UNITY_ASSETS_ADDED.md`
- `Docs/REMAINING_RELEASE_WORK.md`
- `Docs/NETWORK_TEST_CHECKLIST.md`
- `Docs/FINAL_ACCEPTANCE_MATRIX.md`
