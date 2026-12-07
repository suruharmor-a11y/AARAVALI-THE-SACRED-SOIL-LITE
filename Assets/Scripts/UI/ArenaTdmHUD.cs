using Aaravali.Lite.Gameplay;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

namespace Aaravali.Lite.UI
{
    /// <summary>Low-cost 4v4 arena scoreboard and pre-match weapon/bow selection panel.</summary>
    public sealed class ArenaTdmHUD : MonoBehaviour
    {
        private TMP_Text scoreLabel;
        private TMP_Text phaseLabel;
        private Button[] loadoutButtons;
        private Button lobbyButton;
        private Button replayButton;
        private bool victoryPlayed;
        private void Start()
        {
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer && !NetworkManager.Singleton.IsClient) return;
            TMP_Settings.LoadDefaultSettings();
            GameObject canvasGo=new GameObject("ARENA_TDM_HUD",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            Canvas canvas=canvasGo.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=30;
            CanvasScaler scaler=canvasGo.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1080,1920);
            scoreLabel=MakeText(canvasGo.transform,"TDM_Score","TEAM 1 0  •  0 TEAM 2",new Vector2(0,-70),new Vector2(700,70),32);
            phaseLabel=MakeText(canvasGo.transform,"TDM_Phase","WARMUP • CHOOSE LOADOUT",new Vector2(0,-150),new Vector2(700,60),25);
            string[] names={"AR-26 RIFLE","SMG","SNIPER","ARAVALLI DHANUSH"};
            loadoutButtons=new Button[names.Length];
            for(int i=0;i<names.Length;i++){int index=i;loadoutButtons[i]=MakeButton(canvasGo.transform,names[i],new Vector2(0,-240-i*78),()=>SelectLoadout(index));}
            lobbyButton=MakeButton(canvasGo.transform,"CONTINUE TO LOBBY",new Vector2(0,-620),()=>RequestScene("02_Lobby"));
            replayButton=MakeButton(canvasGo.transform,"PLAY AGAIN",new Vector2(0,-700),()=>RequestScene(GameModeRules.ArenaSceneName(PlayerPrefs.GetInt("AARAVALI_ARENA",0))));
            lobbyButton.gameObject.SetActive(false);replayButton.gameObject.SetActive(false);
        }
        private void Update()
        {
            if(scoreLabel==null&&phaseLabel==null)return;
            ArenaTdmMatchController match=FindFirstObjectByType<ArenaTdmMatchController>();
            if(match==null)return;
            if(scoreLabel!=null)scoreLabel.text="TEAM 1  "+match.TeamOneKills.Value+"  /  40     •     "+match.TeamTwoKills.Value+"  /  40  TEAM 2";
            if(phaseLabel!=null)phaseLabel.text=match.WinningTeam.Value!=byte.MaxValue?"VICTORY • TEAM "+(match.WinningTeam.Value+1)+" • GUARDIANS OF THE SACRED SOIL":match.WarmupSeconds.Value>0?"WARMUP • "+match.WarmupSeconds.Value+"s • SELECT WEAPON / BOW":"FIRST TO 40 KILLS";
            if(match.WinningTeam.Value!=byte.MaxValue&&!victoryPlayed){victoryPlayed=true;StartCoroutine(VictorySlowMotion());}
            if(lobbyButton!=null)lobbyButton.gameObject.SetActive(match.WinningTeam.Value!=byte.MaxValue);
            if(replayButton!=null)replayButton.gameObject.SetActive(match.WinningTeam.Value!=byte.MaxValue);
            bool selecting=match.WarmupSeconds.Value>0;
            bool sniperBowOnly=UnityEngine.SceneManagement.SceneManager.GetActiveScene().name=="07_Arena_Chittorgarh";
            if(loadoutButtons!=null)for(int i=0;i<loadoutButtons.Length;i++)if(loadoutButtons[i]!=null)loadoutButtons[i].gameObject.SetActive(selecting&&(!sniperBowOnly||i>=2));
        }
        private System.Collections.IEnumerator VictorySlowMotion()\n        {\n            float previous=Time.timeScale;Time.timeScale=.45f;float elapsed=0f;while(elapsed<2f){elapsed+=Time.unscaledDeltaTime;yield return null;}Time.timeScale=previous;\n        }\n        private void RequestScene(string scene)\n        {\n            ArenaTdmMatchController match=FindFirstObjectByType<ArenaTdmMatchController>();if(match!=null)match.RequestPostMatchScene(scene);\n        }\n        private void SelectLoadout(int index)
        {
            NetworkObject local=NetworkManager.Singleton!=null&&NetworkManager.Singleton.LocalClient!=null?NetworkManager.Singleton.LocalClient.PlayerObject:null;
            PlayerCombatSystem combat=local!=null?local.GetComponent<PlayerCombatSystem>():null;
            if(combat!=null)combat.RequestSelectWeapon(index);
        }
        private static TMP_Text MakeText(Transform p,string name,string value,Vector2 pos,Vector2 size,float font)
        {
            GameObject g=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(TextMeshProUGUI));g.transform.SetParent(p,false);RectTransform r=g.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=new Vector2(.5f,1);r.sizeDelta=size;r.anchoredPosition=pos;TMP_Text t=g.GetComponent<TMP_Text>();t.font=TMP_Settings.defaultFontAsset;t.text=value;t.fontSize=font;t.color=Color.white;t.alignment=TextAlignmentOptions.Center;return t;
        }
        private static Button MakeButton(Transform p,string label,Vector2 pos,UnityEngine.Events.UnityAction action)
        {
            GameObject g=new GameObject("Loadout_"+label,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image),typeof(Button));g.transform.SetParent(p,false);RectTransform r=g.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=new Vector2(.5f,1);r.sizeDelta=new Vector2(600,66);r.anchoredPosition=pos;Image image=g.GetComponent<Image>();image.color=new Color(.7f,.5f,.16f);Button b=g.GetComponent<Button>();b.targetGraphic=image;b.onClick.AddListener(action);
            GameObject tgo=new GameObject("Label",typeof(RectTransform),typeof(CanvasRenderer),typeof(TextMeshProUGUI));tgo.transform.SetParent(g.transform,false);RectTransform tr=tgo.GetComponent<RectTransform>();tr.anchorMin=Vector2.zero;tr.anchorMax=Vector2.one;tr.offsetMin=Vector2.zero;tr.offsetMax=Vector2.zero;TMP_Text text=tgo.GetComponent<TMP_Text>();text.font=TMP_Settings.defaultFontAsset;text.text=label;text.fontSize=22;text.color=Color.black;text.alignment=TextAlignmentOptions.Center;return b;
        }
    }
}