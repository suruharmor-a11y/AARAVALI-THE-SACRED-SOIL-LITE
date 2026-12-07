using System.Collections.Generic;
using UnityEngine;

namespace Aaravali.Lite.Gameplay
{
    /// <summary>Small deterministic policy helpers used only by authoritative server gameplay.</summary>
    public static class ServerAntiCheatPolicy
    {
        public static bool IsMovementWithinBudget(Vector3 previous, Vector3 current, float maxSpeed,
            float tolerance, float deltaSeconds)
        {
            if (!IsFinite(previous) || !IsFinite(current) || float.IsNaN(maxSpeed) ||
                float.IsInfinity(maxSpeed) || float.IsNaN(deltaSeconds) || float.IsInfinity(deltaSeconds))
                return false;
            float budget = Mathf.Max(0f, maxSpeed) * Mathf.Clamp(deltaSeconds, 0f, 0.25f) +
                           Mathf.Clamp(tolerance, 0f, 5f);
            Vector3 planar = current - previous;
            planar.y = 0f;
            return planar.sqrMagnitude <= budget * budget;
        }

        public static bool IsPickupInRange(Vector3 player, Vector3 pickup, float range = 4f)
        {
            if (!IsFinite(player) || !IsFinite(pickup) || range <= 0f) return false;
            return (player - pickup).sqrMagnitude <= range * range;
        }

        public static bool CanDamageSquad(byte attackerSquad, byte targetSquad, byte unassigned)
        {
            return attackerSquad == unassigned || targetSquad == unassigned ||
                   attackerSquad != targetSquad;
        }

        public static bool IsFireCooldownReady(double serverTime, double nextAllowedShot)
        {
            return !double.IsNaN(serverTime) && !double.IsInfinity(serverTime) &&
                   serverTime >= nextAllowedShot;
        }

        public static bool TryConsumeRateLimit(Dictionary<ulong, double> nextAllowedByClient,
            ulong clientId, double serverTime, double minimumInterval)
        {
            if (nextAllowedByClient == null || double.IsNaN(serverTime) ||
                double.IsInfinity(serverTime) || minimumInterval <= 0d) return false;
            if (nextAllowedByClient.TryGetValue(clientId, out double nextAllowed) &&
                serverTime < nextAllowed) return false;
            nextAllowedByClient[clientId] = serverTime + minimumInterval;
            return true;
        }

        private static bool IsFinite(Vector3 value)
        {
            return !float.IsNaN(value.x) && !float.IsNaN(value.y) && !float.IsNaN(value.z) &&
                   !float.IsInfinity(value.x) && !float.IsInfinity(value.y) && !float.IsInfinity(value.z);
        }
    }
}