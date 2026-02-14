using UnityEditor;
using UnityEngine;

/// <summary>
/// Editor build helpers to produce headless builds for training.
/// Place this file under Assets/Editor so it's only compiled into the Editor.
/// </summary>
public static class BuildHeadless
{
    [MenuItem("Build/Headless Windows Build")]
    public static void BuildHeadlessWindows()
    {
        string[] scenes = { "Assets/Scenes/CoopPuzzleTraining.unity" };

        BuildPlayerOptions buildOptions = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = "builds/CoopPuzzleHeadless.exe",
            target = BuildTarget.StandaloneWindows64,
            subtarget = (int)StandaloneBuildSubtarget.Server,
            options = BuildOptions.None
        };

        BuildPipeline.BuildPlayer(buildOptions);
        Debug.Log("Windows headless build complete: builds/CoopPuzzleHeadless.exe");
    }

    [MenuItem("Build/Headless Linux Build")]
    public static void BuildHeadlessLinux()
    {
        string[] scenes = { "Assets/Scenes/CoopPuzzleTraining.unity" };

        BuildPlayerOptions buildOptions = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = "builds/CoopPuzzleHeadless.x86_64",
            target = BuildTarget.StandaloneLinux64,
            subtarget = (int)StandaloneBuildSubtarget.Server,
            options = BuildOptions.None
        };

        BuildPipeline.BuildPlayer(buildOptions);
        Debug.Log("Linux headless build complete: builds/CoopPuzzleHeadless.x86_64");
    }
}
