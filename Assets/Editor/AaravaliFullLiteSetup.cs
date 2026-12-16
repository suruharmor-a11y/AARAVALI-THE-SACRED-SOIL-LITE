#if UNITY_EDITOR
using System;
using Aaravali.Lite.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Aaravali.Lite.Editor
{
    /// <summary>Single entry point that composes the existing deterministic scene generator and preflight checklist.</summary>
    public static class AaravaliFullLiteSetup
    {
        [MenuItem("AARAVALI/ONE-CLICK: Setup & Validate Full Lite Game")]
        public static void SetupAndValidate()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("AARAVALI Setup","Play Mode बंद करें और फिर One-Click Setup चलाएँ।","OK");
                return;
            }
            try
            {
                AaravaliOneClickSetup.GenerateAndSaveLiteScenesForBuild();
                InstallRuntimeServices();
                AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
                AaravaliBuildAutomation.RunLocalBuildChecklist();
                Debug.Log("[AARAVALI] Full Lite setup generation completed. Review Build Checklist errors/warnings and Unity Console before packaging.");
            }
            catch(Exception ex)
            {
                Debug.LogException(ex);
                EditorUtility.DisplayDialog("AARAVALI Setup Failed","Setup/validation रुका। Unity Console में exception देखें।","OK");
            }
        }

        static void InstallRuntimeServices()
        {
            const string battlePath="Assets/Scenes/03_BattleRoyale_Aravalli.unity";
            Scene scene=EditorSceneManager.OpenScene(battlePath,OpenSceneMode.Single);
            GameObject root=GameObject.Find("AARAVALI_RUNTIME_SERVICES");
            if(!root)root=new GameObject("AARAVALI_RUNTIME_SERVICES");
            if(!root.GetComponent<AaravaliAudioManager>())root.AddComponent<AaravaliAudioManager>();
            if(!root.GetComponent<AaravaliObjectPoolRegistry>())root.AddComponent<AaravaliObjectPoolRegistry>();
            if (!UnityEngine.Object.FindFirstObjectByType<MobilePerformanceBootstrap>())
                root.AddComponent<MobilePerformanceBootstrap>();

            InstallCharacterSlots();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("Could not save runtime service wiring to Battle Royale scene.");
        }

        static void InstallCharacterSlots()
        {
            const string prefabPath = "Assets/Generated/AaravaliPlayer.prefab";
            GameObject sourcePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (!sourcePrefab)
            {
                Debug.LogWarning("[AARAVALI] Player prefab was not found; character attire slots were not added: " + prefabPath);
                return;
            }

            GameObject prefabContents = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                if (!prefabContents.GetComponent<CharacterAttireManager>())
                    prefabContents.AddComponent<CharacterAttireManager>();

                PrefabUtility.SaveAsPrefabAsset(prefabContents, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabContents);
            }
        }
    }
}
#endif
