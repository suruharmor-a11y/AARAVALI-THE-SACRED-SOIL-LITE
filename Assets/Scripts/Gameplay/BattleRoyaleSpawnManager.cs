using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace Aaravali.Lite.Gameplay
{
    /// <summary>
    /// Assigns connected players to configured Battle Royale spawn transforms.
    /// Place this component on a server-owned scene NetworkObject and assign spawnPoints.
    /// Player prefabs should use NetworkTransform for replicated server placement.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BattleRoyaleSpawnManager : NetworkBehaviour
    {
        [SerializeField] private Transform[] spawnPoints;
        [SerializeField, Min(0f)] private float fallbackRadius = 35f;
        [SerializeField] private Vector3 fallbackCenter = Vector3.zero;

        private readonly HashSet<ulong> assignedClients = new HashSet<ulong>();
        private int nextSpawnIndex;

        public override void OnNetworkSpawn()
        {
            if (!IsServer || NetworkManager.Singleton == null) return;

            NetworkManager.Singleton.OnClientConnectedCallback += HandleClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback += HandleClientDisconnected;

            foreach (ulong clientId in NetworkManager.Singleton.ConnectedClientsIds)
                StartCoroutine(PlaceWhenPlayerExists(clientId));
        }

        public override void OnNetworkDespawn()
        {
            if (NetworkManager.Singleton != null)
            {
                NetworkManager.Singleton.OnClientConnectedCallback -= HandleClientConnected;
                NetworkManager.Singleton.OnClientDisconnectCallback -= HandleClientDisconnected;
            }
            assignedClients.Clear();
        }

        private void HandleClientConnected(ulong clientId)
        {
            if (IsServer) StartCoroutine(PlaceWhenPlayerExists(clientId));
        }

        private void HandleClientDisconnected(ulong clientId)
        {
            assignedClients.Remove(clientId);
        }

        private IEnumerator PlaceWhenPlayerExists(ulong clientId)
        {
            if (assignedClients.Contains(clientId)) yield break;

            // Netcode may invoke the connection callback before the player prefab is spawned.
            for (int attempt = 0; attempt < 120; attempt++)
            {
                if (!IsSpawned || NetworkManager.Singleton == null) yield break;

                if (NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out NetworkClient client) &&
                    client.PlayerObject != null && client.PlayerObject.IsSpawned)
                {
                    PlacePlayer(client.PlayerObject);
                    assignedClients.Add(clientId);
                    yield break;
                }

                yield return null;
            }

            Debug.LogWarning($"Aaravali: player object for client {clientId} was not available for spawn placement.");
        }

        private void PlacePlayer(NetworkObject player)
        {
            if (!IsServer || player == null) return;

            if (spawnPoints != null && spawnPoints.Length > 0)
            {
                // Keep the four members of each assigned squad together at one of 15 fair spawn clusters.
                int index = -1;
                SquadAssignmentSystem squad = player.GetComponent<SquadAssignmentSystem>();
                if (squad != null && squad.SquadId.Value < SquadAssignmentSystem.SquadCount &&
                    squad.SquadMemberIndex.Value < SquadAssignmentSystem.PlayersPerSquad)
                    index = squad.SquadId.Value * SquadAssignmentSystem.PlayersPerSquad +
                        squad.SquadMemberIndex.Value;
                if (index < 0 || index >= spawnPoints.Length)
                    index = nextSpawnIndex++ % spawnPoints.Length;
                Transform point = spawnPoints[index];
                if (point == null) return;
                player.transform.SetPositionAndRotation(point.position, point.rotation);
                return;
            }

            Vector2 offset = Random.insideUnitCircle * fallbackRadius;
            Vector3 position = fallbackCenter + new Vector3(offset.x, 0f, offset.y);
            player.transform.SetPositionAndRotation(position, Quaternion.LookRotation(
                new Vector3(fallbackCenter.x - position.x, 0f, fallbackCenter.z - position.z),
                Vector3.up));
        }
    }
}
