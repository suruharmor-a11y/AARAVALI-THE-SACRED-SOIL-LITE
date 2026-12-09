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

        private void Start()
        {
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer && !NetworkManager.Singleton.IsClient)
                return;

            TMP_Settings.LoadDefaultSettings();
            GameObject canvasGo = new GameObject("ARENA_TDM_HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30;

            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);

            scoreLabel = MakeText(canvasGo.transform, "TDM_Score", "TEAM 1 0  •  0 TEAM 2", new Vector2(0, -70), new Vector2(700, 70), 32);
            phaseLabel = MakeText(canvasGo.transform, "TDM_Phase", "WARMUP • CHOOSE LOADOUT", new Vector2(0, -150), new Vector2(700, 60), 25);

            string[] names = { "AR-26 RIFLE", "SMG", "SNIPER", "ARAVALLI DHANUSH" };
            loadoutButtons = new Button[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                loadoutButtons[i] = MakeButton(canvasGo.transform, names[i], new Vector2(0, -240 - i * 78), () => SelectLoadout(index));
            }

            lobbyButton = MakeButton(canvasGo.transform, "CONTINUE TO LOBBY", new Vector2(0, -620), () => RequestScene("02_Lobby"));
            replayButton = MakeButton(canvasGo.transform, "PLAY AGAIN", new Vector2(0, -700), () => RequestScene(GameModeRules.ArenaSceneName(PlayerPrefs.GetInt("AARAVALI_ARENA", 0))));
            lobbyButton.gameObject.SetActive(false);
            replayButton.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (scoreLabel == null && phaseLabel == null)
                return;

            ArenaTdmMatchController match = FindFirstObjectByType<ArenaTdmMatchController>();
            if (match == null)
                return;

            if (scoreLabel != null)
                scoreLabel.text = "TEAM 1  " + match.TeamOneKills.Value + "  /  40     •     " + match.TeamTwoKills.Value + "  /  40  TEAM 2";

            if (phaseLabel != null)
            {
                phaseLabel.text = match.WinningTeam.Value != byte.MaxValue
                    ? "VICTORY • TEAM " + (match.WinningTeam.Value + 1) + " • GUARDIANS OF THE SACRED SOIL"
                    : match.WarmupSeconds.Value > 0
                        ? "WARMUP • " + match.WarmupSeconds.Value + "s • SELECT WEAPON / BOW"
                        : "FIRST TO 40 KILLS";
            }

            if (lobbyButton != null)
                lobbyButton.gameObject.SetActive(match.WinningTeam.Value != byte.MaxValue);
            if (replayButton != null)
                replayButton.gameObject.SetActive(match.WinningTeam.Value != byte.MaxValue);

            bool selecting = match.WarmupSeconds.Value > 0;
            bool sniperBowOnly = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "07_Arena_Chittorgarh";
            if (loadoutButtons != null)
            {
                for (int i = 0; i < loadoutButtons.Length; i++)
                {
                    if (loadoutButtons[i] != null)
                        loadoutButtons[i].gameObject.SetActive(selecting && (!sniperBowOnly || i >= 2));
                }
            }
        }

        private System.Collections.IEnumerator VictorySlowMotion()
        {
            float previous = Time.timeScale;
            Time.timeScale = .45f;
            float elapsed = 0f;
            while (elapsed < 2f)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            Time.timeScale = previous;
        }

        private void RequestScene(string scene)
        {
            ArenaTdmMatchController match = FindFirstObjectByType<ArenaTdmMatchController>();
            if (match != null)
                match.RequestPostMatchScene(scene);
        }

        private void SelectLoadout(int index)
        {
            NetworkObject local = NetworkManager.Singleton != null && NetworkManager.Singleton.LocalClient != null
                ? NetworkManager.Singleton.LocalClient.PlayerObject
                : null;
            PlayerCombatSystem combat = local != null ? local.GetComponent<PlayerCombatSystem>() : null;
            if (combat != null)
                combat.RequestSelectWeapon(index);
        }

        private static TMP_Text MakeText(Transform parent, string name, string value, Vector2 position, Vector2 size, float fontSize)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            gameObject.transform.SetParent(parent, false);
            RectTransform rect = gameObject.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, 1);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;

            TMP_Text text = gameObject.GetComponent<TMP_Text>();
            text.font = TMP_Settings.defaultFontAsset;
            text.text = value;
            text.fontSize = fontSize;
            text.color = Color.white;
            text.alignment = TextAlignmentOptions.Center;
            return text;
        }

        private static Button MakeButton(Transform parent, string label, Vector2 position, UnityEngine.Events.UnityAction action)
        {
            GameObject gameObject = new GameObject("Loadout_" + label, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            gameObject.transform.SetParent(parent, false);
            RectTransform rect = gameObject.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, 1);
            rect.sizeDelta = new Vector2(600, 66);
            rect.anchoredPosition = position;

            Image image = gameObject.GetComponent<Image>();
            image.color = new Color(.7f, .5f, .16f);
            Button button = gameObject.GetComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);

            GameObject labelObject = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            labelObject.transform.SetParent(gameObject.transform, false);
            RectTransform labelRect = labelObject.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;

            TMP_Text text = labelObject.GetComponent<TMP_Text>();
            text.font = TMP_Settings.defaultFontAsset;
            text.text = label;
            text.fontSize = 22;
            text.color = Color.black;
            text.alignment = TextAlignmentOptions.Center;
            return button;
        }
    }
}