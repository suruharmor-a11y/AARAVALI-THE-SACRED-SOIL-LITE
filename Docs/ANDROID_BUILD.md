# Android development APK build

The manual Unity 6 workflow creates a development APK from generated project scenes; it must not package the tiny placeholder scene files from a fresh checkout.

- Workflow: `.github/workflows/unity-android-build.yml`
- Unity version: `6000.0.28f1` (must match `ProjectSettings/ProjectVersion.txt`)
- Target: Android ARM64 development APK (not Play Store signed)
- Unity Editor entry point: `Aaravali.Lite.Editor.AaravaliBuildAutomation.BuildAndroidDevelopmentApk`
- Before building, the entry point runs the same non-interactive scene generation used by the menu setup: creates/saves the online main menu, persistent network/services root, player prefab, greybox Battle Royale world, mission sites, wildlife, loot, spawn markers and mobile HUD.
- Output: `build/Android/ARAVALI-The-Sacred-Soil-Lite.apk`
- GitHub Actions artifact: `ARAVALI-Lite-Android-Development` (14-day retention)

## One-time repository setup

1. In Unity Hub, activate the project owner's Unity license for the matching Unity Editor version.
2. Export the license file/XML using Unity's supported activation workflow.
3. In this repository, open **Settings → Secrets and variables → Actions → New repository secret**.
4. Set the secret name to `UNITY_LICENSE` and paste the complete license XML as its value. Do not commit the license file or paste it into source code.
5. Open **Actions → Aaravali Unity 6 Android Build → Run workflow**.
6. Select `feature/unity6-online-foundation` and start the workflow.
7. Download the APK artifact only after the workflow reports success and the exact APK existence check passes.

## What a successful build does not prove

A successful CI build proves that the configured Unity runner imported/compiled the project sufficiently to produce an Android development APK from generated scenes. It does not prove:

- all generated scene objects, prefabs, colliders, cameras and serialized references work correctly in gameplay;
- two physical Android devices can join the same online match;
- dedicated-server DTLS certificate, Unity services, or Multiplay fleet are configured;
- 60 concurrent players can be sustained;
- the APK is signed for Play Store distribution or is a production release.

After the first APK, install it on two Android devices and complete the online acceptance checklist in `Docs/REMAINING_RELEASE_WORK.md`. Replace greybox primitives with final art before release.

Never add Unity license XML, signing keys, certificates, or service credentials to Git.
