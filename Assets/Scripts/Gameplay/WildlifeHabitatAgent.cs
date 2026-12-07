using Unity.Netcode;
using UnityEngine;

namespace Aaravali.Lite.Gameplay
{
    /// <summary>Lightweight server-driven habitat wildlife that wanders and flees nearby players.</summary>
    [DisallowMultipleComponent]
    public sealed class WildlifeHabitatAgent : NetworkBehaviour
    {
        private const int MaxNearbyColliders = 24;
        [SerializeField] private Vector3 habitatCenter;
        [SerializeField, Min(10f)] private float habitatRadius = 85f;
        [SerializeField, Min(0.1f)] private float wanderSpeed = 2.2f;
        [SerializeField, Min(0.1f)] private float fleeSpeed = 5f;
        [SerializeField, Min(2f)] private float fleeRadius = 18f;

        private readonly Collider[] nearby = new Collider[MaxNearbyColliders];
        private Vector3 destination;
        private Transform cachedNearestPlayer;
        private float nextDecisionTime;
        private float nextPlayerScanTime;
        private bool playerScanSaturated;
        private const float PlayerScanInterval = 0.25f;

        public override void OnNetworkSpawn()
        {
            if (!IsServer) return;
            habitatRadius = Mathf.Clamp(habitatRadius, 10f, 250f);
            wanderSpeed = Mathf.Clamp(wanderSpeed, 0.1f, 12f);
            fleeSpeed = Mathf.Clamp(fleeSpeed, 0.1f, 20f);
            fleeRadius = Mathf.Clamp(fleeRadius, 2f, 50f);
            destination = PickWanderPoint();
            nextDecisionTime = Time.time + 1f;
        }

        private void Update()
        {
            if (!IsServer || !IsSpawned) return;

            if (Time.time >= nextPlayerScanTime)
            {
                cachedNearestPlayer = FindNearestPlayer(out playerScanSaturated);
                nextPlayerScanTime = Time.time + PlayerScanInterval;
            }
            if (cachedNearestPlayer == null || !cachedNearestPlayer.gameObject.activeInHierarchy)
                cachedNearestPlayer = null;

            // If the non-alloc query is full and found no player, its result is
            // incomplete. Pause wandering until a complete scan avoids moving
            // wildlife toward a player hidden beyond the truncated collider list.
            if (playerScanSaturated && cachedNearestPlayer == null) return;

            Transform nearestPlayer = cachedNearestPlayer;
            bool fleeing = nearestPlayer != null;
            if (Time.time >= nextDecisionTime || Vector3.Distance(transform.position, destination) < 2f)
            {
                if (fleeing)
                {
                    Vector3 away = transform.position - nearestPlayer.position;
                    away.y = 0f;
                    if (away.sqrMagnitude < 0.01f) away = Random.insideUnitSphere;
                    destination = ClampToHabitat(transform.position + away.normalized * 28f);
                }
                else destination = PickWanderPoint();
                nextDecisionTime = Time.time + (fleeing ? 0.65f : Random.Range(2.5f, 5f));
            }

            Vector3 direction = destination - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.04f)
                transform.rotation = Quaternion.Slerp(transform.rotation,
                    Quaternion.LookRotation(direction.normalized), Time.deltaTime * 3f);

            Vector3 next = Vector3.MoveTowards(transform.position, destination,
                (fleeing ? fleeSpeed : wanderSpeed) * Time.deltaTime);
            Terrain terrain = Terrain.activeTerrain;
            if (terrain != null)
                next.y = terrain.SampleHeight(next) + terrain.transform.position.y + 0.9f;
            transform.position = next;
        }

        private Transform FindNearestPlayer(out bool saturated)
        {
            int count = Physics.OverlapSphereNonAlloc(transform.position, fleeRadius, nearby,
                ~0, QueryTriggerInteraction.Ignore);
            saturated = count >= nearby.Length;
            Transform nearest = null;
            float nearestDistance = fleeRadius * fleeRadius;
            for (int i = 0; i < count; i++)
            {
                Collider hit = nearby[i];
                if (hit == null) continue;
                NetworkObject player = hit.GetComponentInParent<NetworkObject>();
                if (player == null || !player.IsPlayerObject || !player.IsSpawned) continue;
                PlayerHealthArmorSystem health = player.GetComponent<PlayerHealthArmorSystem>();
                if (health == null || health.IsEliminated.Value) continue;
                float distance = (player.transform.position - transform.position).sqrMagnitude;
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearest = player.transform;
                }
            }
            return nearest;
        }

        private Vector3 PickWanderPoint()
        {
            Vector2 offset = Random.insideUnitCircle * habitatRadius;
            return ClampToHabitat(habitatCenter + new Vector3(offset.x, 0f, offset.y));
        }

        private Vector3 ClampToHabitat(Vector3 point)
        {
            Vector3 offset = point - habitatCenter;
            offset.y = 0f;
            if (offset.magnitude > habitatRadius) offset = offset.normalized * habitatRadius;
            return new Vector3(habitatCenter.x + offset.x, transform.position.y,
                habitatCenter.z + offset.z);
        }
    }
}
