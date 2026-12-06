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

        public void RegisterKill()
        {
            if (IsServer) Kills.Value = Mathf.Max(0, Kills.Value + 1);
        }

        public void SetPlacement(int placement)
        {
            if (IsServer) Placement.Value = Mathf.Max(0, placement);
        }

        public void SetAlive(bool alive)
        {
            if (IsServer) IsAlive.Value = alive;
        }

        public void SetTeam(int teamId)
        {
            if (IsServer) TeamId.Value = Mathf.Max(0, teamId);
        }
    }
}