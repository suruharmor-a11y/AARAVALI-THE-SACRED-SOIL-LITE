# AARAVALI: THE SACRED SOIL — Master Scope Gap Audit

**Baseline branch:** `feature/unity6-online-foundation`  
**Baseline commit:** `af9e841b596453a660258dedcfe4e88b9024303b`  
**Audit date:** 2026-12-07  
**Purpose:** Track the user's FINAL MASTER GAME DESIGN & DEVELOPER SCRIPT without confusing source code with a Unity-tested playable game.

## Release strategy

1. Ship **AARAVALI: THE SACRED SOIL LITE** first, targeting 2–4 GB Android devices.
2. Keep the Lite scope small enough to profile and test; do not attempt to ship the entire India/Asia expansion or every weapon/vehicle in the first APK.
3. Expand to **AARAVALI: THE SACRED SOIL (Full Version)** after the Lite vertical slice is proven on devices.
4. Keep progress categories separate: source/design draft, Unity Editor compile, generated scene/prefab validation, Android APK, two-device gameplay, dedicated-server deployment, and capacity/security proof.

## Repository evidence at audit

- The working branch contains 92 tracked files and a Unity 6 source foundation.
- The source-validation and Cloud Code .NET CI jobs previously passed. These are static Python/source-contract checks and a Cloud Code module build, not a Unity build.
- The three committed scene files are minimal placeholders. Editor scripts generate the menu and Battle Royale world at build time; the Lobby scene is registered but is not yet a separately authored lobby experience.
- The world generator creates a 1.2 km procedural **greybox** with named Mewar landmark placeholders, water bodies, village blocks, roads, spawn clusters, loot, three Jal/Zameen/Jungle objectives, primitive wildlife, doors and a prototype vehicle. It is not a surveyed real-world map or final photorealistic art.
- Runtime source includes NGO movement/combat/health, Relay/Lobby flow, Matchmaker client, a Multiplay dedicated-server bootstrap, Cloud Code allocator, safe zone, squad spawn assignment, mobile HUD and sensitivity/gyro systems.
- Relay rooms are capped at 16. The 60-player path requires a deployed dedicated-server fleet and Matchmaker/Cloud Code configuration.
- No Unity Editor compile, generated scene inspection, Android APK, two-device match, deployed Linux server, or 60-client load-test evidence is present at this baseline.

## Master feature gap matrix

| Master requirement | Current repository evidence | Status / next acceptance |
|---|---|---|
| Unity 6 + URP + NGO | Package manifest and runtime source | **Source present**; resolve packages and compile in Unity 6000.0.28f1 |
| Three required scenes | Three placeholder scene files; menu/gameplay generators | **Partial**; generate, save, inspect all three; author a real Lobby scene/flow |
| Photorealistic Mewar/Aravalli map | 1.2 km procedural greybox, named landmark proxies | **Prototype only**; replace with optimized, licensed production terrain/landmark assets and verified geography |
| Udaipur, Jaisamand, Pichola, Fatehsagar, Udaisagar, Rajsamand, Kumbhalgarh, Chittorgarh, City Palace, Sajjangarh | Some named placeholders in world builder; Rajsamand and several locations absent | **Partial**; map plan, correct placement/scale, terrain/water/shoreline and landmark art required |
| Meena-Bhil / Rajasthani culture | Project narrative and some labels | **Not production-ready**; culturally reviewed character models, clothing, props, animation, voice and environmental art required |
| Wildlife | Primitive networked agents that wander/flee | **Partial prototype**; species-specific models/AI, habitat schedules, sound, safe-distance behaviour, rescue/protection interaction and conservation rewards required |
| Jal–Jungle–Zameen objectives | Three server-authoritative capture/hold sites | **Partial**; add actual conservation actions, wildlife rescue/protection, supply bonus and squad reward ledger |
| Traditional + modern outfits | No complete customization/inventory implementation evidenced | **Not implemented**; avatar catalog, equip/save UI, network replication and art |
| Weapon set | Three server-authoritative hitscan profiles: Assault Rifle, SMG, Sniper Rifle | **Partial**; requested Aravalli Dhanush, AR-26, Van-Rakshak identities/mechanics, projectile bow, shotgun spread, presentation, animations, audio and balance remain |
| Vehicle set | One generated network vehicle prototype and server drive/enter/exit source | **Partial**; multiple Indian vehicle classes, boats, vehicle art, seats, terrain handling, sync and mobile tests |
| 60 players / 15 squads × 4 | 15×4 squad assignment and 60-player cap source | **Source only**; prove matchmaking roster, fleet allocation, 60 independent clients and match completion |
| BGMI-like touch controls | Joystick, touch-look, fire/reload, stance/peek/free-look, scope/gyro, HUD editor source | **Partial**; generated HUD inspection, complete control bindings, parachute, inventory/heal/boost, voice/quick chat, sliders and real-device usability tests |
| Sensitivity / gyroscope | Scope-level and gyro settings source | **Source present**; verify all scopes and supported/unsupported gyro devices |
| Languages | No complete localization pipeline/catalog evidenced | **Not implemented**; localization tables, fallback, font coverage and Mewari/Bhili language review |
| Level 1–100, daily missions, ranks | No server-owned persistent progression/reward ledger evidenced | **Not implemented**; server-authoritative profiles, progression, daily reset, rank and anti-abuse |
| Privacy/security | Server RPC validation, JWT/JWKS admission path, DTLS configuration gates, security docs | **Source hardening only**; live negative tests, certificate pinning, secrets, reconnect/duplicate tests and independent security review |
| Android Lite APK | ARM64 development build automation and manual CI workflow | **Not built**; valid Unity license secret, Unity Android build, artifact inspection, install and profile |
| Linux Dedicated Server | Headless build automation and Multiplay bootstrap source | **Not built/deployed**; Unity Linux Server module, fleet/build/region, Cloud Code secrets and live allocation |
| Two-phone same-match test | Checklist only | **Not tested**; install same APK on two Android phones and complete a live match |
| 60-client capacity report | Checklist only | **Not tested**; multi-machine load run with CPU/RAM/bandwidth/tick/latency/loss/crash/match-completion telemetry |

## Lite first playable acceptance (must pass before calling it playable)

1. Unity 6000.0.28f1 restores all packages and compiles with zero errors.
2. One-click generation produces all required scenes, player prefab, NetworkObjects and serialized references; no missing scripts or broken references.
3. A local/offline test match can spawn, move, aim, fire, reload, take damage, collect loot, enter/exit a vehicle, use the safe zone, eliminate and finish a match.
4. A development ARM64 APK is produced and installs on two target Android devices.
5. The two devices join the same match; movement, combat, health, elimination and winner state replicate correctly.
6. Measure memory, frame time, CPU/GPU, thermals and network behaviour on 2 GB and 4 GB class devices. A frame-rate target is not proof until measured.
7. Only after the above, call it a **Lite playable test build**. Do not call it production/release-ready until signing, privacy/security, crash, reconnect and service checks pass.

## Full-version expansion (after Lite)

- Full Mewar map with authentic geography and production art.
- Remaining Rajasthan regions, then India and Asia as separately streamed map packs.
- Complete cultural wardrobe, full weapons and vehicle catalog, wildlife species and conservation missions.
- Complete localization, accessibility, progression, daily missions, ranks and server-owned rewards.
- Higher-end graphics presets and device-tier quality profiles.

## Progress reporting rules

- The earlier **70%** figure belongs to the previous design/source-draft estimate; it is not evidence that 70% of the fully playable Android game exists.
- Do not replace it with a made-up overall percentage. Report separately: **Draft/Source**, **Unity compile**, **Generated scenes**, **Android APK**, **Two-device playable**, **Dedicated server**, and **60-player proof**.
- Static CI passing must never be described as Unity compile, playable, APK success or load-test success.
- Every completed item needs a reproducible artifact, test log or device report.

## Immediate execution order

1. Resolve Unity project generation and compile blockers.
2. Generate and inspect all three scenes; complete a functional Lobby flow or clearly remove it from the first Lite acceptance path.
3. Build and install the first Android development APK.
4. Run the user's priority two-phone same-match test.
5. Fix defects found by that test.
6. Configure and deploy the 60-player dedicated-server path; prove it with independent clients.
7. Expand conservation gameplay, culturally accurate map/art, content catalog, localization and progression in planned Lite/Full releases.
