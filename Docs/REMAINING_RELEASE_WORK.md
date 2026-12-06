# Release gates still requiring Unity/cloud execution

These are real release gates, not paperwork. A GitHub source-validation pass does not satisfy them.

## Gate 1 — Restore the actual Unity project source
1. Commit the complete Unity project tree, including `Assets/`, all `.meta` files, scenes, prefabs, scripts, and required non-secret configuration.
2. Confirm the source archive and repository tree contain the same project revision.
3. Keep secrets, service keys, signing keys, and local credentials out of Git.

## Gate 2 — Unity Editor verification
1. Open with Unity `6000.0.28f1`; resolve Package Manager dependencies.
2. Run the first-open generator, if included; inspect generated scenes, prefabs, serialized references, missing scripts, and Console errors.
3. Run EditMode/PlayMode tests and fix every compile/runtime error.
4. Confirm Android platform modules and URP/mobile settings.

## Gate 3 — Online service integration
1. Configure Unity Dashboard project ID and enable Authentication, Lobby, Relay, and Multiplay Hosting.
2. Implement and verify the production Multiplay allocation/matchmaking bridge. A 60-connection configuration value alone is not a working fleet.
3. Verify authentication, room creation, join code, reconnect/disconnect, match start, server authority, and cleanup.
4. Relay-hosted rooms remain capped at 16 players; use a dedicated-server deployment for the intended 60-player target.

## Gate 4 — Gameplay and device acceptance
1. Test spawn, movement, parachute, weapon/reload, damage, loot, inventory, safe zone, vehicles, death, winner, and disconnect with multiple independent clients.
2. Build the Android APK from the verified Unity project and install it on at least two Android devices.
3. Check touch controls, frame rate, memory, thermal behaviour, network loss, and reconnect behaviour on target-class devices.

## Gate 5 — Capacity proof and release
1. Run 60 independent clients across machines against the deployed dedicated-server fleet.
2. Record CPU, RAM, bandwidth, tick rate, latency, packet loss, server crashes, and match completion.
3. Fix bottlenecks and repeat until acceptance thresholds are met.
4. Only then label the build as a 60-player release candidate.

## Current blockers that cannot be truthfully bypassed from source-only access
- Complete Unity Assets source is not present in this GitHub branch.
- Unity Editor/Android build environment and an installed Multiplay fleet are not available in this execution environment.
- Unity Dashboard project/service configuration and real device/client testing require the owner's Unity account and actual devices.
- No signed or unsigned Android APK artifact has been produced by this repository workflow.

Never report any of these gates as complete without the corresponding artifact or test evidence.
