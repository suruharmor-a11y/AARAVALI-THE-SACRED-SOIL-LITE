#!/usr/bin/env python3
"""Static release-workflow contracts; these do not replace a Unity Editor build."""
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[1]


class AndroidBuildWorkflowTests(unittest.TestCase):
    def test_android_build_is_manual_and_pinned_to_project_unity_version(self):
        workflow = (ROOT / ".github/workflows/unity-android-build.yml").read_text(encoding="utf-8")
        project_version = (ROOT / "ProjectSettings/ProjectVersion.txt").read_text(encoding="utf-8")
        self.assertIn("workflow_dispatch:", workflow)
        self.assertIn("unityVersion: 6000.0.28f1", workflow)
        self.assertIn("6000.0.28f1", project_version)
        self.assertIn("targetPlatform: Android", workflow)

    def test_ci_invokes_scene_generation_and_custom_android_build_method(self):
        workflow = (ROOT / ".github/workflows/unity-android-build.yml").read_text(encoding="utf-8")
        build = (ROOT / "Assets/Editor/AaravaliBuildAutomation.cs").read_text(encoding="utf-8")
        setup = (ROOT / "Assets/Editor/AaravaliOneClickSetup.cs").read_text(encoding="utf-8")
        self.assertIn("buildMethod: Aaravali.Lite.Editor.AaravaliBuildAutomation.BuildAndroidDevelopmentApk", workflow)
        self.assertIn("GenerateAndSaveLiteScenesForBuild()", build)
        self.assertIn("GenerateAndSaveLiteScenesForBuild()", setup)
        self.assertIn("Assets/Generated/AaravaliPlayer.prefab", setup)

    def test_battle_scene_has_dedicated_server_bootstrap_and_duplicate_guard_runs_early(self):
        setup = (ROOT / "Assets/Editor/AaravaliOneClickSetup.cs").read_text(encoding="utf-8")
        persistence = (ROOT / "Assets/Scripts/Network/NetworkRootPersistence.cs").read_text(encoding="utf-8")
        self.assertIn("AaravaliWorldBuilder.EnsureNetworkingBootstrap()", setup)
        self.assertIn("DefaultExecutionOrder(-10000)", persistence)
        self.assertIn("Destroy(gameObject)", persistence)

    def test_generated_gameplay_scene_is_component_audited_before_save(self):
        setup = (ROOT / "Assets/Editor/AaravaliOneClickSetup.cs").read_text(encoding="utf-8")
        for required in ["ValidateGeneratedBattleSceneContents()", "UnityTransport",
                         "BattleRoyaleSpawnManager", "BattleRoyaleZoneController",
                         "MissionObjectiveController", "WildlifeHabitatAgent",
                         "NetworkVehicleController", "NetworkDoorInteractable", "NetworkRigidbody", "NetworkTransform",
                         "BattleRoyaleHUD", "BattleRoyaleMinimap",
                         "MobileHudLayoutManager", "MobilePerformanceBootstrap"]:
            self.assertIn(required, setup)

    def test_workflows_explain_ulf_requirement_and_reject_xml_assumptions(self):
        for path in [".github/workflows/unity-android-build.yml", ".github/workflows/unity-linux-server-build.yml"]:
            workflow = (ROOT / path).read_text(encoding="utf-8")
            self.assertIn("GameCI-compatible Unity_lic.ulf", workflow)
            self.assertIn("UnityEntitlementLicense.xml", workflow)
            self.assertIn("manual .alf activation is unsupported", workflow)

    def test_editor_build_checklist_covers_scenes_shaders_and_both_platform_modules(self):
        build = (ROOT / "Assets/Editor/AaravaliBuildAutomation.cs").read_text(encoding="utf-8")
        self.assertIn('Aaravali/BUILD CHECKLIST: Scenes + Shaders + Build Support', build)
        self.assertIn('BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android)', build)
        self.assertIn('BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneLinux64)', build)
        self.assertIn('Shader.Find("Universal Render Pipeline/Lit")', build)
        self.assertIn('AssetDatabase.FindAssets("t:Material"', build)
        self.assertIn('Assets/Generated/AaravaliPlayer.prefab', build)

    def test_android_build_fails_closed_without_unity_license(self):
        workflow = (ROOT / ".github/workflows/unity-android-build.yml").read_text(encoding="utf-8")
        self.assertIn("secrets.UNITY_LICENSE", workflow)
        self.assertIn("UNITY_PASSWORD", workflow)
        self.assertIn("UNITY_EMAIL", workflow)
        self.assertIn("repository secret is missing", workflow)

    def test_android_build_verifies_and_uploads_only_the_exact_apk(self):
        workflow = (ROOT / ".github/workflows/unity-android-build.yml").read_text(encoding="utf-8")
        self.assertIn("test -s build/Android/ARAVALI-The-Sacred-Soil-Lite.apk", workflow)
        self.assertIn("actions/upload-artifact@v4", workflow)
        self.assertIn("path: build/Android/ARAVALI-The-Sacred-Soil-Lite.apk", workflow)
        self.assertIn("if-no-files-found: error", workflow)
        self.assertIn("retention-days: 14", workflow)

    def test_android_build_targets_arm64_development_apk_in_editor_automation(self):
        build = (ROOT / "Assets/Editor/AaravaliBuildAutomation.cs").read_text(encoding="utf-8")
        self.assertIn("BuildTarget.Android", build)
        self.assertIn("AndroidArchitecture.ARM64", build)
        self.assertIn("buildAppBundle = false", build)
        self.assertIn("DEVELOPMENT APK", build)

    def test_linux_dedicated_server_generates_real_scenes_before_build(self):
        build = (ROOT / "Assets/Editor/AaravaliBuildAutomation.cs").read_text(encoding="utf-8")
        method = build.split("public static void BuildLinuxDedicatedServer()", 1)[1].split(
            "private static bool ValidateBuildScenes()", 1
        )[0]
        self.assertIn("GenerateAndSaveLiteScenesForBuild()", method)
        self.assertIn("BuildTarget.StandaloneLinux64", method)
        self.assertIn("StandaloneBuildSubtarget.Server", method)

    def test_linux_server_workflow_is_manual_secure_and_checks_artifact(self):
        workflow = (ROOT / ".github/workflows/unity-linux-server-build.yml").read_text(encoding="utf-8")
        self.assertIn("workflow_dispatch:", workflow)
        self.assertIn("secrets.UNITY_LICENSE", workflow)
        self.assertIn("UNITY_PASSWORD", workflow)
        self.assertIn("UNITY_EMAIL", workflow)
        self.assertIn("repository secret is missing", workflow)
        self.assertIn("unityVersion: 6000.0.28f1", workflow)
        self.assertIn("targetPlatform: StandaloneLinux64", workflow)
        self.assertIn("buildMethod: Aaravali.Lite.Editor.AaravaliBuildAutomation.BuildLinuxDedicatedServer", workflow)
        self.assertIn("test -s Builds/LinuxServer/AaravaliServer.x86_64", workflow)
        self.assertIn("test -d Builds/LinuxServer/AaravaliServer_Data", workflow)
        self.assertIn("actions/upload-artifact@v4", workflow)
        self.assertIn("if-no-files-found: error", workflow)

    def test_release_runbook_documents_external_gates_and_two_phone_test(self):
        guide = (ROOT / "Docs/UNITY6_BUILD_AND_TWO_DEVICE_TEST_RUNBOOK.md").read_text(encoding="utf-8")
        for required in ["UNITY_LICENSE", "Two-phone Relay smoke test", "DTLS", "60 clients",
                         "not a deployed server", "not a Unity compile"]:
            self.assertIn(required, guide)

    def test_one_click_generates_and_saves_all_three_scenes(self):
        setup = (ROOT / "Assets/Editor/AaravaliOneClickSetup.cs").read_text(encoding="utf-8")
        lobby_builder = (ROOT / "Assets/Editor/AaravaliLobbySceneBuilder.cs").read_text(encoding="utf-8")
        self.assertIn("OpenScene(LobbyPath, OpenSceneMode.Single)", setup)
        self.assertIn("AaravaliLobbySceneBuilder.BuildLobbyScene()", setup)
        self.assertIn("ValidateGeneratedMainMenuContents()", setup)
        self.assertIn("ValidateGeneratedLobbySceneContents()", setup)
        self.assertIn("ValidateGeneratedBattleSceneContents()", setup)
        self.assertIn("LobbySceneUI", lobby_builder)
        self.assertIn("Start_Battle_Button", lobby_builder)
        self.assertIn("Leave_Lobby_Button", lobby_builder)

    def test_main_menu_serializes_relay_and_direct_ip_controls(self):
        builder = (ROOT / "Assets/Editor/AaravaliMenuBuilder.cs").read_text(encoding="utf-8")
        controller = (ROOT / "Assets/Scripts/UI/OnlineLobbyUI.cs").read_text(encoding="utf-8")
        for field in ["directIpAddressInput", "directIpPortInput", "directIpHostButton", "directIpJoinButton"]:
            self.assertIn(field, builder)
            self.assertIn(field, controller)
        self.assertIn("DirectIpHostClicked", controller)
        self.assertIn("DirectIpJoinClicked", controller)

    def test_direct_ip_path_validates_ipv4_port_and_does_not_claim_relay_encryption(self):
        direct = (ROOT / "Assets/Scripts/Network/DirectIpConnectionManager.cs").read_text(encoding="utf-8")
        self.assertIn("AddressFamily.InterNetwork", direct)
        self.assertIn("parsed < 1 || parsed > 65535", direct)
        self.assertIn('transport.UseEncryption = false', direct)
        self.assertIn("router port forwarding", direct)
        self.assertIn("transport.SetConnectionData", direct)
        self.assertIn("manager.Shutdown()", direct)
        self.assertIn("!manager.NetworkConfig.EnableSceneManagement", direct)

    def test_relay_and_direct_ip_hosts_enter_shared_lobby_before_battle(self):
        relay = (ROOT / "Assets/Scripts/Network/RoomRelayManager.cs").read_text(encoding="utf-8")
        direct = (ROOT / "Assets/Scripts/Network/DirectIpConnectionManager.cs").read_text(encoding="utf-8")
        lobby = (ROOT / "Assets/Scripts/UI/LobbySceneUI.cs").read_text(encoding="utf-8")
        self.assertIn('const string lobbyScene = "02_Lobby"', relay)
        self.assertIn("TryLoadLobbyScene(manager)", relay)
        self.assertIn("if (!TryLoadLobbyScene(manager))", relay)
        self.assertIn('"02_Lobby"', direct)
        self.assertIn("StartBattleFromLobbyAsync", relay)
        self.assertIn('"03_BattleRoyale_Aravalli"', lobby)

    def test_generated_network_root_enables_scene_sync_and_direct_ip_service(self):
        world = (ROOT / "Assets/Editor/AaravaliWorldBuilder.cs").read_text(encoding="utf-8")
        self.assertIn("manager.NetworkConfig.EnableSceneManagement = true", world)
        self.assertIn("!manager.NetworkConfig.EnableSceneManagement", (ROOT / "Assets/Editor/AaravaliOneClickSetup.cs").read_text(encoding="utf-8"))
        self.assertIn("Undo.AddComponent<DirectIpConnectionManager>(networkRoot)", world)

    def test_generated_scene_wiring_validates_required_serialized_references(self):
        setup = (ROOT / "Assets/Editor/AaravaliOneClickSetup.cs").read_text(encoding="utf-8")
        self.assertIn("RequireSerializedReference(controller, \"directIpAddressInput\")", setup)
        self.assertIn("RequireSerializedReference(controller, \"startBattleButton\")", setup)
        self.assertIn("ValidateGeneratedBattleSceneContents()", setup)

    def test_local_unity_cli_scripts_call_editor_build_methods_and_check_outputs(self):
        android = (ROOT / "Tools/build_unity_android.sh").read_text(encoding="utf-8")
        linux = (ROOT / "Tools/build_unity_linux_server.sh").read_text(encoding="utf-8")
        self.assertIn("UNITY_EDITOR", android)
        self.assertIn("BuildAndroidDevelopmentApk", android)
        self.assertIn("ARAVALI-The-Sacred-Soil-Lite.apk", android)
        self.assertIn("UNITY_EDITOR", linux)
        self.assertIn("BuildLinuxDedicatedServer", linux)
        self.assertIn("AaravaliServer.x86_64", linux)

    def test_battle_scene_validator_checks_spawn_loot_vehicles_doors_and_landmarks(self):
        setup = (ROOT / "Assets/Editor/AaravaliOneClickSetup.cs").read_text(encoding="utf-8")
        self.assertIn('FindProperty("spawnPoints")', setup)
        self.assertIn("spawnArray.arraySize != 60", setup)
        self.assertIn("spawnArray.GetArrayElementAtIndex(i).objectReferenceValue == null", setup)
        self.assertIn("loot.Length < 36", setup)
        self.assertIn("vehicles.Length < 3", setup)
        self.assertIn("doors.Length < 3", setup)
        for marker in ["Jaisamand_Lake", "Pichola_Lake", "Fatehsagar_Lake", "Udaisagar_Lake",
                       "Rajsamand_Lake", "Jaisamand_Sanctuary", "Nauchowki_Pal", "Udaipur_City",
                       "Kumbhalgarh_Fort", "Chittorgarh_Fort", "City_Palace", "Sajjangarh_Monsoon_Palace"]:
            self.assertIn(marker, setup)

    def test_generated_menu_button_threshold_matches_eight_created_actions(self):
        builder = (ROOT / "Assets/Editor/AaravaliMenuBuilder.cs").read_text(encoding="utf-8")
        setup = (ROOT / "Assets/Editor/AaravaliOneClickSetup.cs").read_text(encoding="utf-8")
        self.assertEqual(builder.count("CreateButton(panel.transform"), 8)
        self.assertIn("FindObjectsSortMode.None).Length < 8", setup)

    def test_battle_scene_validator_requires_all_mobile_hud_bridges_and_controls(self):
        setup = (ROOT / "Assets/Editor/AaravaliOneClickSetup.cs").read_text(encoding="utf-8")
        for required in ["MobileCombatInput", "MobileLootPickupInput", "MobileJumpInputRouter",
                         "MobileAimInput", "MobileStanceInputRouter", "MobileVehicleInput",
                         "MobileInteractInput", "MobileFireButtonSettings", "AimSensitivityPanel",
                         "AimSensitivitySettingsBridge", "MobileVirtualJoystick", "MobileTouchLookArea",
                         "MobileFireButtonInput", "MobileVehicleHoldButton"]:
            self.assertIn(required, setup)
        self.assertIn("Length < 15", setup)

    def test_editor_validator_handles_menu_lobby_and_gameplay_scene_roles(self):
        validator = (ROOT / "Assets/Editor/AaravaliProjectValidator.cs").read_text(encoding="utf-8")
        self.assertIn('sceneName == "01_MainMenu"', validator)
        self.assertIn('sceneName == "02_Lobby"', validator)
        self.assertIn("ValidateMainMenuScene(errors, warnings)", validator)
        self.assertIn("ValidateLobbyScene(errors, warnings)", validator)
        self.assertIn("ValidateSerializedReference", validator)
        self.assertIn("persistent Main Menu root", validator)

    def test_direct_ip_disconnect_callbacks_are_unsubscribed_and_clients_return_to_menu(self):
        direct = (ROOT / "Assets/Scripts/Network/DirectIpConnectionManager.cs").read_text(encoding="utf-8")
        lobby = (ROOT / "Assets/Scripts/UI/LobbySceneUI.cs").read_text(encoding="utf-8")
        self.assertIn("OnClientDisconnectCallback += HandleClientDisconnected", direct)
        self.assertIn("OnClientDisconnectCallback -= HandleClientDisconnected", direct)
        self.assertIn("clientId == manager.LocalClientId", direct)
        self.assertIn("OnClientDisconnectCallback += HandleClientDisconnected", lobby)
        self.assertIn("OnClientDisconnectCallback -= HandleClientDisconnected", lobby)
        self.assertIn("subscribedManager.Shutdown()", lobby)
        self.assertIn('SceneManager.LoadScene("01_MainMenu", LoadSceneMode.Single)', lobby)

    def test_server_interaction_line_of_sight_ignores_player_self_colliders(self):
        helper = (ROOT / "Assets/Scripts/Gameplay/ServerLineOfSight.cs").read_text(encoding="utf-8")
        for gameplay_file in ["WorldLootPickup.cs", "NetworkDoorInteractable.cs", "NetworkVehicleController.cs"]:
            source = (ROOT / "Assets/Scripts/Gameplay" / gameplay_file).read_text(encoding="utf-8")
            self.assertIn("ServerLineOfSight.HasClearPath", source)
        self.assertIn("hitTransform.IsChildOf(observer)", helper)
        self.assertIn("nearestTransform.IsChildOf(target)", helper)
        self.assertIn("Hits[i].distance >= nearestDistance", helper)

    def test_combat_raycast_skips_shooters_own_colliders_and_uses_nearest_hit(self):
        combat = (ROOT / "Assets/Scripts/Gameplay/PlayerCombatSystem.cs").read_text(encoding="utf-8")
        self.assertIn("Physics.RaycastNonAlloc(origin, direction, combatHitBuffer", combat)
        self.assertIn("hitTransform == transform || hitTransform.IsChildOf(transform)", combat)
        self.assertIn("candidate.distance >= nearestDistance", combat)
        self.assertIn("TryGetFirstCombatHit(origin, direction, settings.maximumRange", combat)

    def test_combat_raycast_fails_closed_when_nonalloc_buffer_is_full(self):
        combat = (ROOT / "Assets/Scripts/Gameplay/PlayerCombatSystem.cs").read_text(encoding="utf-8")
        self.assertIn("if (hitCount >= combatHitBuffer.Length) return false", combat)

    def test_vehicle_releases_driver_and_entry_throttle_on_client_disconnect(self):
        vehicle = (ROOT / "Assets/Scripts/Gameplay/NetworkVehicleController.cs").read_text(encoding="utf-8")
        self.assertIn("OnClientDisconnectCallback += HandleClientDisconnected", vehicle)
        self.assertIn("OnClientDisconnectCallback -= HandleClientDisconnected", vehicle)
        self.assertIn("nextEntryRequestAt.Remove(clientId)", vehicle)
        self.assertIn("DriverClientId.Value == clientId", vehicle)
        self.assertIn("ReleaseDriver()", vehicle)

    def test_mobile_performance_bootstrap_is_singleton_across_scene_reloads(self):
        profile = (ROOT / "Assets/Scripts/Gameplay/MobilePerformanceBootstrap.cs").read_text(encoding="utf-8")
        self.assertIn("private static MobilePerformanceBootstrap instance", profile)
        self.assertIn("if (instance != null && instance != this)", profile)
        self.assertIn("Application.lowMemory -= HandleLowMemory", profile)
        self.assertIn("if (instance == this) instance = null", profile)

    def test_low_memory_profile_is_conservative_and_adaptive(self):
        profile = (ROOT / "Assets/Scripts/Gameplay/MobilePerformanceBootstrap.cs").read_text(encoding="utf-8")
        self.assertIn("memoryMb <= 3072", profile)
        self.assertIn("memoryMb <= 4096", profile)
        self.assertIn("Application.targetFrameRate = 30", profile)
        self.assertIn("Application.targetFrameRate = 45", profile)
        self.assertIn("Application.targetFrameRate = 60", profile)
        self.assertIn("Application.lowMemory += HandleLowMemory", profile)


if __name__ == "__main__":
    unittest.main(verbosity=2)
