#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Aaravali.Lite.Editor
{
    /// <summary>
    /// Creates and saves the generated online menu and Battle Royale world into the
    /// checked-in Unity scenes. Run once after Unity has imported all packages.
    /// </summary>
    public static class AaravaliOneClickSetup
    {
        private const string MainMenuPath = "Assets/Scenes/01_MainMenu.unity";
        private const string BattleRoyalePath = "Assets/Scenes/03_BattleRoyale_Aravalli.unity";

        [MenuItem("Aaravali/ONE-CLICK: Generate And Save Lite Scenes")]
        public static void GenerateAndSaveLiteScenes()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("Stop Play Mode before generating Aaravali scenes.");
                return;
            }

            if (!File.Exists(MainMenuPath) || !File.Exists(BattleRoyalePath))
            {
                Debug.LogError("Aaravali setup stopped: one or more required scene files are missing.");
                return;
            }

            try
            {
                Scene menuScene = EditorSceneManager.OpenScene(MainMenuPath, OpenSceneMode.Single);
                AaravaliMenuBuilder.BuildOnlineMainMenu();
                if (!EditorSceneManager.SaveScene(menuScene))
                    throw new IOException("Could not save the generated Main Menu scene.");

                Scene battleScene = EditorSceneManager.OpenScene(BattleRoyalePath, OpenSceneMode.Single);
                AaravaliWorldBuilder.GenerateWorldForAutomation();
                AaravaliGameplayUIBuilder.BuildGameplayHud();
                if (!EditorSceneManager.SaveScene(battleScene))
                    throw new IOException("Could not save the generated Battle Royale scene.");

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("ARAVALI Lite setup complete: generated online menu, persistent services/player prefab, 1.2 km greybox world, mission sites, wildlife, loot, spawn zones and mobile HUD. Unity compilation, service configuration and device testing are still required.");
                EditorUtility.DisplayDialog("ARAVALI Lite Setup",
                    "Generated and saved Main Menu and Battle Royale scenes. Next: check the Unity Console, run Aaravali > Validate Active Scene Setup in the Battle Royale scene, then build the Android Development APK.",
                    "OK");
            }
            catch (System.Exception exception)
            {
                Debug.LogException(exception);
                EditorUtility.DisplayDialog("ARAVALI Lite Setup Failed",
                    "Scene generation stopped. See the Unity Console for the exact error. Existing saved scenes were not intentionally overwritten beyond the completed steps.",
                    "OK");
            }
        }
    }
}
#endif
