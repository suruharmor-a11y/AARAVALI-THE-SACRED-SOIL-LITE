using Unity.Netcode;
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
            if (IsServer) { Phase.Value = MatchPhase.Waiting; AlivePlayers.Value = NetworkManager.Singleton.ConnectedClients.Count; }
        }

        private void Update()
        {
            if (!IsServer || !IsSpawned || Time.time < nextTick) return;
            nextTick = Time.time + 1f;
            int connected = NetworkManager.Singleton != null ? NetworkManager.Singleton.ConnectedClients.Count : 0;
            if (Phase.Value == MatchPhase.Waiting)
            {
                AlivePlayers.Value = connected;
                if (connected >= minimumPlayers) { Phase.Value = MatchPhase.Starting; Countdown.Value = countdownSeconds; }
            }
            else if (Phase.Value == MatchPhase.Starting)
            {
                if (connected < minimumPlayers) { Phase.Value = MatchPhase.Waiting; Countdown.Value = 0; }
                else if (Countdown.Value > 0) Countdown.Value--;
                else Phase.Value = MatchPhase.InProgress;
            }
            else if (Phase.Value == MatchPhase.InProgress && AlivePlayers.Value <= 1)
                Phase.Value = MatchPhase.Finished;
        }

        public void SetAlivePlayerCountServer(int count)
        {
            if (IsServer && Phase.Value == MatchPhase.InProgress) AlivePlayers.Value = Mathf.Max(0, count);
        }
    }
}