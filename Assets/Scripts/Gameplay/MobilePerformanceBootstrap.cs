using UnityEngine;

namespace Aaravali.Lite.Gameplay
{
    /// <summary>
    /// Conservative device-aware defaults for the Lite Android build.
    /// This is a runtime baseline, not a substitute for profiling on target devices.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MobilePerformanceBootstrap : MonoBehaviour
    {
        private static MobilePerformanceBootstrap instance;
        private int appliedMemoryTier;

        private void Awake()
        {
            // This object survives scene changes. A gameplay scene can be revisited,
            // so reject its newly loaded copy before it subscribes to low-memory events.
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);
            ApplyDeviceProfile();
            Application.lowMemory += HandleLowMemory;
        }

        private void ApplyDeviceProfile()
        {
            int memoryMb = Mathf.Max(512, SystemInfo.systemMemorySize);
            int tier = memoryMb <= 3072 ? 0 : memoryMb <= 4096 ? 1 : 2;
            if (tier == appliedMemoryTier && appliedMemoryTier != 0) return;
            appliedMemoryTier = tier;

            QualitySettings.vSyncCount = 0;
            QualitySettings.antiAliasing = 0;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
            QualitySettings.pixelLightCount = 1;
            QualitySettings.softParticles = false;
            QualitySettings.realtimeReflectionProbes = false;
            QualitySettings.shadowResolution = ShadowResolution.Low;
            QualitySettings.shadowCascades = 0;

            switch (tier)
            {
                case 0: // 2–3 GB class devices
                    Application.targetFrameRate = 30;
                    QualitySettings.shadowDistance = 22f;
                    QualitySettings.lodBias = 0.65f;
                    QualitySettings.maximumLODLevel = 1;
                    break;
                case 1: // 4 GB class devices
                    Application.targetFrameRate = 45;
                    QualitySettings.shadowDistance = 32f;
                    QualitySettings.lodBias = 0.8f;
                    QualitySettings.maximumLODLevel = 0;
                    break;
                default:
                    Application.targetFrameRate = 60;
                    QualitySettings.shadowDistance = 45f;
                    QualitySettings.lodBias = 1f;
                    QualitySettings.maximumLODLevel = 0;
                    break;
            }

            Debug.Log($"[ARAVALI Performance] Applied mobile profile: RAM={memoryMb}MB, tier={tier}, targetFPS={Application.targetFrameRate}.");
        }

        private void HandleLowMemory()
        {
            QualitySettings.shadowDistance = Mathf.Min(QualitySettings.shadowDistance, 18f);
            QualitySettings.lodBias = Mathf.Min(QualitySettings.lodBias, 0.55f);
            QualitySettings.maximumLODLevel = Mathf.Max(QualitySettings.maximumLODLevel, 1);
            Debug.LogWarning("[ARAVALI Performance] Low-memory signal received; reduced shadow and LOD cost.");
        }

        private void OnDestroy()
        {
            Application.lowMemory -= HandleLowMemory;
            if (instance == this) instance = null;
        }
    }
}
