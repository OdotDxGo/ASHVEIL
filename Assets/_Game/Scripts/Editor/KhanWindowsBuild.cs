using System;
using ForgottenKhan;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class KhanWindowsBuild
{
    public static void Run()
    {
        string output=Environment.GetEnvironmentVariable("KHAN_WINDOWS_OUTPUT");
        Build<AshTutorial>("Assets/_Game/Scenes/AshThreshold.unity",output);
        string kurgan=Environment.GetEnvironmentVariable("KHAN_WINDOWS_KURGAN_OUTPUT");
        if(!string.IsNullOrWhiteSpace(kurgan))Build<ChestMimic>("Assets/_Game/Scenes/ForgottenKhanKurgan.unity",kurgan);
    }
    private static void Build<T>(string scene,string output) where T:Component
    {
        if(string.IsNullOrWhiteSpace(output))throw new InvalidOperationException("Missing Windows output path");
        EditorSceneManager.OpenScene(scene);
        if(!UnityEngine.Object.FindFirstObjectByType<T>()||!UnityEngine.Object.FindFirstObjectByType<GuardianFirstPerson>())
            throw new InvalidOperationException("Main scene is incomplete");
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes=new[]{scene}, locationPathName=output,
            target=BuildTarget.StandaloneWindows64, options=BuildOptions.None
        });
        Debug.Log($"KHAN WINDOWS {scene} {report.summary.result} errors={report.summary.totalErrors} size={report.summary.totalSize}");
        if(report.summary.result!=BuildResult.Succeeded)throw new InvalidOperationException("Windows build failed");
    }
}
