using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace LastLantern.EditorTools
{
    public static class LastLanternBuild
    {
        const string ScenePath = "Assets/Scenes/LastLantern.unity";
        const string OutputPath = "../Build/LastLantern.exe";

        [MenuItem("Last Lantern/Build Windows EXE")]
        public static void BuildWindows()
        {
            if (!File.Exists(ScenePath)) LastLanternSetup.CreateScene();

            PlayerSettings.productName = "Последний фонарь";
            PlayerSettings.companyName = "IndieDev";
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.resizableWindow = true;

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = OutputPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            var report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;
            Debug.Log($"[Last Lantern] Build {summary.result}: {Path.GetFullPath(OutputPath)} ({summary.totalSize / (1024 * 1024)} MB, {summary.totalErrors} errors)");

            if (Application.isBatchMode)
                EditorApplication.Exit(summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
