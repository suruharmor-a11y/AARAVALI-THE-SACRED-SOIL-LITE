using Unity.Netcode;
using Aaravali.Lite.Network;
using UnityEngine;

namespace Aaravali.Lite.Gameplay
{
    public enum MatchPhase : byte { Waiting, Starting, InProgress, Finished }

    public sealed class MatchStateManager : NetworkBehaviour
    {
        [SerializeField, Min(2)] private int minimumPlayers = 2;
        [SerializeField, Min(1)] private int countdownSeconds = 15;
        public readonly NetworkVariable<MatchPhase> Phase = new(MatchPhase.Waiting, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<int> AlivePlayers = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<int> Countdown = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private float nextTick;

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                Phase.Value = MatchPhase.Waiting;
                AlivePlayers.Value = NetworkManager.Singleton != null ? NetworkManager.Singleton.ConnectedClients.Count : 0;
            }
        }

        private void Update()
        {
            if (!IsServer || !IsSpawned || Time.time < nextTick) return;
            nextTick = Time.time + 1f;

            var manager = NetworkManager.Singleton;
            int connected = manager != null ? manager.ConnectedClients.Count : 0;

            if (Phase.Value == MatchPhase.Waiting)
            {
                AlivePlayers.Value = connected;
                if (connected >= minimumPlayers)
                {
                    Phase.Value = MatchPhase.Starting;
                    Countdown.Value = countdownSeconds;
                }
                return;
            }

            if (Phase.Value == MatchPhase.Starting)
            {
                if (connected < minimumPlayers)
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

            if (Phase.Value == MatchPhase.InProgress)
            {
                AlivePlayers.Value = CountAlivePlayers(manager);
                if (AlivePlayers.Value <= 1) Phase.Value = MatchPhase.Finished;
            }
        }

        private static int CountAlivePlayers(NetworkManager manager)
        {
            if (manager == null) return 0;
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
    }
}