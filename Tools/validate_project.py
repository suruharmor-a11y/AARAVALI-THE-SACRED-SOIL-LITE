#!/usr/bin/env python3
"""Fast source-integrity checks; not a Unity compile or gameplay test."""
from pathlib import Path
import json, re, sys, shutil, subprocess

ROOT = Path(__file__).resolve().parents[1]
errors = []
try:
    manifest = json.loads((ROOT / "Packages/manifest.json").read_text(encoding="utf-8"))
    required = ["com.unity.netcode.gameobjects", "com.unity.services.authentication",
                "com.unity.services.core", "com.unity.services.lobby", "com.unity.services.relay",
                "com.unity.services.matchmaker", "gg.rocketscience.services.multiplay"]
    for package in required:
        if package not in manifest.get("dependencies", {}):
            errors.append(f"Missing package: {package}")
except Exception as exc:
    errors.append(f"Invalid Packages/manifest.json: {exc}")

build_settings = ROOT / "ProjectSettings/EditorBuildSettings.asset"
if not build_settings.is_file():
    errors.append("Missing ProjectSettings/EditorBuildSettings.asset")
    build = ""
else:
    build = build_settings.read_text(encoding="utf-8")

for scene in ["01_MainMenu", "02_Lobby", "03_BattleRoyale_Aravalli"]:
    scene_path = ROOT / f"Assets/Scenes/{scene}.unity"
    meta_path = ROOT / f"Assets/Scenes/{scene}.unity.meta"
    if not scene_path.is_file() or scene_path.stat().st_size < 100:
        errors.append(f"Missing/empty scene: {scene}")
        continue
    if not meta_path.is_file():
        errors.append(f"Missing scene meta: {scene}")
        continue
    match = re.search(r"guid:\s*([0-9a-f]+)", meta_path.read_text(encoding="utf-8"))
    if not match or match.group(1) not in build:
        errors.append(f"Scene GUID not registered: {scene}")
    if f"Assets/Scenes/{scene}.unity" not in build:
        errors.append(f"Scene not listed in build settings: {scene}")

required_scripts = [
    "Assets/Editor/AaravaliProjectValidator.cs",
    "Assets/Editor/AaravaliWorldBuilder.cs",
    "Assets/Editor/AaravaliMenuBuilder.cs",
    "Assets/Editor/AaravaliGameplayUIBuilder.cs",
    "Assets/Editor/AaravaliBuildAutomation.cs",
    "Assets/Editor/AaravaliOneClickSetup.cs",
    "Assets/Editor/AaravaliLobbySceneBuilder.cs",
    "Assets/Scripts/Network/UnityServicesBootstrap.cs",
    "Assets/Scripts/Network/PlayerStateSync.cs",
    "Assets/Scripts/Network/RoomRelayManager.cs",
    "Assets/Scripts/Network/DirectIpConnectionManager.cs",
    "Assets/Scripts/Network/MatchmakerClient.cs",
    "Assets/Scripts/Network/SquadAssignmentSystem.cs",
    "Assets/Scripts/Network/DedicatedServerBootstrap.cs",
    "Assets/Scripts/Network/NetworkRootPersistence.cs",
    "Assets/Scripts/Gameplay/PlayerHealthArmorSystem.cs",
    "Assets/Scripts/Gameplay/MatchStateManager.cs",
    "Assets/Scripts/Gameplay/MissionObjectiveController.cs",
    "Assets/Scripts/Gameplay/WildlifeHabitatAgent.cs",
    "Assets/Scripts/Gameplay/BattleRoyaleZoneController.cs",
    "Assets/Scripts/Gameplay/BattleRoyaleZoneVisual.cs",
    "Assets/Scripts/Gameplay/PlayerCombatSystem.cs",
    "Assets/Scripts/Gameplay/NetworkPlayerMovement.cs",
    "Assets/Scripts/Gameplay/ServerAntiCheatPolicy.cs",
    "Assets/Scripts/Gameplay/GameModeRules.cs",
    "Assets/Scripts/Gameplay/ArenaTdmMatchController.cs",
    "Assets/Scripts/UI/VictoryScorecardUI.cs",
    "Assets/Scripts/UI/ArenaTdmHUD.cs",
    "Assets/Editor/AaravaliArenaSceneBuilder.cs",
    "Assets/Scripts/Gameplay/ThirdPersonCameraRig.cs",
    "Assets/Scripts/Gameplay/AimSensitivitySettings.cs",
    "Assets/Scripts/Gameplay/BattleRoyaleSpawnManager.cs",
    "Assets/Scripts/Gameplay/WorldLootPickup.cs",
    "Assets/Scripts/Gameplay/ServerLineOfSight.cs",
    "Assets/Scripts/Gameplay/NetworkVehicleController.cs",
    "Assets/Scripts/Gameplay/NetworkDoorInteractable.cs",
    "Assets/Scripts/Gameplay/MobilePerformanceBootstrap.cs",
    "Assets/Scripts/UI/BattleRoyaleHUD.cs",
    "Assets/Scripts/UI/BattleRoyaleMinimap.cs",
    "Assets/Scripts/UI/OnlineLobbyUI.cs",
    "Assets/Scripts/UI/LobbySceneUI.cs",
    "Assets/Scripts/UI/MobileCombatInput.cs",
    "Assets/Scripts/UI/MobileAimInput.cs",
    "Assets/Scripts/UI/AimSensitivityPanel.cs",
    "Assets/Scripts/UI/MobileHudLayoutManager.cs",
    "Assets/Scripts/UI/MobileStanceInputRouter.cs",
    "Assets/Scripts/UI/MobileVehicleInput.cs",
    "Assets/Scripts/UI/MobileInteractInput.cs",
    "Assets/Scripts/UI/MobileFireButtonInput.cs",
    "Assets/Scripts/UI/MobilePlayerMovementInput.cs",
    "Assets/Scripts/UI/MobileVirtualJoystick.cs",
    "Assets/Scripts/UI/MobileTouchLookArea.cs",
    "Assets/Scripts/UI/MobileJumpInputRouter.cs",
    "Assets/Scripts/UI/MobileLootPickupInput.cs",
]
for relative in required_scripts:
    if not (ROOT / relative).is_file():
        errors.append(f"Missing required runtime source: {relative}")

performance_path = ROOT / "Assets/Scripts/Gameplay/MobilePerformanceBootstrap.cs"
if performance_path.is_file():
    performance_source = performance_path.read_text(encoding="utf-8")
    for contract in ["SystemInfo.systemMemorySize", "Application.targetFrameRate = 30",
                     "Application.targetFrameRate = 45", "Application.targetFrameRate = 60",
                     "Application.lowMemory", "QualitySettings.shadowDistance"]:
        if contract not in performance_source:
            errors.append(f"Mobile performance profile contract missing: {contract}")

aim_settings_path = ROOT / "Assets/Scripts/Gameplay/AimSensitivitySettings.cs"
if aim_settings_path.is_file():
    aim_source = aim_settings_path.read_text(encoding="utf-8")
    for contract in ["Scope2X", "Scope3X", "Scope4X", "Scope6X", "Scope8X",
                     "SetLook", "SetAds", "SetGyro", "GyroscopeMode",
                     "ResetToDefaults", "PlayerPrefs.Save", "SystemInfo.supportsGyroscope", "GyroscopeMode.ScopeOnly", "FreeLookSensitivity", "SetFreeLookSensitivity"]:
        if contract not in aim_source:
            errors.append(f"Aim/gyro settings contract missing: {contract}")

camera_path = ROOT / "Assets/Scripts/Gameplay/ThirdPersonCameraRig.cs"
if camera_path.is_file():
    camera_source = camera_path.read_text(encoding="utf-8")
    for contract in ["SetAimState", "AimSensitivitySettings.Ads",
                     "AimSensitivitySettings.Gyro", "rotationRateUnbiased", "sensitivityBlend", "ScopeFieldOfView", "firstPersonMode"]:
        if contract not in camera_source:
            errors.append(f"Camera sensitivity integration missing: {contract}")

vehicle_path = ROOT / "Assets/Scripts/Gameplay/NetworkVehicleController.cs"
if vehicle_path.is_file():
    vehicle_source = vehicle_path.read_text(encoding="utf-8")
    for contract in ["EnterRequestRpc", "ExitRequestRpc", "DriveRequestRpc",
                     "DriverClientId", "body.MovePosition", "SubmitDrive"]:
        if contract not in vehicle_source:
            errors.append(f"Network vehicle contract missing: {contract}")

door_path = ROOT / "Assets/Scripts/Gameplay/NetworkDoorInteractable.cs"
if door_path.is_file():
    door_source = door_path.read_text(encoding="utf-8")
    for contract in ["ToggleRequestRpc", "interactionRange", "IsOpen.Value"]:
        if contract not in door_source:
            errors.append(f"Network door interaction contract missing: {contract}")

hud_layout_path = ROOT / "Assets/Scripts/UI/MobileHudLayoutManager.cs"
if hud_layout_path.is_file():
    hud_source = hud_layout_path.read_text(encoding="utf-8")
    for contract in ["IBeginDragHandler", "IDragHandler", "SaveCurrentLayout",
                     "LoadLayout", "ResetDefaults", "PreferencePrefix", "AdjustSelected"]:
        if contract not in hud_source:
            errors.append(f"Custom HUD layout contract missing: {contract}")

world_builder_path = ROOT / "Assets/Editor/AaravaliWorldBuilder.cs"
if world_builder_path.is_file():
    world_builder_source = world_builder_path.read_text(encoding="utf-8")
    for contract in ["CreateNetworkVehicles", "CreateNetworkDoors", "Network_Drivable_Vehicles",
                     "Network_Interactable_Doors"]:
        if contract not in world_builder_source:
            errors.append(f"Generated world interaction/vehicle content missing: {contract}")

hud_builder_path = ROOT / "Assets/Editor/AaravaliGameplayUIBuilder.cs"
if hud_builder_path.is_file():
    hud_builder_source = hud_builder_path.read_text(encoding="utf-8")
    for contract in ["MobileHudLayoutManager", "Sprint_Button", "Crouch_Button",
                     "Prone_Button", "Peek_Left_Button", "Peek_Right_Button",
                     "Free_Look_Button", "Vehicle_Enter_Exit_Button",
                     "Vehicle_Forward_Button", "Interact_Button", "Fire_Left_Button", "Fire_Mode_Button", "Auto_Sprint_Button"]:
        if contract not in hud_builder_source:
            errors.append(f"Gameplay HUD control missing: {contract}")

fire_path = ROOT / "Assets/Scripts/UI/MobileFireButtonInput.cs"
if fire_path.is_file():
    fire_source = fire_path.read_text(encoding="utf-8")
    for contract in ["MobileFireButtonMode.Tap", "MobileFireButtonMode.Hold",
                     "PlayerPrefs.Save", "IPointerDownHandler", "IPointerUpHandler"]:
        if contract not in fire_source:
            errors.append(f"Fire button mode contract missing: {contract}")

setup_path = ROOT / "Assets/Editor/AaravaliOneClickSetup.cs"
if setup_path.is_file():
    setup_source = setup_path.read_text(encoding="utf-8")
    for contract in ["EnsureBuildScenesRegistered", "ValidateGeneratedSceneFiles",
                     "Assets/Scenes/02_Lobby.unity", "EditorBuildSettings.scenes"]:
        if contract not in setup_source:
            errors.append(f"One-click setup contract missing: {contract}")

admission_path = ROOT / "Assets/Scripts/Network/DedicatedServerBootstrap.cs"
if admission_path.is_file():
    admission_source = admission_path.read_text(encoding="utf-8", errors="replace")
    for contract in ["GetPayloadAllocationFromJsonAs<MatchmakingResults>", "results.MatchId",
                     "LoadExpectedMatchPlayersAsync(config.AllocationId)",
                     "expectedPlayerIds.Contains(playerId)", "TryValidatePlayerToken",
                     "VerifyPlayerWithUnityAuthenticationAsync", "response.Pending = true",
                     "RSASignaturePadding.Pkcs1", "HashAlgorithmName.SHA256",
                     "PlayerAuthJwksUrl", "claims.exp <= now", "PlayerAuthUserResponse"]:
        if contract not in admission_source:
            errors.append(f"Dedicated-server admission security contract missing: {contract}")

transport_server_path = ROOT / "Assets/Scripts/Network/DedicatedServerBootstrap.cs"
transport_client_path = ROOT / "Assets/Scripts/Network/MatchmakerClient.cs"
if transport_server_path.is_file():
    server_transport_source = transport_server_path.read_text(encoding="utf-8", errors="replace")
    for contract in ["ARAVALI_SERVER_CERTIFICATE_PEM", "ARAVALI_SERVER_PRIVATE_KEY_PEM",
                     "SetServerSecrets", "UseEncryption = true", "refusing plaintext"]:
        if contract not in server_transport_source:
            errors.append(f"Dedicated-server DTLS contract missing: {contract}")
if transport_client_path.is_file():
    client_transport_source = transport_client_path.read_text(encoding="utf-8", errors="replace")
    for contract in ["trustedServerCertificate", "SetClientSecrets",
                     "UseEncryption = true", "refusing plaintext UDP"]:
        if contract not in client_transport_source:
            errors.append(f"Client DTLS contract missing: {contract}")

certificate_setup = ROOT / "Tools/generate_dedicated_server_cert.sh"
if not certificate_setup.is_file():
    errors.append("Missing dedicated-server DTLS certificate setup script")
elif shutil.which("bash"):
    syntax = subprocess.run(["bash", "-n", str(certificate_setup)],
                            capture_output=True, text=True)
    if syntax.returncode != 0:
        errors.append(f"Invalid DTLS certificate setup shell script: {syntax.stderr.strip()}")

dtls_guide = ROOT / "Docs/DEDICATED_SERVER_DTLS_SETUP.md"
if not dtls_guide.is_file():
    errors.append("Missing dedicated-server DTLS setup guide")

security_doc = ROOT / "Docs/SECURITY_HARDENING.md"
if not security_doc.is_file():
    errors.append("Missing multiplayer security hardening document")

security_contracts = {
    "Assets/Scripts/Gameplay/NetworkPlayerMovement.cs": [
        "InputRpcInterval", "InputTimeout", "ServerAntiCheatPolicy.IsMovementWithinBudget", "controller.Move", "ResetStanceForVehicle"
    ],
    "Assets/Scripts/Gameplay/PlayerCombatSystem.cs": [
        "FireRequestRpcInterval", "nextAllowedShot", "reloadCompletesAt",
        "selfHealth.IsEliminated.Value", "target.ApplyDamageServer"
    ],
    "Assets/Scripts/Gameplay/NetworkVehicleController.cs": [
        "DriveRpcInterval", "DriveInputTimeout", "planarVelocity",
        "DriverClientId.Value", "body.MovePosition", "VehicleHealth", "IsDisabled", "ApplyDamageServer"
    ],
    "Assets/Scripts/Gameplay/ServerLineOfSight.cs": [
        "Physics.RaycastNonAlloc", "hitTransform.IsChildOf(observer)",
        "nearestTransform == target || nearestTransform.IsChildOf(target)", "if (hitCount >= Hits.Length) return false"
    ],
    "Assets/Scripts/Gameplay/WorldLootPickup.cs": [
        "PickupRequestCooldown", "collected.Value", "pickupRange",
        "playerHealth.IsEliminated.Value"
    ],
    "Assets/Scripts/Gameplay/NetworkDoorInteractable.cs": [
        "InteractionCooldown", "interactionRange", "health.IsEliminated.Value",
        "IsOpen.Value = !IsOpen.Value"
    ],
}
for relative, contracts in security_contracts.items():
    path = ROOT / relative
    if not path.is_file():
        errors.append(f"Missing security-critical source: {relative}")
        continue
    source = path.read_text(encoding="utf-8", errors="replace")
    for contract in contracts:
        if contract not in source:
            errors.append(f"Security contract missing in {relative}: {contract}")

client_sources = "\\n".join(
    path.read_text(encoding="utf-8", errors="replace")
    for path in (ROOT / "Assets/Scripts").rglob("*.cs")
    if path.name != "DedicatedServerBootstrap.cs"  # Entire implementation is UNITY_SERVER-only.
)
for forbidden in ["ROCKET_SCIENCE_MULTIPLAY_API_KEY", "Authorization = new AuthenticationHeaderValue"]:
    if forbidden in client_sources:
        errors.append(f"Provider credential wiring leaked into client source: {forbidden}")

scripts = list((ROOT / "Assets").rglob("*.cs"))
for path in scripts:
    source = path.read_text(encoding="utf-8-sig", errors="replace")
    clean = re.sub(r"/\*.*?\*/|//[^\n]*", "", source, flags=re.S)
    for left, right in [("{", "}"), ("(", ")"), ("[", "]")]:
        depth = 0
        for char in clean:
            if char == left: depth += 1
            elif char == right:
                depth -= 1
                if depth < 0: break
        if depth != 0:
            errors.append(f"Unbalanced {left}{right}: {path.relative_to(ROOT)}")
            break

if errors:
    print("SOURCE VALIDATION FAILED")
    for error in errors: print(" -", error)
    sys.exit(1)
print(f"SOURCE VALIDATION PASSED: {len(scripts)} C# scripts; required runtime files and three build scenes checked.")
print("Unity compilation, Android packaging, and multiplayer capacity are not tested here.")
