#if UNITY_EDITOR
using System.IO;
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
                    "Generated and saved Main Menu and Battle Royale scenes. Check the Unity Console, run Aaravali > Validate Active Scene Setup, then test an Android Development APK.",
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

            EnsureBuildScenesRegistered();

            Scene menuScene = EditorSceneManager.OpenScene(MainMenuPath, OpenSceneMode.Single);
            AaravaliMenuBuilder.BuildOnlineMainMenu();
            if (!EditorSceneManager.SaveScene(menuScene))
                throw new IOException("Could not save the generated Main Menu scene.");

            Scene battleScene = EditorSceneManager.OpenScene(BattleRoyalePath, OpenSceneMode.Single);
            AaravaliWorldBuilder.GenerateWorldForAutomation();
            AaravaliGameplayUIBuilder.BuildGameplayHud();
            // The dedicated server starts directly in this scene, without visiting the
            // Main Menu. Give it its own bootstrap root; clients/hosts retain the menu
            // root and discard this duplicate before its NetworkManager initializes.
            AaravaliWorldBuilder.EnsureNetworkingBootstrap();
            if (!EditorSceneManager.SaveScene(battleScene))
                throw new IOException("Could not save the generated Battle Royale scene.");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            ValidateGeneratedSceneFiles();
            Debug.Log("ARAVALI Lite scenes generated and saved for build: online menu, persistent services/player prefab, greybox world, mission sites, wildlife, loot, spawn zones and mobile HUD.");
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
            foreach (string path in new[] { MainMenuPath, LobbyPath, BattleRoyalePath })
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
