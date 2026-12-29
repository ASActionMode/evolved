using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Command-line build entry points for native CI runners (Windows, macOS, iOS).
/// </summary>
public static class CIBuild
{
    public static void BuildWindows64()
    {
        Build(BuildTarget.StandaloneWindows64, NamedBuildTarget.Standalone, "build/StandaloneWindows64/evolved.exe");
    }

    public static void BuildOSX()
    {
        Build(BuildTarget.StandaloneOSX, NamedBuildTarget.Standalone, "build/StandaloneOSX/evolved.app");
    }

    public static void BuildIOS()
    {
        Build(BuildTarget.iOS, NamedBuildTarget.iOS, "build/iOS");
    }

    private static void Build(BuildTarget target, NamedBuildTarget namedTarget, string outputPath)
    {
        string[] scenes = EditorBuildSettings.scenes
            .Where(s => s.enabled)
            .Select(s => s.path)
            .ToArray();

        if (scenes.Length == 0)
        {
            Debug.LogError("[CIBuild] No enabled scenes found in EditorBuildSettings.");
            EditorApplication.Exit(1);
            return;
        }

        PlayerSettings.SetScriptingBackend(namedTarget, ScriptingImplementation.IL2CPP);

        string directory = target == BuildTarget.iOS
            ? outputPath
            : Path.GetDirectoryName(outputPath);

        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = outputPath,
            target = target,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary summary = report.summary;

        Debug.Log($"[CIBuild] {target} result={summary.result}, size={summary.totalSize} bytes, errors={summary.totalErrors}, warnings={summary.totalWarnings}");

        if (summary.result != BuildResult.Succeeded)
        {
            Debug.LogError($"[CIBuild] Build failed for {target}: {summary.result}");
            EditorApplication.Exit(1);
            return;
        }

        EditorApplication.Exit(0);
    }
}
