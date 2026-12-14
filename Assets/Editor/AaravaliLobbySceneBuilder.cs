#if UNITY_EDITOR
using Aaravali.Lite.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
namespace Aaravali.Lite.Editor
{
 public static class AaravaliLobbySceneBuilder
 {
  private const string CanvasName="AARAVALI_LOBBY_CANVAS", StageName="AARAVALI_MEWAR_LOBBY_STAGE";
  public static void BuildLobbyScene()
  {
   GameObject old=GameObject.Find(CanvasName);if(old!=null)Object.DestroyImmediate(old);
   old=GameObject.Find(StageName);if(old!=null)Object.DestroyImmediate(old);
   EnsureEventSystem();BuildBackdrop();
   GameObject canvasGo=new GameObject(CanvasName,typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
   Canvas canvas=canvasGo.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
   CanvasScaler scaler=canvasGo.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);
   GameObject panel=new GameObject("Lobby_Panel",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));panel.transform.SetParent(canvasGo.transform,false);
   RectTransform pr=panel.GetComponent<RectTransform>();pr.anchorMin=pr.anchorMax=new Vector2(.5f,.5f);pr.sizeDelta=new Vector2(1740,1000);
   panel.GetComponent<Image>().color=new Color(.02f,.055f,.09f,.94f);
   TMP_Text title=Text(panel.transform,"Lobby_Title","AARAVALI • MEWAR LOBBY",0,790,38,new Color(.98f,.78f,.32f),900,80);
   TMP_Text status=Text(panel.transform,"Lobby_Status","Waiting for host connection...",0,700,21,Color.white,900,85);
   TMP_Text mode=Text(panel.transform,"Mode_Selected","MODE: SQUAD • 15 TEAMS",0,620,25,new Color(.95f,.83f,.55f),900,55);
   Text(panel.transform,"Mode_Header","CHOOSE BATTLE MODE",0,560,22,Color.white,900,45);
   LobbySceneUI ui=panel.AddComponent<LobbySceneUI>();
   string[] modes={"SOLO 60","DUO 30×2","SQUAD 15×4","CUSTOM 1v1","CUSTOM 2v2","TDM 4v4"};
   for(int i=0;i<6;i++){int col=i%2,row=i/2;Button b=Button(panel.transform,"Mode_"+i,modes[i],col==0?-225:225,500-row*80,420,66);UnityEventTools.AddIntPersistentListener(b.onClick,ui.SelectMode,i);}
   Text(panel.transform,"Arena_Header","TDM ARENA • CHOOSE BATTLEFIELD",0,245,20,Color.white,900,40);
   string[] arenas={"KUMBHALGARH RAMPART","JAISAMAND GHAT DOCKS","ARAVALLI FOREST OUTPOST","CHITTORGARH • SNIPER / BOW"};
   for(int i=0;i<4;i++){int col=i%2,row=i/2;Button b=Button(panel.transform,"Arena_"+i,arenas[i],col==0?-225:225,200-row*58,420,50);UnityEventTools.AddIntPersistentListener(b.onClick,ui.SelectArena,i);}
   Text(panel.transform,"Outfit_Header","CHARACTER OUTFIT PREVIEW",0,65,22,Color.white,900,45);
   Button traditional=Button(panel.transform,"Outfit_Traditional","MEWARI / BHIL PAGDI • ANGRAKHA",-220,5,430,75);
   Button tactical=Button(panel.transform,"Outfit_Tactical","MODERN TACTICAL GEAR",220,5,430,75);
   UnityEventTools.AddIntPersistentListener(traditional.onClick,ui.SelectOutfit,0);UnityEventTools.AddIntPersistentListener(tactical.onClick,ui.SelectOutfit,1);
   TMP_Text outfit=Text(panel.transform,"Outfit_Selected","OUTFIT: MEWARI / BHIL TRADITIONAL",0,-50,18,Color.white,900,40);
   Text(panel.transform,"Language_Header","LANGUAGE",0,-105,20,Color.white,900,42);
   string[] langs={"मेवाड़ी","भीली","हिंदी","ENGLISH","ગુજરાતી","मराठी"};
   for(int i=0;i<6;i++){int col=i%3,row=i/3;Button b=Button(panel.transform,"Language_"+i,langs[i],-300+col*300,-150-row*55,270,54);UnityEventTools.AddIntPersistentListener(b.onClick,ui.SelectLanguage,i);}
   TMP_Text language=Text(panel.transform,"Language_Selected","LANGUAGE: हिंदी",0,-270,18,Color.white,900,36);
   Text(panel.transform,"Invite_Header","INVITE YOUR BROTHER / FRIENDS",0,-325,22,Color.white,900,45);
   Button copy=Button(panel.transform,"Copy_Room_Code","COPY ROOM CODE",0,-380,850,62);UnityEventTools.AddPersistentListener(copy.onClick,ui.CopyInviteCode);
   TMP_InputField ip=Input(panel.transform,"Direct_IP_Address","Host IPv4 address",0,-450,850,62);
   TMP_InputField port=Input(panel.transform,"Direct_IP_Port","UDP Port (7777)",0,-520,850,62);port.contentType=TMP_InputField.ContentType.IntegerNumber;
   Button host=Button(panel.transform,"Direct_IP_Host","HOST LAN GAME",-220,-590,420,68);
   Button join=Button(panel.transform,"Direct_IP_Join","JOIN BY DIRECT IP",220,-590,420,68);
   UnityEventTools.AddPersistentListener(host.onClick,ui.HostDirectIp);UnityEventTools.AddPersistentListener(join.onClick,ui.JoinDirectIp);
   Button start=Button(panel.transform,"Start_Battle_Button","START BATTLE",0,-685,850,85);
   Button leave=Button(panel.transform,"Leave_Lobby_Button","LEAVE LOBBY",0,-780,850,70);
   SerializedObject so=new SerializedObject(ui);
   so.FindProperty("titleLabel").objectReferenceValue=title;so.FindProperty("statusLabel").objectReferenceValue=status;
   so.FindProperty("modeLabel").objectReferenceValue=mode;so.FindProperty("outfitLabel").objectReferenceValue=outfit;
   so.FindProperty("languageLabel").objectReferenceValue=language;so.FindProperty("directIpAddressInput").objectReferenceValue=ip;
   so.FindProperty("directIpPortInput").objectReferenceValue=port;so.FindProperty("startBattleButton").objectReferenceValue=start;
   so.FindProperty("leaveButton").objectReferenceValue=leave;so.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(ui);
   // Reflow the portrait-authored lobby into a landscape-safe vertical rhythm.
   foreach(Transform child in panel.transform){RectTransform r=child as RectTransform;if(r!=null)r.anchoredPosition=new Vector2(r.anchoredPosition.x,r.anchoredPosition.y*.55f);}
   UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
  }
  private static void BuildBackdrop()
  {
   GameObject root=new GameObject(StageName);Material hill=Mat("Lobby_Mountain",new Color(.25f,.27f,.25f)),lake=Mat("Lobby_Lake",new Color(.08f,.34f,.46f)),stone=Mat("Lobby_Sandstone",new Color(.58f,.38f,.2f)),cloth=Mat("Lobby_Cloth",new Color(.68f,.12f,.12f));
   Primitive(root.transform,PrimitiveType.Cube,"Lake_View",new Vector3(0,-.7f,18),new Vector3(70,.25f,45),lake);
   for(int i=0;i<9;i++){GameObject h=Primitive(root.transform,PrimitiveType.Cube,"Aravalli_Ridge_"+i,new Vector3(-38+i*9,4+(i%3)*2,38+(i%2)*7),new Vector3(12,15+(i%3)*4,10),hill);h.transform.rotation=Quaternion.Euler(0,0,(i%2==0?1:-1)*18);}
   Primitive(root.transform,PrimitiveType.Cube,"Stone_Team_Stand",new Vector3(0,0,4),new Vector3(16,1,5),stone);
   for(int i=0;i<4;i++){float x=-5+i*3.3f;Primitive(root.transform,PrimitiveType.Capsule,"Team_Character_"+(i+1),new Vector3(x,1.35f,3.8f),new Vector3(.7f,1.25f,.7f),i%2==0?cloth:stone);Primitive(root.transform,PrimitiveType.Sphere,"Character_Head_"+i,new Vector3(x,2.8f,3.8f),new Vector3(.48f,.48f,.48f),stone);}
   Primitive(root.transform,PrimitiveType.Cube,"Weapon_Showcase",new Vector3(10,1,3),new Vector3(3,.3f,1),hill);Primitive(root.transform,PrimitiveType.Cube,"Vehicle_Showcase",new Vector3(-11,.6f,3),new Vector3(3,1.2f,4),stone);
   if(Object.FindFirstObjectByType<Camera>()==null){GameObject c=new GameObject("Lobby_Showcase_Camera");c.tag="MainCamera";c.transform.position=new Vector3(0,9,-23);c.transform.rotation=Quaternion.Euler(12,0,0);c.AddComponent<Camera>();}
   if(RenderSettings.sun==null){GameObject s=new GameObject("Lobby_Golden_Sun");s.transform.rotation=Quaternion.Euler(35,-25,0);Light l=s.AddComponent<Light>();l.type=LightType.Directional;l.intensity=1.2f;RenderSettings.sun=l;}
  }
  private static GameObject Primitive(Transform parent,PrimitiveType type,string name,Vector3 pos,Vector3 scale,Material mat){GameObject g=GameObject.CreatePrimitive(type);g.name=name;g.transform.SetParent(parent,false);g.transform.localPosition=pos;g.transform.localScale=scale;Renderer r=g.GetComponent<Renderer>();if(r!=null)r.sharedMaterial=mat;Collider c=g.GetComponent<Collider>();if(c!=null)Object.DestroyImmediate(c);return g;}
  private static Material Mat(string name,Color color)
  {
   if(!AssetDatabase.IsValidFolder("Assets/Generated"))AssetDatabase.CreateFolder("Assets","Generated");
   string path="Assets/Generated/"+name+".mat";Material existing=AssetDatabase.LoadAssetAtPath<Material>(path);
   if(existing!=null){existing.color=color;EditorUtility.SetDirty(existing);return existing;}
   Shader s=Shader.Find("Universal Render Pipeline/Lit");if(s==null)s=Shader.Find("Standard");
   Material material=new Material(s){name=name,color=color};AssetDatabase.CreateAsset(material,path);return material;
  }
  private static void EnsureEventSystem(){if(Object.FindFirstObjectByType<EventSystem>()!=null)return;GameObject e=new GameObject("Aaravali_Lobby_EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));e.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();}
  private static TMP_Text Text(Transform p,string name,string value,float x,float y,float size,Color color,float w,float h){GameObject g=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(TextMeshProUGUI));g.transform.SetParent(p,false);RectTransform r=g.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.sizeDelta=new Vector2(w,h);r.anchoredPosition=new Vector2(x,y);TMP_Text t=g.GetComponent<TMP_Text>();TMP_Settings.LoadDefaultSettings();t.font=TMP_Settings.defaultFontAsset;t.text=value;t.fontSize=size;t.color=color;t.alignment=TextAlignmentOptions.Center;t.textWrappingMode = TextWrappingModes.Normal;return t;}
  private static Button Button(Transform p,string name,string label,float x,float y,float w,float h){GameObject g=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image),typeof(Button));g.transform.SetParent(p,false);RectTransform r=g.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.sizeDelta=new Vector2(w,h);r.anchoredPosition=new Vector2(x,y);Image i=g.GetComponent<Image>();i.color=new Color(.76f,.56f,.19f);Button b=g.GetComponent<Button>();b.targetGraphic=i;TMP_Text t=Text(g.transform,"Label",label,0,0,20,new Color(.04f,.07f,.1f),w-12,h-8);t.rectTransform.anchorMin=Vector2.zero;t.rectTransform.anchorMax=Vector2.one;t.rectTransform.offsetMin=Vector2.zero;t.rectTransform.offsetMax=Vector2.zero;return b;}
  private static TMP_InputField Input(Transform p,string name,string hint,float x,float y,float w,float h){GameObject g=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image),typeof(TMP_InputField));g.transform.SetParent(p,false);RectTransform r=g.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=new Vector2(.5f,.5f);r.sizeDelta=new Vector2(w,h);r.anchoredPosition=new Vector2(x,y);Image bg=g.GetComponent<Image>();bg.color=new Color(.92f,.94f,.96f);TMP_Text t=Text(g.transform,"Text","",0,0,22,Color.black,w-24,h-8);t.alignment=TextAlignmentOptions.MidlineLeft;TMP_Text ph=Text(g.transform,"Placeholder",hint,0,0,20,new Color(.35f,.4f,.45f),w-24,h-8);ph.alignment=TextAlignmentOptions.MidlineLeft;GameObject viewportGo=new GameObject("Text_Viewport",typeof(RectTransform),typeof(RectMask2D));viewportGo.transform.SetParent(g.transform,false);RectTransform viewport=viewportGo.GetComponent<RectTransform>();viewport.anchorMin=Vector2.zero;viewport.anchorMax=Vector2.one;viewport.offsetMin=new Vector2(12,6);viewport.offsetMax=new Vector2(-12,-6);t.transform.SetParent(viewport,false);ph.transform.SetParent(viewport,false);t.rectTransform.anchorMin=Vector2.zero;t.rectTransform.anchorMax=Vector2.one;t.rectTransform.offsetMin=Vector2.zero;t.rectTransform.offsetMax=Vector2.zero;ph.rectTransform.anchorMin=Vector2.zero;ph.rectTransform.anchorMax=Vector2.one;ph.rectTransform.offsetMin=Vector2.zero;ph.rectTransform.offsetMax=Vector2.zero;TMP_InputField input=g.GetComponent<TMP_InputField>();input.textViewport=viewport;input.textComponent=t;input.placeholder=ph;input.targetGraphic=bg;input.lineType=TMP_InputField.LineType.SingleLine;input.contentType=TMP_InputField.ContentType.Standard;return input;}
 }
}
#endif