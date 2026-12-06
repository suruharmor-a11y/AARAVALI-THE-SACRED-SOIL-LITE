# Final acceptance matrix

| Area | Current evidence | Acceptance |
|---|---|---|
| Repository setup | Unity 6 metadata, package manifest, build settings, docs and validator | Foundation present |
| Unity Assets source | Services bootstrap, Relay Lobby, player state, health/armor, combat/reload, server-authoritative movement, server-validated ammo/armor/health loot, spawn assignment, match winner/placement and safe-zone scripts; three minimal scene files, Editor setup audit, replicated HUD presenter, owner-local third-person camera and mobile joystick/fire/reload/loot input bridges | Partial source; Unity integration still required |
| Static source validation | GitHub Actions runs Python source integrity and gameplay contract tests | Static checks only |
| Unity compilation | No Unity Editor compile log | Not tested |
| Scene/prefab integrity | Editor generator source can create terrain, 60 spawn markers, 36 ammo/armor/health loot pickups, NetworkManager/UnityTransport, capsule player prefab and gameplay NetworkObjects; generator has not been executed in Unity | Partial tooling; Editor execution/inspection required |
| Lobby/Relay | Relay-backed Lobby create/quick-join/invite-code source and Lobby UI controller; no Unity Dashboard or device test evidence | Source only; not service-tested |
| Combat and player lifecycle | Server RPC hitscan requests, three weapon profiles and switching with per-weapon ammo, reload state, health/armor, per-player elimination placement, spawn assignment and match winner source | Source foundation; not PlayMode-tested |
| Safe zone | Server-side radius shrink, horizontal distance checks, fractional damage and throttled radius replication | Source foundation; not PlayMode-tested |
| Dedicated server | Rocket Science Multiplay allocation/deallocation bootstrap, SQP updates, 60-connection approval cap and Linux Dedicated Server build entry point added; no fleet deployment or Matchmaker allocation test | Source foundation; not deployed or load-tested |
| World/map/art | Procedural 1.2 km Aravalli terrain and greybox generator source with village blocks, rock outcrops, dirt roads, 60 spawn markers and 36 loot pickups; generator has not been run in Unity and art is prototype geometry | Partial tooling; final world/art not ready |
| Mobile UI/controls | Online Lobby UI controller, TMP HUD presenter and button-callable movement/fire/reload/loot bridges exist; Editor generator source can create a portrait Canvas/HUD, joystick, touch-look surface and action buttons; it has not been executed or device-tested, and menus/settings are still incomplete | Partial source; Unity scene wiring required |
| Android APK | Editor build automation can produce an ARM64 development APK; Unity Editor/Android module not run in this environment | Build entry point added; no APK artifact |
| Two-device multiplayer | No device test report | Not tested |
| 60-client capacity | No 60-client run or telemetry | Not proven |

## Release decision

**Not release-ready.** Passing GitHub Actions confirms only static source checks. It is not a Unity compile, configured playable build, deployed online service, Android APK, or 60-player capacity proof.
