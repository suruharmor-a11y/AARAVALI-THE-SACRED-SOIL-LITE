using UnityEngine;

namespace Aaravali.Lite.Gameplay
{
    /// <summary>Client-side visual ring driven by the replicated safe-zone center and radius.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(LineRenderer))]
    public sealed class BattleRoyaleZoneVisual : MonoBehaviour
    {
        [SerializeField, Range(24, 128)] private int segments = 72;
        [SerializeField, Min(0.1f)] private float lineWidth = 2f;
        [SerializeField] private float heightOffset = 1.2f;

        private BattleRoyaleZoneController zone;
        private LineRenderer line;

        private void Awake()
        {
            zone = GetComponent<BattleRoyaleZoneController>();
            line = GetComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.loop = true;
            line.positionCount = Mathf.Max(24, segments);
            line.startWidth = lineWidth;
            line.endWidth = lineWidth;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
        }

        private void LateUpdate()
        {
            if (zone == null || line == null || !zone.IsSpawned) return;
            int count = Mathf.Max(24, segments);
            if (line.positionCount != count) line.positionCount = count;

            Vector3 center = zone.Center.Value;
            float radius = zone.Radius.Value;
            float step = Mathf.PI * 2f / count;
            for (int i = 0; i < count; i++)
            {
                float angle = i * step;
                line.SetPosition(i, new Vector3(
                    center.x + Mathf.Cos(angle) * radius,
                    center.y + heightOffset,
                    center.z + Mathf.Sin(angle) * radius));
            }
        }
    }
}
