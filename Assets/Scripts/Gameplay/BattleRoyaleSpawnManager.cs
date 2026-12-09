using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using Aaravali.Lite.Network;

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
        // A connection callback and the initial ConnectedClientsIds scan can overlap.
        // Reserve the client before starting a coroutine so one player cannot be placed twice.
        private readonly HashSet<ulong> pendingClients = new HashSet<ulong>();
        private int nextSpawnIndex;

        public override void OnNetworkSpawn()
        {
            if (!IsServer || NetworkManager.Singleton == null) return;

            NetworkManager.Singleton.OnClientConnectedCallback += HandleClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback += HandleClientDisconnected;

            foreach (ulong clientId in NetworkManager.Singleton.ConnectedClientsIds)
                QueuePlayerPlacement(clientId);
        }

        public override void OnNetworkDespawn()
        {
            if (NetworkManager.Singleton != null)
            {
                NetworkManager.Singleton.OnClientConnectedCallback -= HandleClientConnected;
                NetworkManager.Singleton.OnClientDisconnectCallback -= HandleClientDisconnected;
            }
            assignedClients.Clear();
            pendingClients.Clear();
        }

        private void HandleClientConnected(ulong clientId)
        {
            if (IsServer) QueuePlayerPlacement(clientId);
        }

        private void QueuePlayerPlacement(ulong clientId)
        {
            if (!IsServer || assignedClients.Contains(clientId) || !pendingClients.Add(clientId)) return;
            StartCoroutine(PlaceWhenPlayerExists(clientId));
        }

        private void HandleClientDisconnected(ulong clientId)
        {
            assignedClients.Remove(clientId);
            pendingClients.Remove(clientId);
        }

        private IEnumerator PlaceWhenPlayerExists(ulong clientId)
        {
            // Netcode may invoke the connection callback before the player prefab is spawned.
            // QueuePlayerPlacement owns the pending reservation until success or timeout.
            for (int attempt = 0; attempt < 120; attempt++)
            {
                if (!IsSpawned || NetworkManager.Singleton == null)
                {
                    pendingClients.Remove(clientId);
                    yield break;
                }

                if (NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out NetworkClient client) &&
                    client.PlayerObject != null && client.PlayerObject.IsSpawned)
                {
                    // Mark assigned before placement to make re-entrant callbacks harmless.
                    assignedClients.Add(clientId);
                    pendingClients.Remove(clientId);
                    PlacePlayer(client.PlayerObject);
                    yield break;
                }

                yield return null;
            }

            pendingClients.Remove(clientId);
            Debug.LogWarning($"Aaravali: player object for client {clientId} was not available for spawn placement.");
        }

        private void PlacePlayer(NetworkObject player)
        {
            if (!IsServer || player == null) return;

            if (spawnPoints != null && spawnPoints.Length > 0)
            {
                // Keep the four members of each assigned squad together at one of 15 fair spawn clusters.
                int index = -1;
                bool isTdmArena = FindFirstObjectByType<ArenaTdmMatchController>() != null;
                int teamSize = isTdmArena ? 4 : GameModeRules.TeamSize(GameModeRules.SelectedMode);
                int teamCount = isTdmArena ? 2 : GameModeRules.MaximumTeams(GameModeRules.SelectedMode);
                SquadAssignmentSystem squad = player.GetComponent<SquadAssignmentSystem>();
                if (squad != null && squad.SquadId.Value < teamCount &&
                    squad.SquadMemberIndex.Value < teamSize)
                    index = squad.SquadId.Value * teamSize + squad.SquadMemberIndex.Value;
                if (index < 0 || index >= spawnPoints.Length)
                    index = nextSpawnIndex++ % spawnPoints.Length;
                Transform point = spawnPoints[index];
                if (point != null)
                {
                    player.transform.SetPositionAndRotation(point.position, point.rotation);
                    return;
                }

                Debug.LogWarning($"Aaravali: spawn point {index} is unassigned; using the safe fallback spawn.");
            }

            // Keep malformed or partially assigned spawn arrays playable instead of leaving
            // a player at world origin. Guard LookRotation against a zero-length direction.
            Vector2 offset = Random.insideUnitCircle * Mathf.Clamp(fallbackRadius, 0f, 500f);
            Vector3 position = fallbackCenter + new Vector3(offset.x, 0f, offset.y);
            Vector3 towardCenter = fallbackCenter - position;
            towardCenter.y = 0f;
            Quaternion rotation = towardCenter.sqrMagnitude > 0.001f
                ? Quaternion.LookRotation(towardCenter.normalized, Vector3.up)
                : Quaternion.identity;
            player.transform.SetPositionAndRotation(position, rotation);
        }
    }
}
