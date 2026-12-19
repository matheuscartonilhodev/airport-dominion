using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace AirportDominion.Lab.Editor
{
    public static class LabPlayerBuilder
    {
        private const string SceneFolder = "Assets/Lab/Scenes";
        private const string MainScenePath = SceneFolder + "/LabComparison.unity";
        private const string EmptyBuildOutputPath = "Builds/EmptyPlayer/AirportDominionUnityLab.exe";
        private const string Etapa2BuildOutputPath = "Builds/Etapa2Player/AirportDominionUnityLab.exe";
        private const string Etapa3BuildOutputPath = "Builds/Etapa3Player/AirportDominionUnityLab.exe";
        private const string Etapa4BuildOutputPath = "Builds/Etapa4Player/AirportDominionUnityLab.exe";
        private const string Etapa5BuildOutputPath = "Builds/Etapa5Player/AirportDominionUnityLab.exe";

        [MenuItem("Airport Dominion/Build Empty Windows x64 (Mono)")]
        public static void BuildEmptyWindows64Mono()
        {
            EnsureBaselineProjectSettings();
            EnsureMainSceneAndBuildList();
            AssetDatabase.SaveAssets();
            RunWindows64Build(EmptyBuildOutputPath);
        }

        [MenuItem("Airport Dominion/Rebuild Etapa 2 Scene & Build Windows x64 (Mono)")]
        public static void BuildEtapa2Windows64Mono()
        {
            EnsureBaselineProjectSettings();
            LabComparisonSceneBuilder.BuildComparisonScene();
            AssetDatabase.SaveAssets();
            RunWindows64Build(Etapa2BuildOutputPath);
        }

        [MenuItem("Airport Dominion/Rebuild Etapa 3 Scene & Build Windows x64 (Mono)")]
        public static void BuildEtapa3Windows64Mono()
        {
            EnsureBaselineProjectSettings();
            LabComparisonSceneBuilder.BuildComparisonScene();
            AssetDatabase.SaveAssets();
            RunWindows64Build(Etapa3BuildOutputPath);
        }

        [MenuItem("Airport Dominion/Rebuild Etapa 4 Scene & Build Windows x64 (Mono)")]
        public static void BuildEtapa4Windows64Mono()
        {
            EnsureBaselineProjectSettings();
            LabComparisonSceneBuilder.BuildComparisonScene();
            AssetDatabase.SaveAssets();
            RunWindows64Build(Etapa4BuildOutputPath);
        }

        [MenuItem("Airport Dominion/Rebuild Etapa 5 Scene & Build Windows x64 (Mono)")]
        public static void BuildEtapa5Windows64Mono()
        {
            EnsureBaselineProjectSettings();
            LabComparisonSceneBuilder.BuildComparisonScene();
            AssetDatabase.SaveAssets();
            RunWindows64Build(Etapa5BuildOutputPath);
        }

        private static void RunWindows64Build(string outputPath)
        {
            string outputDirectory = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(outputDirectory))
            {
                Directory.CreateDirectory(outputDirectory);
            }

            var options = new BuildPlayerOptions
            {
                scenes = new[] { MainScenePath },
                locationPathName = outputPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            Debug.Log(
                $"[LabPlayerBuilder] Build result: {summary.result} | " +
                $"Output: {summary.outputPath} | " +
                $"Size: {summary.totalSize / (1024f * 1024f):F2} MB | " +
                $"Time: {summary.totalTime.TotalSeconds:F2}s | " +
                $"Errors: {summary.totalErrors} | Warnings: {summary.totalWarnings} | " +
                $"Backend: {PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone)} | " +
                $"ColorSpace: {PlayerSettings.colorSpace} | " +
                $"GraphicsAPIs: {string.Join(", ", PlayerSettings.GetGraphicsAPIs(BuildTarget.StandaloneWindows64))}"
            );

            if (summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Windows x64 Mono build failed with status {summary.result} ({summary.totalErrors} errors)."
                );
            }
        }

        private static void EnsureBaselineProjectSettings()
        {
            PlayerSettings.companyName = "Airport Dominion";
            PlayerSettings.productName = "Airport Dominion Unity Lab";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
            PlayerSettings.SetGraphicsAPIs(
                BuildTarget.StandaloneWindows64,
                new[] { GraphicsDeviceType.Direct3D11 }
            );
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.defaultIsNativeResolution = false;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.enableFrameTimingStats = true;
        }

        private static void EnsureMainSceneAndBuildList()
        {
            if (!File.Exists(MainScenePath))
            {
                Directory.CreateDirectory(SceneFolder);
                var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, MainScenePath);
                AssetDatabase.Refresh();
            }

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainScenePath, true)
            };
        }
    }
}
