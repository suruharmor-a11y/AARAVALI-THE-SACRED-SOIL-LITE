#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Aaravali.Lite.Editor
{
    /// <summary>Repeatable Unity Editor build entry points. Android output is a development APK, not a signed store release.</summary>
    public static class AaravaliBuildAutomation
    {
        private const string AndroidOutput = "build/Android/ARAVALI-The-Sacred-Soil-Lite.apk";
        private const string ServerOutput = "Builds/LinuxServer/AaravaliServer.x86_64";
        private static readonly string[] RequiredScenes =
        {
            "01_MainMenu", "02_Lobby", "03_BattleRoyale_Aravalli"
        };

        [MenuItem("Aaravali/Build Android Development APK")]
        public static void BuildAndroidDevelopmentApk()
        {
            // Always regenerate from source before building. This prevents CI from
            // silently packaging the tiny placeholder .unity files in a fresh checkout.
            AaravaliOneClickSetup.GenerateAndSaveLiteScenesForBuild();

            if (!ValidateBuildScenes())
                throw new BuildFailedException("Aaravali required scenes or generated player prefab failed validation.");
            if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
                throw new BuildFailedException("Aaravali Android build target could not be activated. Install Android Build Support in Unity Hub.");

            Directory.CreateDirectory(Path.GetDirectoryName(AndroidOutput));
            PlayerSettings.productName = "ARAVALI: THE SACRED SOIL - Lite";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            ConfigureInputSystemOnly();
            PlayerSettings.companyName = "ARAVALI";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.aravali.thesacredsoil.lite");
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            EditorUserBuildSettings.buildAppBundle = false;

            var options = new BuildPlayerOptions
            {
                scenes = EnabledScenePaths(),
                locationPathName = AndroidOutput,
                target = BuildTarget.Android,
                options = BuildOptions.Development | BuildOptions.AllowDebugging
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            LogBuildResult(report, AndroidOutput);
            if (report == null || report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("Aaravali Android development APK build failed.");
        }

        [MenuItem("Aaravali/Build Linux Dedicated Server")]
        public static void BuildLinuxDedicatedServer()
        {
            // Generate the real gameplay scene and network player prefab from source before
            // building a dedicated server. A clean checkout contains lightweight scene
            // placeholders, so building without this step would package an empty battlefield.
            AaravaliOneClickSetup.GenerateAndSaveLiteScenesForBuild();

            if (!ValidateBuildScenes())
                throw new BuildFailedException("Aaravali required scenes or generated player prefab failed validation.");
            if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneLinux64))
                throw new BuildFailedException("Aaravali Linux build target could not be activated. Install Linux Dedicated Server Build Support in Unity Hub.");

            Directory.CreateDirectory(Path.GetDirectoryName(ServerOutput));
            PlayerSettings.productName = "ARAVALI: THE SACRED SOIL - Lite Server";
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.IL2CPP);
            EditorUserBuildSettings.standaloneBuildSubtarget = StandaloneBuildSubtarget.Server;

            var options = new BuildPlayerOptions
            {
                scenes = EnabledScenePaths(),
                locationPathName = ServerOutput,
                target = BuildTarget.StandaloneLinux64,
                subtarget = (int)StandaloneBuildSubtarget.Server,
                options = BuildOptions.Development
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            LogBuildResult(report, ServerOutput);
            if (report == null || report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("Aaravali Linux dedicated-server build failed.");
        }

        // Unity 6 does not expose PlayerSettings.activeInputHandler as a public API.
        // Set the serialized Player Settings value using the same compatibility approach
        // used by the Input System package for Unity versions without a public setter.
        private static void ConfigureInputSystemOnly()
        {
            PlayerSettings settings = Resources.FindObjectsOfTypeAll<PlayerSettings>().FirstOrDefault();
            if (settings == null)
            {
                Debug.LogWarning("Aaravali: PlayerSettings object was not available; keep Active Input Handling configured in Project Settings.");
                return;
            }

            var serializedSettings = new SerializedObject(settings);
            var inputHandler = serializedSettings.FindProperty("activeInputHandler");
            if (inputHandler == null)
            {
                Debug.LogWarning("Aaravali: Active Input Handling property was not found; keep it set to Input System Package (New) in Project Settings.");
                return;
            }

            inputHandler.intValue = 1; // 0 = old Input Manager, 1 = Input System, 2 = both.
            serializedSettings.ApplyModifiedProperties();
        }

        private static bool ValidateBuildScenes()
        {
            string[] enabled = EnabledScenePaths();
            foreach (string required in RequiredScenes)
            {
                if (!enabled.Any(path => Path.GetFileNameWithoutExtension(path) == required))
                {
                    Debug.LogError($"Aaravali build blocked: scene {required} is missing or disabled in Build Settings.");
                    return false;
                }
            }

            if (!File.Exists("Assets/Generated/AaravaliPlayer.prefab"))
            {
                Debug.LogError("Aaravali build blocked: generated player prefab is missing. Run the One-Click scene setup first.");
                return false;
            }

            return true;
        }

        private static string[] EnabledScenePaths() =>
            EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();

        private static void LogBuildResult(BuildReport report, string outputPath)
        {
            if (report == null)
                throw new BuildFailedException("Aaravali build did not return a BuildReport.");

            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"Aaravali build failed: {report.summary.result}; errors={report.summary.totalErrors}; warnings={report.summary.totalWarnings}");

            Debug.Log($"Aaravali build succeeded: {outputPath}; size={report.summary.totalSize} bytes; duration={report.summary.totalTime}.");
            if (outputPath.EndsWith(".apk", StringComparison.OrdinalIgnoreCase))
                Debug.LogWarning("This is a DEVELOPMENT APK. Configure a private release keystore and perform device/security tests before publishing.");
        }
    }
}
#endif
