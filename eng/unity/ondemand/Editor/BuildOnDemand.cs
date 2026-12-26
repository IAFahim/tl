using System;
using System.IO;
using System.Linq;
using OnDemandHost;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BuildOnDemand
{
    public static void Android()
    {
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "tl.ondemand");
        Build(BuildTarget.Android, NamedBuildTarget.Android, "Builds/OnDemand.apk", ScriptingImplementation.IL2CPP);
    }

    public static void Linux() => Build(BuildTarget.StandaloneLinux64, NamedBuildTarget.Standalone, "Builds/Linux/OnDemand.x86_64", ScriptingImplementation.IL2CPP);

    public static void Windows() => Build(BuildTarget.StandaloneWindows64, NamedBuildTarget.Standalone, "Builds/Windows/OnDemand.exe", ScriptingImplementation.IL2CPP);

    public static void WindowsCoreClr() => Build(BuildTarget.StandaloneWindows64, NamedBuildTarget.Standalone, "Builds/WindowsCoreClr/OnDemand.exe",
        Enum.GetValues(typeof(ScriptingImplementation)).Cast<ScriptingImplementation>().First(static b => b.ToString().IndexOf("CoreCLR", StringComparison.OrdinalIgnoreCase) >= 0));

    static bool SameInEditor()
    {
        var wrong = OnDemandRunner.Compare("editor", new JobHost(true));
        if (wrong != null) Debug.LogError("ONDEMAND FAILED " + wrong);
        return wrong == null;
    }

    static void Build(BuildTarget target, NamedBuildTarget named, string output, ScriptingImplementation backend)
    {
        if (!SameInEditor()) EditorApplication.Exit(1);
        const string scene = "Assets/OnDemand.unity";
        var made = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        new GameObject("OnDemand").AddComponent<OnDemandRunner>();
        EditorSceneManager.SaveScene(made, scene);
        PlayerSettings.SetScriptingBackend(named, backend);
        if (backend == ScriptingImplementation.IL2CPP) PlayerSettings.SetIl2CppCompilerConfiguration(named, Il2CppCompilerConfiguration.Release);
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { scene }, locationPathName = output, target = target });
        Debug.Log("ONDEMAND BUILD " + report.summary.result + " " + output);
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorApplication.Exit(1);
    }
}
