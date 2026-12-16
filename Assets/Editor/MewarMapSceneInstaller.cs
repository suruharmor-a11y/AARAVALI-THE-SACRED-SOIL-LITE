#if UNITY_EDITOR
using Aaravali.Lite.UI;
using Aaravali.Lite.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Aaravali.Lite.Editor
{
    /// <summary>Installs the Mewar map runtime loader and tactical UI into generated Aravalli scenes.</summary>
    public static class MewarMapSceneInstaller
    {
        private const string JsonPath = "Assets/Data/MewarMapLocations.json";
        private const string RootName = "Mewar_Map_System";

        public static void Install(Transform parent)
        {
            TextAsset json = AssetDatabase.LoadAssetAtPath<TextAsset>(JsonPath);
            if (json == null)
                throw new System.InvalidOperationException("Missing " + JsonPath + ". Add the Mewar POI data before generating the scene.");

            Transform existing = parent != null ? parent.Find(RootName) : null;
            GameObject root = existing != null ? existing.gameObject : new GameObject(RootName);
            if (existing == null && parent != null) root.transform.SetParent(parent, false);

            MewarMapDataLoader loader = root.GetComponent<MewarMapDataLoader>();
            if (loader == null) loader = Undo.AddComponent<MewarMapDataLoader>(root);
            SerializedObject loaderObject = new SerializedObject(loader);
            loaderObject.FindProperty("mapJson").objectReferenceValue = json;
            loaderObject.FindProperty("loadOnAwake").boolValue = false;
            loaderObject.ApplyModifiedPropertiesWithoutUndo();

            if (root.GetComponent<MewarTacticalMapUI>() == null)
                Undo.AddComponent<MewarTacticalMapUI>(root);

            EditorUtility.SetDirty(root);
            EditorUtility.SetDirty(loader);
        }

        [MenuItem("Aaravali/Mewar/Install Tactical Map in Active Scene")]
        public static void InstallInActiveScene()
        {
            Install(null);
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            Debug.Log("[Mewar] Tactical map loader and runtime POI UI installed. Save the active scene.");
        }
    }
}
#endif
