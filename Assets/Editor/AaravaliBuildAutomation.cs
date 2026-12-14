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
            PlayerSettings.activeInputHandler = ActiveInputHandler.InputSystemPackage;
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
