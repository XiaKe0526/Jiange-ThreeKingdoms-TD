using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace JiangeTD.Editor
{
    public static class ProjectSceneAndBuildTools
    {
        private const string MainScenePath = "Assets/Scenes/JiangeBattleScene.unity";

        [MenuItem("JiangeTD/1. Configure Assets & Generate Main Scene")]
        public static void ConfigureAssetsAndCreateScene()
        {
            ConfigureResourceImporters();
            CreateAndSaveMainScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("=== [JiangeTD] Main Scene & Asset Importers Configured Successfully ===");
        }

        [MenuItem("JiangeTD/2. Build Windows Standalone Executable")]
        public static void BuildWindowsStandalone()
        {
            ConfigureAssetsAndCreateScene();

            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string buildDir = Path.Combine(projectRoot, "Builds", "Windows");
            Directory.CreateDirectory(buildDir);
            string exePath = Path.Combine(buildDir, "JiangeThreeKingdomsTD.exe");

            PlayerSettings.companyName = "ThreeKingdomsStudio";
            PlayerSettings.productName = "剑阁风云：三国战略塔防";
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;

            // Ensure Built-in shaders used dynamically at runtime are always included in standalone builds
            EnsureAlwaysIncludedShaders();

            var buildOptions = new BuildPlayerOptions
            {
                scenes = new[] { MainScenePath },
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(buildOptions);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new Exception($"Windows build failed: {report.summary.result} (Errors: {report.summary.totalErrors})");
            }

            Debug.Log($"=== [JiangeTD] Windows Standalone Build Succeeded: {exePath} ({report.summary.totalSize} bytes) ===");
        }

        private static void ConfigureResourceImporters()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Resources/Portraits", "Assets/Resources/Textures" });
            foreach (var guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (ti != null)
                {
                    bool dirty = false;
                    if (!ti.alphaIsTransparency) { ti.alphaIsTransparency = true; dirty = true; }
                    if (ti.mipmapEnabled) { ti.mipmapEnabled = false; dirty = true; }
                    if (dirty) ti.SaveAndReimport();
                }
            }
        }

        private static void CreateAndSaveMainScene()
        {
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "Scenes"));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Main Camera
            var camGo = new GameObject("MainBattleCamera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.09f, 0.11f, 1f);
            cam.fieldOfView = 44f;
            camGo.AddComponent<AudioListener>();
            camGo.transform.position = new Vector3(-4.0f, 24.5f, -25.0f);
            camGo.transform.rotation = Quaternion.Euler(45f, 0f, 0f);

            // Directional War Sunlight
            var lightGo = new GameObject("DirectionalWarSunLight");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1.0f, 0.92f, 0.80f, 1f);
            light.intensity = 1.25f;
            light.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(48f, -32f, 0f);

            // Game Root Bootstrapper
            var rootGo = new GameObject("JiangeGameBootstrapper");
            rootGo.AddComponent<GameBootstrapper>();

            EditorSceneManager.SaveScene(scene, MainScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainScenePath, true)
            };
        }

        private static void EnsureAlwaysIncludedShaders()
        {
            string[] shaderNames =
            {
                "Standard",
                "Sprites/Default",
                "Unlit/Texture",
                "Unlit/Color",
                "Particles/Standard Unlit"
            };

            var graphicsSettingsObj = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (graphicsSettingsObj == null || graphicsSettingsObj.Length == 0) return;

            var so = new SerializedObject(graphicsSettingsObj[0]);
            var prop = so.FindProperty("m_AlwaysIncludedShaders");
            if (prop == null) return;

            foreach (var sn in shaderNames)
            {
                Shader sh = Shader.Find(sn);
                if (sh == null) continue;
                bool exists = false;
                for (int i = 0; i < prop.arraySize; i++)
                {
                    if (prop.GetArrayElementAtIndex(i).objectReferenceValue == sh)
                    {
                        exists = true;
                        break;
                    }
                }
                if (!exists)
                {
                    int idx = prop.arraySize;
                    prop.InsertArrayElementAtIndex(idx);
                    prop.GetArrayElementAtIndex(idx).objectReferenceValue = sh;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
