using Unity.Netcode;
using UnityEngine;

namespace Aaravali.Lite.Gameplay
{
    [RequireComponent(typeof(SphereCollider))]
    public sealed class BattleRoyaleZoneController : NetworkBehaviour
    {
        [SerializeField, Min(1f)] private float initialRadius = 250f;
        [SerializeField, Min(1f)] private float finalRadius = 15f;
        [SerializeField, Min(1f)] private float shrinkDuration = 600f;
        [SerializeField, Min(0f)] private float damagePerSecond = 5f;
        public readonly NetworkVariable<float> Radius = new(250f, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private SphereCollider zone;
        private float elapsed;

        private void Awake()
        {
            zone = GetComponent<SphereCollider>();
            zone.isTrigger = true;
        }

        public override void OnNetworkSpawn()
        {
            if (IsServer) Radius.Value = initialRadius;
            Radius.OnValueChanged += OnRadiusChanged;
            ApplyRadius(Radius.Value);
        }

        public override void OnNetworkDespawn() => Radius.OnValueChanged -= OnRadiusChanged;

        private void Update()
        {
            if (!IsServer || !IsSpawned) return;
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / shrinkDuration);
            Radius.Value = Mathf.Lerp(initialRadius, finalRadius, t);
        }

        private void OnTriggerStay(Collider other)
        {
            if (!IsServer || !other.CompareTag("Player")) return;
            var health = other.GetComponentInParent<PlayerHealthArmorSystem>();
            if (health == null || !health.IsSpawned) return;
            if (Vector3.Distance(transform.position, other.bounds.center) > Radius.Value)
                health.ApplyDamageServer(Mathf.CeilToInt(damagePerSecond * Time.fixedDeltaTime));
        }

        private void OnRadiusChanged(float oldValue, float newValue) => ApplyRadius(newValue);
        private void ApplyRadius(float value) { if (zone != null) zone.radius = Mathf.Max(0.1f, value); }
    }
}