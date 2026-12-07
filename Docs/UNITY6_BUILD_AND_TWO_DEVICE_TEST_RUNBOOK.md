# Unity 6 Build and Two-Device Test Runbook

This runbook covers the first verifiable AARAVALI: THE SACRED SOIL LITE build. It does not claim that the project has already compiled or passed device tests.

## 1. Before opening Unity

- Use Unity Editor **6000.0.28f1** (match `ProjectSettings/ProjectVersion.txt`).
- Install Android Build Support, Android SDK & NDK tools, and OpenJDK through Unity Hub for APK work.
- Install Linux Dedicated Server Build Support for the server build.
- Clone the repository and check out `feature/unity6-online-foundation`.
- Let Unity Package Manager finish resolving `Packages/manifest.json` before running any generator.

## 2. Generate the Lite scenes and prefabs

1. Open the project in Unity.
2. Wait for script compilation and package resolution to finish.
3. Run **Aaravali > ONE-CLICK: Generate And Save Lite Scenes** from the Unity menu.
4. Open `Assets/Scenes/01_MainMenu.unity`, `02_Lobby.unity`, and `03_BattleRoyale_Aravalli.unity` one by one.
5. In each scene run **Aaravali > Validate Active Scene Setup**.
6. Resolve every red error before attempting a build. Review warnings; some are expected in a deliberately limited Lite greybox, but missing runtime bootstrap/network components are not.
7. Save all generated scenes and prefabs. The build automation also regenerates the Lite scenes before packaging.

## Unity Dashboard project linkage (required for Relay/Lobby/Matchmaker)

1. Open the project in Unity 6000.0.28f1.
2. Open **Edit > Project Settings > Services** and link this project to the correct Unity Dashboard organization/project. The linked Project ID must be present in Unity project settings; the runtime now reports a clear error when `Application.cloudProjectId` is empty.
3. In the same Dashboard project/environment, enable/configure Authentication, Lobby and Relay for the two-phone Relay test.
4. Configure the Matchmaker queue `AARAVALI_BR_60`, Cloud Code module deployment and Multiplay/Rocket Science fleet/build/region only when preparing the dedicated-server path.
5. Do not paste Dashboard credentials, provider API keys, signing material or private certificates into Git or chat. Store provider credentials in the intended Unity Cloud Code Secret Manager / hosting environment.

Direct IPv4 LAN smoke testing does not require Unity Dashboard linkage; Relay, Lobby, Authentication and Matchmaker do.

## 3. Build a local Android development APK

1. Switch the active build target to Android.
2. Confirm Android ARM64 is selected and the device has USB debugging enabled.
3. Run **Aaravali > Build Android Development APK**.
4. Expected output: `build/Android/ARAVALI-The-Sacred-Soil-Lite.apk`.
5. Install on a physical Android phone and retain the Unity Player log for failures.
6. This is a development APK, not a store-ready signed release. Do not publish it as-is.

## 4. GitHub Actions Android build

1. In the repository, open **Settings > Secrets and variables > Actions**.
2. Add a repository secret named exactly `UNITY_LICENSE` containing the valid Unity license XML.
3. Never paste the license XML, keystore, signing password, or service credentials into an issue, commit, or ChatGPT message.
4. Open **Actions > Aaravali Unity 6 Android Build > Run workflow**.
5. Select `feature/unity6-online-foundation` and run it.
6. A successful workflow uploads the artifact `ARAVALI-Lite-Android-Development` for 14 days.

## 5. Direct-IP two-phone test (same Wi-Fi/LAN only)

1. On phone A, open the Main Menu and leave the direct-IP address field blank; enter UDP port `7777` (or the same custom port on both phones).
2. Tap **HOST DIRECT-IP GAME**. The host opens the shared Lobby and listens on UDP port 7777.
3. Find phone A's private IPv4 address in Android Wi-Fi network details (for example, `192.168.1.20`).
4. On phone B, enter that address and the same UDP port, then tap **JOIN DIRECT-IP GAME**.
5. Confirm phone B reaches the shared Lobby; the host alone should see an enabled **START BATTLE** button.
6. Start the battle on phone A and verify both phones enter the same gameplay scene.
7. Direct IP is an unencrypted UDP development path. Use it only on a trusted LAN for smoke testing. Across the public internet it requires router UDP port forwarding and firewall configuration; prefer Relay for normal internet play. Do not expose direct-IP sessions as a production service without a separate authenticated, encrypted transport/security design.

## 6. Local Unity batchmode commands

Set `UNITY_EDITOR` to the Unity 6000.0.28f1 Editor executable, then run from the repository root:

- Android ARM64 IL2CPP development APK: `bash Tools/build_unity_android.sh`
- Linux IL2CPP headless dedicated server: `bash Tools/build_unity_linux_server.sh`

Both commands write a Unity log beside their output and fail if the expected output is absent. Install the matching Unity Hub build modules first. These scripts do not bypass Unity licensing or Dashboard configuration.

## 7. Build the Linux dedicated server

1. Install Linux Dedicated Server Build Support for the same Unity Editor version.
2. Run **Aaravali > Build Linux Dedicated Server**, or trigger **Actions > Aaravali Unity 6 Linux Dedicated Server Build** after adding `UNITY_LICENSE`.
3. Expected executable: `Builds/LinuxServer/AaravaliServer.x86_64`.
4. The build artifact is not a deployed server. A hosting allocation, open UDP port, Unity Multiplay/Rocket Science configuration, Matchmaker configuration, and private DTLS certificate/key environment variables are still required.
5. Generate deployment certificates using `Tools/generate_dedicated_server_cert.sh` and follow `Docs/DEDICATED_SERVER_DTLS_SETUP.md`. Keep the private key out of Git and client builds.
6. The server deliberately refuses to start if its DTLS certificate/private key are missing; do not weaken this security check to make a local test appear successful.

## 8. Two-phone Relay smoke test (user + brother)

Run only after a valid APK exists and the Unity Services project is configured.

1. Install the same build on two separate Android phones.
2. Confirm both phones can sign in to Unity Authentication.
3. Connect both phones to the same network for an initial local/Relay smoke test; then repeat on separate mobile networks.
4. On phone A, create a room. On phone B, join using the room code or invite flow.
5. Confirm both players appear once, receive a squad assignment, and see replicated movement.
6. Test walking, sprint, crouch, prone, jump, camera/free-look, aiming, firing, reload, weapon switch, loot, doors, and vehicle entry/exit.
7. Confirm a player cannot damage a squadmate, cannot fire while eliminated, and cannot keep moving after input stops or the connection is lost.
8. Confirm both clients see health, ammo, alive count, safe-zone state, and match phase consistently.
9. Capture logs from both devices and record phone model, Android version, RAM, network type, FPS, crashes, and observed defects.

## 9. Dedicated-server acceptance (not covered by the two-phone Relay test)

- Deploy the Linux server build to the configured hosting provider.
- Configure the allocation roster and Matchmaker ticket path.
- Verify that only expected allocation player IDs with valid Unity Authentication tokens are admitted.
- Verify DTLS is enabled end-to-end and plaintext dedicated-server startup is rejected.
- Test two clients against the dedicated server before scaling up.
- Run staged load tests (4, 8, 16, 32, then 60 clients) and record CPU, RAM, bandwidth, tick rate, latency, disconnects, and server logs.
- Do not advertise 60-player readiness until the 60-client test and reconnect/failure tests pass.

## Evidence and status rules

- Source-validation CI is not a Unity compile.
- A successful Unity build is not proof that the game is playable.
- A two-phone Relay match is not proof of the 60-player dedicated-server path.
- Record each gate separately: source validation, Unity compile, generated-scene validation, Android APK, two-device Relay match, dedicated-server deployment, and 60-client load/security test.


## Playable-loop update: modes, warmup, victory and TDM arenas

- The one-click generator now creates four compact arena scenes: `04_Arena_Kumbhalgarh`, `05_Arena_Jaisamand`, `06_Arena_Forest`, and `07_Arena_Chittorgarh`.
- The Lobby mode selector supports Solo (60 individual teams), Duo (30 two-player teams), Squad (15 four-player teams), Custom 1v1, Custom 2v2, and 4v4 TDM. The host-selected mode is applied by server-side squad allocation and spawn placement.
- Battle Royale now enters a 30-second server-counted warmup after the lobby countdown. Weapon fire during warmup consumes ammo and runs the server ray validation but does not damage players or vehicles.
- TDM uses two four-player teams, server-scored kills to 40, three-second server respawns, and a pre-match loadout choice including Aravalli Dhanush. These scenes are generated by the Unity Editor; they are not committed as hand-authored binary scenes until the one-click generator runs.
- Match scorecard values (kills, damage, survival seconds, assists, stewardship score and XP/level) are replicated with server-write-only NetworkVariables. Assist credit requires at least 20 damage from a non-final attacker.
- Post-match Lobby/Replay transitions are requested by clients but executed and allowlisted on the server. Share Victory Card currently copies a share-ready text card to the system clipboard.
- Relay-hosted rooms remain limited to 16 players; the 60-player Solo/Duo/Squad capacity applies to the dedicated-server configuration. The four TDM arenas and custom 1v1/2v2 are intended for private host/Relay/LAN rooms unless their own dedicated Matchmaker queues are configured.
- The Mewari/Bhili, Hindi, English, Gujarati and Marathi choices currently persist the player's language preference; complete translated text tables are a separate localization content task. Outfit selection updates the lobby character preview preference and preview colors; production character clothing assets remain art work.


### Dedicated Matchmaker mode queues

The main menu lets the player select Solo, Duo or Squad before searching. The client creates tickets in:
- `AARAVALI_BR_SOLO_60`
- `AARAVALI_BR_DUO_60`
- `AARAVALI_BR_60` (existing Squad queue)

Create the two new Solo and Duo queues in the same Unity Matchmaker environment and point them to the existing 60-player dedicated-server fleet/build. The client sends the selected mode and queue in its DTLS-protected connection payload; after Unity Authentication verifies the player, the dedicated server validates the mode/queue mapping and requires every admitted player in that allocation to use the same mode before player spawning. The server then applies the corresponding team size and spawn allocation. Custom 1v1, Custom 2v2 and 4v4 TDM remain private Relay/LAN room modes.
