using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace Aaravali.Lite.Gameplay
{
    public sealed class BattleRoyaleZoneController : NetworkBehaviour
    {
        [SerializeField, Min(1f)] private float initialRadius = 250f;
        [SerializeField, Min(1f)] private float finalRadius = 15f;
        [SerializeField, Min(1f)] private float shrinkDuration = 600f;
        [SerializeField, Min(0f)] private float damagePerSecond = 5f;
        [SerializeField, Min(0.1f)] private float damageTickSeconds = 1f;

        public readonly NetworkVariable<float> Radius = new(250f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly Dictionary<ulong, float> fractionalDamage = new Dictionary<ulong, float>();
        private float elapsed;
        private float nextDamageTick;

        public override void OnNetworkSpawn()
        {
            if (IsServer)
            {
                Radius.Value = initialRadius;
                elapsed = 0f;
                nextDamageTick = Time.time;
                fractionalDamage.Clear();
            }
        }

        public override void OnNetworkDespawn()
        {
            fractionalDamage.Clear();
        }

        private void Update()
        {
            if (!IsServer || !IsSpawned) return;

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(1f, shrinkDuration));
            Radius.Value = Mathf.Lerp(initialRadius, finalRadius, t);

            if (Time.time < nextDamageTick) return;
            float tick = Mathf.Max(0.1f, damageTickSeconds);
            nextDamageTick = Time.time + tick;
            ApplyZoneDamageToPlayers(tick);
        }

        private void ApplyZoneDamageToPlayers(float tickSeconds)
        {
            var manager = NetworkManager.Singleton;
            if (manager == null) return;

            foreach (var client in manager.ConnectedClientsList)
            {
                var playerObject = client.PlayerObject;
                if (playerObject == null || !playerObject.IsSpawned) continue;

                float distance = Vector3.Distance(transform.position, playerObject.transform.position);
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

                if (damage <= 0) continue;
                var health = playerObject.GetComponent<PlayerHealthArmorSystem>();
                if (health != null) health.ApplyDamageServer(damage);
            }
        }
    }
}
