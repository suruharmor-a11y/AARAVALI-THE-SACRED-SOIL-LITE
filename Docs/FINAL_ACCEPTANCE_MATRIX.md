# Final acceptance matrix

| Area | Current evidence | Acceptance |
|---|---|---|
| Repository setup | Unity 6 metadata, package manifest, build settings, docs and validator | Foundation present |
| Unity Assets source | Services bootstrap, Relay Lobby, player state, health/armor, combat/reload, server-authoritative movement, server-validated ammo/armor/health loot, squad-aware 15-cluster spawn assignment, server-side 60-player squad cap, three server-authoritative Jal/Zameen/Jungle capture objectives, match winner/placement and a live-match-gated, drifting safe-zone controller and replicated boundary-ring visual; three minimal scene files, Editor setup audit, replicated HUD presenter, owner-local TPS/FPP camera, smooth optic FOV, free-look, per-scope camera/ADS/gyro sensitivity, gyro modes, sprint/auto-sprint/crouch/prone/peek, tap/hold dual-side fire, reload/weapon switch, pickup/door interaction, three-slot draggable HUD editor, and network vehicle enter/exit/drive controls | Partial source; Unity integration still required |
| Static source validation | GitHub Actions runs Python source integrity and gameplay contract tests | Static checks only |
| Unity compilation | No Unity Editor compile log | Not tested |
| Scene/prefab integrity | Editor generator source can create terrain, 15 four-slot squad spawn clusters, three mission capture sites, 36 ammo/armor/health loot pickups, NetworkManager/UnityTransport, capsule player prefab and gameplay NetworkObjects; generator has not been executed in Unity | Partial tooling; Editor execution/inspection required |
| Lobby/Relay/Matchmaker | Relay Lobby create/quick-join/invite-code and Matchmaker `AARAVALI_BR_60` ticket client source; no Unity Dashboard queue/fleet setup or device test evidence | Source only; not service-tested |
| Combat and player lifecycle | Server RPC hitscan requests, three weapon profiles and switching with per-weapon ammo, reload state, health/armor, per-player elimination placement, spawn assignment and match winner source | Source foundation; not PlayMode-tested |
| Safe zone | Server-side radius shrink, horizontal distance checks, fractional damage and throttled radius replication | Source foundation; not PlayMode-tested |
| Dedicated server/matchmaking | Rocket Science server lifecycle, 60-connection cap, Matchmaker ticket client, Cloud Code allocate/poll module and Linux Dedicated Server build entry point added; no fleet, secret, queue or Cloud Code deployment verified | End-to-end source path present; not deployed or load-tested |
| World/map/art | Procedural 1.2 km Aravalli terrain and greybox generator source with village blocks, rock outcrops, dirt roads, 15 squad spawn clusters, three Jal/Zameen/Jungle capture sites and 36 loot pickups; generator has not been run in Unity and art is prototype geometry | Partial tooling; final world/art not ready |
| Mobile UI/controls | Online Lobby UI controller, TMP HUD presenter and button-callable movement/fire/reload/loot bridges exist; Editor generator source can create a portrait Canvas/HUD, joystick, touch-look surface, stance/aim/fire/loot/interaction/vehicle buttons, a runtime HUD editor and sensitivity panel; generated controls and vehicle/door scene objects have not been executed or device-tested | Partial source; Unity scene wiring required |
| Android APK | Editor build automation can produce an ARM64 development APK; Unity Editor/Android module not run in this environment | Build entry point added; no APK artifact |
| Two-device multiplayer | No device test report | Not tested |
| 60-client capacity | No 60-client run or telemetry | Not proven |

## Release decision

**Not release-ready.** Passing GitHub Actions confirms only static source checks. It is not a Unity compile, configured playable build, deployed online service, Android APK, or 60-player capacity proof.
