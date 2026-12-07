using System;
using System.Collections.Generic;
using Aaravali.Lite.Network;
using Unity.Netcode;
using UnityEngine;

namespace Aaravali.Lite.Gameplay
{
    public enum MatchPhase : byte { Waiting, Starting, InProgress, Finished }

    /// <summary>Server-authoritative match lifecycle, elimination placement and winner tracking.</summary>
    public sealed class MatchStateManager : NetworkBehaviour
    {
        [SerializeField, Min(2)] private int minimumPlayers = 2;
        [SerializeField, Min(1)] private int countdownSeconds = 15;

        public readonly NetworkVariable<MatchPhase> Phase = new(MatchPhase.Waiting, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<int> AlivePlayers = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<int> Countdown = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<ulong> WinnerClientId = new(ulong.MaxValue, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        private readonly Dictionary<ulong, PlayerHealthArmorSystem> trackedPlayers = new();
        private readonly Dictionary<ulong, Action> eliminationHandlers = new();
        private readonly HashSet<ulong> eliminatedClients = new();
        private float nextTick;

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
#if UNITY_SERVER
            // Keep two-client smoke tests easy to run, but let the deployed fleet wait
            // for the configured Battle Royale population before starting the countdown.
            string configuredMinimumPlayers = Environment.GetEnvironmentVariable("ARAVALI_MINIMUM_PLAYERS");
            if (!string.IsNullOrWhiteSpace(configuredMinimumPlayers) &&
                int.TryParse(configuredMinimumPlayers, out int serverMinimumPlayers))
                minimumPlayers = serverMinimumPlayers;
#endif
            minimumPlayers = Mathf.Clamp(minimumPlayers, 2, SquadAssignmentSystem.MaximumPlayers);
            countdownSeconds = Mathf.Clamp(countdownSeconds, 3, 120);
            Debug.Log($"[ARAVALI Match] Minimum players before start: {minimumPlayers}/{SquadAssignmentSystem.MaximumPlayers}.");
            Phase.Value = MatchPhase.Waiting;
            AlivePlayers.Value = 0;
            Countdown.Value = 0;
            WinnerClientId.Value = ulong.MaxValue;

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
                    Phase.Value = MatchPhase.InProgress;
                    var relayRoom = FindFirstObjectByType<RoomRelayManager>();
                    if (relayRoom != null) _ = relayRoom.SetMatchStartedAsync(true);
                }
                return;
            }

            if (Phase.Value != MatchPhase.InProgress) return;

            AlivePlayers.Value = CountAlivePlayers(manager);
            if (AlivePlayers.Value <= 1)
            {
                // Zero survivors is a draw/empty server, never award a phantom winner.
                WinnerClientId.Value = AlivePlayers.Value == 1
                    ? FindLastSurvivor(manager) : ulong.MaxValue;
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
