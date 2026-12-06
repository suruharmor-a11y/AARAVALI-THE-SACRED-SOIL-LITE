# AARAVALI LITE — v6 source fixes

## Fixed in this source revision
- Fixed a match-flow blocker: the battle-scene spawner no longer starts the match immediately on network scene spawn. Previously, connection approval could switch out of Lobby before players had joined.
- The host start action now begins the match only after Netcode reports the networked battle-scene load has completed and synchronized.
- Added a guard against starting the same match twice.
- Match-end handling now distinguishes a single surviving player from a zero-survivor draw.
- Added a lightweight source-package regression validator.

## Validation boundary
The validator checks package-manifest JSON, expected scene presence, C# delimiter balance, and the lobby/match-start regression guard. It is not a Unity compile, Editor test, APK build, server deployment, or multi-client capacity test.

## Still required
Open in Unity 6000.0.28f1, resolve packages, run the generator, inspect Console and serialized references, then test host/client flows. Configure Unity Dashboard and implement actual Multiplay allocation/matchmaking before production dedicated-server use. Build and test the Android APK on devices, and run real multi-machine load tests before claiming 60-player capacity. Replace placeholder world/characters/vehicles/UI with licensed production assets.
