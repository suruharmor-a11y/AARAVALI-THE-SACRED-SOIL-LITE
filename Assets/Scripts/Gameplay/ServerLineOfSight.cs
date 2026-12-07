using UnityEngine;

namespace Aaravali.Lite.Gameplay
{
    /// <summary>
    /// Server-side line-of-sight check that ignores colliders belonging to the requesting
    /// player, then validates the nearest remaining hit. A bounded NonAlloc buffer avoids
    /// per-interaction garbage while failing closed if the buffer is saturated.
    /// </summary>
    public static class ServerLineOfSight
    {
        private static readonly RaycastHit[] Hits = new RaycastHit[64];

        public static bool HasClearPath(Transform observer, Vector3 origin, Vector3 targetPosition, Transform target)
        {
            if (observer == null || target == null) return false;

            Vector3 delta = targetPosition - origin;
            float distance = delta.magnitude;
            if (distance <= 0.01f) return true;

            int hitCount = Physics.RaycastNonAlloc(origin, delta / distance, Hits, distance,
                ~0, QueryTriggerInteraction.Ignore);
            if (hitCount >= Hits.Length) return false;

            float nearestDistance = float.PositiveInfinity;
            Transform nearestTransform = null;
            for (int i = 0; i < hitCount; i++)
            {
                Collider collider = Hits[i].collider;
                if (collider == null) continue;

                Transform hitTransform = collider.transform;
                if (hitTransform == observer || hitTransform.IsChildOf(observer)) continue;
                if (Hits[i].distance >= nearestDistance) continue;

                nearestDistance = Hits[i].distance;
                nearestTransform = hitTransform;
            }

            return nearestTransform == null ||
                nearestTransform == target || nearestTransform.IsChildOf(target);
        }
    }
}
