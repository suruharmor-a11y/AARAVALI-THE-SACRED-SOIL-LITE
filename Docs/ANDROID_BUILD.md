# Android development APK build

The repository includes a manual Unity 6 Android build workflow:

- Workflow: `.github/workflows/unity-android-build.yml`
- Unity version: `6000.0.28f1` (must match `ProjectSettings/ProjectVersion.txt`)
- Target: Android ARM64 development build
- Output: GitHub Actions artifact `ARAVALI-Lite-Android-Development`
- Artifact retention: 14 days

## One-time repository setup

1. In Unity Hub, activate the project owner's Unity license for the matching Unity Editor version.
2. Export the license file/XML using Unity's supported activation workflow.
3. In this repository, open **Settings → Secrets and variables → Actions → New repository secret**.
4. Set the secret name to `UNITY_LICENSE` and paste the complete license XML as its value. Do not commit the license file or paste it into source code.
5. Open **Actions → Aaravali Unity 6 Android Build → Run workflow**.
6. Select `feature/unity6-online-foundation` and start the workflow.
7. Download the artifact only after the workflow reports success. A failed or missing artifact is not an APK.

## What this workflow does not prove

A successful CI build only proves that the configured Unity runner produced an Android development build from the checked-out source. It does not prove:

- the generated scenes and prefabs have been reviewed in the Unity Editor;
- two physical Android devices can join the same online match;
- the dedicated-server DTLS certificate, Unity services, or Multiplay fleet are configured;
- 60 concurrent players can be sustained;
- the APK is signed for Play Store distribution or is a production release.

The generated scenes/assets still need to be created and saved in Unity using **Aaravali → ONE-CLICK: Generate And Save Lite Scenes**. Then install the APK on two devices and complete the online acceptance checklist in `Docs/REMAINING_RELEASE_WORK.md`.

Never add Unity license XML, signing keys, certificates, or service credentials to Git.
