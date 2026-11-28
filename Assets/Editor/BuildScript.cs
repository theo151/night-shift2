using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
#if UNITY_IOS
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;
#endif

namespace NightShift.EditorTools
{
    /// <summary>
    /// Configures the whole project from code (the repo only carries ProjectVersion.txt): a URP asset with two renderers —
    /// 0 "Pixel" (draws the world into the low-res target and runs the NSPixel pass: outlines, fog, palette, glow, rain) and
    /// 1 "Present" (a bare renderer for the camera that clears the screen behind the upscaled image) — player settings, scene.
    /// </summary>
    public static class BuildScript
    {
        const string RenderDir = "Assets/Resources/Rendering";
        public const string Version = "1.0.0";

        static UniversalRendererData Renderer(string name, bool features)
        {
            var path = RenderDir + "/" + name + ".asset";
            var rd = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path);
            if (rd == null)
            {
                var create = typeof(UniversalRenderPipelineAsset).GetMethod("CreateRendererAsset", BindingFlags.NonPublic | BindingFlags.Static);
                rd = (UniversalRendererData)create.Invoke(null, new object[] { path, RendererType.UniversalRenderer, false, name });
            }
            rd.renderingMode = RenderingMode.ForwardPlus; rd.depthPrimingMode = DepthPrimingMode.Disabled; rd.copyDepthMode = CopyDepthMode.AfterOpaques;
            if (features && !rd.rendererFeatures.Any(f => f is FullScreenPassRendererFeature))
            {
                var matPath = RenderDir + "/NSPixel.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null) { mat = new Material(Shader.Find("NightShift/Pixel")); AssetDatabase.CreateAsset(mat, matPath); }
                var fs = ScriptableObject.CreateInstance<FullScreenPassRendererFeature>(); fs.name = "PixelPass";
                fs.injectionPoint = FullScreenPassRendererFeature.InjectionPoint.BeforeRenderingPostProcessing; fs.fetchColorBuffer = true;
                fs.requirements = ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Normal; fs.passMaterial = mat; fs.passIndex = 0;
                AddFeature(rd, fs);
            }
            EditorUtility.SetDirty(rd);
            return rd;
        }

        [MenuItem("Night Shift/Configure Project")]
        public static void Configure()
        {
            Directory.CreateDirectory(RenderDir);
            var pixel = Renderer("PixelRenderer", true);
            var present = Renderer("PresentRenderer", false);

            var assetPath = RenderDir + "/NSPipeline.asset";
            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(assetPath);
            if (urp == null) { urp = UniversalRenderPipelineAsset.Create(pixel); AssetDatabase.CreateAsset(urp, assetPath); }
            var u = new SerializedObject(urp);
            var list = u.FindProperty("m_RendererDataList");
            list.arraySize = 2; list.GetArrayElementAtIndex(0).objectReferenceValue = pixel; list.GetArrayElementAtIndex(1).objectReferenceValue = present;
            SetI(u, "m_DefaultRendererIndex", 0);
            SetB(u, "m_SupportsHDR", true); SetI(u, "m_HDRColorBufferPrecision", 0); SetI(u, "m_MSAA", 1); SetF(u, "m_RenderScale", 1);
            SetB(u, "m_RequireDepthTexture", true); SetB(u, "m_RequireOpaqueTexture", false);
            SetI(u, "m_MainLightRenderingMode", 1); SetB(u, "m_MainLightShadowsSupported", true); SetI(u, "m_MainLightShadowmapResolution", 2048);
            SetI(u, "m_AdditionalLightsRenderingMode", 1); SetB(u, "m_AdditionalLightShadowsSupported", false); SetI(u, "m_AdditionalLightsPerObjectLimit", 8);
            // crisp pixel shadows: hard, one cascade sized to the orthographic view
            SetF(u, "m_ShadowDistance", 210); SetI(u, "m_ShadowCascadeCount", 1); SetB(u, "m_SoftShadowsSupported", false); SetB(u, "m_AnyShadowsSupported", true);
            SetF(u, "m_ShadowDepthBias", 1.0f); SetF(u, "m_ShadowNormalBias", .6f);
            SetB(u, "m_UseSRPBatcher", true); SetB(u, "m_SupportsDynamicBatching", false); SetI(u, "m_ColorGradingMode", 1);
            SetB(u, "m_UseFastSRGBLinearConversion", true);
            u.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(urp);

            GraphicsSettings.defaultRenderPipeline = urp;
            for (int i = 0; i < QualitySettings.names.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = urp; }
            QualitySettings.SetQualityLevel(QualitySettings.names.Length - 1, false);
            QualitySettings.vSyncCount = 0; QualitySettings.antiAliasing = 0;
            var gsType = typeof(UniversalRenderPipelineAsset).Assembly.GetType("UnityEngine.Rendering.Universal.UniversalRenderPipelineGlobalSettings");
            var ensure = gsType?.GetMethod("Ensure", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static);
            try { ensure?.Invoke(null, new object[] { true }); } catch (Exception e) { Debug.LogWarning("URP global settings: " + e.Message); }

            ConfigurePlayer();
            ConfigureScene();
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            Debug.Log("[NightShift] project configured");
        }

        static void AddFeature(ScriptableRendererData rd, ScriptableRendererFeature f)
        {
            AssetDatabase.AddObjectToAsset(f, rd); AssetDatabase.SaveAssets();
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(f, out _, out long id);
            var so = new SerializedObject(rd);
            var list = so.FindProperty("m_RendererFeatures"); var map = so.FindProperty("m_RendererFeatureMap");
            list.arraySize++; list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = f;
            map.arraySize++; map.GetArrayElementAtIndex(map.arraySize - 1).longValue = id;
            so.ApplyModifiedPropertiesWithoutUndo(); rd.SetDirty(); EditorUtility.SetDirty(rd);
        }
        static void SetB(SerializedObject o, string n, bool v) { var p = o.FindProperty(n); if (p != null) p.boolValue = v; else Debug.LogWarning("missing " + n); }
        static void SetI(SerializedObject o, string n, int v) { var p = o.FindProperty(n); if (p != null) p.intValue = v; else Debug.LogWarning("missing " + n); }
        static void SetF(SerializedObject o, string n, float v) { var p = o.FindProperty(n); if (p != null) p.floatValue = v; else Debug.LogWarning("missing " + n); }

        /// <summary>All materials are made at runtime, so keep every instancing variant and save one reference material per shader.</summary>
        static void KeepShaders()
        {
            try
            {
                var gs = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
                if (gs != null && gs.Length > 0) { var so = new SerializedObject(gs[0]); var p = so.FindProperty("m_InstancingStripping"); if (p != null) { p.intValue = 2; so.ApplyModifiedPropertiesWithoutUndo(); } }
            }
            catch (Exception e) { Debug.LogWarning("instancing stripping: " + e.Message); }
            const string dir = "Assets/Resources/Keep"; Directory.CreateDirectory(dir);
            foreach (var n in new[] { "NSToon", "NSUnlit", "NSSky", "NSXray" })
            {
                var sh = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Resources/Shaders/" + n + ".shader"); if (sh == null) continue;
                var path = dir + "/" + n + "_Keep.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null) { m = new Material(sh) { enableInstancing = true }; AssetDatabase.CreateAsset(m, path); }
            }
            AssetDatabase.SaveAssets();
        }

        static void ConfigurePlayer()
        {
            KeepShaders();
            var ios = NamedBuildTarget.iOS;
            PlayerSettings.companyName = "Night Shift"; PlayerSettings.productName = "Night Shift";
            PlayerSettings.SetApplicationIdentifier(ios, Env("BUNDLE_ID", "com.nightshift.game"));
            PlayerSettings.bundleVersion = Version; PlayerSettings.iOS.buildNumber = Env("BUILD_NUMBER", "1");
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetGraphicsAPIs(BuildTarget.iOS, new[] { GraphicsDeviceType.Metal });
            PlayerSettings.SetScriptingBackend(ios, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetManagedStrippingLevel(ios, ManagedStrippingLevel.Low);
            PlayerSettings.SetArchitecture(ios, 1);
            PlayerSettings.iOS.targetOSVersionString = "15.0";
            PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneAndiPad;
            PlayerSettings.iOS.requiresFullScreen = true; PlayerSettings.iOS.hideHomeButton = true;
            PlayerSettings.iOS.deferSystemGesturesMode = UnityEngine.iOS.SystemGestureDeferMode.All;
            PlayerSettings.statusBarHidden = true;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = true; PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true; PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.accelerometerFrequency = 0;
            PlayerSettings.stripUnusedMeshComponents = false;
            PlayerSettings.SplashScreen.backgroundColor = new Color(.05f, .03f, .08f);
            var team = Env("APPLE_TEAM_ID", ""); if (team.Length > 0) { PlayerSettings.iOS.appleDeveloperTeamID = team; PlayerSettings.iOS.appleEnableAutomaticSigning = true; }
            var ps = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset").FirstOrDefault();
            if (ps != null) { var so = new SerializedObject(ps); var p = so.FindProperty("activeInputHandler"); if (p != null) { p.intValue = 0; so.ApplyModifiedPropertiesWithoutUndo(); } }
            AssetDatabase.ImportAsset("Assets/Icons/icon_1024.png", ImportAssetOptions.ForceUpdate);
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Icons/icon_1024.png");
            if (icon != null) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tm.FindProperty("layers");
            if (layers != null && layers.arraySize > 9) { layers.GetArrayElementAtIndex(8).stringValue = "Car"; layers.GetArrayElementAtIndex(9).stringValue = "Actors"; tm.ApplyModifiedPropertiesWithoutUndo(); }
        }

        static void ConfigureScene()
        {
            Directory.CreateDirectory("Assets/Scenes");
            const string path = "Assets/Scenes/Main.unity";
            if (!File.Exists(path))
            {
                var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                new GameObject("NightShift").AddComponent<Boot>();
                EditorSceneManager.SaveScene(s, path);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(path, true) };
        }

        static string Env(string k, string d) { var v = Environment.GetEnvironmentVariable(k); return string.IsNullOrEmpty(v) ? d : v; }

        public static void BuildIOS()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.iOS) EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.iOS, BuildTarget.iOS);
            Configure();
            var opts = new BuildPlayerOptions { scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(), locationPathName = Env("OUTPUT", "Builds/iOS"), target = BuildTarget.iOS, targetGroup = BuildTargetGroup.iOS, options = BuildOptions.None };
            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log($"[NightShift] build {report.summary.result} · {report.summary.totalErrors} errors");
            if (report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        public static void BuildWebGL()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL) EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);
            Configure();
            PlayerSettings.SetGraphicsAPIs(BuildTarget.WebGL, new[] { GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.powerPreference = WebGLPowerPreference.HighPerformance;
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Low);
            var opts = new BuildPlayerOptions { scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(), locationPathName = Env("OUTPUT", "Builds/WebGL"), target = BuildTarget.WebGL, targetGroup = BuildTargetGroup.WebGL, options = BuildOptions.None };
            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log($"[NightShift] webgl build {report.summary.result} · {report.summary.totalErrors} errors · {report.summary.totalSize / 1048576f:0.0} MB");
            if (report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        public static void Validate() { Configure(); Debug.Log("[NightShift] validate ok"); }

#if UNITY_IOS
        [PostProcessBuild(100)]
        public static void OnPostprocess(BuildTarget target, string path)
        {
            if (target != BuildTarget.iOS) return;
            var plistPath = Path.Combine(path, "Info.plist"); var plist = new PlistDocument(); plist.ReadFromFile(plistPath);
            plist.root.SetBoolean("ITSAppUsesNonExemptEncryption", false);
            plist.root.SetBoolean("CADisableMinimumFrameDurationOnPhone", true);
            plist.root.SetBoolean("UIRequiresFullScreen", true);
            plist.WriteToFile(plistPath);
        }
#endif
    }
}
