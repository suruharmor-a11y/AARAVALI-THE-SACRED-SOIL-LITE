# Release gates still requiring Unity/cloud execution

These are real release gates, not paperwork. A GitHub source-validation pass does not satisfy them.

## Gate 1 — Restore the actual Unity project source
1. Keep runtime/editor C# source, package manifest, scenes and generated `.meta` files in source control. Generated prefabs/materials/terrain assets are intentionally produced by the Editor setup/build method rather than committed as binary scene output. The Android CI build now invokes the non-interactive generator and fails closed if the generated player prefab or required gameplay components are missing. Review the generated output in Unity and commit approved generated assets/scenes if the team chooses to version them.
2. Confirm the source archive and repository tree contain the same project revision.
3. Keep secrets, service keys, signing keys, and local credentials out of Git.

## Gate 2 — Unity Editor verification
1. Open with Unity `6000.0.28f1`; resolve Package Manager dependencies.
2. Run `Aaravali > ONE-CLICK: Generate And Save Lite Scenes`; the generator now creates a network bootstrap in the Battle Royale scene for dedicated servers that start there directly. A duplicate-root guard destroys duplicate scene bootstrap components before their NetworkManager can initialize when a menu-launched client/host loads the gameplay scene. Inspect generated scenes, prefabs, serialized references, missing scripts, and Console errors.
3. Run EditMode/PlayMode tests and fix every compile/runtime error.
4. Confirm Android platform modules and URP/mobile settings. Inspect the generated HUD's drag/scale/opacity and three preset slots, north-up minimap rendering and objective markers, the on-demand 10 Hz minimap camera, RAM-tier mobile quality defaults (2–3 GB: 30 FPS, 4 GB: 45 FPS, higher-memory: 60 FPS), all eight optic sensitivity levels, free-look sensitivity, gyro modes, tap/hold fire mode, stance/peek controls, network doors and vehicle enter/exit/drive components. Profile frame time, GPU/CPU load, thermals and memory on real 2–4 GB Android devices; source defaults are not performance proof.

## Gate 3 — Online service integration
1. Configure Unity Dashboard project ID and enable Authentication, Lobby, Relay, and Multiplay Hosting.
2. Implement and verify the production Multiplay allocation/matchmaking bridge. A 60-connection configuration value alone is not a working fleet.
3. Verify authentication, room creation, join code, reconnect/disconnect, match start, server authority, and cleanup.
4. Relay-hosted rooms remain capped at 16 players; use a dedicated-server deployment for the intended 60-player target.
5. The dedicated server now derives its match-start threshold from the validated Matchmaker allocation roster (2–60 players) before starting NGO. This avoids a stale environment setting causing the server to wait for more players than were actually assigned. Relay smoke tests retain the two-player default. This controls when the countdown begins; it does not provision or prove a 60-player fleet.

## Gate 4 — Gameplay and device acceptance
1. Test spawn, movement, sprint/auto-sprint, jump, crouch/prone, peek/free-look, all optic levels, gyro on supported/unsupported devices, tap/hold fire, weapon/reload, damage, loot, door interaction, vehicle enter/exit/steering, safe zone, death, winner, and disconnect with multiple independent clients.
2. Build the Android APK from the verified Unity project and install it on at least two Android devices.
3. Check touch controls, frame rate, memory, thermal behaviour, network loss, and reconnect behaviour on target-class devices.

## Gate 5 — Capacity proof and release
1. Run 60 independent clients across machines against the deployed dedicated-server fleet.
2. Record CPU, RAM, bandwidth, tick rate, latency, packet loss, server crashes, and match completion.
3. Fix bottlenecks and repeat until acceptance thresholds are met.
4. Only then label the build as a 60-player release candidate.

## Current blockers that cannot be truthfully bypassed from source-only access
- Generated Unity assets (player/loot prefabs, materials, terrain data and fully populated saved scenes) are not yet present in this GitHub branch; only the source builders and minimal scene placeholders are committed.
- Unity Editor/Android build environment and an installed Multiplay fleet are not available in this execution environment.
- Unity Dashboard project/service configuration and real device/client testing require the owner's Unity account and actual devices.
- No signed or unsigned Android APK artifact has been produced by this repository workflow.

Never report any of these gates as complete without the corresponding artifact or test evidence.


## Multiplayer security release gates

- Generate and pin the public dedicated-server DTLS certificate in the client `MatchmakerClient.trustedServerCertificate` field; inject the matching certificate and private key only as dedicated-server environment variables. Follow `Docs/DEDICATED_SERVER_DTLS_SETUP.md`.
- Run live allocation tests proving the server receives the Matchmaker payload, verifies the Unity Authentication JWT via JWKS, and admits only listed Player IDs. Test invalid signature, expired token, wrong issuer, unlisted Player ID, duplicate connection and reconnect behavior.
- Verify malformed RPCs, movement/vehicle limits, fire/reload cadence, duplicate pickups, line-of-sight and eliminated-player restrictions in server/client test sessions.
- No XP or persistent progression exists yet; do not award local/client-supplied progression until a server-owned persistent reward ledger is implemented.


## Latest source-side release hardening (2026-12-07)

- Android CI now calls `AaravaliBuildAutomation.BuildAndroidDevelopmentApk`, which generates/saves scenes before packaging and checks for the exact non-empty APK output.
- Generated Battle Royale scene preflight checks NetworkManager/UnityTransport, player prefab components, match/spawn/zone objects, three mission objectives, four wildlife agents, network vehicles/doors and HUD/minimap/mobile performance components. Replicated props are checked for NetworkObject/NetworkTransform (and NetworkRigidbody on vehicles).
- The Battle Royale scene receives its own bootstrap for dedicated-server direct startup; duplicate roots disable sibling behaviours before destruction and use early execution order.
- These are source and automation changes. They have not yet been validated by a Unity Editor compile, APK run, dedicated server deployment or physical-device test.


## Additional source hardening (2026-12-07)

- Linux Dedicated Server build automation now invokes the same non-interactive scene/prefab generator as the Android build before validating and packaging. This prevents a clean checkout from silently producing a server build with placeholder scene files.
- Spawn placement now reserves each client while waiting for its NGO PlayerObject, preventing the initial connected-client scan and connection callback from scheduling duplicate placement coroutines.
- Missing entries in the generated spawn transform array now fall back to a bounded safe spawn position; zero-length look directions are guarded.
- Static contract tests cover the server-build generation path, spawn de-duplication and safe fallback. GitHub source validation is not a substitute for Unity Editor compilation or live multiplayer tests.
