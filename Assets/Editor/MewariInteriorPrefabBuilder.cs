#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Aaravali.Lite.Editor
{
    /// <summary>Creates modular, greybox interior prefab layouts; replace generated materials/meshes with licensed photoreal art.</summary>
    public static class MewariInteriorPrefabBuilder
    {
        private const string Output = "Assets/Prefabs/World/Interiors";
        [MenuItem("Aaravali/World/Generate Mewari Interior Prefabs")]
        public static void Generate()
        {
            EnsureFolder("Assets/Prefabs"); EnsureFolder("Assets/Prefabs/World"); EnsureFolder(Output);
            Build("MewariVillageHouse_Small", 1, false, 4, 2);
            Build("MewariVillageHouse_KeluposhDouble", 2, true, 7, 4);
            Build("HeritageFortAndPalace", 3, true, 14, 8);
            Build("ForestOutpostAndTemple", 4, true, 6, 3);
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            Debug.Log("Mewari interior greybox prefabs generated. These are structural prototypes, not photorealistic final art.");
        }
        private static void Build(string name, int type, bool roofAccess, int lootCount, int windows)
        {
            var root = new GameObject(name);
            var floor = Cube(root.transform, "Stone_Floor", new Vector3(0, .1f, 0), new Vector3(12, .2f, 10));
            floor.GetComponent<Renderer>().sharedMaterial = Material("Mewar_Stone", new Color(.42f,.37f,.29f));
            Wall(root.transform,"North_Wall",new Vector3(0,1.6f,5),new Vector3(12,3.2f,.3f));
            Wall(root.transform,"West_Wall",new Vector3(-6,1.6f,0),new Vector3(.3f,3.2f,10));
            Wall(root.transform,"East_Wall",new Vector3(6,1.6f,0),new Vector3(.3f,3.2f,10));
            if (type != 1) Wall(root.transform,"South_Wall_Left",new Vector3(-4,1.6f,-5),new Vector3(4,3.2f,.3f));
            if (type >= 2)
            {
                Wall(root.transform,"Storage_Room_Divider",new Vector3(0,1.6f,1),new Vector3(.25f,3.2f,7));
                Cube(root.transform,"Keluposh_Roof",new Vector3(0,3.4f,0),new Vector3(12.8f,.25f,10.8f));
                if (roofAccess) Cube(root.transform,"Wooden_Roof_Ladder",new Vector3(4.5f,1.5f,-2),new Vector3(.25f,3f,2.5f));
            }
            if (type == 1 || type == 2) Cube(root.transform,"Angan_Courtyard",new Vector3(0,.22f,0),new Vector3(type==1?4:3,.08f,type==1?4:3));
            Cube(root.transform,"Chulha_Corner",new Vector3(-4,.35f,-3.5f),new Vector3(1.1f,.45f,1.1f));
            Cube(root.transform,"Padva_Verandah",new Vector3(0,.3f,-4.1f),new Vector3(7,.18f,1.4f));
            for (int i=0;i<lootCount;i++) { var spot=new GameObject("Loot_Spawn_"+(i+1).ToString("00")); spot.transform.SetParent(root.transform,false); spot.transform.localPosition=new Vector3(-4.5f+(i%4)*3f,.45f,2f-(i/4)*3f); }
            for (int i=0;i<windows;i++) { var win=new GameObject("Window_Opening_"+(i+1).ToString("00")); win.transform.SetParent(root.transform,false); win.transform.localPosition=new Vector3(-5.8f,1.8f,-3.5f+(i%4)*2f); }
            if (type >= 3) { Cube(root.transform,"Darikhana_Hall",new Vector3(0,.25f,2),new Vector3(5,.1f,3)); Cube(root.transform,"Rampart_Walkway",new Vector3(0,3.1f,4.5f),new Vector3(12,.35f,1)); }
            string path=Output+"/"+name+".prefab";
            PrefabUtility.SaveAsPrefabAsset(root,path); Object.DestroyImmediate(root);
        }
        private static void Wall(Transform p,string n,Vector3 pos,Vector3 scale) { Cube(p,n,pos,scale); }
        private static GameObject Cube(Transform p,string n,Vector3 pos,Vector3 scale) { var g=GameObject.CreatePrimitive(PrimitiveType.Cube); g.name=n; g.transform.SetParent(p,false); g.transform.localPosition=pos; g.transform.localScale=scale; return g; }
        private static Material Material(string n,Color c) { string path="Assets/Generated/Materials/"+n+".mat"; if(!AssetDatabase.IsValidFolder("Assets/Generated"))AssetDatabase.CreateFolder("Assets","Generated"); if(!AssetDatabase.IsValidFolder("Assets/Generated/Materials"))AssetDatabase.CreateFolder("Assets/Generated","Materials"); var m=AssetDatabase.LoadAssetAtPath<Material>(path); if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m,path);} m.color=c; return m; }
        private static void EnsureFolder(string path) { if(AssetDatabase.IsValidFolder(path))return; var parent=Path.GetDirectoryName(path).Replace("\\","/"); var name=Path.GetFileName(path); if(!AssetDatabase.IsValidFolder(parent))EnsureFolder(parent); AssetDatabase.CreateFolder(parent,name); }
    }
}
#endif
