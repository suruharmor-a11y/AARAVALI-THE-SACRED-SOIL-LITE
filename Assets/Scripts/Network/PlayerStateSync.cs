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

        public void RegisterKill()
        {
            if (IsServer) Kills.Value = Mathf.Clamp(Kills.Value + 1, 0, SquadAssignmentSystem.MaximumPlayers - 1);
        }

        public void SetPlacement(int placement)
        {
            if (IsServer) Placement.Value = Mathf.Clamp(placement, 0, SquadAssignmentSystem.MaximumPlayers);
        }

        public void SetAlive(bool alive)
        {
            if (IsServer) IsAlive.Value = alive;
        }

        public void AwardStewardshipServer(int points)\n        {\n            if (IsServer && points > 0) StewardshipScore.Value = Mathf.Clamp(StewardshipScore.Value + points, 0, 1000000);\n        }\n\n        public void SetTeam(int teamId)
        {
            if (IsServer) TeamId.Value = Mathf.Clamp(teamId, 0, SquadAssignmentSystem.SquadCount);
        }
    }
}