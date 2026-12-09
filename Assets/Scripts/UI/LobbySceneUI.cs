using Aaravali.Lite.Gameplay;
using Aaravali.Lite.Network;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Aaravali.Lite.UI
{
    /// <summary>Lobby controls for room invitation, team mode, outfit preview and language preference.</summary>
    [DisallowMultipleComponent]
    public sealed class LobbySceneUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private TMP_Text statusLabel;
        [SerializeField] private TMP_Text modeLabel;
        [SerializeField] private TMP_Text outfitLabel;
        [SerializeField] private TMP_Text languageLabel;
        [SerializeField] private TMP_InputField directIpAddressInput;
        [SerializeField] private TMP_InputField directIpPortInput;
        [SerializeField] private Button startBattleButton;
        [SerializeField] private Button leaveButton;
        private RoomRelayManager relay;
        private DirectIpConnectionManager directIp;
        private NetworkManager subscribedManager;
        private bool busy;

        private void Start()
        {
            relay = FindFirstObjectByType<RoomRelayManager>();
            directIp = FindFirstObjectByType<DirectIpConnectionManager>();
            subscribedManager = NetworkManager.Singleton;
            if (subscribedManager != null) subscribedManager.OnClientDisconnectCallback += HandleClientDisconnected;
            if (relay != null) relay.StatusChanged += HandleStatus;
            if (directIp != null) directIp.StatusChanged += HandleStatus;
            if (startBattleButton != null) startBattleButton.onClick.AddListener(StartBattleClicked);
            if (leaveButton != null) leaveButton.onClick.AddListener(LeaveClicked);
            Refresh();
        }

        private void OnDestroy()
        {
            if (relay != null) relay.StatusChanged -= HandleStatus;
            if (directIp != null) directIp.StatusChanged -= HandleStatus;
            if (subscribedManager != null) subscribedManager.OnClientDisconnectCallback -= HandleClientDisconnected;
            if (startBattleButton != null) startBattleButton.onClick.RemoveListener(StartBattleClicked);
            if (leaveButton != null) leaveButton.onClick.RemoveListener(LeaveClicked);
        }

        private void Update() { Refresh(); }

        private void Refresh()
        {
            NetworkManager manager = NetworkManager.Singleton;
            bool connected = manager != null && manager.IsListening;
            bool host = connected && manager.IsHost;
            if (titleLabel != null)
            {
                string code = relay != null ? relay.CurrentLobbyCode : string.Empty;
                titleLabel.text = string.IsNullOrWhiteSpace(code) ? "AARAVALI • MEWAR LOBBY" : "ROOM CODE: " + code;
            }
            if (modeLabel != null) modeLabel.text = "MODE: " + GameModeRules.DisplayName(GameModeRules.SelectedMode);
            if (outfitLabel != null) outfitLabel.text = "OUTFIT: " + PlayerPrefs.GetString("AARAVALI_OUTFIT", "MEWARI / BHIL TRADITIONAL");
            if (languageLabel != null) languageLabel.text = "LANGUAGE: " + PlayerPrefs.GetString("AARAVALI_LANGUAGE", "हिंदी");
            if (startBattleButton != null) startBattleButton.interactable = host && !busy;
            if (leaveButton != null) leaveButton.interactable = connected && !busy;
            if (statusLabel != null && !connected && !busy) statusLabel.text = "Not connected. Join with room code from Main Menu or Direct IP below.";
            else if (statusLabel != null && connected && !busy)
            {
                int capacity = relay != null && relay.CurrentLobby != null
                    ? Mathf.Min(16, GameModeRules.MaximumPlayers(GameModeRules.SelectedMode))
                    : GameModeRules.MaximumPlayers(GameModeRules.SelectedMode);
                statusLabel.text = (host ? "HOST READY" : "CONNECTED") + " • PLAYERS " + manager.ConnectedClientsIds.Count +
                    "/" + capacity + (host ? " • You can start the match." : " • Waiting for host.");
            }
        }

        public void SelectMode(int value)
        {
            if (!GameModeRules.IsValid(value)) { HandleStatus("Invalid game mode selection."); return; }
            NetworkManager manager = NetworkManager.Singleton;
            if (manager != null && manager.IsListening && !manager.IsHost) { HandleStatus("Only the room host can select the game mode."); return; }
            GameModeRules.SelectedMode = (AaravaliGameMode)value;
            Refresh();
            HandleStatus("Selected " + GameModeRules.DisplayName(GameModeRules.SelectedMode) + ". Host starts when players are ready.");
        }

        public void SelectArena(int value)
        {
            if (value < 0 || value > 3) return;
            NetworkManager manager = NetworkManager.Singleton;
            if (manager != null && manager.IsListening && !manager.IsHost) { HandleStatus("Only the host can choose the arena."); return; }
            PlayerPrefs.SetInt("AARAVALI_ARENA", value); PlayerPrefs.Save();
            HandleStatus("Arena selected: " + GameModeRules.ArenaSceneName(value));
        }

        public void SelectOutfit(int value)
        {
            string outfit = value == 0 ? "MEWARI / BHIL TRADITIONAL" : "MODERN TACTICAL GEAR";
            PlayerPrefs.SetString("AARAVALI_OUTFIT", outfit); PlayerPrefs.Save();
            Renderer[] preview = new Renderer[4];
            for (int i = 0; i < preview.Length; i++) { GameObject character = GameObject.Find("Team_Character_" + (i + 1)); if (character != null) { Renderer r = character.GetComponent<Renderer>(); if (r != null) { r.material.color = value == 0 ? new Color(.72f,.22f,.16f) : new Color(.22f,.28f,.34f); } } }
            Refresh();
            HandleStatus("Character preview preference: " + outfit + ".");
        }

        public void SelectLanguage(int value)
        {
            string[] languages = { "मेवाड़ी", "भीली", "हिंदी", "English", "ગુજરાતી", "मराठी" };
            if (value < 0 || value >= languages.Length) return;
            PlayerPrefs.SetString("AARAVALI_LANGUAGE", languages[value]); PlayerPrefs.Save(); Refresh();
            HandleStatus("Language preference saved: " + languages[value] + ". Localization tables can be expanded without changing match data.");
        }

        public void HostDirectIp()
        {
            if (directIp == null) { HandleStatus("Direct-IP service is missing."); return; }
            NetworkManager manager = NetworkManager.Singleton;
            if (manager != null && manager.IsListening && manager.IsHost) { CopyInviteCode(); return; }
            if (!directIp.StartHost(directIpPortInput != null ? directIpPortInput.text : "7777"))
                HandleStatus("Direct-IP host could not start. Use Main Menu or check UDP port.");
        }

        public void JoinDirectIp()
        {
            if (directIp == null) { HandleStatus("Direct-IP service is missing."); return; }
            if (!directIp.StartClient(directIpAddressInput != null ? directIpAddressInput.text : string.Empty,
                directIpPortInput != null ? directIpPortInput.text : "7777"))
                HandleStatus("Direct-IP join failed. Verify the host IPv4 address and UDP port.");
        }

        public void CopyInviteCode()
        {
            string code = relay != null ? relay.CurrentLobbyCode : string.Empty;
            if (!string.IsNullOrWhiteSpace(code)) { GUIUtility.systemCopyBuffer = code; HandleStatus("Relay room code copied: " + code); return; }
            NetworkManager manager = NetworkManager.Singleton;
            if (manager != null && manager.IsHost && directIp != null && directIp.IsConnected)
            {
                string ip = DirectIpConnectionManager.GetLocalIPv4Address();
                if (!string.IsNullOrWhiteSpace(ip)) { string port = directIpPortInput != null && !string.IsNullOrWhiteSpace(directIpPortInput.text) ? directIpPortInput.text : "7777"; GUIUtility.systemCopyBuffer = ip + ":" + port; HandleStatus("LAN invite copied: " + ip + ":" + port); return; }
            }
            HandleStatus("No Relay code or active LAN host address is available.");
        }

        private async void StartBattleClicked()
        {
            if (busy) return;
            NetworkManager manager = NetworkManager.Singleton;
            if (manager == null || !manager.IsListening || !manager.IsHost || manager.SceneManager == null)
            { HandleStatus("Only the active host can start this match."); return; }
            AaravaliGameMode mode = GameModeRules.SelectedMode;
            int maxPlayers = relay != null && relay.CurrentLobby != null ? Mathf.Min(16, GameModeRules.MaximumPlayers(mode)) : GameModeRules.MaximumPlayers(mode);
            if (manager.ConnectedClientsIds.Count > maxPlayers)
            { HandleStatus("This connection supports at most " + maxPlayers + " players for the selected mode."); return; }
            busy = true; Refresh();
            try
            {
                if (relay != null && relay.IsLobbyHost && relay.CurrentLobby != null)
                    await relay.StartBattleFromLobbyAsync(mode == AaravaliGameMode.TeamDeathmatch4v4 ? GameModeRules.ArenaSceneName(PlayerPrefs.GetInt("AARAVALI_ARENA", 0)) : "03_BattleRoyale_Aravalli");
                else
                {
                    string target = mode == AaravaliGameMode.TeamDeathmatch4v4 ? GameModeRules.ArenaSceneName(PlayerPrefs.GetInt("AARAVALI_ARENA", 0)) : "03_BattleRoyale_Aravalli";
                    SceneEventProgressStatus result = manager.SceneManager.LoadScene(target, LoadSceneMode.Single);
                    if (result != SceneEventProgressStatus.Started) HandleStatus("Scene load failed: " + result);
                    else HandleStatus("Starting " + GameModeRules.DisplayName(mode) + "...");
                }
            }
            finally { busy = false; Refresh(); }
        }

        private async void LeaveClicked()
        {
            if (busy) return;
            busy = true; Refresh();
            try
            {
                if (relay != null && relay.CurrentLobby != null) await relay.LeaveRoomAsync();
                else if (directIp != null) directIp.StopConnection();
                else if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening) NetworkManager.Singleton.Shutdown();
                SceneManager.LoadScene("01_MainMenu", LoadSceneMode.Single);
            }
            finally { busy = false; }
        }

        private void HandleClientDisconnected(ulong clientId)
        {
            if (subscribedManager == null || subscribedManager.IsServer || clientId != subscribedManager.LocalClientId) return;
            if (statusLabel != null) statusLabel.text = "HOST DISCONNECTED. RETURNING TO MAIN MENU...";
            if (subscribedManager.IsListening) subscribedManager.Shutdown();
            SceneManager.LoadScene("01_MainMenu", LoadSceneMode.Single);
        }
        private void HandleStatus(string message) { if (statusLabel != null) statusLabel.text = message; }
    }
}