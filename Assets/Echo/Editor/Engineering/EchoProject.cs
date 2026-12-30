using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Echo.Editor
{
    public static class EchoProject
    {
        private const string Bootstrap = "Assets/Echo/Scenes/Bootstrap.unity";
        private const string MainGame = "Assets/Echo/Scenes/MainGame.unity";

        [MenuItem("ECHO/Generate missing project assets")]
        public static void Generate()
        {
            Directory.CreateDirectory("Assets/Echo/Scenes");
            Directory.CreateDirectory("Assets/Echo/Resources");
            if (!File.Exists(Bootstrap)) Scene<EchoBootstrap>(Bootstrap, "Dispatch Bootstrap");
            if (!File.Exists(MainGame)) Scene<EchoGame>(MainGame, "ECHO Runtime");
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Bootstrap, true), new EditorBuildSettingsScene(MainGame, true) };
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(Bootstrap);
        }

        private static void Scene<T>(string path, string root) where T : Component
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject(root, typeof(T));
            if (!EditorSceneManager.SaveScene(scene, path))
                throw new InvalidOperationException("Unable to create " + path);
        }

        [MenuItem("ECHO/Build macOS standalone")]
        public static void BuildMac() => Build(BuildTarget.StandaloneOSX, "Builds/macOS/ECHO.app");

        [MenuItem("ECHO/Build Windows standalone")]
        public static void BuildWindows() => Build(BuildTarget.StandaloneWindows64, "Builds/Windows/ECHO.exe");

        [MenuItem("ECHO/Build Linux standalone")]
        public static void BuildLinux() => Build(BuildTarget.StandaloneLinux64, "Builds/Linux/ECHO.x86_64");

        private static void Build(BuildTarget target, string location)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, target))
                throw new InvalidOperationException($"The {target} build module is not installed with this Unity editor.");
            var options = new BuildPlayerOptions
            {
                scenes = new[] { Bootstrap, MainGame },
                locationPathName = location,
                target = target,
                options = BuildOptions.StrictMode
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException($"{target} build failed: {report.summary.result}");
            Debug.Log($"ECHO {target} build complete: {report.summary.outputPath} ({report.summary.totalSize} bytes)");
        }
    }
}
