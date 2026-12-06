using UnityEngine;
#if UNITY_SERVER
using System;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using RocketScience.Services.Multiplay;
using UnityEngine.SceneManagement;
#endif

namespace Aaravali.Lite.Network
{
    /// <summary>
    /// Unity Multiplay Hosting dedicated-server lifecycle. This code is compiled only
    /// for Dedicated Server builds and must run on a deployed Multiplay server.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DedicatedServerBootstrap : MonoBehaviour
    {
#if UNITY_SERVER
        public const int MaximumPlayers = 60;
        private IMultiplayService multiplay;
        private IServerEvents serverEvents;
        private IServerQueryHandler queryHandler;
        private NetworkManager networkManager;
        private bool serverStarted;
        private bool startupInProgress;
        private bool serverStartInProgress;
        private readonly System.Collections.Generic.HashSet<ulong> reservedClientIds = new();
        private float nextQueryUpdate;

        private async void Start()
        {
            if (!Application.isBatchMode) return;
            if (startupInProgress) return;
            startupInProgress = true;

            try
            {
                UnityServicesBootstrap services = UnityServicesBootstrap.Instance;
                if (services == null)
                    throw new InvalidOperationException("UnityServicesBootstrap is missing from the dedicated server scene.");
                await services.InitializeAsync();
                if (!services.IsReady)
                    throw new InvalidOperationException("Unity Gaming Services initialization failed.");

                await EnsureGameplaySceneLoadedAsync();
                networkManager = NetworkManager.Singleton;
                if (networkManager == null)
                    throw new InvalidOperationException("NetworkManager is missing from the dedicated server scene.");

                UnityTransport transport = networkManager.GetComponent<UnityTransport>();
                if (transport == null)
                    throw new InvalidOperationException("UnityTransport is missing from NetworkManager.");

                networkManager.NetworkConfig.ConnectionApproval = true;
                networkManager.ConnectionApprovalCallback += ApproveConnection;
                networkManager.OnClientDisconnectCallback += HandleClientDisconnected;

                multiplay = MultiplayService.Instance;
                var callbacks = new MultiplayEventCallbacks();
                callbacks.Allocate += HandleAllocate;
                callbacks.Deallocate += HandleDeallocate;
                callbacks.Error += HandleMultiplayError;
                callbacks.SubscriptionStateChanged += HandleSubscriptionStateChanged;
                serverEvents = await multiplay.SubscribeToServerEventsAsync(callbacks);

                queryHandler = await multiplay.StartServerQueryHandlerAsync(
                    MaximumPlayers, "ARAVALI: THE SACRED SOIL - Lite",
                    "battle_royale", Application.version, "aravalli");

                // Multiplay will not allocate an idle process until it has been marked ready.
                await multiplay.ReadyServerForPlayersAsync();

                ServerConfig config = multiplay.ServerConfig;
                if (!string.IsNullOrWhiteSpace(config.AllocationId))
                    await StartAllocatedServerAsync(config);

                Debug.Log("[Aaravali Dedicated Server] Multiplay lifecycle initialized.");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Aaravali Dedicated Server] Startup failed: {ex}");
            }
            finally
            {
                startupInProgress = false;
            }
        }

        private static async Task EnsureGameplaySceneLoadedAsync()
        {
            const string gameplayScene = "03_BattleRoyale_Aravalli";
            if (SceneManager.GetActiveScene().name == gameplayScene) return;

            AsyncOperation load = SceneManager.LoadSceneAsync(gameplayScene, LoadSceneMode.Single);
            if (load == null)
                throw new InvalidOperationException($"Could not load dedicated-server scene {gameplayScene}.");
            while (!load.isDone) await Task.Yield();
        }

        private void Update()
        {
            if (queryHandler == null || Time.unscaledTime < nextQueryUpdate) return;
            nextQueryUpdate = Time.unscaledTime + 1f;
            if (networkManager != null)
                queryHandler.CurrentPlayers = (ushort)Mathf.Clamp(networkManager.ConnectedClients.Count, 0, MaximumPlayers);
            queryHandler.UpdateServerCheck();
        }

        private void ApproveConnection(NetworkManager.ConnectionApprovalRequest request,
            NetworkManager.ConnectionApprovalResponse response)
        {
            // Reserve at approval time: simultaneous handshakes must not overbook 60 slots.
            bool alreadyReserved = reservedClientIds.Contains(request.ClientNetworkId);
            bool hasCapacity = networkManager != null &&
                (alreadyReserved || reservedClientIds.Count < MaximumPlayers);
            response.Approved = hasCapacity;
            response.CreatePlayerObject = hasCapacity;
            response.Pending = false;
            if (hasCapacity)
                reservedClientIds.Add(request.ClientNetworkId);
            else
                response.Reason = "AARAVALI match is full.";
        }

        private void HandleClientDisconnected(ulong clientId)
        {
            reservedClientIds.Remove(clientId);
        }

        private async void HandleAllocate(MultiplayAllocation allocation)
        {
            if (serverStarted) return;
            try
            {
                await StartAllocatedServerAsync(multiplay.ServerConfig);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Aaravali Dedicated Server] Allocation startup failed: {ex}");
            }
        }

        private Task StartAllocatedServerAsync(ServerConfig config)
        {
            if (serverStarted || serverStartInProgress || networkManager == null)
                return Task.CompletedTask;
            serverStartInProgress = true;
            try
            {
                UnityTransport transport = networkManager.GetComponent<UnityTransport>();
                if (transport == null) throw new InvalidOperationException("UnityTransport is missing.");

                string serverCertificate = Environment.GetEnvironmentVariable("ARAVALI_SERVER_CERTIFICATE_PEM");
                string serverPrivateKey = Environment.GetEnvironmentVariable("ARAVALI_SERVER_PRIVATE_KEY_PEM");
                if (string.IsNullOrWhiteSpace(serverCertificate) || string.IsNullOrWhiteSpace(serverPrivateKey))
                    throw new InvalidOperationException("Secure DTLS certificate/key environment variables are missing; refusing plaintext dedicated-server startup.");
                transport.SetServerSecrets(serverCertificate, serverPrivateKey);
                transport.UseEncryption = true;
                transport.SetConnectionData("0.0.0.0", config.Port, "0.0.0.0");
                if (!networkManager.StartServer())
                    throw new InvalidOperationException("Netcode failed to start the dedicated server.");

                serverStarted = true;
                Debug.Log($"[Aaravali Dedicated Server] Allocated on port {config.Port}; capacity {MaximumPlayers}.");
                return Task.CompletedTask;
            }
            finally
            {
                serverStartInProgress = false;
            }
        }

        private async void HandleDeallocate(MultiplayDeallocation deallocation)
        {
            try
            {
                if (networkManager != null && networkManager.IsListening)
                    networkManager.Shutdown();
                serverStarted = false;
                reservedClientIds.Clear();
                await ReloadGameplaySceneAsync();
                if (multiplay != null) await multiplay.ReadyServerForPlayersAsync();
                Debug.Log("[Aaravali Dedicated Server] Allocation released; world reset and process returned to ready pool.");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[Aaravali Dedicated Server] Deallocation cleanup failed: {ex}");
            }
        }

        private static async Task ReloadGameplaySceneAsync()
        {
            const string gameplayScene = "03_BattleRoyale_Aravalli";
            AsyncOperation load = SceneManager.LoadSceneAsync(gameplayScene, LoadSceneMode.Single);
            if (load == null)
                throw new InvalidOperationException($"Could not reset dedicated-server scene {gameplayScene}.");
            while (!load.isDone) await Task.Yield();
        }

        private void HandleMultiplayError(MultiplayError error)
        {
            Debug.LogError($"[Aaravali Dedicated Server] Multiplay error: {error.Reason} - {error.Detail}");
        }

        private void HandleSubscriptionStateChanged(MultiplayServerSubscriptionState state)
        {
            Debug.Log($"[Aaravali Dedicated Server] Subscription state: {state}");
        }

        private async void OnDestroy()
        {
            if (networkManager != null)
            {
                networkManager.ConnectionApprovalCallback -= ApproveConnection;
                networkManager.OnClientDisconnectCallback -= HandleClientDisconnected;
            }
            if (multiplay != null)
            {
                try { await multiplay.UnreadyServerAsync(); }
                catch (Exception ex) { Debug.LogWarning($"[Aaravali Dedicated Server] Unready: {ex.Message}"); }
            }
            if (serverEvents != null)
            {
                try { await serverEvents.UnsubscribeAsync(); }
                catch (Exception ex) { Debug.LogWarning($"[Aaravali Dedicated Server] Event unsubscribe: {ex.Message}"); }
            }
        }
#endif
    }
}

