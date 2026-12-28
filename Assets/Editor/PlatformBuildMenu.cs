using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class PlatformBuildMenu
{
    [MenuItem("Build/Release/Windows")]
    public static void Windows() => Build(BuildTarget.StandaloneWindows64);

    [MenuItem("Build/Release/macOS")]
    public static void Mac() => Build(BuildTarget.StandaloneOSX);

    [MenuItem("Build/Release/Android APK")]
    public static void AndroidApk() => Build(BuildTarget.Android);

    [MenuItem("Build/Release/Android AAB")]
    public static void AndroidAab() => Build(BuildTarget.Android, true);

    [MenuItem("Build/Release/iOS Xcode")]
    public static void Ios() => Build(BuildTarget.iOS);

    // Batch mode entry points. Launch Unity with the matching -buildTarget.
    public static void BuildWindows() => Windows();
    public static void BuildMac() => Mac();
    public static void BuildAndroidApk() => AndroidApk();
    public static void BuildAndroidAab() => AndroidAab();
    public static void BuildIos() => Ios();

    private static void Build(BuildTarget target, bool appBundle = false)
    {
        var group = BuildPipeline.GetBuildTargetGroup(target);
        if (!BuildPipeline.IsBuildTargetSupported(group, target))
            throw new BuildFailedException($"{target} の Unity Build Support をインストールしてください。");
        if (EditorUserBuildSettings.activeBuildTarget != target)
            throw new BuildFailedException($"先に Build Profiles で {target} に切り替えてください。");
        var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        if (scenes.Length == 0) throw new BuildFailedException("有効なビルドシーンがありません。");

        var label = target == BuildTarget.Android ? (appBundle ? "Android-AAB" : "Android-APK") : target.ToString();
        var folder = Path.GetFullPath(Path.Combine("Build", "Release", label,
            DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")));
        Directory.CreateDirectory(folder);
        var name = target == BuildTarget.StandaloneWindows64 ? "HairMan.exe" :
            target == BuildTarget.StandaloneOSX ? "HairMan.app" :
            target == BuildTarget.Android ? (appBundle ? "HairMan.aab" : "HairMan.apk") : "Xcode";
        bool previousBundle = EditorUserBuildSettings.buildAppBundle;
        try
        {
            if (target == BuildTarget.Android) EditorUserBuildSettings.buildAppBundle = appBundle;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                target = target,
                locationPathName = Path.Combine(folder, name),
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"Build failed: {report.summary.result}");
            Debug.Log($"Build succeeded: {folder}");
        }
        finally
        {
            if (target == BuildTarget.Android) EditorUserBuildSettings.buildAppBundle = previousBundle;
        }
    }
}

// Check the actual build scenes, including disabled objects and nested prefabs.
internal sealed class OfflineSceneCheck : IProcessSceneWithReport
{
    public int callbackOrder => 0;

    public void OnProcessScene(UnityEngine.SceneManagement.Scene scene, BuildReport report)
    {
        if (report == null) return;
        foreach (var root in scene.GetRootGameObjects())
            if (root.GetComponentInChildren<unityroom.Api.UnityroomApiClient>(true) != null)
                throw new BuildFailedException($"{scene.path} に UnityroomApiClient が残っています。配布前に外してください。");
    }
}
