using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Command line builds for every platform, see tools/build.sh.
///   Unity -batchmode -quit -projectPath game -buildTarget WebGL -executeMethod BuildGame.Web
/// Players go to $GAME_BUILD_DIR.
/// </summary>
public static class BuildGame
{
    static string OutDir => Environment.GetEnvironmentVariable("GAME_BUILD_DIR") is { Length: > 0 } d ? d : Path.GetFullPath(Path.Combine(Application.dataPath, "../../build/release"));
    const string FileName = "HotMitts";

    public static void Web()
    {
        // Plain files: GitHub Pages compresses the program while sending it, and the browser compiles it while it arrives.
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled; PlayerSettings.WebGL.decompressionFallback = false; PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly; PlayerSettings.WebGL.initialMemorySize = 256;
        PlayerSettings.WebGL.powerPreference = WebGLPowerPreference.HighPerformance;
        var quick = Environment.GetEnvironmentVariable("GAME_WEB_CODE");
        PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.WebGL, quick == "BuildTimes" ? Il2CppCodeGeneration.OptimizeSize : Il2CppCodeGeneration.OptimizeSpeed);
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.High);
        // The Web module may not be installed, so this setting is reached by name.
        var web = Type.GetType("UnityEditor.WebGL.UserBuildSettings, UnityEditor.WebGL.Extensions")?.GetProperty("codeOptimization");
        web?.SetValue(null, Enum.Parse(web.PropertyType, quick ?? "RuntimeSpeed"));
        var to = Path.Combine(OutDir, "web"); if (Directory.Exists(to)) Directory.Delete(to, true);
        Run(BuildTarget.WebGL, BuildTargetGroup.WebGL, to); Pack(to);
    }

    /// <summary>Gets a finished web build ready for a host such as GitHub Pages.</summary>
    public static void Pack(string to)
    {
        // The host does not compress the data file, so it is packed here. The page unpacks it and needs its real size.
        string files = Path.Combine(to, "Build"), data = Path.Combine(files, "web.data"), page = Path.Combine(to, "index.html");
        if (!File.Exists(data) || !File.ReadAllText(page).Contains("size: 0,")) return;
        var size = new FileInfo(data).Length;
        using (var from = File.OpenRead(data)) using (var file = File.Create(data + ".pack")) using (var zip = new GZipStream(file, System.IO.Compression.CompressionLevel.SmallestSize)) from.CopyTo(zip);
        File.Delete(data);

        // Browsers keep what they know for some minutes without asking. Under the same address a new release would run the old program with the new data, so every build gets addresses of its own.
        using var sum = System.Security.Cryptography.IncrementalHash.CreateHash(System.Security.Cryptography.HashAlgorithmName.SHA256);
        foreach (var f in Directory.GetFiles(files).OrderBy(f => f, StringComparer.Ordinal).Append(Path.Combine(to, "page.js")).Append(Path.Combine(to, "page.css"))) sum.AppendData(File.ReadAllBytes(f));
        var id = BitConverter.ToString(sum.GetHashAndReset(), 0, 5).Replace("-", "").ToLowerInvariant(); Directory.Move(files, $"{files}-{id}");
        File.WriteAllText(page, File.ReadAllText(page).Replace("size: 0,", $"size: {size},").Replace("\"Build/", $"\"Build-{id}/").Replace("./page.js", $"./page.js?v={id}").Replace("./page.css", $"./page.css?v={id}"));
    }

    public static void Mac() => Run(BuildTarget.StandaloneOSX, BuildTargetGroup.Standalone, Path.Combine(OutDir, "mac", PlayerSettings.productName + ".app"));
    public static void Windows() => Run(BuildTarget.StandaloneWindows64, BuildTargetGroup.Standalone, Path.Combine(OutDir, "windows", FileName + ".exe"));
    public static void Linux() => Run(BuildTarget.StandaloneLinux64, BuildTargetGroup.Standalone, Path.Combine(OutDir, "linux", FileName + ".x86_64"));

    public static void Android()
    {
        var store = Environment.GetEnvironmentVariable("ANDROID_KEYSTORE");
        if (!string.IsNullOrEmpty(store))
        {
            PlayerSettings.Android.useCustomKeystore = true; PlayerSettings.Android.keystoreName = store; PlayerSettings.Android.keystorePass = Environment.GetEnvironmentVariable("ANDROID_KEYSTORE_PASS");
            PlayerSettings.Android.keyaliasName = Environment.GetEnvironmentVariable("ANDROID_KEY_ALIAS"); PlayerSettings.Android.keyaliasPass = Environment.GetEnvironmentVariable("ANDROID_KEYSTORE_PASS");
        }
        EditorUserBuildSettings.buildAppBundle = false;
        try { Run(BuildTarget.Android, BuildTargetGroup.Android, Path.Combine(OutDir, "android", FileName + ".apk")); }
        finally { PlayerSettings.Android.useCustomKeystore = false; PlayerSettings.Android.keystoreName = ""; PlayerSettings.Android.keyaliasName = ""; }
    }

    public static void iOS() { PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK; Run(BuildTarget.iOS, BuildTargetGroup.iOS, Path.Combine(OutDir, "ios")); }

    public static void iOSSimulator()
    {
        PlayerSettings.iOS.sdkVersion = iOSSdkVersion.SimulatorSDK;
        try { Run(BuildTarget.iOS, BuildTargetGroup.iOS, Path.Combine(OutDir, "ios-simulator")); } finally { PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK; }
    }

    static void Run(BuildTarget target, BuildTargetGroup group, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)); var started = DateTime.Now;
        bool dev = Environment.GetEnvironmentVariable("GAME_BUILD_DEV") == "1"; PlayerSettings.forceSingleInstance = !(Environment.GetEnvironmentVariable("GAME_DEFINES") ?? "").Contains("ROBOT");   // robots may play side by side
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(), locationPathName = path, target = target, targetGroup = group,
            options = dev ? BuildOptions.Development : BuildOptions.None,
            extraScriptingDefines = (Environment.GetEnvironmentVariable("GAME_DEFINES") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries),
        });
        var s = report.summary;
        Debug.Log($"[BuildGame] {target} {s.result} size={s.totalSize / 1048576f:0.0}MB errors={s.totalErrors} warnings={s.totalWarnings} time={(DateTime.Now - started).TotalSeconds:0}s -> {path}");
        if (s.result != BuildResult.Succeeded && Application.isBatchMode) EditorApplication.Exit(1);
        if (s.result != BuildResult.Succeeded) throw new BuildFailedException($"{target} build failed");
    }
}
