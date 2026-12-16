using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class PlaytestBuild
{
    public static void Run()
    {
        PlayerSettings.companyName = "SaucerAnts QA";
        PlayerSettings.productName = "Ant Passage Playtest";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.saucerants.playtest");
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.macRetinaSupport = false;
        PlayerSettings.runInBackground = true;

        var report = BuildPipeline.BuildPlayer(new[] { "Assets/Scenes/KarincaAtolyesi.unity" },
            "Harness.app", BuildTarget.StandaloneOSX, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
    }
}
