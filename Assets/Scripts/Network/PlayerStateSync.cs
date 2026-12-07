using Unity.Netcode;
using UnityEngine;

namespace Aaravali.Lite.Network
{
    public sealed class PlayerStateSync : NetworkBehaviour
    {
        public readonly NetworkVariable<int> Kills = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<int> Placement = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<bool> IsAlive = new(true, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<int> TeamId = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<int> StewardshipScore = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<int> DamageDealt = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<int> Assists = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<int> SurvivalSeconds = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<int> PlayerLevel = new(1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<int> Experience = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private double spawnedAt;

        public override void OnNetworkSpawn()
        {
            if (!IsServer) return;
            spawnedAt = NetworkManager.ServerTime.Time;
            Kills.Value = 0;
            DamageDealt.Value = 0;
            Assists.Value = 0;
            SurvivalSeconds.Value = 0;
            StewardshipScore.Value = 0;
        }

        private void Update()
        {
            if (IsServer && IsSpawned && IsAlive.Value)
                SurvivalSeconds.Value = Mathf.Max(0, (int)(NetworkManager.ServerTime.Time - spawnedAt));
        }

        public void RegisterKill()
        {
            if (IsServer) { Kills.Value = Mathf.Clamp(Kills.Value + 1, 0, SquadAssignmentSystem.MaximumPlayers - 1); AddExperienceServer(150); }
        }
        public void RecordDamageServer(int amount)
        {
            if (IsServer && amount > 0) DamageDealt.Value = Mathf.Clamp(DamageDealt.Value + amount, 0, 1000000);
        }
        public void RegisterAssistServer()
        {
            if (IsServer) { Assists.Value = Mathf.Clamp(Assists.Value + 1, 0, SquadAssignmentSystem.MaximumPlayers); AddExperienceServer(50); }
        }
        public void SetPlacement(int placement)
        {
            if (IsServer) Placement.Value = Mathf.Clamp(placement, 0, SquadAssignmentSystem.MaximumPlayers);
        }
        public void SetAlive(bool alive) { if (IsServer) IsAlive.Value = alive; }
        public void AwardStewardshipServer(int points)
        {
            if (IsServer && points > 0)
            {
                StewardshipScore.Value = Mathf.Clamp(StewardshipScore.Value + points, 0, 1000000);
                AddExperienceServer(points * 2);
            }
        }
        public void SetTeam(int teamId)
        {
            if (IsServer) TeamId.Value = Mathf.Clamp(teamId, 0, SquadAssignmentSystem.MaximumPlayers);
        }
        private void AddExperienceServer(int amount)
        {
            if (!IsServer || amount <= 0) return;
            Experience.Value = Mathf.Clamp(Experience.Value + amount, 0, 100000000);
            while (PlayerLevel.Value < 100 && Experience.Value >= PlayerLevel.Value * 1000)
                PlayerLevel.Value++;
        }
    }
}