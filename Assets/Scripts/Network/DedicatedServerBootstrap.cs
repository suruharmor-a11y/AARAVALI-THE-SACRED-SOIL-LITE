using UnityEngine;
#if UNITY_SERVER
using Aaravali.Lite.Gameplay;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using RocketScience.Services.Multiplay;
using Unity.Services.Matchmaker.Models;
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
        private bool expectedMatchPlayersLoaded;
        private bool serverMatchModeSet;
        private readonly HashSet<ulong> reservedClientIds = new();
        private readonly HashSet<string> expectedPlayerIds = new(StringComparer.Ordinal);
        private readonly HashSet<string> admittedPlayerIds = new(StringComparer.Ordinal);
        private readonly HashSet<string> pendingPlayerIds = new(StringComparer.Ordinal);
        private readonly Dictionary<ulong, string> authenticatedPlayerIdsByClientId = new();
        private readonly Dictionary<ulong, string> pendingPlayerIdsByClientId = new();
        private readonly Dictionary<string, RSA> signingKeysById = new(StringComparer.Ordinal);
        private const string PlayerAuthJwksUrl = "https://player-auth.services.api.unity.com/.well-known/jwks.json";
        private const string PlayerAuthIssuer = "https://player-auth.services.api.unity.com";
        private const int MaximumConnectionPayloadBytes = 8192;
        private static readonly HttpClient PlayerAuthHttpClient = new() { Timeout = TimeSpan.FromSeconds(8) };
        private static readonly SemaphoreSlim PlayerAuthRequestGate = new(12, 12);
        private static readonly SemaphoreSlim PlayerAuthRateGate = new(1, 1);
        private static DateTime nextPlayerAuthRequestUtc = DateTime.MinValue;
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
                networkManager.NetworkConfig.ClientConnectionBufferTimeout = 15;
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
            response.Approved = false;
            response.CreatePlayerObject = false;
            response.Pending = false;

            // UTP DTLS is enabled before StartServer; the approval payload is therefore
            // carried inside the encrypted transport, not sent as plaintext UDP.
            if (networkManager == null || request.Payload == null ||
                request.Payload.Length == 0 || request.Payload.Length > MaximumConnectionPayloadBytes)
            {
                response.Reason = "AARAVALI authentication payload is invalid.";
                return;
            }

            bool alreadyReserved = reservedClientIds.Contains(request.ClientNetworkId);
            if (!alreadyReserved && reservedClientIds.Count >= MaximumPlayers)
            {
                response.Reason = "AARAVALI match is full.";
                return;
            }

            ConnectionAuthPayload payload;
            try
            {
                payload = JsonUtility.FromJson<ConnectionAuthPayload>(Encoding.UTF8.GetString(request.Payload));
            }
            catch
            {
                response.Reason = "AARAVALI authentication payload is malformed.";
                return;
            }

            if (payload == null || string.IsNullOrWhiteSpace(payload.playerId) ||
                string.IsNullOrWhiteSpace(payload.accessToken) || string.IsNullOrWhiteSpace(payload.gameMode) ||
                string.IsNullOrWhiteSpace(payload.queueName) ||
                !TryValidatePlayerToken(payload.accessToken, payload.playerId))
            {
                response.Reason = "AARAVALI player authentication failed.";
                return;
            }

            string playerId = payload.playerId;
            if (!expectedPlayerIds.Contains(playerId))
            {
                response.Reason = "Player is not assigned to this Matchmaker allocation.";
                return;
            }

            if (admittedPlayerIds.Contains(playerId) || pendingPlayerIds.Contains(playerId))
            {
                response.Reason = "This authenticated player is already connected.";
                return;
            }

            // Keep NGO's approval pending while Unity Authentication confirms that this
            // signed token belongs to the claimed Player ID and the account is not disabled.
            reservedClientIds.Add(request.ClientNetworkId);
            pendingPlayerIds.Add(playerId);
            pendingPlayerIdsByClientId[request.ClientNetworkId] = playerId;
            response.Pending = true;
            _ = CompleteConnectionApprovalAsync(request.ClientNetworkId, response, playerId, payload.accessToken, payload.gameMode, payload.queueName);
        }

        private void HandleClientDisconnected(ulong clientId)
        {
            reservedClientIds.Remove(clientId);
            if (pendingPlayerIdsByClientId.TryGetValue(clientId, out string pendingPlayerId))
            {
                pendingPlayerIdsByClientId.Remove(clientId);
                pendingPlayerIds.Remove(pendingPlayerId);
            }
            if (authenticatedPlayerIdsByClientId.TryGetValue(clientId, out string playerId))
            {
                authenticatedPlayerIdsByClientId.Remove(clientId);
                admittedPlayerIds.Remove(playerId);
            }
        }

        private async Task CompleteConnectionApprovalAsync(ulong clientId,
            NetworkManager.ConnectionApprovalResponse response, string playerId, string token, string gameMode, string queueName)
        {
            bool authenticated = false;
            try
            {
                authenticated = await VerifyPlayerWithUnityAuthenticationAsync(playerId, token);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Aaravali Auth] Player verification failed ({ex.GetType().Name}).");
            }

            if (!pendingPlayerIdsByClientId.TryGetValue(clientId, out string pendingId) ||
                !string.Equals(pendingId, playerId, StringComparison.Ordinal))
                return; // Client disconnected or allocation was released while verification was pending.

            pendingPlayerIdsByClientId.Remove(clientId);
            pendingPlayerIds.Remove(playerId);
            if (!authenticated || networkManager == null || !networkManager.IsListening)
            {
                reservedClientIds.Remove(clientId);
                response.Approved = false;
                response.CreatePlayerObject = false;
                response.Reason = "Unity Authentication could not verify this player.";
                response.Pending = false;
                return;
            }

            if (!GameModeRules.TryParse(gameMode, out AaravaliGameMode requestedMode) ||
                string.IsNullOrWhiteSpace(GameModeRules.MatchmakerQueueName(requestedMode)) ||
                !string.Equals(GameModeRules.MatchmakerQueueName(requestedMode), queueName, StringComparison.Ordinal))
            {
                reservedClientIds.Remove(clientId);
                response.Approved = false;
                response.CreatePlayerObject = false;
                response.Reason = "The selected game mode does not match an allowed dedicated Matchmaker queue.";
                response.Pending = false;
                return;
            }
            if (serverMatchModeSet && GameModeRules.SelectedMode != requestedMode)
            {
                reservedClientIds.Remove(clientId);
                response.Approved = false;
                response.CreatePlayerObject = false;
                response.Reason = "All players in this allocation must use the same game mode.";
                response.Pending = false;
                return;
            }
            if (!serverMatchModeSet)
            {
                GameModeRules.SelectedMode = requestedMode;
                MatchStateManager match = FindFirstObjectByType<MatchStateManager>();
                if (match != null) match.SetGameModeServer(requestedMode);
                serverMatchModeSet = true;
            }

            admittedPlayerIds.Add(playerId);
            authenticatedPlayerIdsByClientId[clientId] = playerId;
            response.Approved = true;
            response.CreatePlayerObject = true;
            response.Pending = false;
        }

        private async Task<bool> VerifyPlayerWithUnityAuthenticationAsync(string playerId, string token)
        {
            string projectId = Application.cloudProjectId;
            if (string.IsNullOrWhiteSpace(projectId)) return false;

            bool acquired = await PlayerAuthRequestGate.WaitAsync(TimeSpan.FromSeconds(6));
            if (!acquired) return false;
            try
            {
                await PlayerAuthRateGate.WaitAsync();
                try
                {
                    TimeSpan delay = nextPlayerAuthRequestUtc - DateTime.UtcNow;
                    if (delay > TimeSpan.Zero) await Task.Delay(delay);
                    nextPlayerAuthRequestUtc = DateTime.UtcNow.AddMilliseconds(70);
                }
                finally
                {
                    PlayerAuthRateGate.Release();
                }

                string url = "https://player-auth.services.api.unity.com/v1/users/" +
                    Uri.EscapeDataString(playerId);
                using var request = new HttpRequestMessage(HttpMethod.Get, url);
                request.Headers.Add("ProjectId", projectId);
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                using HttpResponseMessage response = await PlayerAuthHttpClient.SendAsync(request);
                if (!response.IsSuccessStatusCode) return false;

                string json = await response.Content.ReadAsStringAsync();
                PlayerAuthUserResponse user = JsonUtility.FromJson<PlayerAuthUserResponse>(json);
                return user != null && !user.disabled &&
                    string.Equals(user.id, playerId, StringComparison.Ordinal);
            }
            finally
            {
                PlayerAuthRequestGate.Release();
            }
        }

        [Serializable] public sealed class ConnectionAuthPayload
        {
            public string playerId;
            public string accessToken;
            public string gameMode;
            public string queueName;
        }
        [Serializable] public sealed class PlayerAuthUserResponse
        {
            public string id;
            public bool disabled;
        }

        private async Task LoadExpectedMatchPlayersAsync(string allocationId)
        {
            if (expectedMatchPlayersLoaded) return;
            MatchmakingResults results = await multiplay.GetPayloadAllocationFromJsonAs<MatchmakingResults>();
            if (results == null || string.IsNullOrWhiteSpace(results.MatchId) ||
                !string.Equals(results.MatchId, allocationId, StringComparison.Ordinal))
                throw new InvalidOperationException("Matchmaker payload MatchId does not match this server allocation.");
            List<Unity.Services.Matchmaker.Models.Player> players = results?.MatchProperties?.Players;
            if (players == null || players.Count == 0 || players.Count > MaximumPlayers)
                throw new InvalidOperationException("Matchmaker allocation payload has no valid expected-player list.");

            expectedPlayerIds.Clear();
            foreach (Unity.Services.Matchmaker.Models.Player player in players)
            {
                if (player == null || string.IsNullOrWhiteSpace(player.Id) ||
                    !expectedPlayerIds.Add(player.Id))
                    throw new InvalidOperationException("Matchmaker payload contains an invalid or duplicate player identity.");
            }
            expectedMatchPlayersLoaded = true;
        }

        private async Task RefreshPlayerAuthSigningKeysAsync()
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(12) };
            string json = await client.GetStringAsync(PlayerAuthJwksUrl);
            JwksDocument document = JsonUtility.FromJson<JwksDocument>(json);
            if (document?.keys == null || document.keys.Length == 0)
                throw new InvalidOperationException("Unity Authentication signing-key response was empty.");

            var refreshed = new Dictionary<string, RSA>(StringComparer.Ordinal);
            foreach (JwkEntry key in document.keys)
            {
                if (key == null || key.kty != "RSA" || key.use != "sig" ||
                    key.alg != "RS256" || string.IsNullOrWhiteSpace(key.kid) ||
                    string.IsNullOrWhiteSpace(key.n) || string.IsNullOrWhiteSpace(key.e))
                    continue;

                RSA rsa = RSA.Create();
                try
                {
                    rsa.ImportParameters(new RSAParameters
                    {
                        Modulus = Base64UrlDecode(key.n),
                        Exponent = Base64UrlDecode(key.e)
                    });
                    refreshed.Add(key.kid, rsa);
                }
                catch
                {
                    rsa.Dispose();
                    throw;
                }
            }

            if (refreshed.Count == 0)
                throw new InvalidOperationException("Unity Authentication did not provide a supported RS256 signing key.");

            foreach (RSA oldKey in signingKeysById.Values) oldKey.Dispose();
            signingKeysById.Clear();
            foreach (var pair in refreshed) signingKeysById.Add(pair.Key, pair.Value);
        }

        private bool TryValidatePlayerToken(string token, string playerId)
        {
            if (signingKeysById.Count == 0 || string.IsNullOrWhiteSpace(token)) return false;

            string[] parts = token.Split('.');
            if (parts.Length != 3) return false;

            JwtHeader header;
            JwtClaims claims;
            byte[] signature;
            try
            {
                header = JsonUtility.FromJson<JwtHeader>(Encoding.UTF8.GetString(Base64UrlDecode(parts[0])));
                claims = JsonUtility.FromJson<JwtClaims>(Encoding.UTF8.GetString(Base64UrlDecode(parts[1])));
                signature = Base64UrlDecode(parts[2]);
            }
            catch { return false; }

            if (header == null || claims == null || header.alg != "RS256" ||
                string.IsNullOrWhiteSpace(header.kid) ||
                !signingKeysById.TryGetValue(header.kid, out RSA signingKey))
                return false;

            bool signatureValid;
            try
            {
                signatureValid = signingKey.VerifyData(
                    Encoding.ASCII.GetBytes(parts[0] + "." + parts[1]),
                    signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            }
            catch { return false; }

            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            // A valid signature alone is not enough: bind this token to the exact
            // Unity Player Authentication issuer and the claimed Player ID. Missing
            // issuer/subject claims fail closed instead of silently skipping checks.
            if (!signatureValid || claims.exp <= 0 || claims.exp <= now ||
                (claims.nbf > 0 && claims.nbf > now + 30) ||
                !string.Equals(claims.iss, PlayerAuthIssuer, StringComparison.Ordinal) ||
                !string.Equals(claims.sub, playerId, StringComparison.Ordinal) ||
                (!string.IsNullOrWhiteSpace(claims.project_id) &&
                 !string.Equals(claims.project_id, Application.cloudProjectId, StringComparison.Ordinal)))
                return false;

            return true;
        }

        private static byte[] Base64UrlDecode(string value)
        {
            string base64 = value.Replace('-', '+').Replace('_', '/');
            switch (base64.Length % 4)
            {
                case 2: base64 += "=="; break;
                case 3: base64 += "="; break;
                case 1: throw new FormatException("Invalid Base64URL length.");
            }
            return Convert.FromBase64String(base64);
        }

        [Serializable] public sealed class JwksDocument { public JwkEntry[] keys; }
        [Serializable] public sealed class JwkEntry
        {
            public string kid;
            public string kty;
            public string alg;
            public string use;
            public string n;
            public string e;
        }
        [Serializable] public sealed class JwtHeader { public string alg; public string kid; }
        [Serializable] public sealed class JwtClaims
        {
            public string iss;
            public string sub;
            public long exp;
            public long nbf;
            public string project_id;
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

        private async Task StartAllocatedServerAsync(ServerConfig config)
        {
            if (serverStarted || serverStartInProgress || networkManager == null)
                return;
            serverStartInProgress = true;
            serverMatchModeSet = false;
            try
            {
                // Matchmaker payload is server-to-server allocation data. Only its player
                // IDs are admitted after their Unity Authentication JWT is verified.
                await LoadExpectedMatchPlayersAsync(config.AllocationId);
                MatchStateManager matchState = FindFirstObjectByType<MatchStateManager>();
                if (matchState == null)
                    throw new InvalidOperationException("MatchStateManager is missing from the dedicated-server gameplay scene.");
                matchState.ConfigureMinimumPlayersForServer(expectedPlayerIds.Count);
                await RefreshPlayerAuthSigningKeysAsync();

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
                Debug.Log($"[Aaravali Dedicated Server] Secure allocation started on port {config.Port}; expected players {expectedPlayerIds.Count}/{MaximumPlayers}.");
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
                serverMatchModeSet = false;
                reservedClientIds.Clear();
                expectedPlayerIds.Clear();
                expectedMatchPlayersLoaded = false;
                admittedPlayerIds.Clear();
                pendingPlayerIds.Clear();
                authenticatedPlayerIdsByClientId.Clear();
                pendingPlayerIdsByClientId.Clear();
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
            foreach (RSA key in signingKeysById.Values) key.Dispose();
            signingKeysById.Clear();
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

