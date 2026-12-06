using UnityEngine;

namespace Aaravali.Lite.Gameplay
{
    public enum AimScopeLevel
    {
        ThirdPerson = 0, FirstPerson = 1, IronRedHolo = 2,
        Scope2X = 3, Scope3X = 4, Scope4X = 5, Scope6X = 6, Scope8X = 7
    }

    public enum GyroscopeMode
    {
        Off = 0, AlwaysOn = 1, ScopeOnly = 2
    }

    /// <summary>Locally persisted, per-optic look/ADS/gyro tuning. Values are multipliers.</summary>
    public static class AimSensitivitySettings
    {
        public const int ScopeCount = 8;
        public const float Minimum = 0.05f;
        public const float Maximum = 4f;
        private const string Prefix = "AARAVALI.Aim.v1.";

        private static readonly float[] DefaultLook = { 1f, 0.85f, 0.72f, 0.58f, 0.48f, 0.38f, 0.28f, 0.20f };
        private static readonly float[] DefaultAds  = { 1f, 0.85f, 0.72f, 0.58f, 0.48f, 0.38f, 0.28f, 0.20f };
        private static readonly float[] DefaultGyro = { 1f, 0.9f, 0.8f, 0.68f, 0.58f, 0.48f, 0.36f, 0.28f };
        private static readonly float[] look = new float[ScopeCount];
        private static readonly float[] ads = new float[ScopeCount];
        private static readonly float[] gyro = new float[ScopeCount];
        private static bool loaded;
        private static float freeLookSensitivity = 1.15f;

        public static GyroscopeMode GyroMode { get; private set; }
        public static bool ScopeGyroEnabled { get; private set; }
        public static bool InvertGyroX { get; private set; }
        public static bool InvertGyroY { get; private set; }
        public static bool HasGyroscope => SystemInfo.supportsGyroscope;
        public static float FreeLookSensitivity { get { Load(); return freeLookSensitivity; } }

        public static void Load()
        {
            if (loaded) return;
            for (int i = 0; i < ScopeCount; i++)
            {
                look[i] = Mathf.Clamp(PlayerPrefs.GetFloat(Key("look", i), DefaultLook[i]), Minimum, Maximum);
                ads[i] = Mathf.Clamp(PlayerPrefs.GetFloat(Key("ads", i), DefaultAds[i]), Minimum, Maximum);
                gyro[i] = Mathf.Clamp(PlayerPrefs.GetFloat(Key("gyro", i), DefaultGyro[i]), Minimum, Maximum);
            }
            freeLookSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "freeLook", 1.15f), Minimum, Maximum);
            GyroMode = (GyroscopeMode)Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "gyroMode", 0), 0, 2);
            ScopeGyroEnabled = PlayerPrefs.GetInt(Prefix + "scopeGyro", 1) == 1;
            InvertGyroX = PlayerPrefs.GetInt(Prefix + "invertX", 0) == 1;
            InvertGyroY = PlayerPrefs.GetInt(Prefix + "invertY", 0) == 1;
            loaded = true;
        }

        public static float Look(AimScopeLevel scope) { Load(); return look[Index(scope)]; }
        public static float Ads(AimScopeLevel scope) { Load(); return ads[Index(scope)]; }
        public static float Gyro(AimScopeLevel scope) { Load(); return gyro[Index(scope)]; }

        public static void SetLook(AimScopeLevel scope, float value) { Load(); look[Index(scope)] = Clamp(value); }
        public static void SetAds(AimScopeLevel scope, float value) { Load(); ads[Index(scope)] = Clamp(value); }
        public static void SetGyro(AimScopeLevel scope, float value) { Load(); gyro[Index(scope)] = Clamp(value); }
        public static void SetGyroMode(GyroscopeMode mode) { Load(); GyroMode = mode; }
        public static void SetFreeLookSensitivity(float value) { Load(); freeLookSensitivity = Clamp(value); }
        public static void SetScopeGyro(bool enabled) { Load(); ScopeGyroEnabled = enabled; }
        public static void SetGyroInvert(bool horizontal, bool vertical)
        {
            Load(); InvertGyroX = horizontal; InvertGyroY = vertical;
        }

        public static bool ShouldUseGyro(bool aiming)
        {
            Load();
            if (!HasGyroscope || GyroMode == GyroscopeMode.Off) return false;
            if (GyroMode == GyroscopeMode.ScopeOnly) return aiming && ScopeGyroEnabled;
            return !aiming || ScopeGyroEnabled;
        }

        public static void Save()
        {
            Load();
            for (int i = 0; i < ScopeCount; i++)
            {
                PlayerPrefs.SetFloat(Key("look", i), look[i]);
                PlayerPrefs.SetFloat(Key("ads", i), ads[i]);
                PlayerPrefs.SetFloat(Key("gyro", i), gyro[i]);
            }
            PlayerPrefs.SetFloat(Prefix + "freeLook", freeLookSensitivity);
            PlayerPrefs.SetInt(Prefix + "gyroMode", (int)GyroMode);
            PlayerPrefs.SetInt(Prefix + "scopeGyro", ScopeGyroEnabled ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "invertX", InvertGyroX ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "invertY", InvertGyroY ? 1 : 0);
            PlayerPrefs.Save();
        }

        public static void ResetToDefaults()
        {
            loaded = false;
            for (int i = 0; i < ScopeCount; i++)
            {
                PlayerPrefs.DeleteKey(Key("look", i));
                PlayerPrefs.DeleteKey(Key("ads", i));
                PlayerPrefs.DeleteKey(Key("gyro", i));
            }
            PlayerPrefs.DeleteKey(Prefix + "freeLook");
            PlayerPrefs.DeleteKey(Prefix + "gyroMode");
            PlayerPrefs.DeleteKey(Prefix + "scopeGyro");
            PlayerPrefs.DeleteKey(Prefix + "invertX");
            PlayerPrefs.DeleteKey(Prefix + "invertY");
            Load();
            Save();
        }

        private static int Index(AimScopeLevel scope) => Mathf.Clamp((int)scope, 0, ScopeCount - 1);
        private static float Clamp(float value) => Mathf.Clamp(value, Minimum, Maximum);
        private static string Key(string group, int index) => Prefix + group + "." + index;
    }

    /// <summary>UI-facing settings bridge. Bind sliders/dropdowns/toggles to these methods.</summary>
    public sealed class AimSensitivitySettingsBridge : MonoBehaviour
    {
        public void SetLook(int scope, float value) => AimSensitivitySettings.SetLook((AimScopeLevel)Mathf.Clamp(scope, 0, 7), value);
        public void SetAds(int scope, float value) => AimSensitivitySettings.SetAds((AimScopeLevel)Mathf.Clamp(scope, 0, 7), value);
        public void SetGyro(int scope, float value) => AimSensitivitySettings.SetGyro((AimScopeLevel)Mathf.Clamp(scope, 0, 7), value);
        public void SetGyroMode(int mode) => AimSensitivitySettings.SetGyroMode((GyroscopeMode)Mathf.Clamp(mode, 0, 2));
        public void SetFreeLookSensitivity(float value) => AimSensitivitySettings.SetFreeLookSensitivity(value);
        public void SetScopeGyro(bool enabled) => AimSensitivitySettings.SetScopeGyro(enabled);
        public void SetGyroInvert(bool horizontal, bool vertical) => AimSensitivitySettings.SetGyroInvert(horizontal, vertical);
        public void SaveSettings() => AimSensitivitySettings.Save();
        public void ResetSettings() => AimSensitivitySettings.ResetToDefaults();
    }
}
