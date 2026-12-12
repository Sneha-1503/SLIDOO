#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
public static class RecoveryAndroidBuild
{
    public static void Build()
    {
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.GauravGo.Slidoo");
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
        PlayerSettings.Android.useCustomKeystore = false;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        EditorUserBuildSettings.buildAppBundle = false;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
        RecoverySetup.RestoreScene();
        AssetDatabase.SaveAssets();
        if (!GooglePlayServices.PlayServicesResolver.ResolveSync(true)) throw new Exception("Android dependency resolution failed");
        Directory.CreateDirectory("Builds");
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[]{"Assets/Scenes/SampleScene.unity"}, locationPathName="Builds/Slidoo-Recovery.apk", target=BuildTarget.Android, options=BuildOptions.None });
        File.WriteAllText("RecoveryEvidence/android-build.txt",report.summary.result+"; bytes="+report.summary.totalSize+"; errors="+report.summary.totalErrors);
        if (report.summary.result != BuildResult.Succeeded) throw new Exception("Recovery APK build failed");
    }
}
#endif
