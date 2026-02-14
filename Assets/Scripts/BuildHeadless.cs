// using UnityEngine;
// using UnityEditor;

// #if UNITY_EDITOR
// public class BuildHeadless
// {
//     [MenuItem("Build/Headless Training Build")]
//     public static void BuildHeadlessTraining()
//     {
//     string[] scenes = { "Assets/Scenes/CoopPuzzleTraining.unity" };
        
//     BuildPlayerOptions buildOptions = new BuildPlayerOptions
//     {
//             scenes = scenes,
//             locationPathName = "builds/CoopPuzzleHeadless.exe",
//             target = BuildTarget.StandaloneWindows64,
//             subtarget = (int)StandaloneBuildSubtarget.Server, // headless/server build
//             options = BuildOptions.None
//     };
    
//     BuildPipeline.BuildPlayer(buildOptions);
//     Debug.Log("Headless build complete!");
//     }
// }
// #endif

// #if UNITY_STANDALONE_LINUX
// // BuildHeadless.cs (Linux headless)
// public class BuildHeadlessLinux
// {
//     [ContextMenu("Build/Build Headless Training")]
//     public static void BuildHeadlessTraining()
//     {
//         string[] scenes = { "Assets/Scenes/CoopPuzzleTraining.unity" };
//         BuildPlayerOptions buildOptions = new BuildPlayerOptions
//         {
//             scenes = scenes,
//             locationPathName = "builds/CoopPuzzleHeadless.x86_64",
//             target = BuildTarget.StandaloneLinux64,
//             subtarget = (int)StandaloneBuildSubtarget.Server,
//             options = BuildOptions.None
//         };
//         BuildPipeline.BuildPlayer(buildOptions);
//         Debug.Log("Linux headless build complete!");
//     }
// }
// #endif