#if UNITY_EDITOR
using Aaravali.Lite.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Aaravali.Lite.Editor
{
    public static class MewarWorldBakeMenu
    {
        const string ScenePath="Assets/Scenes/03_BattleRoyale_Aravalli.unity";
        [MenuItem("AARAVALI/Mewar/Setup Battle Royale World")]
        public static void SetupScene()
        {
            var scene=SceneManager.GetActiveScene();
            if(scene.path!=ScenePath){EditorUtility.DisplayDialog("AARAVALI","पहले 03_BattleRoyale_Aravalli scene खोलें।","OK");return;}
            var data=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Data/MewarMapLocations.json");
            if(!data){EditorUtility.DisplayDialog("AARAVALI","MewarMapLocations.json नहीं मिला।","OK");return;}
            var root=GameObject.Find("Mewar_World_Root");if(!root)root=new GameObject("Mewar_World_Root");
            var loader=root.GetComponent<MewarMapDataLoader>();if(!loader)loader=root.AddComponent<MewarMapDataLoader>();
            var so=new SerializedObject(loader);so.FindProperty("mapJson").objectReferenceValue=data;so.FindProperty("loadOnAwake").boolValue=true;so.ApplyModifiedPropertiesWithoutUndo();
            var world=root.GetComponent<MewarWorldGenerator>();if(!world)world=root.AddComponent<MewarWorldGenerator>();
            var hud=root.GetComponent<Aaravali.Lite.UI.MewarNearbyPoiHUD>();if(!hud)hud=root.AddComponent<Aaravali.Lite.UI.MewarNearbyPoiHUD>();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            EditorUtility.DisplayDialog("AARAVALI","World root, map loader और nearby POI HUD scene में जोड़ दिए। Terrain bake के लिए Build World चलाएँ।","OK");
        }
        [MenuItem("AARAVALI/Mewar/Build World (Procedural Greybox)")]
        public static void BuildWorld()
        {
            var root=GameObject.Find("Mewar_World_Root");if(!root){SetupScene();root=GameObject.Find("Mewar_World_Root");}
            if(!root)return;
            var world=root.GetComponent<MewarWorldGenerator>();if(!world)world=root.AddComponent<MewarWorldGenerator>();
            if(!world.BuildWorld())return;
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            EditorUtility.DisplayDialog("AARAVALI","Procedural terrain/POI anchors/road greybox/lake placeholders बनाए। SRTM DEM और reviewed OSM vectors से final GIS bake अभी अलग चरण है।","OK");
        }
    }
}
#endif