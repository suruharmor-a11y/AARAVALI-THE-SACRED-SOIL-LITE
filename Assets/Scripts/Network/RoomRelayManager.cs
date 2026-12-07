using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Networking.Transport.Relay;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Aaravali.Lite.Network
{
    /// <summary>
    /// Relay-backed player-hosted rooms. Relay host rooms are intentionally limited to 16 players.
    /// This is not the dedicated-server/60-player deployment path.
    /// </summary>
    public sealed class RoomRelayManager : MonoBehaviour
    {
        private const int RelayRoomLimit = 16;
        private const string GameModeKey = "GameMode";
        private const string MatchStartedKey = "MatchStarted";
        private const string RelayCodeKey = "RelayJoinCode";
        private const string GameModeValue = "BR_LITE_RELAY";

        [SerializeField, Min(2)] private int roomPlayerLimit = 16;
        [SerializeField] private string roomNamePrefix = "ARAVALI";
        private Lobby currentLobby;
        private bool isLobbyHost;
        private Coroutine heartbeatRoutine;
        private bool operationInProgress;

        public Lobby CurrentLobby => currentLobby;
        public string CurrentLobbyCode => currentLobby != null ? currentLobby.LobbyCode : string.Empty;
        public bool IsBusy => operationInProgress;
        public bool IsLobbyHost => isLobbyHost;
        public event Action<string> StatusChanged;

        public async Task<bool> CreateRoomAsync(string displayName)
        {
            if (operationInProgress) return false;
            operationInProgress = true;
            try
            {
                if (!ServicesReady()) throw new InvalidOperationException("Unity Services sign-in is not ready.");
                var manager = RequireNetworkManager();
                var transport = RequireTransport(manager);
                int capacity = Mathf.Clamp(roomPlayerLimit, 2, RelayRoomLimit);

                Allocation allocation = await RelayService.Instance.CreateAllocationAsync(capacity - 1);
                string joinCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
                transport.UseEncryption = false; // RelayServerData selects its own DTLS mode.
                transport.SetRelayServerData(new RelayServerData(allocation, "dtls"));

                var options = new CreateLobbyOptions
                {
                    IsPrivate = false,
                    Data = new Dictionary<string, DataObject>
                    {
                        { GameModeKey, new DataObject(DataObject.VisibilityOptions.Public, GameModeValue, DataObject.IndexOptions.S1) },
                        { MatchStartedKey, new DataObject(DataObject.VisibilityOptions.Public, "false", DataObject.IndexOptions.S2) },
                        { RelayCodeKey, new DataObject(DataObject.VisibilityOptions.Member, joinCode) }
                    }
                };

                currentLobby = await LobbyService.Instance.CreateLobbyAsync(
                    BuildRoomName(displayName), capacity, options);

                if (!manager.StartHost())
                {
                    await LobbyService.Instance.DeleteLobbyAsync(currentLobby.Id);
                    currentLobby = null;
                    throw new InvalidOperationException("Netcode could not start the Relay host.");
                }

                isLobbyHost = true;
                manager.OnClientDisconnectCallback += HandleNetworkDisconnect;
                heartbeatRoutine = StartCoroutine(HeartbeatLoop());
                if (!TryLoadLobbyScene(manager))
                    throw new InvalidOperationException("Relay host started but the shared Lobby scene could not be synchronized.");
                StatusChanged?.Invoke("Room created. Share the lobby invite with friends.");
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"Create Relay room failed: {ex}");
                StatusChanged?.Invoke(ex.Message);
                await CleanupFailedRoomCreationAsync();
                return false;
            }
            finally { operationInProgress = false; }
        }

        private async Task CleanupFailedRoomCreationAsync()
        {
            // A failure after Lobby creation must not leave a discoverable room behind.
            // Only shut down Netcode when this operation had already become the host.
            if (heartbeatRoutine != null)
            {
                StopCoroutine(heartbeatRoutine);
                heartbeatRoutine = null;
            }

            if (isLobbyHost && NetworkManager.Singleton != null)
            {
                NetworkManager manager = NetworkManager.Singleton;
                manager.OnClientDisconnectCallback -= HandleNetworkDisconnect;
                if (manager.IsListening) manager.Shutdown();
            }

            if (currentLobby != null)
            {
                string lobbyId = currentLobby.Id;
                try
                {
                    await LobbyService.Instance.DeleteLobbyAsync(lobbyId);
                }
                catch (Exception cleanupError)
                {
                    Debug.LogWarning($"Failed to delete partially-created Relay lobby: {cleanupError.Message}");
                }
                finally
                {
                    currentLobby = null;
                }
            }

            isLobbyHost = false;
        }

        private static bool TryLoadLobbyScene(NetworkManager manager)
        {
            const string lobbyScene = "02_Lobby";
            if (SceneManager.GetActiveScene().name == lobbyScene) return true;
            if (manager == null || !manager.IsListening || manager.SceneManager == null)
            {
                Debug.LogError("Aaravali: network scene management is not ready; cannot enter the shared Lobby.");
                return false;
            }

            SceneEventProgressStatus status = manager.SceneManager.LoadScene(
                lobbyScene, LoadSceneMode.Single);
            if (status != SceneEventProgressStatus.Started)
                Debug.LogError($"Aaravali: lobby scene load did not start: {status}");
            return status == SceneEventProgressStatus.Started;
        }

        public async Task<bool> QuickJoinAsync()
        {
            if (operationInProgress) return false;
            operationInProgress = true;
            try
            {
                if (!ServicesReady()) throw new InvalidOperationException("Unity Services sign-in is not ready.");
                var manager = RequireNetworkManager();
                var transport = RequireTransport(manager);

                var query = await LobbyService.Instance.QueryLobbiesAsync(new QueryLobbiesOptions
                {
                    Count = 25,
                    Filters = new List<QueryFilter>
                    {
                        new QueryFilter(QueryFilter.FieldOptions.AvailableSlots, QueryFilter.OpOptions.GT, "0"),
                        new QueryFilter(QueryFilter.FieldOptions.S1, QueryFilter.OpOptions.EQ, GameModeValue),
                        new QueryFilter(QueryFilter.FieldOptions.S2, QueryFilter.OpOptions.EQ, "false")
                    }
                });

                if (query.Results == null || query.Results.Count == 0)
                    throw new InvalidOperationException("No open Relay room was found.");

                Lobby candidate = query.Results[0];
                currentLobby = await LobbyService.Instance.JoinLobbyByIdAsync(candidate.Id);
                if (currentLobby.Data == null || !currentLobby.Data.TryGetValue(RelayCodeKey, out DataObject relayCode) ||
                    string.IsNullOrWhiteSpace(relayCode.Value))
                    throw new InvalidOperationException("The room did not provide a Relay join code.");

                JoinAllocation allocation = await RelayService.Instance.JoinAllocationAsync(relayCode.Value);
                transport.UseEncryption = false; // RelayServerData selects its own DTLS mode.
                transport.SetRelayServerData(new RelayServerData(allocation, "dtls"));

                if (!manager.StartClient())
                    throw new InvalidOperationException("Netcode could not start the Relay client.");

                isLobbyHost = false;
                manager.OnClientDisconnectCallback += HandleNetworkDisconnect;
                StatusChanged?.Invoke("Joined room. Connecting to host...");
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"Quick join failed: {ex}");
                StatusChanged?.Invoke(ex.Message);
                if (currentLobby != null && !isLobbyHost)
                {
                    try { await LobbyService.Instance.RemovePlayerAsync(currentLobby.Id, AuthenticationPlayerId()); }
                    catch (Exception cleanupError) { Debug.LogWarning(cleanupError.Message); }
                    currentLobby = null;
                }
                return false;
            }
            finally { operationInProgress = false; }
        }

        public async Task<bool> JoinByCodeAsync(string lobbyCode)
        {
            if (operationInProgress) return false;
            if (string.IsNullOrWhiteSpace(lobbyCode))
            {
                StatusChanged?.Invoke("Enter a valid room code.");
                return false;
            }

            operationInProgress = true;
            try
            {
                if (!ServicesReady()) throw new InvalidOperationException("Unity Services sign-in is not ready.");
                var manager = RequireNetworkManager();
                var transport = RequireTransport(manager);

                currentLobby = await LobbyService.Instance.JoinLobbyByCodeAsync(lobbyCode.Trim());
                if (currentLobby.Data == null ||
                    !currentLobby.Data.TryGetValue(RelayCodeKey, out DataObject relayCode) ||
                    string.IsNullOrWhiteSpace(relayCode.Value))
                    throw new InvalidOperationException("The room did not provide a Relay join code.");

                JoinAllocation allocation = await RelayService.Instance.JoinAllocationAsync(relayCode.Value);
                transport.UseEncryption = false; // RelayServerData selects its own DTLS mode.
                transport.SetRelayServerData(new RelayServerData(allocation, "dtls"));
                if (!manager.StartClient())
                    throw new InvalidOperationException("Netcode could not start the Relay client.");

                isLobbyHost = false;
                manager.OnClientDisconnectCallback += HandleNetworkDisconnect;
                StatusChanged?.Invoke("Joined room by code. Connecting to host...");
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"Join by room code failed: {ex}");
                StatusChanged?.Invoke(ex.Message);
                if (currentLobby != null && !isLobbyHost)
                {
                    try { await LobbyService.Instance.RemovePlayerAsync(currentLobby.Id, AuthenticationPlayerId()); }
                    catch (Exception cleanupError) { Debug.LogWarning(cleanupError.Message); }
                    currentLobby = null;
                }
                return false;
            }
            finally { operationInProgress = false; }
        }


        public async Task<bool> StartBattleFromLobbyAsync(string targetScene = "03_BattleRoyale_Aravalli")
        {
            if (!isLobbyHost || currentLobby == null)
            {
                StatusChanged?.Invoke("Only the room host can start this Relay match.");
                return false;
            }

            NetworkManager manager = NetworkManager.Singleton;
            if (manager == null || !manager.IsListening || !manager.IsHost || manager.SceneManager == null)
            {
                StatusChanged?.Invoke("Network host or scene management is not ready.");
                return false;
            }

            await SetMatchStartedAsync(true);
            if (string.IsNullOrWhiteSpace(targetScene) || !Application.CanStreamedLevelBeLoaded(targetScene))
            { StatusChanged?.Invoke("Requested match scene is not in Build Settings: " + targetScene); return false; }
            SceneEventProgressStatus status = manager.SceneManager.LoadScene(targetScene, LoadSceneMode.Single);
            if (status != SceneEventProgressStatus.Started)
            {
                await SetMatchStartedAsync(false);
                StatusChanged?.Invoke($"Battle scene load did not start: {status}");
                return false;
            }

            StatusChanged?.Invoke("Starting the Aravalli battle...");
            return true;
        }

        public async Task SetMatchStartedAsync(bool started)
        {
            if (!isLobbyHost || currentLobby == null) return;
            try
            {
                currentLobby = await LobbyService.Instance.UpdateLobbyAsync(currentLobby.Id,
                    new UpdateLobbyOptions
                    {
                        Data = new Dictionary<string, DataObject>
                        {
                            { MatchStartedKey, new DataObject(DataObject.VisibilityOptions.Public,
                                started ? "true" : "false", DataObject.IndexOptions.S2) }
                        }
                    });
            }
            catch (Exception ex)
            {
                Debug.LogError($"Could not update lobby match state: {ex.Message}");
                StatusChanged?.Invoke(ex.Message);
            }
        }

        public async Task LeaveRoomAsync()
        {
            if (operationInProgress) return;
            operationInProgress = true;
            try
            {
                if (heartbeatRoutine != null) { StopCoroutine(heartbeatRoutine); heartbeatRoutine = null; }
                if (NetworkManager.Singleton != null)
                {
                    NetworkManager.Singleton.OnClientDisconnectCallback -= HandleNetworkDisconnect;
                    if (NetworkManager.Singleton.IsListening)
                        NetworkManager.Singleton.Shutdown();
                }

                if (currentLobby != null)
                {
                    if (isLobbyHost) await LobbyService.Instance.DeleteLobbyAsync(currentLobby.Id);
                    else await LobbyService.Instance.RemovePlayerAsync(currentLobby.Id, AuthenticationPlayerId());
                }
            }
            catch (Exception ex) { Debug.LogWarning($"Leave room cleanup: {ex.Message}"); }
            finally
            {
                currentLobby = null;
                isLobbyHost = false;
                operationInProgress = false;
                StatusChanged?.Invoke("Left room.");
            }
        }

        private void HandleNetworkDisconnect(ulong clientId)
        {
            var manager = NetworkManager.Singleton;
            if (isLobbyHost || manager == null || clientId != manager.LocalClientId || operationInProgress)
                return;

            StatusChanged?.Invoke("Host disconnected. Leaving the room...");
            _ = LeaveRoomAsync();
        }

        private IEnumerator HeartbeatLoop()
        {
            var wait = new WaitForSecondsRealtime(15f);
            while (currentLobby != null && isLobbyHost)
            {
                yield return wait;
                _ = SendHeartbeatAsync();
            }
        }

        private async Task SendHeartbeatAsync()
        {
            try
            {
                if (currentLobby != null && isLobbyHost)
                    await LobbyService.Instance.SendHeartbeatPingAsync(currentLobby.Id);
            }
            catch (Exception ex) { Debug.LogWarning($"Lobby heartbeat failed: {ex.Message}"); }
        }

        private static bool ServicesReady() =>
            UnityServicesBootstrap.Instance != null && UnityServicesBootstrap.Instance.IsReady;

        private static string AuthenticationPlayerId() =>
            Unity.Services.Authentication.AuthenticationService.Instance.PlayerId;

        private static NetworkManager RequireNetworkManager()
        {
            if (NetworkManager.Singleton == null)
                throw new InvalidOperationException("Add and configure a Netcode NetworkManager first.");
            return NetworkManager.Singleton;
        }

        private static UnityTransport RequireTransport(NetworkManager manager)
        {
            var transport = manager.GetComponent<UnityTransport>();
            if (transport == null)
                throw new InvalidOperationException("Add UnityTransport to the NetworkManager GameObject.");
            return transport;
        }

        private string BuildRoomName(string displayName)
        {
            string suffix = string.IsNullOrWhiteSpace(displayName) ? "Player" : displayName.Trim();
            string name = $"{roomNamePrefix}-{suffix}";
            return name.Length > 32 ? name.Substring(0, 32) : name;
        }

        private async void OnDestroy()
        {
            if (NetworkManager.Singleton != null)
                NetworkManager.Singleton.OnClientDisconnectCallback -= HandleNetworkDisconnect;
            if (heartbeatRoutine != null) StopCoroutine(heartbeatRoutine);
            if (currentLobby == null) return;
            try
            {
                if (isLobbyHost) await LobbyService.Instance.DeleteLobbyAsync(currentLobby.Id);
                else if (Unity.Services.Authentication.AuthenticationService.Instance.IsSignedIn)
                    await LobbyService.Instance.RemovePlayerAsync(currentLobby.Id, AuthenticationPlayerId());
            }
            catch (Exception ex) { Debug.LogWarning($"Room shutdown cleanup failed: {ex.Message}"); }
        }
    }
}