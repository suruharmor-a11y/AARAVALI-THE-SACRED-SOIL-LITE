using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace Aaravali.Lite.Gameplay
{
    /// <summary>Server-authoritative stationary-center safe zone with bandwidth-throttled radius replication.</summary>
    public sealed class BattleRoyaleZoneController : NetworkBehaviour
    {
        [SerializeField, Min(1f)] private float initialRadius = 250f;
        [SerializeField, Min(1f)] private float finalRadius = 15f;
        [SerializeField, Min(1f)] private float shrinkDuration = 600f;
        [SerializeField, Min(0f)] private float maximumCenterShift = 90f;
        [SerializeField, Min(0f)] private float damagePerSecond = 5f;
        [SerializeField, Min(0.1f)] private float damageTickSeconds = 1f;
        [SerializeField, Min(0.05f)] private float radiusReplicationInterval = 0.25f;

        public readonly NetworkVariable<float> Radius = new(250f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        public readonly NetworkVariable<Vector3> Center = new(Vector3.zero,
            NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly Dictionary<ulong, float> fractionalDamage = new();
        private float elapsed;
        private float nextDamageTick;
        private float nextRadiusSync;
        private bool matchHasStarted;
        private MatchStateManager matchState;
        private float nextMatchLookupTime;
        private Vector3 initialCenter;
        private Vector3 targetCenter;

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                initialRadius = Mathf.Clamp(initialRadius, 20f, 1000f);
                finalRadius = Mathf.Clamp(finalRadius, 1f, initialRadius);
                shrinkDuration = Mathf.Clamp(shrinkDuration, 30f, 3600f);
                maximumCenterShift = Mathf.Clamp(maximumCenterShift, 0f, 250f);
                damagePerSecond = Mathf.Clamp(damagePerSecond, 0f, 100f);
                damageTickSeconds = Mathf.Clamp(damageTickSeconds, 0.1f, 5f);
                radiusReplicationInterval = Mathf.Clamp(radiusReplicationInterval, 0.05f, 2f);
                Radius.Value = initialRadius;
                initialCenter = transform.position;
                targetCenter = initialCenter;
                Center.Value = initialCenter;
                elapsed = 0f;
                nextDamageTick = Time.time;
                nextRadiusSync = Time.time;
                fractionalDamage.Clear();
                matchHasStarted = false;
                matchState = FindFirstObjectByType<MatchStateManager>();
            }
        }

        public override void OnNetworkDespawn() => fractionalDamage.Clear();

        private void Update()
        {
            if (!IsServer || !IsSpawned) return;

            if (matchState == null && Time.time >= nextMatchLookupTime)
            {
                matchState = FindFirstObjectByType<MatchStateManager>();
                nextMatchLookupTime = Time.time + 1f;
            }
            if (matchState == null || matchState.Phase.Value != MatchPhase.InProgress) return;

            if (!matchHasStarted)
            {
                matchHasStarted = true;
                elapsed = 0f;
                Radius.Value = initialRadius;
                initialCenter = transform.position;
                Vector2 shift = Random.insideUnitCircle * maximumCenterShift;
                targetCenter = initialCenter + new Vector3(shift.x, 0f, shift.y);
                Center.Value = initialCenter;
                nextDamageTick = Time.time;
                nextRadiusSync = Time.time;
                fractionalDamage.Clear();
            }

            elapsed += Time.deltaTime;
            if (Time.time >= nextRadiusSync)
            {
                float t = Mathf.Clamp01(elapsed / Mathf.Max(1f, shrinkDuration));
                Radius.Value = Mathf.Lerp(initialRadius, finalRadius, t);
                Center.Value = Vector3.Lerp(initialCenter, targetCenter, t);
                nextRadiusSync = Time.time + Mathf.Max(0.05f, radiusReplicationInterval);
            }

            if (Time.time < nextDamageTick) return;
            float tick = Mathf.Max(0.1f, damageTickSeconds);
            nextDamageTick = Time.time + tick;
            ApplyZoneDamageToPlayers(tick);
        }

        private void ApplyZoneDamageToPlayers(float tickSeconds)
        {
            var manager = NetworkManager.Singleton;
            if (manager == null) return;

            Vector3 center = Center.Value;
            foreach (var client in manager.ConnectedClientsList)
            {
                var playerObject = client.PlayerObject;
                if (playerObject == null || !playerObject.IsSpawned) continue;

                PlayerHealthArmorSystem health = playerObject.GetComponent<PlayerHealthArmorSystem>();
                if (health == null || health.IsEliminated.Value)
                {
                    fractionalDamage.Remove(client.ClientId);
                    continue;
                }

                Vector3 position = playerObject.transform.position;
                float distance = Vector2.Distance(new Vector2(center.x, center.z),
                    new Vector2(position.x, position.z));
                if (distance <= Radius.Value)
                {
                    fractionalDamage.Remove(client.ClientId);
                    continue;
                }

                if (damagePerSecond <= 0f) continue;
                fractionalDamage.TryGetValue(client.ClientId, out float carry);
                carry += damagePerSecond * tickSeconds;
                int damage = Mathf.FloorToInt(carry);
                fractionalDamage[client.ClientId] = carry - damage;

                if (damage > 0) health.ApplyDamageServer(damage);
            }
        }
    }
}
