using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using Aaravali.Lite.Gameplay;

namespace Aaravali.Lite.Network
{
    /// <summary>Server assigns each player to one of 15 four-player squads.</summary>
    [DisallowMultipleComponent]
    public sealed class SquadAssignmentSystem : NetworkBehaviour
    {
        public const int SquadCount = 15;
        public const int PlayersPerSquad = 4;
        public const int MaximumPlayers = SquadCount * PlayersPerSquad;
        public const byte Unassigned = byte.MaxValue;

        public readonly NetworkVariable<byte> SquadId = new(
            Unassigned, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<byte> SquadMemberIndex = new(
            Unassigned, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public override void OnNetworkSpawn()
        {
            if (IsServer) AssignUnassignedPlayers();
        }

        private void AssignUnassignedPlayers()
        {
            NetworkManager manager = NetworkManager.Singleton;
            if (!IsServer || manager == null) return;

            AaravaliGameMode mode = GameModeRules.SelectedMode;
            bool isTdmArena = Object.FindFirstObjectByType<ArenaTdmMatchController>() != null;
            int teamSize = isTdmArena ? 4 : GameModeRules.TeamSize(mode);
            int teamCount = isTdmArena ? 2 : GameModeRules.MaximumTeams(mode);
            var counts = new int[teamCount];
            var rejectedClients = new List<ulong>();
            foreach (NetworkClient client in manager.ConnectedClientsList)
            {
                SquadAssignmentSystem assignment = client.PlayerObject != null
                    ? client.PlayerObject.GetComponent<SquadAssignmentSystem>() : null;
                if (assignment != null && assignment.SquadId.Value < teamCount)
                    counts[assignment.SquadId.Value]++;
            }

            foreach (NetworkClient client in manager.ConnectedClientsList)
            {
                if (client.PlayerObject == null) continue;
                SquadAssignmentSystem assignment = client.PlayerObject.GetComponent<SquadAssignmentSystem>();
                if (assignment == null || assignment.SquadId.Value != Unassigned) continue;

                int squad = -1;
                for (int i = 0; i < SquadCount; i++)
                {
                    if (counts[i] < teamSize) { squad = i; break; }
                }
                if (squad < 0)
                {
                    Debug.LogWarning("ARAVALI match is full (" + MaximumPlayers + " players). Rejecting client " + client.ClientId + ".");
                    rejectedClients.Add(client.ClientId);
                    continue;
                }

                assignment.SquadId.Value = (byte)squad;
                assignment.SquadMemberIndex.Value = (byte)counts[squad];
                PlayerStateSync playerState = assignment.GetComponent<PlayerStateSync>();
                if (playerState != null) playerState.SetTeam(squad + 1);
                counts[squad]++;
            }

            // Disconnect only after enumeration so the connected-client collection stays stable.
            foreach (ulong rejectedClient in rejectedClients)
                manager.DisconnectClient(rejectedClient);
        }
    }
}
