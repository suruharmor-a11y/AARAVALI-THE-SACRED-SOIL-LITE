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

    def test_android_build_fails_closed_without_unity_license(self):
        workflow = (ROOT / ".github/workflows/unity-android-build.yml").read_text(encoding="utf-8")
        self.assertIn("secrets.UNITY_LICENSE", workflow)
        self.assertIn("UNITY_LICENSE repository secret is missing", workflow)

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
        self.assertIn("UNITY_LICENSE repository secret is missing", workflow)
        self.assertIn("unityVersion: 6000.0.28f1", workflow)
        self.assertIn("targetPlatform: StandaloneLinux64", workflow)
        self.assertIn("buildMethod: Aaravali.Lite.Editor.AaravaliBuildAutomation.BuildLinuxDedicatedServer", workflow)
        self.assertIn("test -s Builds/LinuxServer/AaravaliServer.x86_64", workflow)
        self.assertIn("test -d Builds/LinuxServer/AaravaliServer_Data", workflow)
        self.assertIn("actions/upload-artifact@v4", workflow)
        self.assertIn("if-no-files-found: error", workflow)

    def test_release_runbook_documents_external_gates_and_two_phone_test(self):
        guide = (ROOT / "Docs/UNITY6_BUILD_AND_TWO_DEVICE_TEST_RUNBOOK.md").read_text(encoding="utf-8")
        for required in ["UNITY_LICENSE", "two-phone smoke test", "DTLS", "60 clients",
                         "not a deployed server", "not a Unity compile"]:
            self.assertIn(required, guide)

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
