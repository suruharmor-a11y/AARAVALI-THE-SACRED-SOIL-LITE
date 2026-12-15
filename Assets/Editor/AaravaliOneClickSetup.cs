#if UNITY_EDITOR
using System.IO;
using System.Linq;
using Aaravali.Lite.Gameplay;
using Aaravali.Lite.Network;
using Aaravali.Lite.UI;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Netcode.Components;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Aaravali.Lite.Editor
{
    /// <summary>Generates and saves the online menu and Battle Royale scene for local and CI builds.</summary>
    public static class AaravaliOneClickSetup
    {
        private const string MainMenuPath = "Assets/Scenes/01_MainMenu.unity";
        private const string BattleRoyalePath = "Assets/Scenes/03_BattleRoyale_Aravalli.unity";
        private const string LobbyPath = "Assets/Scenes/02_Lobby.unity";

        [MenuItem("Aaravali/ONE-CLICK: Generate And Save Lite Scenes")]
        public static void GenerateAndSaveLiteScenes()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("Stop Play Mode before generating Aaravali scenes.");
                return;
            }

            try
            {
                GenerateAndSaveLiteScenesForBuild();
                EditorUtility.DisplayDialog("ARAVALI Lite Setup",
                    "Generated and saved Main Menu, Lobby and Battle Royale scenes. Check the Unity Console and validate each scene before building.",
                    "OK");
            }
            catch (System.Exception exception)
            {
                Debug.LogException(exception);
                EditorUtility.DisplayDialog("ARAVALI Lite Setup Failed",
                    "Scene generation stopped. See the Unity Console for the exact error. Do not use this project build until the errors are fixed.",
                    "OK");
            }
        }

        // CI entry point: intentionally has no dialogs and throws on failure so the
        // Unity batch process exits unsuccessfully instead of packaging placeholder scenes.
        public static void GenerateAndSaveLiteScenesForBuild()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new System.InvalidOperationException("Stop Play Mode before generating Aaravali scenes.");

            foreach (string path in new[] { MainMenuPath, LobbyPath, BattleRoyalePath })
                if (!File.Exists(path))
                    throw new FileNotFoundException("Required build scene is missing.", path);

            AaravaliMewarCatalogBuilder.EnsureCatalog();
            AaravaliMobileRenderingFixes.ApplyAll();
            EnsureBuildScenesRegistered();

            Scene menuScene = EditorSceneManager.OpenScene(MainMenuPath, OpenSceneMode.Single);
            AaravaliMenuBuilder.BuildOnlineMainMenu();
            if (!EditorSceneManager.SaveScene(menuScene))
                throw new IOException("Could not save the generated Main Menu scene.");
            ValidateGeneratedMainMenuContents();

            Scene lobbyScene = EditorSceneManager.OpenScene(LobbyPath, OpenSceneMode.Single);
            AaravaliLobbySceneBuilder.BuildLobbyScene();
            ValidateGeneratedLobbySceneContents();
            if (!EditorSceneManager.SaveScene(lobbyScene))
                throw new IOException("Could not save the generated Lobby scene.");

            Scene battleScene = EditorSceneManager.OpenScene(BattleRoyalePath, OpenSceneMode.Single);
            AaravaliWorldBuilder.GenerateWorldForAutomation();
            // Generated world materials are created during world generation; run the URP repair pass again afterwards.
            AaravaliMobileRenderingFixes.ApplyAll();
            AaravaliGameplayUIBuilder.BuildGameplayHud();
            // The dedicated server starts directly in this scene, without visiting the
            // Main Menu. Give it its own bootstrap root; clients/hosts retain the menu
            // root and discard this duplicate before its NetworkManager initializes.
            AaravaliWorldBuilder.EnsureNetworkingBootstrap();
            ValidateGeneratedBattleSceneContents();
            if (!EditorSceneManager.SaveScene(battleScene))
                throw new IOException("Could not save the generated Battle Royale scene.");

            AaravaliArenaSceneBuilder.BuildArenaScenesForAutomation();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            ValidateGeneratedSceneFiles();
            Debug.Log("ARAVALI Lite scenes generated and saved: wired Relay/direct-IP Main Menu, shared Lobby, Battle Royale greybox, persistent player prefab, objectives, wildlife, loot, vehicles, doors, spawn points, safe zone and mobile HUD.");
        }

        private static void ValidateGeneratedMainMenuContents()
        {
            if (Object.FindFirstObjectByType<Canvas>() == null ||
                Object.FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
                throw new System.InvalidOperationException("Generated Main Menu is missing its Canvas or EventSystem.");

            OnlineLobbyUI controller = Object.FindFirstObjectByType<OnlineLobbyUI>();
            if (controller == null)
                throw new System.InvalidOperationException("Generated Main Menu is missing OnlineLobbyUI.");
            RequireSerializedReference(controller, "displayNameInput");
            RequireSerializedReference(controller, "lobbyCodeInput");
            RequireSerializedReference(controller, "directIpAddressInput");
            RequireSerializedReference(controller, "directIpPortInput");
            RequireSerializedReference(controller, "createButton");
            RequireSerializedReference(controller, "quickJoinButton");
            RequireSerializedReference(controller, "joinCodeButton");
            RequireSerializedReference(controller, "matchmakeButton");
            RequireSerializedReference(controller, "cancelMatchmakingButton");
            RequireSerializedReference(controller, "leaveButton");
            RequireSerializedReference(controller, "directIpHostButton");
            RequireSerializedReference(controller, "directIpJoinButton");
            RequireSerializedReference(controller, "statusLabel");
            RequireSceneObject<NetworkManager>("Main Menu NetworkManager");
            RequireSceneObject<DirectIpConnectionManager>("Direct-IP connection service");
            RequireSceneObject<RoomRelayManager>("Relay connection service");
            if (Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None).Length < 8)
                throw new System.InvalidOperationException("Generated Main Menu is missing one or more Relay/direct-IP buttons.");
        }

        private static void ValidateGeneratedLobbySceneContents()
        {
            if (Object.FindFirstObjectByType<Canvas>() == null ||
                Object.FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
                throw new System.InvalidOperationException("Generated Lobby is missing its Canvas or EventSystem.");

            LobbySceneUI controller = Object.FindFirstObjectByType<LobbySceneUI>();
            if (controller == null)
                throw new System.InvalidOperationException("Generated LobbySceneUI is missing.");
            RequireSerializedReference(controller, "titleLabel");
            RequireSerializedReference(controller, "statusLabel");
            RequireSerializedReference(controller, "startBattleButton");
            RequireSerializedReference(controller, "leaveButton");
            RequireSerializedReference(controller, "modeLabel");
            RequireSerializedReference(controller, "outfitLabel");
            RequireSerializedReference(controller, "languageLabel");
            RequireSerializedReference(controller, "directIpAddressInput");
            RequireSerializedReference(controller, "directIpPortInput");
            if (Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None).Length < 18)
                throw new System.InvalidOperationException("Generated Lobby is missing mode, outfit, language, arena or invite buttons.");
        }

        private static void RequireSerializedReference(Object target, string propertyName)
        {
            SerializedProperty property = new SerializedObject(target).FindProperty(propertyName);
            if (property == null || property.objectReferenceValue == null)
                throw new System.InvalidOperationException(target.GetType().Name +
                    " has an unassigned required reference: " + propertyName);
        }

        private static void ValidateGeneratedBattleSceneContents()
        {
            NetworkManager manager = Object.FindFirstObjectByType<NetworkManager>();
            if (manager == null || manager.GetComponent<UnityTransport>() == null ||
                manager.NetworkConfig == null || !manager.NetworkConfig.EnableSceneManagement)
                throw new System.InvalidOperationException("Generated Battle Royale scene requires NetworkManager + UnityTransport with NGO scene management enabled.");

            GameObject playerPrefab = manager.NetworkConfig != null ? manager.NetworkConfig.PlayerPrefab : null;
            if (playerPrefab == null)
                throw new System.InvalidOperationException("Generated network player prefab is not assigned.");
            Require<PlayerHealthArmorSystem>(playerPrefab, "player prefab");
            Require<PlayerStateSync>(playerPrefab, "player prefab");
            Require<SquadAssignmentSystem>(playerPrefab, "player prefab");
            Require<PlayerCombatSystem>(playerPrefab, "player prefab");
            Require<NetworkPlayerMovement>(playerPrefab, "player prefab");
            Require<ThirdPersonCameraRig>(playerPrefab, "player prefab");
            Require<CharacterController>(playerPrefab, "player prefab");
            Require<NetworkObject>(playerPrefab, "player prefab");
            Require<NetworkTransform>(playerPrefab, "player prefab");

            RequireSceneObject<MatchStateManager>("match state");
            BattleRoyaleSpawnManager spawnManager = RequireSceneObject<BattleRoyaleSpawnManager>("spawn manager");
            SerializedProperty spawnArray = new SerializedObject(spawnManager).FindProperty("spawnPoints");
            if (spawnArray == null || spawnArray.arraySize != 60)
                throw new System.InvalidOperationException("Battle Royale requires exactly 60 squad spawn transforms.");
            for (int i = 0; i < spawnArray.arraySize; i++)
                if (spawnArray.GetArrayElementAtIndex(i).objectReferenceValue == null)
                    throw new System.InvalidOperationException("Spawn transform " + i + " is not assigned.");
            RequireSceneObject<BattleRoyaleZoneController>("safe zone");

            MissionObjectiveController[] objectives = Object.FindObjectsByType<MissionObjectiveController>(FindObjectsSortMode.None);
            if (objectives.Length < 4)
                throw new System.InvalidOperationException("The four Jal, Zameen, Jungle and Wildlife mission sites were not generated.");
            foreach (MissionObjectiveController objective in objectives)
                Require<NetworkObject>(objective.gameObject, "mission objective " + objective.name);

            WildlifeHabitatAgent[] wildlife = Object.FindObjectsByType<WildlifeHabitatAgent>(FindObjectsSortMode.None);
            if (wildlife.Length < 4)
                throw new System.InvalidOperationException("Protected wildlife habitat agents were not generated.");
            foreach (WildlifeHabitatAgent animal in wildlife)
            {
                Require<NetworkObject>(animal.gameObject, "wildlife agent " + animal.name);
                Require<NetworkTransform>(animal.gameObject, "wildlife agent " + animal.name);
            }

            NetworkVehicleController[] vehicles = Object.FindObjectsByType<NetworkVehicleController>(FindObjectsSortMode.None);
            if (vehicles.Length < 3)
                throw new System.InvalidOperationException("The three Lite network vehicles were not generated.");
            foreach (NetworkVehicleController vehicle in vehicles)
            {
                Require<NetworkObject>(vehicle.gameObject, "vehicle " + vehicle.name);
                Require<NetworkTransform>(vehicle.gameObject, "vehicle " + vehicle.name);
                Require<NetworkRigidbody>(vehicle.gameObject, "vehicle " + vehicle.name);
            }

            NetworkDoorInteractable[] doors = Object.FindObjectsByType<NetworkDoorInteractable>(FindObjectsSortMode.None);
            if (doors.Length < 3)
                throw new System.InvalidOperationException("No network door was generated.");
            foreach (NetworkDoorInteractable door in doors)
            {
                Require<NetworkObject>(door.gameObject, "door " + door.name);
                Require<NetworkTransform>(door.gameObject, "door " + door.name);
            }

            WorldLootPickup[] loot = Object.FindObjectsByType<WorldLootPickup>(FindObjectsSortMode.None);
            if (loot.Length < 36)
                throw new System.InvalidOperationException("At least 36 scene-synchronized loot pickups are required.");
            foreach (WorldLootPickup pickup in loot)
                Require<NetworkObject>(pickup.gameObject, "loot pickup " + pickup.name);

            foreach (string landmark in new[]
            {
                "Jaisamand_Lake", "Pichola_Lake", "Fatehsagar_Lake", "Udaisagar_Lake", "Rajsamand_Lake",
                "Jaisamand_Sanctuary", "Nauchowki_Pal", "Udaipur_City",
                "Kumbhalgarh_Fort", "Chittorgarh_Fort", "City_Palace", "Sajjangarh_Monsoon_Palace"
            })
                if (GameObject.Find(landmark) == null)
                    throw new System.InvalidOperationException("Mewar/Aravalli landmark is missing: " + landmark);

            BattleRoyaleHUD hud = RequireSceneObject<BattleRoyaleHUD>("Battle Royale HUD");
            RequireSceneObject<VictoryScorecardUI>("Rakshak victory scorecard");
            foreach (string field in new[] { "phaseLabel", "aliveLabel", "countdownLabel", "winnerLabel",
                "healthLabel", "armorLabel", "ammoLabel", "weaponLabel", "killsLabel", "squadLabel", "placementLabel" })
                RequireSerializedReference(hud, field);

            BattleRoyaleMinimap minimap = RequireSceneObject<BattleRoyaleMinimap>("Battle Royale minimap");
            RequireSerializedReference(minimap, "mapImage");
            RequireSerializedReference(minimap, "markerRoot");
            RequireSerializedReference(minimap, "playerMarker");
            RequireSceneObject<MobileHudLayoutManager>("mobile HUD layout");
            RequireSceneObject<MobilePerformanceBootstrap>("mobile performance bootstrap");
            RequireSceneObject<MobileCombatInput>("mobile combat input");
            RequireSceneObject<MobileLootPickupInput>("mobile loot input");
            RequireSceneObject<MobileJumpInputRouter>("mobile jump input");
            RequireSceneObject<MobileAimInput>("mobile aim input");
            RequireSceneObject<MobileStanceInputRouter>("mobile stance input");
            RequireSceneObject<MobileVehicleInput>("mobile vehicle input");
            RequireSceneObject<MobileInteractInput>("mobile interact input");
            RequireSceneObject<MobileFireButtonSettings>("mobile fire settings");
            RequireSceneObject<AimSensitivityPanel>("aim sensitivity panel");
            RequireSceneObject<AimSensitivitySettingsBridge>("aim sensitivity bridge");
            RequireSceneObject<MobileVirtualJoystick>("mobile virtual joystick");
            RequireSceneObject<MobileTouchLookArea>("mobile touch-look area");
            if (Object.FindObjectsByType<MobileFireButtonInput>(FindObjectsSortMode.None).Length < 2)
                throw new System.InvalidOperationException("Both left and right fire buttons must be wired.");
            if (Object.FindObjectsByType<MobileVehicleHoldButton>(FindObjectsSortMode.None).Length < 4)
                throw new System.InvalidOperationException("Vehicle throttle and steering hold buttons are incomplete.");
            if (Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None).Length < 15)
                throw new System.InvalidOperationException("Generated gameplay HUD is missing required action buttons.");
        }

        private static T RequireSceneObject<T>(string description) where T : Component
        {
            T component = Object.FindFirstObjectByType<T>();
            if (component == null)
                throw new System.InvalidOperationException("Generated Battle Royale scene is missing " + description + ".");
            if (component is NetworkBehaviour && component.GetComponent<NetworkObject>() == null)
                throw new System.InvalidOperationException(description + " requires a NetworkObject on the same GameObject.");
            return component;
        }

        private static void Require<T>(GameObject target, string description) where T : Component
        {
            if (target.GetComponent<T>() == null)
                throw new System.InvalidOperationException("Generated " + description + " is missing " + typeof(T).Name + ".");
        }

        private static void EnsureBuildScenesRegistered()
        {
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(
                EditorBuildSettings.scenes);
            foreach (string path in new[] { MainMenuPath, LobbyPath, BattleRoyalePath })
            {
                int index = scenes.FindIndex(scene => scene.path == path);
                if (index >= 0)
                {
                    if (!scenes[index].enabled)
                        scenes[index] = new EditorBuildSettingsScene(path, true);
                    continue;
                }

                scenes.Add(new EditorBuildSettingsScene(path, true));
            }

            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void ValidateGeneratedSceneFiles()
        {
            foreach (string path in new[] { MainMenuPath, LobbyPath, BattleRoyalePath }.Concat(AaravaliArenaSceneBuilder.ScenePaths))
            {
                if (!File.Exists(path))
                    throw new FileNotFoundException("A required scene disappeared during setup.", path);
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null)
                    throw new IOException("Unity could not import the scene asset: " + path);
            }

            if (!File.Exists("Assets/Generated/AaravaliPlayer.prefab"))
                throw new IOException("Generated network player prefab is missing; refusing to build placeholder scenes.");
        }
    }
}
#endif
