# AARAVALI: THE SACRED SOIL LITE

Unity 6 online Battle Royale project — source foundation and release preparation.

## Current verified repository state

- Default branch: `main`.
- Working branch: `feature/unity6-online-foundation`.
- This working branch contains Unity project metadata, package manifest, build-scene settings, documentation, a source-validation helper, and GitHub Actions workflow.
- **The Unity `Assets/` tree is not committed to this repository.** The separately prepared v7 source archive was generated in a prior ChatGPT runtime; it is not currently available as a repository object or downloadable GitHub release in this repository.
- GitHub Actions run #13 passed the repository setup workflow. Because `Assets/` is absent, that result is **not** a Unity source compile, APK build, gameplay test, or multiplayer test.
- Relay-hosted rooms are intentionally capped at 16 players. The dedicated-server configuration's 60-connection target is not a measured or proven 60-player capacity result.

## Required Unity environment

Open the complete source project with Unity `6000.0.28f1`, restore packages, inspect Console errors, generate/inspect scenes and prefabs, and validate serialized references before building.

## Release status

No production Android APK, deployed dedicated-server fleet, two-device multiplayer test, or 60-client load-test result is present in this repository. Do not treat the source-validation workflow as release approval.

See:
- `Docs/CHANGELOG_v7.md`
- `Docs/REMAINING_RELEASE_WORK.md`
- `Docs/NETWORK_TEST_CHECKLIST.md`
- `Docs/FINAL_ACCEPTANCE_MATRIX.md`
