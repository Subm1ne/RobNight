// Written with Claude: Windows 64-bit build of Rob Night into Builds/RobNight/.
using UnityEditor; using UnityEditor.Build.Reporting; using UnityEngine;
public static class BuildGame {
  public static string Run() {
    PlayerSettings.companyName = "Castamere Games"; PlayerSettings.productName = "Rob Night";
    PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow; PlayerSettings.defaultScreenWidth = 1920; PlayerSettings.defaultScreenHeight = 1080;
    PlayerSettings.runInBackground = false;
    var opts = new BuildPlayerOptions { scenes = new[] { "Assets/_Project/Scenes/SC_Mansion.unity" }, locationPathName = "Builds/RobNight/RobNight.exe",
                                        target = BuildTarget.StandaloneWindows64, options = BuildOptions.None };
    var r = BuildPipeline.BuildPlayer(opts);
    return $"{r.summary.result} errors={r.summary.totalErrors} size={r.summary.totalSize / (1024 * 1024)}MB time={r.summary.totalTime}";
  } }
