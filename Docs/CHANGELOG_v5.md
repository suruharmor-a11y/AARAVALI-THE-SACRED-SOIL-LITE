# LITE source update v5

- Selected the Unity 6 project with the real Assets/Packages/ProjectSettings structure as the base.
- Corrected the three build-scene GUID references.
- Added first-open Editor generation for prefabs, placeholder Aravalli landscape, basic menu, and mobile HUD.
- Registered player, vehicle, and loot network prefabs in NetworkManager.
- Split client-hosted Relay (maximum 16 total players) from the dedicated-server 60-connection target.
- Added a server-side connection cap and late-join lock after match start.
- Changed player movement/transform replication to server-authored state with client input RPCs.
- Added server-side fire-rate/ammo/reload checks and safer loot pickup/consumable handling.
- Added a server-simulated vehicle with driver-only input and touch controls.
- Added one-click Android APK and Linux headless dedicated-server build menu items.
- Added source-integrity validation and a GitHub Actions workflow.

## Not yet verified

This environment does not contain Unity Editor, Android SDK/NDK, or a deployed Unity Multiplay fleet. Therefore no Unity compile, APK, dedicated-server binary, real-device session, or 60-independent-client load test is claimed. Primitive world art is a LITE placeholder and must be replaced before a polished release.
