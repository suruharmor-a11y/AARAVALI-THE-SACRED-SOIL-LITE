using System;
using System.Collections.Generic;
using Aaravali.Lite.Network;
using Unity.Netcode;
using UnityEngine;

namespace Aaravali.Lite.Gameplay
{
    public enum MatchPhase : byte { Waiting, Starting, Warmup, InProgress, Finished }

    /// <summary>Server-authoritative match lifecycle, elimination placement and winner tracking.</summary>
    public sealed class MatchStateManager : NetworkBehaviour
    {
        [SerializeField, Min(2)] private int minimumPlayers = 2;
        [SerializeField, Min(1)] private int countdownSeconds = 15;
        [SerializeField, Min(1)] private int warmupSeconds = 30;

        public readonly NetworkVariable<MatchPhase> Phase = new(MatchPhase.Waiting, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<int> AlivePlayers = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<int> Countdown = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<int> WarmupCountdown = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<AaravaliGameMode> GameMode = new(AaravaliGameMode.BattleRoyaleSquad, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<byte> WinnerSquadId = new(byte.MaxValue, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<ulong> WinnerClientId = new(ulong.MaxValue, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private readonly Dictionary<ulong, PlayerHealthArmorSystem> trackedPlayers = new();
        private readonly Dictionary<ulong, Action> eliminationHandlers = new();
        private readonly HashSet<ulong> eliminatedClients = new();
        private float nextTick;
        private int initialAliveTeams;

        /// <summary>Sets the dedicated-server start threshold from the validated Matchmaker allocation roster.</summary>
        public void ConfigureMinimumPlayersForServer(int expectedPlayers)
        {
#if UNITY_SERVER
            if (IsSpawned)
                throw new InvalidOperationException("Match population must be configured before NetworkManager starts.");
            minimumPlayers = Mathf.Clamp(expectedPlayers, 2, SquadAssignmentSystem.MaximumPlayers);
            Debug.Log($"[ARAVALI Match] Dedicated allocation roster requires {minimumPlayers} players before start.");
#endif
        }

        public override void OnNetworkSpawn()
        {
            if (!IsServer) return;
            // Dedicated servers override this from the validated Matchmaker allocation roster
            // before StartServer; Relay smoke tests retain the serialized default of two.
            minimumPlayers = Mathf.Clamp(minimumPlayers, 2, SquadAssignmentSystem.MaximumPlayers);
            countdownSeconds = Mathf.Clamp(countdownSeconds, 3, 120);
            Debug.Log($"[ARAVALI Match] Minimum players before start: {minimumPlayers}/{SquadAssignmentSystem.MaximumPlayers}.");
            Phase.Value = MatchPhase.Waiting;
            AlivePlayers.Value = 0;
            Countdown.Value = 0;
            WinnerClientId.Value = ulong.MaxValue;
            WinnerSquadId.Value = byte.MaxValue;
            GameMode.Value = GameModeRules.SelectedMode;
            warmupSeconds = Mathf.Clamp(warmupSeconds, 5, 60);

            if (NetworkManager.Singleton != null)
            {
                NetworkManager.Singleton.OnClientConnectedCallback += HandleClientConnected;
                NetworkManager.Singleton.OnClientDisconnectCallback += HandleClientDisconnected;
                foreach (ulong clientId in NetworkManager.Singleton.ConnectedClientsIds)
                    TryTrackPlayer(clientId);
            }
        }

        public override void OnNetworkDespawn()
        {
            if (NetworkManager.Singleton != null)
            {
                NetworkManager.Singleton.OnClientConnectedCallback -= HandleClientConnected;
                NetworkManager.Singleton.OnClientDisconnectCallback -= HandleClientDisconnected;
            }
            foreach (var pair in trackedPlayers)
                if (pair.Value != null && eliminationHandlers.TryGetValue(pair.Key, out Action handler))
                    pair.Value.Eliminated -= handler;
            trackedPlayers.Clear();
            eliminationHandlers.Clear();
            eliminatedClients.Clear();
        }

        private void HandleClientConnected(ulong clientId) => TryTrackPlayer(clientId);

        private void HandleClientDisconnected(ulong clientId)
        {
            if (trackedPlayers.TryGetValue(clientId, out PlayerHealthArmorSystem health) &&
                health != null && eliminationHandlers.TryGetValue(clientId, out Action handler))
                health.Eliminated -= handler;
            trackedPlayers.Remove(clientId);
            eliminationHandlers.Remove(clientId);
            eliminatedClients.Remove(clientId);
        }

        private void TryTrackPlayer(ulong clientId)
        {
            if (!IsServer || NetworkManager.Singleton == null ||
                !NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out NetworkClient client) ||
                client.PlayerObject == null) return;

            PlayerHealthArmorSystem health = client.PlayerObject.GetComponent<PlayerHealthArmorSystem>();
            if (health == null || (trackedPlayers.TryGetValue(clientId, out var existing) && existing == health))
                return;

            if (trackedPlayers.TryGetValue(clientId, out existing) && existing != null &&
                eliminationHandlers.TryGetValue(clientId, out Action oldHandler))
                existing.Eliminated -= oldHandler;

            Action handler = () => HandlePlayerEliminated(clientId);
            trackedPlayers[clientId] = health;
            eliminationHandlers[clientId] = handler;
            health.Eliminated += handler;
            if (health.IsEliminated.Value) HandlePlayerEliminated(clientId);
        }

        private void HandlePlayerEliminated(ulong clientId)
        {
            if (!IsServer || NetworkManager.Singleton == null || !eliminatedClients.Add(clientId))
                return;

            int alive = CountAlivePlayers(NetworkManager.Singleton);
            if (NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out NetworkClient eliminated) &&
                eliminated.PlayerObject != null)
            {
                PlayerStateSync state = eliminated.PlayerObject.GetComponent<PlayerStateSync>();
                if (state != null) state.SetPlacement(alive + 1);
            }
            AlivePlayers.Value = alive;
        }

        private void Update()
        {
            if (!IsServer || !IsSpawned || Time.time < nextTick) return;
            nextTick = Time.time + 1f;

            var manager = NetworkManager.Singleton;
            if (manager == null) return;

            foreach (ulong clientId in manager.ConnectedClientsIds)
                if (!trackedPlayers.ContainsKey(clientId)) TryTrackPlayer(clientId);

            int readyPlayers = CountAlivePlayers(manager);
            AlivePlayers.Value = readyPlayers;
            if (Phase.Value == MatchPhase.Waiting)
            {
                if (readyPlayers >= minimumPlayers)
                {
                    Phase.Value = MatchPhase.Starting;
                    Countdown.Value = countdownSeconds;
                }
                return;
            }

            if (Phase.Value == MatchPhase.Starting)
            {
                if (readyPlayers < minimumPlayers)
                {
                    Phase.Value = MatchPhase.Waiting;
                    Countdown.Value = 0;
                }
                else if (Countdown.Value > 0) Countdown.Value--;
                else
                {
                    Phase.Value = MatchPhase.Warmup;
                    WarmupCountdown.Value = warmupSeconds;
                }
                return;
            }

            if (Phase.Value == MatchPhase.Warmup)
            {
                if (readyPlayers < minimumPlayers) { Phase.Value = MatchPhase.Waiting; Countdown.Value = 0; WarmupCountdown.Value = 0; }
                else if (WarmupCountdown.Value > 0) WarmupCountdown.Value--;
                else
                {
                    Phase.Value = MatchPhase.InProgress;
                    initialAliveTeams = CountAliveTeams(manager);
                    var relayRoom = FindFirstObjectByType<RoomRelayManager>();
                    if (relayRoom != null) _ = relayRoom.SetMatchStartedAsync(true);
                }
                return;
            }

            if (Phase.Value != MatchPhase.InProgress) return;

            AlivePlayers.Value = CountAlivePlayers(manager);
            int aliveTeams = CountAliveTeams(manager);
            if (AlivePlayers.Value <= 1 || (initialAliveTeams > 1 && aliveTeams <= 1))
            {
                // A winner is the last surviving team; solo mode naturally has one player per team.
                WinnerClientId.Value = aliveTeams == 1 ? FindLastSurvivor(manager) : ulong.MaxValue;
                WinnerSquadId.Value = WinnerClientId.Value != ulong.MaxValue && manager.ConnectedClients.TryGetValue(WinnerClientId.Value, out NetworkClient winnerClient) && winnerClient.PlayerObject != null && winnerClient.PlayerObject.TryGetComponent(out SquadAssignmentSystem winningSquad) ? winningSquad.SquadId.Value : byte.MaxValue;
                if (WinnerClientId.Value != ulong.MaxValue &&
                    manager.ConnectedClients.TryGetValue(WinnerClientId.Value, out NetworkClient winner) &&
                    winner.PlayerObject != null)
                {
                    PlayerStateSync winnerState = winner.PlayerObject.GetComponent<PlayerStateSync>();
                    if (winnerState != null) winnerState.SetPlacement(1);
                }
                Phase.Value = MatchPhase.Finished;
                var lobby = FindFirstObjectByType<RoomRelayManager>();
                if (lobby != null) _ = lobby.SetMatchStartedAsync(false);
            }
        }

        public void SetGameModeServer(AaravaliGameMode mode)
        {
            if (IsServer && GameModeRules.IsValid((int)mode)) GameMode.Value = mode;
        }

        public void RequestPostMatchScene(string sceneName)
        {
            if (IsSpawned) PostMatchSceneRequestRpc(sceneName);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
        private void PostMatchSceneRequestRpc(string sceneName)
        {
            if (!IsServer || Phase.Value != MatchPhase.Finished || NetworkManager.Singleton == null ||
                NetworkManager.Singleton.SceneManager == null) return;
            if (sceneName != "02_Lobby" && sceneName != "03_BattleRoyale_Aravalli") return;
            if (!Application.CanStreamedLevelBeLoaded(sceneName)) return;
            RoomRelayManager relay = FindFirstObjectByType<RoomRelayManager>();
            if (relay != null) _ = relay.SetMatchStartedAsync(false);
            NetworkManager.Singleton.SceneManager.LoadScene(sceneName, UnityEngine.SceneManagement.LoadSceneMode.Single);
        }

        private static int CountAlivePlayers(NetworkManager manager)
        {
            int alive = 0;
            foreach (var client in manager.ConnectedClientsList)
            {
                var player = client.PlayerObject;
                if (player == null || !player.IsSpawned) continue;
                var health = player.GetComponent<PlayerHealthArmorSystem>();
                if (health != null && !health.IsEliminated.Value) alive++;
            }
            return alive;
        }

        private static int CountAliveTeams(NetworkManager manager)
        {
            var teams = new HashSet<byte>();
            foreach (NetworkClient client in manager.ConnectedClientsList)
            {
                NetworkObject player = client.PlayerObject;
                if (player == null || !player.IsSpawned) continue;
                PlayerHealthArmorSystem health = player.GetComponent<PlayerHealthArmorSystem>();
                SquadAssignmentSystem squad = player.GetComponent<SquadAssignmentSystem>();
                if (health != null && !health.IsEliminated.Value && squad != null && squad.SquadId.Value != SquadAssignmentSystem.Unassigned) teams.Add(squad.SquadId.Value);
            }
            return teams.Count;
        }

        private static ulong FindLastSurvivor(NetworkManager manager)
        {
            foreach (var client in manager.ConnectedClientsList)
            {
                var player = client.PlayerObject;
                if (player == null || !player.IsSpawned) continue;
                var health = player.GetComponent<PlayerHealthArmorSystem>();
                if (health != null && !health.IsEliminated.Value) return client.ClientId;
            }
            return ulong.MaxValue;
        }
    }
}
