using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;

public static class BuildPlayerCheck
{
    public static string Main()
    {
        var output = Path.GetFullPath("../Builds/Verification/TrailCheck.app");
        var options = new BuildPlayerOptions
        {
            scenes = new[]
            {
                "Assets/Scenes/Trilha.unity"
            },
            target = BuildTarget.StandaloneOSX,
            locationPathName = output,
            extraScriptingDefines = new[]
            {
                "TRILHA_CHECK"
            }
        };
        var report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
            throw new System.Exception(report.summary.result.ToString());
        return output;
    }
}
