using System.Collections;
using System.Linq;
using System.Text;
using Aaravali.Lite.Gameplay;
using Aaravali.Lite.Network;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Aaravali.Lite.UI
{
    /// <summary>Client-only, low-allocation victory presentation and post-match scorecard.</summary>
    [DisallowMultipleComponent]
    public sealed class VictoryScorecardUI : MonoBehaviour
    {
        private Canvas canvas;
        private GameObject bannerRoot;
        private GameObject cardRoot;
        private TMP_Text bannerText;
        private TMP_Text rosterText;
        private TMP_Text bonusText;
        private TMP_Text missionText;
        private TMP_Text statusText;
        private Slider xpSlider;
        private TMP_Text xpText;
        private bool shown;
        private bool sequenceRunning;
        private Light sun;
        private Color originalSunColor;
        private float originalSunIntensity;

        private void Start()
        {
#if UNITY_SERVER
            return;
#endif
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer && !NetworkManager.Singleton.IsClient) return;
            TMP_Settings.LoadDefaultSettings();
            BuildUi();
            sun = RenderSettings.sun != null ? RenderSettings.sun : FindFirstObjectByType<Light>();
            if (sun != null) { RenderSettings.sun = sun; originalSunColor = sun.color; originalSunIntensity = sun.intensity; }
        }

        private void Update()
        {
            MatchStateManager match = FindFirstObjectByType<MatchStateManager>();
            ArenaTdmMatchController tdm = FindFirstObjectByType<ArenaTdmMatchController>();
            bool battleRoyaleFinished = match != null && match.IsSpawned && match.Phase.Value == MatchPhase.Finished;
            bool arenaFinished = tdm != null && tdm.IsSpawned && tdm.WinningTeam.Value != byte.MaxValue;
            if (!shown && !sequenceRunning && (battleRoyaleFinished || arenaFinished) &&
                NetworkManager.Singleton != null && NetworkManager.Singleton.IsClient)
                StartCoroutine(PlayVictorySequence(match, tdm));
        }

        private IEnumerator PlayVictorySequence(MatchStateManager match, ArenaTdmMatchController tdm)
        {
            sequenceRunning = true;
            bool localWon = IsLocalWinningTeam(match, tdm);
            if (!localWon) { shown = true; sequenceRunning = false; yield break; }
            bannerRoot.SetActive(true);
            bannerText.text = "अरावली के सच्चे रक्षक — विजय!\nGUARDIANS OF THE SACRED SOIL — VICTORY!";
            if (sun != null) { sun.color = new Color(1f, 0.78f, 0.32f); sun.intensity = Mathf.Max(originalSunIntensity, 1.35f); }
            PlayVictoryTone();
            float previousScale = Time.timeScale;
            Time.timeScale = 0.45f;
            float elapsed = 0f;
            while (elapsed < 2f) { elapsed += Time.unscaledDeltaTime; yield return null; }
            Time.timeScale = previousScale;
            bannerRoot.SetActive(false);
            if (sun != null) { sun.color = originalSunColor; sun.intensity = originalSunIntensity; }
            PopulateScorecard(match, tdm);
            cardRoot.SetActive(true);
            shown = true;
            sequenceRunning = false;
        }

        private bool IsLocalWinningTeam(MatchStateManager match, ArenaTdmMatchController tdm)
        {
            if (NetworkManager.Singleton == null || NetworkManager.Singleton.LocalClient == null ||
                NetworkManager.Singleton.LocalClient.PlayerObject == null) return false;
            SquadAssignmentSystem localSquad = NetworkManager.Singleton.LocalClient.PlayerObject.GetComponent<SquadAssignmentSystem>();
            if (localSquad == null) return false;
            if (tdm != null) return localSquad.SquadId.Value == tdm.WinningTeam.Value;
            if (match == null) return false;
            return match.WinnerSquadId.Value != byte.MaxValue
                ? localSquad.SquadId.Value == match.WinnerSquadId.Value
                : NetworkManager.Singleton.LocalClientId == match.WinnerClientId.Value;
        }

        private void BuildUi()
        {
            GameObject root = new GameObject("AARAVALI_VICTORY_UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 100;
            CanvasScaler scaler = root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1080, 1920);
            bannerRoot = new GameObject("Victory_Banner", typeof(RectTransform), typeof(Image)); bannerRoot.transform.SetParent(root.transform, false);
            Stretch(bannerRoot.GetComponent<RectTransform>()); bannerRoot.GetComponent<Image>().color = new Color(0.10f, 0.07f, 0.025f, 0.94f);
            bannerText = MakeText(bannerRoot.transform, "Victory_Title", string.Empty, 42, new Color(1f, 0.82f, 0.34f), new Vector2(900, 420));
            bannerRoot.SetActive(false);

            cardRoot = new GameObject("Rakshak_Scorecard", typeof(RectTransform), typeof(Image)); cardRoot.transform.SetParent(root.transform, false);
            RectTransform cardRect = cardRoot.GetComponent<RectTransform>(); cardRect.anchorMin = new Vector2(.06f,.08f); cardRect.anchorMax = new Vector2(.94f,.92f); cardRect.offsetMin = Vector2.zero; cardRect.offsetMax = Vector2.zero;
            cardRoot.GetComponent<Image>().color = new Color(.025f,.06f,.10f,.97f);
            MakeText(cardRoot.transform,"Scorecard_Title","RAKSHAK SCORECARD  •  TEAM RANK #1",34,new Color(1f,.8f,.3f),new Vector2(850,90),new Vector2(.5f,1f),new Vector2(.5f,1f),new Vector2(0,-65));
            MakeText(cardRoot.transform,"MVP_Badge","🏅 MVP  •  ARAVALI RAKSHAK",25,Color.white,new Vector2(850,60),new Vector2(.5f,1f),new Vector2(.5f,1f),new Vector2(0,-155));
            rosterText = MakeText(cardRoot.transform,"Team_Roster","",20,Color.white,new Vector2(850,450),new Vector2(.5f,1f),new Vector2(.5f,1f),new Vector2(0,-205));
            bonusText = MakeText(cardRoot.transform,"Stewardship_Bonus","",22,new Color(.5f,.9f,.62f),new Vector2(850,120),new Vector2(.5f,1f),new Vector2(.5f,1f),new Vector2(0,-675));
            missionText = MakeText(cardRoot.transform,"Mission_Status","",20,Color.white,new Vector2(850,65),new Vector2(.5f,1f),new Vector2(.5f,1f),new Vector2(0,-805));
            xpSlider = MakeSlider(cardRoot.transform,new Vector2(740,24),new Vector2(0,-930));
            xpText = MakeText(cardRoot.transform,"XP_Progress","LEVEL 1  •  0 / 1000 XP",18,Color.white,new Vector2(850,38),new Vector2(.5f,1f),new Vector2(.5f,1f),new Vector2(0,-965));
            statusText = MakeText(cardRoot.transform,"Share_Status","",16,new Color(.8f,.85f,.9f),new Vector2(850,36),new Vector2(.5f,0f),new Vector2(.5f,0f),new Vector2(0,330));
            MakeButton(cardRoot.transform,"Continue_Lobby","CONTINUE TO LOBBY",new Vector2(0,240),ContinueToLobby);
            MakeButton(cardRoot.transform,"Play_Again","PLAY AGAIN",new Vector2(0,150),PlayAgain);
            MakeButton(cardRoot.transform,"Share_Victory","SHARE VICTORY CARD",new Vector2(0,60),ShareCard);
            cardRoot.SetActive(false);
        }

        private void PopulateScorecard(MatchStateManager match, ArenaTdmMatchController tdm)
        {
            var states = FindObjectsByType<PlayerStateSync>(FindObjectsSortMode.None);
            var rows = new StringBuilder();
            int totalStewardship = 0;
            PlayerStateSync mvp = null;
            int mvpValue = -1;
            byte localTeam = byte.MaxValue;
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.LocalClient != null && NetworkManager.Singleton.LocalClient.PlayerObject != null)
            {
                SquadAssignmentSystem localSquad = NetworkManager.Singleton.LocalClient.PlayerObject.GetComponent<SquadAssignmentSystem>();
                if (localSquad != null) localTeam = localSquad.SquadId.Value;
            }
            int rank = 0;
            foreach (PlayerStateSync state in states)
            {
                if (state == null) continue;
                SquadAssignmentSystem squad = state.GetComponent<SquadAssignmentSystem>();
                if (localTeam != byte.MaxValue && (squad == null || squad.SquadId.Value != localTeam)) continue;
                rank++;
                rows.Append("PLAYER ").Append(rank).Append("   K ").Append(state.Kills.Value)
                    .Append("   DMG ").Append(state.DamageDealt.Value).Append("   SURV ").Append(state.SurvivalSeconds.Value)
                    .Append("s   AST ").Append(state.Assists.Value).Append('\n');
                totalStewardship += state.StewardshipScore.Value;
                int score = state.Kills.Value * 1000 + state.DamageDealt.Value;
                if (score > mvpValue) { mvpValue = score; mvp = state; }
            }
            rosterText.text = rows.Length > 0 ? rows.ToString() : "TEAM SCORE DATA UNAVAILABLE";
            if (mvp != null) statusText.text = "MVP: " + (mvp.Kills.Value + " KILLS • " + mvp.DamageDealt.Value + " DAMAGE");
            bonusText.text = "JAL • ZAMEEN • JUNGLE • WILDLIFE DEFENCE BONUS\n+" + totalStewardship + " RAKSHAK POINTS";
            MissionObjectiveController[] objectives = FindObjectsByType<MissionObjectiveController>(FindObjectsSortMode.None);
            int secured = objectives.Count(x => x != null && x.ControllingSquad.Value == localTeam);
            missionText.text = tdm != null
                ? "TDM RESULT: " + tdm.TeamOneKills.Value + " - " + tdm.TeamTwoKills.Value + " • FIRST TO 40 KILLS"
                : "MISSION STATUS: " + secured + "/" + objectives.Length + " SITES SECURED";
            PlayerStateSync local = NetworkManager.Singleton != null && NetworkManager.Singleton.LocalClient != null && NetworkManager.Singleton.LocalClient.PlayerObject != null
                ? NetworkManager.Singleton.LocalClient.PlayerObject.GetComponent<PlayerStateSync>() : null;
            int level = local != null ? local.PlayerLevel.Value : 1;
            int xp = local != null ? local.Experience.Value : 0;
            int threshold = Mathf.Max(1, level * 1000);
            xpSlider.value = Mathf.Clamp01((xp % threshold) / (float)threshold);
            xpText.text = "LEVEL " + level + " / 100  •  " + xp + " XP";
        }

        private void ContinueToLobby() { LoadNetworkScene("02_Lobby"); }
        private void PlayAgain() { LoadNetworkScene(FindFirstObjectByType<ArenaTdmMatchController>() != null ? GameModeRules.ArenaSceneName(PlayerPrefs.GetInt("AARAVALI_ARENA", 0)) : "03_BattleRoyale_Aravalli"); }
        private void LoadNetworkScene(string scene)
        {
            MatchStateManager match = FindFirstObjectByType<MatchStateManager>();
            if (match != null) match.RequestPostMatchScene(scene);
            else
            {
                ArenaTdmMatchController tdm = FindFirstObjectByType<ArenaTdmMatchController>();
                if (tdm == null) { statusText.text = "Match transition service is unavailable."; return; }
                tdm.RequestPostMatchScene(scene);
            }
            statusText.text = "Requesting shared scene transition...";
        }
        private void ShareCard()
        {
            GUIUtility.systemCopyBuffer = "AARAVALI: THE SACRED SOIL • GUARDIANS OF THE SACRED SOIL — VICTORY!\n" + rosterText.text + "\n" + bonusText.text;
            statusText.text = "Victory card copied. Paste it into your chat or social post.";
        }
        private void PlayVictoryTone()
        {
            AudioSource source = GetComponent<AudioSource>(); if (source == null) source = gameObject.AddComponent<AudioSource>();
            const int rate = 22050; const float duration = .85f;
            AudioClip clip = AudioClip.Create("Aaravali_Victory_Fanfare", (int)(rate * duration), 1, rate, false);
            float[] samples = new float[(int)(rate * duration)];
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
            for (int i=0;i<samples.Length;i++) { float t=i/(float)rate; int n=Mathf.Min(3,(int)(t/duration*4f)); float envelope=Mathf.Clamp01((duration-t)*3f); samples[i]=Mathf.Sin(2f*Mathf.PI*notes[n]*t)*.18f*envelope; }
            clip.SetData(samples,0); source.PlayOneShot(clip);
        }
        private static void Stretch(RectTransform rect) { rect.anchorMin=Vector2.zero; rect.anchorMax=Vector2.one; rect.offsetMin=Vector2.zero; rect.offsetMax=Vector2.zero; }
        private static TMP_Text MakeText(Transform parent,string name,string value,float size,Color color,Vector2 dimensions,Vector2 anchorMin,Vector2 anchorMax,Vector2 offset)
        {
            GameObject go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(TextMeshProUGUI)); go.transform.SetParent(parent,false);
            RectTransform rect=go.GetComponent<RectTransform>(); rect.anchorMin=anchorMin; rect.anchorMax=anchorMax; rect.pivot=new Vector2(.5f,.5f); rect.sizeDelta=dimensions; rect.anchoredPosition=offset;
            TMP_Text text=go.GetComponent<TMP_Text>(); text.font=TMP_Settings.defaultFontAsset; text.text=value; text.fontSize=size; text.color=color; text.alignment=TextAlignmentOptions.Center; text.textWrappingMode=TextWrappingModes.Normal; return text;
        }
        private static TMP_Text MakeText(Transform parent,string name,string value,float size,Color color,Vector2 dimensions)
        { return MakeText(parent,name,value,size,color,dimensions,new Vector2(.5f,.5f),new Vector2(.5f,.5f),Vector2.zero); }
        private static Slider MakeSlider(Transform parent,Vector2 size,Vector2 position)
        {
            GameObject go=new GameObject("XP_Progress_Bar",typeof(RectTransform),typeof(Slider),typeof(Image)); go.transform.SetParent(parent,false);
            RectTransform r=go.GetComponent<RectTransform>(); r.anchorMin=r.anchorMax=new Vector2(.5f,1f); r.sizeDelta=size; r.anchoredPosition=position;
            Image bg=go.GetComponent<Image>(); bg.color=new Color(.12f,.16f,.2f); Slider slider=go.GetComponent<Slider>(); slider.minValue=0; slider.maxValue=1;
            GameObject fill=new GameObject("Fill",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image)); fill.transform.SetParent(go.transform,false);
            RectTransform fr=fill.GetComponent<RectTransform>(); fr.anchorMin=Vector2.zero; fr.anchorMax=Vector2.one; fr.offsetMin=Vector2.zero; fr.offsetMax=Vector2.zero;
            slider.fillRect=fr; slider.targetGraphic=fill.GetComponent<Image>(); slider.direction=Slider.Direction.LeftToRight; return slider;
        }
        private static void MakeButton(Transform parent,string name,string label,Vector2 position,UnityEngine.Events.UnityAction action)
        {
            GameObject go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(Image),typeof(Button)); go.transform.SetParent(parent,false);
            RectTransform r=go.GetComponent<RectTransform>(); r.anchorMin=r.anchorMax=new Vector2(.5f,0f); r.sizeDelta=new Vector2(720,78); r.anchoredPosition=position;
            Image image=go.GetComponent<Image>(); image.color=new Color(.72f,.52f,.16f); Button button=go.GetComponent<Button>(); button.targetGraphic=image; button.onClick.AddListener(action);
            TMP_Text text=MakeText(go.transform,"Label",label,22,new Color(.03f,.06f,.1f),new Vector2(700,70)); Stretch(text.rectTransform);
        }
    }
}