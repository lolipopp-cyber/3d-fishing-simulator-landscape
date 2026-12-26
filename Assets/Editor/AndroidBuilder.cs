using System;
using System.IO;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEngine;

/// <summary>Builds the landscape APK. SDK, NDK, and JDK paths may come from environment variables.</summary>
public static class AndroidBuilder
{
    [MenuItem("Fishing/3. Build Android APK")]
    public static void Build()
    {
        void Use(string env, Action<string> set) { var v = Environment.GetEnvironmentVariable(env); if (!string.IsNullOrEmpty(v)) set(v); }
        Use("FISHING_SDK", v => AndroidExternalToolsSettings.sdkRootPath = v);
        Use("FISHING_NDK", v => AndroidExternalToolsSettings.ndkRootPath = v);
        Use("FISHING_JDK", v => AndroidExternalToolsSettings.jdkRootPath = v);
        Debug.Log($"TOOLS sdk={AndroidExternalToolsSettings.sdkRootPath} ndk={AndroidExternalToolsSettings.ndkRootPath} jdk={AndroidExternalToolsSettings.jdkRootPath}");

        // Mono needs no NDK but only runs on phones that still support 32-bit apps
        bool mono = Environment.GetEnvironmentVariable("FISHING_MONO") == "1";
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, mono ? ScriptingImplementation.Mono2x : ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = mono ? AndroidArchitecture.ARMv7 : AndroidArchitecture.ARM64;
        PlayerSettings.Android.bundleVersionCode = 2;
        PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;
        EditorUserBuildSettings.buildAppBundle = false;
        EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;

        const string dir = "Build/v2.0.0";
        Directory.CreateDirectory(dir);
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Main.unity" }, locationPathName = dir + (mono ? "/DermagaSenja-v2.0.0-armv7.apk" : "/DermagaSenja-v2.0.0.apk"),
            target = BuildTarget.Android, targetGroup = BuildTargetGroup.Android, options = BuildOptions.CompressWithLz4HC
        });
        Debug.Log($"BUILD_{r.summary.result} errors={r.summary.totalErrors} size={r.summary.totalSize / 1048576}MB time={r.summary.totalTime}");
        if (Application.isBatchMode) EditorApplication.Exit(r.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
    }
}
