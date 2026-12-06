# AARAVALI: THE SACRED SOIL LITE

Unity 6 online Battle Royale project — source foundation and release preparation.

## Current verified repository state

- Default branch: `main`.
- Working branch: `feature/unity6-online-foundation`.
- This branch now contains six initial Unity runtime C# scripts (services bootstrap, Relay Lobby host/quick-join, replicated player state, health/armor, match phases, and server-side safe-zone damage), three minimal scene bootstrap files, project metadata, package manifest, docs, validator, and GitHub Actions.
- These are **foundation files, not a complete playable game**. production matchmaking and dedicated-server flow, player spawning, combat/loot/vehicles/UI content, generated prefabs, and full world art are not yet present in this branch.
- GitHub Actions run #35 passed the static source validator. It checked package manifest, scene paths/GUIDs, and C# delimiter balance. It did **not** compile C# with Unity.
- Relay-hosted rooms remain capped at 16 players. The dedicated-server 60-connection target is not a measured or proven 60-player capacity result.

## Required Unity environment

Open with Unity `6000.0.28f1`, restore packages, inspect Console errors, attach and configure the runtime components on valid NetworkObjects, then run PlayMode tests before any Android build.

## Release status

No production Android APK, deployed dedicated-server fleet, two-device multiplayer test, or 60-client load-test result is present in this repository. Do not treat the static source-validation workflow as release approval.

See:
- `Docs/UNITY_ASSETS_ADDED.md`
- `Docs/REMAINING_RELEASE_WORK.md`
- `Docs/NETWORK_TEST_CHECKLIST.md`
- `Docs/FINAL_ACCEPTANCE_MATRIX.md`
