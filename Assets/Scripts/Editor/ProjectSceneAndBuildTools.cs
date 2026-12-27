using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace JiangeTD.Editor
{
    [InitializeOnLoad]
    public static class ProjectSceneAndBuildTools
    {
        private const string MainScenePath = "Assets/Scenes/JiangeBattleScene.unity";

        static ProjectSceneAndBuildTools()
        {
            EditorApplication.delayCall += () =>
            {
                GameBootstrapper.ApplyUltraHdRenderQuality();
                ConfigureResourceImporters();
                ResetEditorGameViewScaleToNative1x();
            };
        }

        [MenuItem("JiangeTD/1. Configure HD Assets & Generate Main Scene")]
        public static void ConfigureAssetsAndCreateScene()
        {
            GameBootstrapper.ApplyUltraHdRenderQuality();
            ConfigureResourceImporters();
            CreateAndSaveMainScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            ResetEditorGameViewScaleToNative1x();
            Debug.Log("=== [JiangeTD] HD Assets, 8x MSAA & Main Scene Configured Successfully ===");
        }

        [MenuItem("JiangeTD/2. Reset Game View To Native 1.0x HD Sharpness")]
        public static void ResetEditorGameViewScaleToNative1x()
        {
            if (Application.isBatchMode) return;
            try
            {
                Type gvType = typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView");
                if (gvType == null) return;
                var views = Resources.FindObjectsOfTypeAll(gvType);
                MethodInfo snapZoom = gvType.GetMethod("SnapZoom", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                FieldInfo lowResField = gvType.GetField("m_LowResolutionForAspectRatios", BindingFlags.Instance | BindingFlags.NonPublic);

                foreach (var v in views)
                {
                    if (lowResField != null && lowResField.GetValue(v) is bool[] arr)
                    {
                        for (int i = 0; i < arr.Length; i++) arr[i] = false;
                    }
                    snapZoom?.Invoke(v, new object[] { 1.0f });
                    (v as EditorWindow)?.Repaint();
                }
            }
            catch
            {
                // Ignore internal reflection differences across minor Editor builds
            }
        }

        [MenuItem("JiangeTD/3. Build Windows Standalone Executable")]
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
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;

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

        [MenuItem("JiangeTD/4. Build WebGL for GitHub Pages (docs/)")]
        public static void BuildWebGLForGitHubPages()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
            {
                if (!Application.isBatchMode)
                {
                    EditorUtility.DisplayDialog(
                        "缺少 WebGL 模块 / WebGL Module Missing",
                        "请先在 Unity Hub -> Installs -> 6000.6.12f1 -> Add Modules 中勾选安装 WebGL Build Support，然后再点击此菜单一键生成 Unity 3D 网页版到 docs/！",
                        "知道了 / OK");
                }
                throw new Exception("WebGL Build Support module is not installed for Unity 6000.6.12f1.");
            }

            ConfigureAssetsAndCreateScene();

            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string webglDir = Path.Combine(projectRoot, "docs");
            Directory.CreateDirectory(webglDir);

            PlayerSettings.companyName = "ThreeKingdomsStudio";
            PlayerSettings.productName = "剑阁风云：三国战略塔防";
            PlayerSettings.WebGL.template = "PROJECT:JiangeWuxia";
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true; // Auto JS decompression on GitHub Pages!
            PlayerSettings.runInBackground = true;

            EnsureAlwaysIncludedShaders();

            var buildOptions = new BuildPlayerOptions
            {
                scenes = new[] { MainScenePath },
                locationPathName = webglDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(buildOptions);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new Exception($"WebGL build failed: {report.summary.result} (Errors: {report.summary.totalErrors})");
            }

            File.WriteAllText(Path.Combine(webglDir, ".nojekyll"), "");
            Debug.Log($"=== [JiangeTD] Unity 6 WebGL Build Exported to {webglDir} ({report.summary.totalSize} bytes) ===");
        }

        public static void ConfigureResourceImporters()
        {
            // 1. Uncompressed, Non-Power-Of-Two native 512x720 General Portraits & Faction Banners (ZERO DXT/NPOT blur!)
            string[] portraitGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Resources/Portraits" });
            foreach (var guid in portraitGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (ti == null) continue;
                bool dirty = false;
                if (ti.npotScale != TextureImporterNPOTScale.None) { ti.npotScale = TextureImporterNPOTScale.None; dirty = true; }
                if (ti.textureCompression != TextureImporterCompression.Uncompressed) { ti.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }
                if (ti.mipmapEnabled) { ti.mipmapEnabled = false; dirty = true; }
                if (ti.filterMode != FilterMode.Bilinear) { ti.filterMode = FilterMode.Bilinear; dirty = true; }
                if (ti.maxTextureSize < 2048) { ti.maxTextureSize = 2048; dirty = true; }
                if (dirty) ti.SaveAndReimport();
            }

            // 2. High-Aniso Uncompressed Terrain, Brick, Roof Tile & Banner Textures
            string[] texGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Resources/Textures" });
            foreach (var guid in texGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (ti == null) continue;
                bool isTiled3D = path.Contains("tex_");
                bool dirty = false;

                if (ti.npotScale != TextureImporterNPOTScale.None) { ti.npotScale = TextureImporterNPOTScale.None; dirty = true; }
                if (ti.textureCompression != TextureImporterCompression.Uncompressed) { ti.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }
                if (ti.maxTextureSize < 2048) { ti.maxTextureSize = 2048; dirty = true; }

                if (isTiled3D)
                {
                    if (!ti.mipmapEnabled) { ti.mipmapEnabled = true; dirty = true; }
                    if (ti.filterMode != FilterMode.Trilinear) { ti.filterMode = FilterMode.Trilinear; dirty = true; }
                    if (ti.anisoLevel != 8) { ti.anisoLevel = 8; dirty = true; }
                    if (ti.wrapMode != TextureWrapMode.Repeat) { ti.wrapMode = TextureWrapMode.Repeat; dirty = true; }
                }
                else
                {
                    if (!ti.alphaIsTransparency) { ti.alphaIsTransparency = true; dirty = true; }
                    if (ti.mipmapEnabled) { ti.mipmapEnabled = false; dirty = true; }
                }

                if (dirty) ti.SaveAndReimport();
            }
        }

        private static void CreateAndSaveMainScene()
        {
            Directory.CreateDirectory(Path.Combine(Application.dataPath, "Scenes"));
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("MainBattleCamera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.11f, 0.12f, 0.14f, 1f);
            cam.allowMSAA = true;
            cam.allowHDR = true;
            cam.fieldOfView = 44f;
            camGo.AddComponent<AudioListener>();
            camGo.transform.position = new Vector3(-4.0f, 24.5f, -25.0f);
            camGo.transform.rotation = Quaternion.Euler(45f, 0f, 0f);

            var lightGo = new GameObject("DirectionalWarSunLight");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1.0f, 0.93f, 0.82f, 1f);
            light.intensity = 1.32f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.72f;
            lightGo.transform.rotation = Quaternion.Euler(48f, -34f, 0f);

            var rimGo = new GameObject("CoolRimFillLight");
            var rim = rimGo.AddComponent<Light>();
            rim.type = LightType.Directional;
            rim.color = new Color(0.58f, 0.68f, 0.85f, 1f);
            rim.intensity = 0.38f;
            rim.shadows = LightShadows.None;
            rimGo.transform.rotation = Quaternion.Euler(32f, 145f, 0f);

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
                "Particles/Standard Unlit",
                "Legacy Shaders/Particles/Alpha Blended",
                "Legacy Shaders/Particles/Additive"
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
