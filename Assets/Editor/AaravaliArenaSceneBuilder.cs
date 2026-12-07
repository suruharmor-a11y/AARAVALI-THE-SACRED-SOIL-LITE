#if UNITY_EDITOR
using System.IO;
using Aaravali.Lite.Gameplay;
using Aaravali.Lite.UI;
using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
namespace Aaravali.Lite.Editor
{
 public static class AaravaliArenaSceneBuilder
 {
  public static readonly string[] ScenePaths={
   "Assets/Scenes/04_Arena_Kumbhalgarh.unity",
   "Assets/Scenes/05_Arena_Jaisamand.unity",
   "Assets/Scenes/06_Arena_Forest.unity",
   "Assets/Scenes/07_Arena_Chittorgarh.unity"
  };
  private static readonly string[] ArenaNames={"Kumbhalgarh Rampart Arena","Jaisamand Ghat Docks","Aravalli Forest Outpost","Chittorgarh Courtyard • Sniper & Bow"};
  public static void BuildArenaScenesForAutomation()
  {
   if(!AssetDatabase.IsValidFolder("Assets/Scenes"))AssetDatabase.CreateFolder("Assets","Scenes");
   for(int i=0;i<ScenePaths.Length;i++)BuildOne(i);
   RegisterBuildScenes();
  }
  private static void BuildOne(int index)
  {
   Scene scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
   if(Object.FindFirstObjectByType<EventSystem>()==null){GameObject es=new GameObject("Arena_EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));es.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();}
   GameObject root=new GameObject("AARAVALI_TDM_ARENA_"+index);
   Material floor=Material("ArenaFloor_"+index,new Color(.31f,.29f,.24f));
   Material wall=Material("ArenaStone_"+index,new Color(.48f,.4f,.3f));
   Material accent=Material("ArenaAccent_"+index,new Color(.12f,.24f,.22f));
   GameObject ground=Primitive(root.transform,"Arena_Ground",PrimitiveType.Cube,new Vector3(0,-.6f,0),new Vector3(90,1,90),floor);
   for(int side=0;side<4;side++)
   {
    Vector3 pos=side==0?new Vector3(0,3,45):side==1?new Vector3(0,3,-45):side==2?new Vector3(45,3,0):new Vector3(-45,3,0);
    Vector3 scale=side<2?new Vector3(90,6,2):new Vector3(2,6,90);
    Primitive(root.transform,"Arena_Perimeter_"+side,PrimitiveType.Cube,pos,scale,wall);
   }
   // Four distinct cover patterns keep each compact map readable on low-memory phones.
   for(int n=0;n<18;n++)
   {
    float x=((n%6)-2.5f)*12f, z=((n/6)-1f)*18f;
    Vector3 pos=new Vector3(x,.9f,z);
    if(index==0)pos.y=1.4f;
    if(index==1){pos.x=Mathf.Sin(n*1.7f)*28f;pos.z=Mathf.Cos(n*1.7f)*28f;}
    if(index==2){pos.x+=Mathf.Sin(n)*5f;pos.z+=Mathf.Cos(n)*5f;}
    if(index==3){pos.x=((n%3)-1)*22f;pos.z=((n/3)-2)*12f;}
    Primitive(root.transform,"Arena_Cover_"+n,PrimitiveType.Cube,pos,new Vector3(index==3?2.2f:3.5f,1.8f,index==1?2.2f:5f),n%3==0?accent:wall);
   }
   if(index==0){for(int i=0;i<8;i++)Primitive(root.transform,"Rampart_Tower_"+i,PrimitiveType.Cylinder,new Vector3(-36+i*10,3, i%2==0?36:-36),new Vector3(3,6,3),accent);}
   if(index==1){for(int i=0;i<6;i++)Primitive(root.transform,"Dock_Pier_"+i,PrimitiveType.Cube,new Vector3(-30+i*12,.15f,-32),new Vector3(5,.3f,22),accent);}
   if(index==2){for(int i=0;i<12;i++)Primitive(root.transform,"Forest_Tree_"+i,PrimitiveType.Cylinder,new Vector3(Mathf.Sin(i*2.1f)*37,3,Mathf.Cos(i*2.1f)*37),new Vector3(2,6,2),accent);}
   if(index==3){for(int i=0;i<4;i++)Primitive(root.transform,"Courtyard_Pillar_"+i,PrimitiveType.Cylinder,new Vector3(i%2==0?-30:30,4,i<2?-30:30),new Vector3(3,8,3),accent);}
   Transform[] spawns=new Transform[8];
   for(int team=0;team<2;team++)for(int member=0;member<4;member++)
   {
    int slot=team*4+member;float x=(team==0?-1:1)*(24f+(member%2)*5f);float z=-18f+(member/2)*36f;
    GameObject point=new GameObject("TDM_Team"+(team+1)+"_Spawn_"+(member+1));point.transform.SetParent(root.transform,false);point.transform.position=new Vector3(x,1,z);point.transform.rotation=Quaternion.LookRotation(new Vector3(-x,0,-z).normalized);spawns[slot]=point.transform;
   }
   GameObject spawnRoot=new GameObject("Arena_Spawn_Manager");spawnRoot.AddComponent<NetworkObject>();BattleRoyaleSpawnManager spawn=spawnRoot.AddComponent<BattleRoyaleSpawnManager>();
   SerializedObject so=new SerializedObject(spawn);SerializedProperty array=so.FindProperty("spawnPoints");array.arraySize=spawns.Length;
   for(int i=0;i<spawns.Length;i++)array.GetArrayElementAtIndex(i).objectReferenceValue=spawns[i];so.ApplyModifiedPropertiesWithoutUndo();
   GameObject tdmRoot=new GameObject("Arena_TDM_Match_Controller");tdmRoot.AddComponent<NetworkObject>();tdmRoot.AddComponent<ArenaTdmMatchController>();
   GameObject arenaUi=new GameObject("Arena_TDM_HUD");arenaUi.AddComponent<ArenaTdmHUD>();arenaUi.AddComponent<VictoryScorecardUI>();
   GameObject lightRoot=new GameObject("Arena_Sun");lightRoot.transform.rotation=Quaternion.Euler(42,-30,0);Light sun=lightRoot.AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.1f;RenderSettings.sun=sun;
   GameObject camera=new GameObject("Arena_Editor_Camera");camera.tag="MainCamera";camera.transform.position=new Vector3(0,65,-90);camera.transform.rotation=Quaternion.Euler(35,0,0);camera.AddComponent<Camera>();
   AaravaliWorldBuilder.EnsureNetworkingBootstrap();
   EditorSceneManager.MarkSceneDirty(scene);
   string path=ScenePaths[index];if(!EditorSceneManager.SaveScene(scene,path))throw new IOException("Could not save TDM arena scene: "+path);
   Debug.Log("Generated compact arena: "+ArenaNames[index]);
  }
  private static void RegisterBuildScenes()
  {
   var list=new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
   foreach(string path in ScenePaths){int i=list.FindIndex(x=>x.path==path);if(i<0)list.Add(new EditorBuildSettingsScene(path,true));else if(!list[i].enabled)list[i]=new EditorBuildSettingsScene(path,true);}
   EditorBuildSettings.scenes=list.ToArray();
  }
  private static GameObject Primitive(Transform parent,string name,PrimitiveType type,Vector3 pos,Vector3 scale,Material mat)
  {
   GameObject go=GameObject.CreatePrimitive(type);go.name=name;go.transform.SetParent(parent,false);go.transform.localPosition=pos;go.transform.localScale=scale;Renderer r=go.GetComponent<Renderer>();if(r!=null)r.sharedMaterial=mat;return go;
  }
  private static Material Material(string name,Color color)
  {
   if(!AssetDatabase.IsValidFolder("Assets/Generated"))AssetDatabase.CreateFolder("Assets","Generated");
   string path="Assets/Generated/"+name+".mat";
   Material existing=AssetDatabase.LoadAssetAtPath<Material>(path);
   if(existing!=null){existing.color=color;EditorUtility.SetDirty(existing);return existing;}
   Shader shader=Shader.Find("Universal Render Pipeline/Lit");if(shader==null)shader=Shader.Find("Standard");
   Material material=new Material(shader){name=name,color=color};AssetDatabase.CreateAsset(material,path);return material;
  }
 }
}
#endif