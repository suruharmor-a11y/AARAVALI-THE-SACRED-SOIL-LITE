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
        private float elapsed;
        private float nextDamageTick;

        public override void OnNetworkSpawn()
        {
            if (IsServer) Radius.Value = initialRadius;
        }

        private void Update()
        {
            if (!IsServer || !IsSpawned) return;

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / shrinkDuration);
            Radius.Value = Mathf.Lerp(initialRadius, finalRadius, t);

            if (Time.time < nextDamageTick) return;
            nextDamageTick = Time.time + damageTickSeconds;
            ApplyZoneDamageToPlayers();
        }

        private void ApplyZoneDamageToPlayers()
        {
            var manager = NetworkManager.Singleton;
            if (manager == null) return;

            int damage = Mathf.CeilToInt(damagePerSecond * damageTickSeconds);
            if (damage <= 0) return;

            foreach (var client in manager.ConnectedClientsList)
            {
                var playerObject = client.PlayerObject;
                if (playerObject == null || !playerObject.IsSpawned) continue;

                float distance = Vector3.Distance(transform.position, playerObject.transform.position);
                if (distance <= Radius.Value) continue;

                var health = playerObject.GetComponent<PlayerHealthArmorSystem>();
                if (health != null) health.ApplyDamageServer(damage);
            }
        }
    }
}