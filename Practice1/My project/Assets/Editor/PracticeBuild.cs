using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;

public static class PracticeBuild
{
    [MenuItem("Practice 01/Build Windows player")]
    public static void Build()
    {
        if (EditorApplication.isPlaying) return;
        Directory.CreateDirectory("Build");
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/01-CannonAndTargets.unity" },
            locationPathName = "Build/Practice01.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        });
        File.WriteAllText("Documentation/player-build.txt",
            $"{report.summary.result}; errors={report.summary.totalErrors}; warnings={report.summary.totalWarnings}; size={report.summary.totalSize} bytes; duration={report.summary.totalTime}");
    }
}
