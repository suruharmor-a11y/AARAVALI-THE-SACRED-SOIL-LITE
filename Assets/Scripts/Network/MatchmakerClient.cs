using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Text;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Matchmaker;
using Unity.Services.Matchmaker.Models;
using UnityEngine;
using Aaravali.Lite.Gameplay;

namespace Aaravali.Lite.Network
{
    /// <summary>Unity Matchmaker ticket flow for the Rocket Science 60-player dedicated-server queue.</summary>
    [DisallowMultipleComponent]
    public sealed class MatchmakerClient : MonoBehaviour
    {
        [Serializable] public sealed class ConnectionAuthPayload
        {
            public string playerId;
            public string accessToken;
            public string gameMode;
            public string queueName;
        }
        public const string QueueName = "AARAVALI_BR_60";
        private static readonly TimeSpan MaximumSearchDuration = TimeSpan.FromMinutes(2);
        public bool IsSearching { get; private set; }
        public event Action<string> StatusChanged;

        [Header("Dedicated Server Transport Security")]
        [SerializeField] private string serverCommonName = "aravali-server";
        [SerializeField] private TextAsset trustedServerCertificate;

        private CancellationTokenSource cancellation;
        private string currentTicketId;

        public async Task<bool> StartMatchmakingAsync()
        {
            if (IsSearching) return false;
            IsSearching = true;
            cancellation = new CancellationTokenSource();
            bool connected = false;

            try
            {
                UnityServicesBootstrap services = UnityServicesBootstrap.Instance;
                if (services == null) throw new InvalidOperationException("Online services bootstrap is missing.");
                await services.InitializeAsync();
                if (!services.IsReady) throw new InvalidOperationException("Online services are not ready.");
                if (!AuthenticationService.Instance.IsSignedIn)
                    await AuthenticationService.Instance.SignInAnonymouslyAsync();

                NetworkManager manager = NetworkManager.Singleton;
                if (manager == null) throw new InvalidOperationException("NetworkManager is missing.");
                UnityTransport transport = manager.GetComponent<UnityTransport>();
                if (transport == null) throw new InvalidOperationException("UnityTransport is missing.");

                RoomRelayManager relay = FindFirstObjectByType<RoomRelayManager>();
                if (relay != null && relay.CurrentLobby != null)
                    await relay.LeaveRoomAsync();
                else if (manager.IsListening)
                    manager.Shutdown();

                string queueName = GameModeRules.MatchmakerQueueName(GameModeRules.SelectedMode);
                if (string.IsNullOrWhiteSpace(queueName))
                    throw new InvalidOperationException("Custom 1v1, Custom 2v2 and TDM are private-room modes. Use Relay or Direct IP from the Lobby.");
                StatusChanged?.Invoke("SEARCHING FOR " + GameModeRules.DisplayName(GameModeRules.SelectedMode) + " MATCH...");
                var players = new List<Player>
                {
                    new Player(AuthenticationService.Instance.PlayerId)
                };
                var options = new CreateTicketOptions(queueName, new Dictionary<string, object>());
                TicketResponse ticket = await MatchmakerService.Instance.CreateTicketAsync(players, options);
                currentTicketId = ticket.Id;
                var searchTimer = System.Diagnostics.Stopwatch.StartNew();

                while (!cancellation.IsCancellationRequested)
                {
                    if (searchTimer.Elapsed >= MaximumSearchDuration)
                        throw new TimeoutException("No dedicated server became available within 2 minutes. Please try again.");

                    TicketStatusResponse status = await MatchmakerService.Instance.GetTicketAsync(currentTicketId);
                    if (status.Type == typeof(MultiplayAssignment))
                    {
                        MultiplayAssignment assignment = (MultiplayAssignment)status.Value;
                        if (assignment.Status == MultiplayAssignment.StatusOptions.Found)
                        {
                            if (string.IsNullOrWhiteSpace(assignment.Ip) ||
                                assignment.Port == null || assignment.Port <= 0 || assignment.Port > ushort.MaxValue)
                                throw new InvalidOperationException("Matchmaker returned an invalid server address.");

                            TextAsset trustCertificate = trustedServerCertificate != null
                                ? trustedServerCertificate
                                : Resources.Load<TextAsset>("Network/AaravaliServerCertificate");
                            if (trustCertificate == null || string.IsNullOrWhiteSpace(trustCertificate.text))
                                throw new InvalidOperationException("Dedicated server trust certificate is missing. Secure DTLS connection is required; refusing plaintext UDP.");
                            if (string.IsNullOrWhiteSpace(serverCommonName))
                                throw new InvalidOperationException("Dedicated server certificate common name is not configured.");
                            transport.SetClientSecrets(serverCommonName.Trim(), trustCertificate.text);
                            transport.UseEncryption = true;
                            transport.SetConnectionData(assignment.Ip, (ushort)assignment.Port.Value);
                            string playerAccessToken = AuthenticationService.Instance.AccessToken;
                            string playerId = AuthenticationService.Instance.PlayerId;
                            if (string.IsNullOrWhiteSpace(playerAccessToken) || string.IsNullOrWhiteSpace(playerId))
                                throw new InvalidOperationException("Unity Authentication identity is unavailable; sign in again before joining.");
                            // Sent only after DTLS is configured; the dedicated server verifies
                            // the signed token, then confirms this Player ID with Unity Auth and
                            // checks the Matchmaker allowlist before spawning.
                            manager.NetworkConfig.ConnectionData = Encoding.UTF8.GetBytes(
                                JsonUtility.ToJson(new ConnectionAuthPayload
                                {
                                    playerId = playerId,
                                    accessToken = playerAccessToken,
                                    gameMode = GameModeRules.SelectedMode.ToString(),
                                    queueName = queueName
                                }));
                            var connection = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                            Action<ulong> onConnected = clientId =>
                            {
                                if (clientId == manager.LocalClientId) connection.TrySetResult(true);
                            };
                            Action<ulong> onDisconnected = clientId =>
                            {
                                if (clientId == manager.LocalClientId) connection.TrySetResult(false);
                            };

                            manager.OnClientConnectedCallback += onConnected;
                            manager.OnClientDisconnectCallback += onDisconnected;
                            try
                            {
                                if (!manager.StartClient())
                                    throw new InvalidOperationException("Netcode could not start the allocated match connection.");

                                StatusChanged?.Invoke("MATCH FOUND. CONNECTING TO THE BATTLEFIELD...");
                                Task timeout = Task.Delay(TimeSpan.FromSeconds(25), cancellation.Token);
                                Task completed = await Task.WhenAny(connection.Task, timeout);
                                if (completed != connection.Task || !await connection.Task)
                                    throw new TimeoutException("Could not connect to the allocated match server.");

                                connected = true;
                                manager.NetworkConfig.ConnectionData = Array.Empty<byte>();
                                currentTicketId = null;
                                StatusChanged?.Invoke("CONNECTED. ENTERING THE BATTLEFIELD...");
                                return true;
                            }
                            finally
                            {
                                manager.OnClientConnectedCallback -= onConnected;
                                manager.OnClientDisconnectCallback -= onDisconnected;
                                manager.NetworkConfig.ConnectionData = Array.Empty<byte>();
                            }
                        }

                        if (assignment.Status == MultiplayAssignment.StatusOptions.Timeout ||
                            assignment.Status == MultiplayAssignment.StatusOptions.Failed)
                            throw new InvalidOperationException($"Matchmaking {assignment.Status}: {assignment.Message}");
                    }

                    await Task.Delay(1000, cancellation.Token);
                }

                StatusChanged?.Invoke("MATCHMAKING CANCELLED.");
                return false;
            }
            catch (OperationCanceledException)
            {
                StatusChanged?.Invoke("MATCHMAKING CANCELLED.");
                return false;
            }
            catch (Exception ex)
            {
                Debug.LogError($"Aaravali Matchmaker failed: {ex}");
                StatusChanged?.Invoke(ex.Message);
                return false;
            }
            finally
            {
                IsSearching = false;
                cancellation?.Dispose();
                cancellation = null;
                if (!connected && NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
                    NetworkManager.Singleton.Shutdown();
                if (!connected && !string.IsNullOrEmpty(currentTicketId))
                    await DeleteCurrentTicketAsync();
            }
        }

        public async Task CancelMatchmakingAsync()
        {
            if (!IsSearching) return;
            cancellation?.Cancel();
            await DeleteCurrentTicketAsync();
        }

        private async Task DeleteCurrentTicketAsync()
        {
            string ticket = currentTicketId;
            if (string.IsNullOrEmpty(ticket)) return;
            currentTicketId = null;
            try { await MatchmakerService.Instance.DeleteTicketAsync(ticket); }
            catch (Exception ex) { Debug.LogWarning($"Aaravali ticket cleanup failed: {ex.Message}"); }
        }

        private async void OnDestroy()
        {
            cancellation?.Cancel();
            await DeleteCurrentTicketAsync();
            cancellation?.Dispose();
            cancellation = null;
        }
    }
}
