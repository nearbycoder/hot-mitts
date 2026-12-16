using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Every project setting in one place, so nothing depends on what somebody once clicked in a window.
/// Menu "Hot Mitts/Set up project", or: tools/editor.sh call SetUp.Run
/// </summary>
public static class SetUp
{
    public const string Company = "Nearby Games", Product = "Hot Mitts", Id = "com.nearbycoder.hotmitts", Version = "1.0.0";
    public const string Main = "Assets/Main.unity";

    [MenuItem("Hot Mitts/Set up project")]
    public static void Run()
    {
        EditorSettings.enterPlayModeOptionsEnabled = true; EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.None; Names(); Screens(); Phones(); Pipelines(); Physics(); Sounds(); Scene(); Icons();
        AssetDatabase.SaveAssets(); Debug.Log("Project set up");
    }

    static void Names()
    {
        PlayerSettings.companyName = Company; PlayerSettings.productName = Product; PlayerSettings.bundleVersion = Version;
        foreach (var t in new[] { NamedBuildTarget.Standalone, NamedBuildTarget.Android, NamedBuildTarget.iOS }) PlayerSettings.SetApplicationIdentifier(t, Id);
        PlayerSettings.SplashScreen.show = false; PlayerSettings.SplashScreen.showUnityLogo = false; PlayerSettings.SplashScreen.backgroundColor = new Color32(22, 38, 66, 255);
    }

    static void Screens()
    {
        PlayerSettings.colorSpace = ColorSpace.Linear;
        // 1 is "Input System Package (New)". New projects start with 0, the old input: then buttons on the screen work, but no key, mouse button or gamepad ever reaches the game.
        var input = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]); input.FindProperty("activeInputHandler").intValue = 1; input.ApplyModifiedPropertiesWithoutUndo();
        PlayerSettings.defaultScreenWidth = 1600; PlayerSettings.defaultScreenHeight = 900; PlayerSettings.defaultWebScreenWidth = 1600; PlayerSettings.defaultWebScreenHeight = 900;
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow; PlayerSettings.resizableWindow = true; PlayerSettings.allowFullscreenSwitch = true; PlayerSettings.runInBackground = false; PlayerSettings.forceSingleInstance = true;
        PlayerSettings.macRetinaSupport = true; PlayerSettings.gcIncremental = true; PlayerSettings.stripEngineCode = true;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true; PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        if (Directory.Exists("Assets/WebGLTemplates/Mitts")) PlayerSettings.WebGL.template = "PROJECT:Mitts";
    }

    static void Phones()
    {
        PlayerSettings.Android.bundleVersionCode = 1; PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64; PlayerSettings.Android.renderOutsideSafeArea = true; PlayerSettings.Android.startInFullscreen = true;
        PlayerSettings.iOS.buildNumber = "1"; PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneAndiPad; PlayerSettings.iOS.requiresFullScreen = true; PlayerSettings.iOS.hideHomeButton = false;
        PlayerSettings.iOS.deferSystemGesturesMode = UnityEngine.iOS.SystemGestureDeferMode.All; PlayerSettings.statusBarHidden = true; PlayerSettings.accelerometerFrequency = 0;
        foreach (var t in new[] { NamedBuildTarget.Android, NamedBuildTarget.iOS, NamedBuildTarget.WebGL }) { PlayerSettings.SetScriptingBackend(t, ScriptingImplementation.IL2CPP); PlayerSettings.SetManagedStrippingLevel(t, ManagedStrippingLevel.Medium); }
    }

    /// <summary>Two looks: "Full" for computers and "Lite" for phones. The game picks one when it starts.</summary>
    static void Pipelines()
    {
        Directory.CreateDirectory("Assets/Settings");
        var full = Pipeline("Full", 4, 2048, 2, 70, true, 1f, true);
        var lite = Pipeline("Lite", 2, 1024, 1, 34, true, .8f, false);
        GraphicsSettings.defaultRenderPipeline = full;
        var q = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]); var list = q.FindProperty("m_QualitySettings"); list.arraySize = 2;
        for (int i = 0; i < 2; i++)
        {
            var one = list.GetArrayElementAtIndex(i); one.FindPropertyRelative("name").stringValue = i == 0 ? "Lite" : "Full"; one.FindPropertyRelative("vSyncCount").intValue = 1; one.FindPropertyRelative("customRenderPipeline").objectReferenceValue = i == 0 ? lite : full;
            one.FindPropertyRelative("softParticles").boolValue = false; one.FindPropertyRelative("realtimeReflectionProbes").boolValue = false; one.FindPropertyRelative("anisotropicTextures").intValue = 1; one.FindPropertyRelative("lodBias").floatValue = i == 0 ? 1f : 2f; one.FindPropertyRelative("globalTextureMipmapLimit").intValue = 0;
            var not = one.FindPropertyRelative("excludedTargetPlatforms"); if (not != null) not.ClearArray();
        }
        q.FindProperty("m_CurrentQuality").intValue = 1; var per = q.FindProperty("m_PerPlatformDefaultQuality");
        if (per != null) for (int i = 0; i < per.arraySize; i++) { var e = per.GetArrayElementAtIndex(i); var n = e.FindPropertyRelative("first").stringValue; e.FindPropertyRelative("second").intValue = n is "Android" or "iPhone" or "iOS" ? 0 : 1; }
        q.ApplyModifiedPropertiesWithoutUndo();
        GraphicsSettings.lightsUseLinearIntensity = true; GraphicsSettings.lightsUseColorTemperature = false;
    }

    static UniversalRenderPipelineAsset Pipeline(string name, int msaa, int shadows, int cascades, float distance, bool hdr, float scale, bool soft)
    {
        string rendererPath = $"Assets/Settings/{name}Renderer.asset", pipePath = $"Assets/Settings/{name}.asset";
        var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
        if (!data) { data = ScriptableObject.CreateInstance<UniversalRendererData>(); AssetDatabase.CreateAsset(data, rendererPath); ResourceReloader.TryReloadAllNullIn(data, UniversalRenderPipelineAsset.packagePath); }
        if (!data.postProcessData) data.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
        EditorUtility.SetDirty(data);
        var pipe = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipePath);
        if (!pipe) { pipe = UniversalRenderPipelineAsset.Create(data); AssetDatabase.CreateAsset(pipe, pipePath); }
        pipe.supportsHDR = hdr; pipe.msaaSampleCount = msaa; pipe.supportsCameraDepthTexture = false; pipe.supportsCameraOpaqueTexture = false; pipe.renderScale = scale; pipe.useSRPBatcher = true;
        pipe.shadowDistance = distance; pipe.shadowCascadeCount = cascades; pipe.mainLightShadowmapResolution = shadows; if (cascades == 2) pipe.cascade2Split = .28f; pipe.shadowDepthBias = 1.2f; pipe.shadowNormalBias = .8f;
        var so = new SerializedObject(pipe);
        void Set(string prop, int v) { var p = so.FindProperty(prop); if (p == null) return; if (p.propertyType == SerializedPropertyType.Boolean) p.boolValue = v != 0; else p.intValue = v; }
        Set("m_MainLightRenderingMode", 1); Set("m_MainLightShadowsSupported", 1); Set("m_AdditionalLightsRenderingMode", 0); Set("m_AdditionalLightShadowsSupported", 0); Set("m_SoftShadowsSupported", soft ? 1 : 0); Set("m_SoftShadowQuality", 2); Set("m_AnyShadowsSupported", 1);
        Set("m_SupportsTerrainHoles", 0); Set("m_MixedLightingSupported", 0); Set("m_SupportsLightCookies", 0); Set("m_SupportsLightLayers", 0); Set("m_UseAdaptivePerformance", 0); Set("m_SupportDataDrivenLensFlare", 0); Set("m_SupportScreenSpaceLensFlare", 0); Set("m_EnableLODCrossFade", 0); Set("m_ReflectionProbeBlending", 0); Set("m_ReflectionProbeBoxProjection", 0); Set("m_ReflectionProbeAtlas", 0);
        Set("m_ColorGradingLutSize", 32);
        so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(pipe);
        return pipe;
    }

    static void Physics()
    {
        var d = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/DynamicsManager.asset")[0]);
        void Set(string n, Action<SerializedProperty> f) { var p = d.FindProperty(n); if (p != null) f(p); }
        Set("m_Gravity", p => p.vector3Value = new Vector3(0, -19f, 0)); Set("m_SleepThreshold", p => p.floatValue = .06f); Set("m_DefaultSolverIterations", p => p.intValue = 4); Set("m_AutoSyncTransforms", p => p.boolValue = false); Set("m_ReuseCollisionCallbacks", p => p.boolValue = true);
        d.ApplyModifiedPropertiesWithoutUndo();
        var t = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TimeManager.asset")[0]);
        var m = t.FindProperty("Maximum Allowed Timestep"); if (m != null) m.floatValue = .06f; t.ApplyModifiedPropertiesWithoutUndo();
        var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]); var layers = tags.FindProperty("layers");
        // Keep in step with Layers.cs
        string[] names = { "Ground", "Ice", "Loose", "Hero", "Props", "Helper", "Trigger", "Slim" }; for (int i = 0; i < names.Length; i++) layers.GetArrayElementAtIndex(8 + i).stringValue = names[i];
        tags.ApplyModifiedPropertiesWithoutUndo();
    }

    static void Sounds()
    {
        var a = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/AudioManager.asset")[0]);
        void Set(string name, int v) { var p = a.FindProperty(name); if (p != null) p.intValue = v; }
        Set("m_DSPBufferSize", 512); Set("m_RequestedDSPBufferSize", 512); Set("m_RealVoiceCount", 40); Set("m_VirtualVoiceCount", 128); a.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>The game builds itself in code: the scene holds one object.</summary>
    static void Scene()
    {
        var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var type = Type.GetType("HotMitts.Boot, HotMitts"); if (type != null) new GameObject("Hot Mitts", type);
        RenderSettings.skybox = null; RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
        EditorSceneManager.SaveScene(s, Main);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Main, true) };
    }

    static void Icons()
    {
        Texture2D Pic(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Icons/{n}.png");
        var whole = Pic("app"); if (!whole) return;
        foreach (var t in new[] { NamedBuildTarget.Unknown, NamedBuildTarget.Standalone, NamedBuildTarget.iOS })
        {
            var sizes = t == NamedBuildTarget.Unknown ? new[] { 128 } : PlayerSettings.GetIconSizes(t, IconKind.Application); var all = new Texture2D[sizes.Length];
            for (int i = 0; i < all.Length; i++) all[i] = t == NamedBuildTarget.Standalone && Pic("icon_mac") ? Pic("icon_mac") : whole;
            PlayerSettings.SetIcons(t, all, IconKind.Application);
        }
        foreach (var kind in PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android))
        {
            var icons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kind);
            foreach (var i in icons) { if (i.maxLayerCount >= 3) i.SetTextures(Pic("app_back"), Pic("app_fore"), Pic("app_mono")); else if (i.maxLayerCount == 2) i.SetTextures(Pic("app_back"), Pic("app_fore")); else i.SetTexture(Pic("icon_mac") ?? whole); }
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, kind, icons);
        }
    }
}
