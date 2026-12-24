using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class ReleaseBuild
{
    private const string MainScenePath = "Assets/Scenes/Main.unity";

    public static void Windows()
    {
        string output = Path.Combine("Build", "CriticalImpulse.exe");
        Directory.CreateDirectory("Build");
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { MainScenePath },
            locationPathName = output,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException("Сборка Windows не удалась.");

        const string fontLicense = "IBM-Plex-Sans-OFL.txt";
        string licenses = Path.Combine("Build", "Licenses");
        Directory.CreateDirectory(licenses);
        File.Copy(Path.Combine("docs", "Licenses", fontLicense),
            Path.Combine(licenses, fontLicense), true);
        Debug.Log("RELEASE_BUILD_PASS: " + report.summary.totalSize);
    }

    public static void ValidateAndBuild()
    {
        GameValidation.Run();
        Windows();
    }
}
