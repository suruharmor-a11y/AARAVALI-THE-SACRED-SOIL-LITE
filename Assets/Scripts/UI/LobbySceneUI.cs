using Aaravali.Lite.Network;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Aaravali.Lite.UI
{
    /// <summary>Shared pre-match lobby. The host alone can start the Battle Royale scene.</summary>
    [DisallowMultipleComponent]
    public sealed class LobbySceneUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text titleLabel;
        [SerializeField] private TMP_Text statusLabel;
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
            if (subscribedManager != null)
                subscribedManager.OnClientDisconnectCallback += HandleClientDisconnected;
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
            if (subscribedManager != null)
                subscribedManager.OnClientDisconnectCallback -= HandleClientDisconnected;
            if (startBattleButton != null) startBattleButton.onClick.RemoveListener(StartBattleClicked);
            if (leaveButton != null) leaveButton.onClick.RemoveListener(LeaveClicked);
        }

        private void Update()
        {
            Refresh();
        }

        private void Refresh()
        {
            NetworkManager manager = NetworkManager.Singleton;
            bool connected = manager != null && manager.IsListening;
            bool host = connected && manager.IsHost;
            if (titleLabel != null)
            {
                string code = relay != null ? relay.CurrentLobbyCode : string.Empty;
                titleLabel.text = string.IsNullOrWhiteSpace(code)
                    ? "AARAVALI LOBBY" : $"AARAVALI LOBBY  |  ROOM CODE: {code}";
            }
            if (startBattleButton != null)
                startBattleButton.interactable = host && !busy;
            if (leaveButton != null)
                leaveButton.interactable = connected && !busy;
            if (statusLabel != null && !connected && !busy)
                statusLabel.text = "Waiting for host connection...";
            else if (statusLabel != null && connected && !busy)
                statusLabel.text = host
                    ? $"HOST READY  |  PLAYERS: {manager.ConnectedClientsIds.Count}/16  |  Start when your squad is ready."
                    : $"CONNECTED  |  PLAYERS: {manager.ConnectedClientsIds.Count}/16  |  Waiting for the host to start.";
        }

        private async void StartBattleClicked()
        {
            if (busy) return;
            NetworkManager manager = NetworkManager.Singleton;
            if (manager == null || !manager.IsListening || !manager.IsHost || manager.SceneManager == null)
            {
                HandleStatus("Only the active host can start the battle.");
                return;
            }

            busy = true;
            Refresh();
            try
            {
                if (relay != null && relay.IsLobbyHost && relay.CurrentLobby != null)
                    await relay.StartBattleFromLobbyAsync();
                else
                {
                    SceneEventProgressStatus result = manager.SceneManager.LoadScene(
                        "03_BattleRoyale_Aravalli", LoadSceneMode.Single);
                    if (result != SceneEventProgressStatus.Started)
                        HandleStatus($"Battle scene load did not start: {result}");
                    else HandleStatus("Starting the Aravalli battle...");
                }
            }
            finally
            {
                busy = false;
                Refresh();
            }
        }

        private async void LeaveClicked()
        {
            if (busy) return;
            busy = true;
            Refresh();
            try
            {
                if (relay != null && relay.CurrentLobby != null)
                    await relay.LeaveRoomAsync();
                else if (directIp != null)
                    directIp.StopConnection();
                else if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
                    NetworkManager.Singleton.Shutdown();

                SceneManager.LoadScene("01_MainMenu", LoadSceneMode.Single);
            }
            finally
            {
                busy = false;
            }
        }

        private void HandleClientDisconnected(ulong clientId)
        {
            if (subscribedManager == null || subscribedManager.IsServer ||
                clientId != subscribedManager.LocalClientId)
                return;

            if (statusLabel != null)
                statusLabel.text = "HOST DISCONNECTED. RETURNING TO MAIN MENU...";
            if (subscribedManager.IsListening)
                subscribedManager.Shutdown();
            SceneManager.LoadScene("01_MainMenu", LoadSceneMode.Single);
        }

        private void HandleStatus(string message)
        {
            if (statusLabel != null) statusLabel.text = message;
        }
    }
}