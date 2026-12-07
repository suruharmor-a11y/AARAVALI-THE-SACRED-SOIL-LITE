using System.Threading.Tasks;
using Aaravali.Lite.Network;
using Aaravali.Lite.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Aaravali.Lite.UI
{
    /// <summary>Inspector-wired online menu controller for create, quick join, invite-code join and leave.</summary>
    public sealed class OnlineLobbyUI : MonoBehaviour
    {
        [Header("Fields")]
        [SerializeField] private TMP_InputField displayNameInput;
        [SerializeField] private TMP_InputField lobbyCodeInput;
        [SerializeField] private TMP_InputField directIpAddressInput;
        [SerializeField] private TMP_InputField directIpPortInput;
        [SerializeField] private TMP_Text statusLabel;

        [Header("Buttons")]
        [SerializeField] private Button createButton;
        [SerializeField] private Button quickJoinButton;
        [SerializeField] private Button joinCodeButton;
        [SerializeField] private Button leaveButton;
        [SerializeField] private Button matchmakeButton;
        [SerializeField] private Button cancelMatchmakingButton;
        [SerializeField] private Button directIpHostButton;
        [SerializeField] private Button directIpJoinButton;

        private RoomRelayManager relay;
        private MatchmakerClient matchmaker;
        private UnityServicesBootstrap services;
        private DirectIpConnectionManager directIp;
        private bool listenersBound;
        private bool busy;

        private void Start()
        {
            relay = FindFirstObjectByType<RoomRelayManager>();
            matchmaker = FindFirstObjectByType<MatchmakerClient>();
            services = FindFirstObjectByType<UnityServicesBootstrap>();
            directIp = FindFirstObjectByType<DirectIpConnectionManager>();
            if (relay != null) relay.StatusChanged += HandleStatusChanged;
            if (matchmaker != null) matchmaker.StatusChanged += HandleMatchmakerStatusChanged;
            if (services != null) services.ReadyChanged += HandleServicesReady;
            if (directIp != null) directIp.StatusChanged += HandleStatusChanged;
            BindButtons();
            UpdateButtons();
            SetStatus(services != null && services.IsReady
                ? "ONLINE SERVICES READY" : "CONNECTING TO ONLINE SERVICES...");
        }

        private void OnDestroy()
        {
            if (relay != null) relay.StatusChanged -= HandleStatusChanged;
            if (matchmaker != null) matchmaker.StatusChanged -= HandleMatchmakerStatusChanged;
            if (services != null) services.ReadyChanged -= HandleServicesReady;
            if (directIp != null) directIp.StatusChanged -= HandleStatusChanged;
            if (listenersBound)
            {
                if (createButton != null) createButton.onClick.RemoveListener(CreateRoomClicked);
                if (quickJoinButton != null) quickJoinButton.onClick.RemoveListener(QuickJoinClicked);
                if (joinCodeButton != null) joinCodeButton.onClick.RemoveListener(JoinCodeClicked);
                if (leaveButton != null) leaveButton.onClick.RemoveListener(LeaveRoomClicked);
                if (matchmakeButton != null) matchmakeButton.onClick.RemoveListener(MatchmakeClicked);
                if (cancelMatchmakingButton != null) cancelMatchmakingButton.onClick.RemoveListener(CancelMatchmakingClicked);
                if (directIpHostButton != null) directIpHostButton.onClick.RemoveListener(DirectIpHostClicked);
                if (directIpJoinButton != null) directIpJoinButton.onClick.RemoveListener(DirectIpJoinClicked);
            }
        }

        private void BindButtons()
        {
            if (listenersBound) return;
            if (createButton != null) createButton.onClick.AddListener(CreateRoomClicked);
            if (quickJoinButton != null) quickJoinButton.onClick.AddListener(QuickJoinClicked);
            if (joinCodeButton != null) joinCodeButton.onClick.AddListener(JoinCodeClicked);
            if (leaveButton != null) leaveButton.onClick.AddListener(LeaveRoomClicked);
            if (matchmakeButton != null) matchmakeButton.onClick.AddListener(MatchmakeClicked);
            if (cancelMatchmakingButton != null) cancelMatchmakingButton.onClick.AddListener(CancelMatchmakingClicked);
            if (directIpHostButton != null) directIpHostButton.onClick.AddListener(DirectIpHostClicked);
            if (directIpJoinButton != null) directIpJoinButton.onClick.AddListener(DirectIpJoinClicked);
            listenersBound = true;
        }

        public void SelectGameMode(int value)
        {
            if (value < 0 || value > 2) { SetStatus("Dedicated Matchmaker supports Solo, Duo and Squad Battle Royale queues."); return; }
            GameModeRules.SelectedMode = (AaravaliGameMode)value;
            SetStatus("MATCH MODE SELECTED: " + GameModeRules.DisplayName(GameModeRules.SelectedMode));
        }

        public void CreateRoomClicked() => RunOperation(() =>
            relay.CreateRoomAsync(displayNameInput != null ? displayNameInput.text : "Player"), true);

        public void QuickJoinClicked() => RunOperation(() => relay.QuickJoinAsync(), false);

        public void JoinCodeClicked() => RunOperation(() =>
            relay.JoinByCodeAsync(lobbyCodeInput != null ? lobbyCodeInput.text : string.Empty), false);

        public void LeaveRoomClicked() => RunOperation(() => LeaveAndClearAsync(), false);

        public void DirectIpHostClicked()
        {
            if (busy || directIp == null) { SetStatus("DIRECT-IP SERVICE IS NOT AVAILABLE."); return; }
            directIp.StartHost(directIpPortInput != null ? directIpPortInput.text : string.Empty);
        }

        public void DirectIpJoinClicked()
        {
            if (busy || directIp == null) { SetStatus("DIRECT-IP SERVICE IS NOT AVAILABLE."); return; }
            directIp.StartClient(
                directIpAddressInput != null ? directIpAddressInput.text : string.Empty,
                directIpPortInput != null ? directIpPortInput.text : string.Empty);
        }

        public void MatchmakeClicked()
        {
            if (busy || matchmaker == null) return;
            _ = RunMatchmakingAsync();
        }

        public void CancelMatchmakingClicked()
        {
            if (matchmaker != null) _ = matchmaker.CancelMatchmakingAsync();
        }

        private async Task RunMatchmakingAsync()
        {
            busy = true;
            UpdateButtons();
            try { await matchmaker.StartMatchmakingAsync(); }
            finally { busy = false; UpdateButtons(); }
        }

        private async void RunOperation(System.Func<Task<bool>> operation, bool showInviteCode)
        {
            if (busy || relay == null)
            {
                SetStatus("ONLINE ROOM SERVICE IS NOT AVAILABLE.");
                return;
            }

            busy = true;
            UpdateButtons();
            try
            {
                bool success = await operation();
                if (success && showInviteCode && !string.IsNullOrWhiteSpace(relay.CurrentLobbyCode))
                    SetStatus($"ROOM CREATED. INVITE CODE: {relay.CurrentLobbyCode}");
            }
            finally
            {
                busy = false;
                UpdateButtons();
            }
        }

        private async Task<bool> LeaveAndClearAsync()
        {
            await relay.LeaveRoomAsync();
            return true;
        }

        private void HandleStatusChanged(string message)
        {
            UpdateButtons();
            if (relay != null && !string.IsNullOrWhiteSpace(relay.CurrentLobbyCode) &&
                message.StartsWith("Room created"))
                SetStatus($"ROOM CREATED. INVITE CODE: {relay.CurrentLobbyCode}");
            else SetStatus(message);
        }

        private void HandleMatchmakerStatusChanged(string message) => SetStatus(message);

        private void HandleServicesReady(bool ready, string message)
        {
            SetStatus(ready ? "ONLINE SERVICES READY" : $"ONLINE SERVICES ERROR: {message}");
            UpdateButtons();
        }

        private void UpdateButtons()
        {
            bool ready = services != null && services.IsReady;
            if (createButton != null) createButton.interactable = ready && !busy;
            if (quickJoinButton != null) quickJoinButton.interactable = ready && !busy;
            if (joinCodeButton != null) joinCodeButton.interactable = ready && !busy;
            if (leaveButton != null) leaveButton.interactable = relay != null &&
                relay.CurrentLobby != null && !busy;
            if (matchmakeButton != null) matchmakeButton.interactable = ready && !busy &&
                matchmaker != null && !matchmaker.IsSearching;
            if (cancelMatchmakingButton != null) cancelMatchmakingButton.interactable =
                matchmaker != null && matchmaker.IsSearching;
            if (directIpHostButton != null) directIpHostButton.interactable = directIp != null && !busy &&
                (Unity.Netcode.NetworkManager.Singleton == null || !Unity.Netcode.NetworkManager.Singleton.IsListening);
            if (directIpJoinButton != null) directIpJoinButton.interactable = directIp != null && !busy &&
                (Unity.Netcode.NetworkManager.Singleton == null || !Unity.Netcode.NetworkManager.Singleton.IsListening);
        }

        private void SetStatus(string value)
        {
            if (statusLabel != null) statusLabel.text = value;
        }
    }
}
