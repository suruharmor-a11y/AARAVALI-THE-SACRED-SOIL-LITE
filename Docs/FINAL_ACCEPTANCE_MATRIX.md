# Final acceptance matrix

| Area | Current evidence | Acceptance |
|---|---|---|
| Repository setup | Unity 6 metadata, package manifest, build settings, docs and validator | Foundation present |
| Unity Assets source | Services bootstrap, Relay Lobby, player state, health/armor, combat/reload, server-validated ammo/armor/health loot, spawn assignment, match winner/placement and safe-zone scripts; three minimal scene files, Editor setup audit, replicated HUD presenter and mobile fire/reload/loot input bridges | Partial source; Unity integration still required |
| Static source validation | GitHub Actions runs Python source integrity and gameplay contract tests | Static checks only |
| Unity compilation | No Unity Editor compile log | Not tested |
| Scene/prefab integrity | Three minimal scene bootstrap files; no complete map, configured player prefab or Unity Editor inspection | Not ready |
| Lobby/Relay | Relay-backed Lobby create/quick-join source; no Unity Dashboard or device test evidence | Source only; not service-tested |
| Combat and player lifecycle | Server RPC hitscan requests, ammo/reload state, health/armor, per-player elimination placement, spawn assignment and match winner source | Source foundation; not PlayMode-tested |
| Safe zone | Server-side radius shrink, horizontal distance checks, fractional damage and throttled radius replication | Source foundation; not PlayMode-tested |
| Dedicated server | 60-player target remains a future dedicated-server deployment path; Relay host is capped at 16 | Not ready |
| World/map/art | Procedural 1.2 km Aravalli terrain and greybox generator source with village blocks, rock outcrops, dirt roads and 60 spawn markers; generator has not been run in Unity and art is prototype geometry | Partial tooling; final world/art not ready |
| Mobile UI/controls | TMP HUD presenter and button-callable fire/reload/loot bridges exist; no authored Canvas, touch layout, menus or settings integration | Partial source; Unity scene wiring required |
| Android APK | No APK artifact | Not built |
| Two-device multiplayer | No device test report | Not tested |
| 60-client capacity | No 60-client run or telemetry | Not proven |

## Release decision

**Not release-ready.** Passing GitHub Actions confirms only static source checks. It is not a Unity compile, configured playable build, deployed online service, Android APK, or 60-player capacity proof.
