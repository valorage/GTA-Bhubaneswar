using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BuildWebGL
{
    public static void Run()
    {
        string output = Environment.GetEnvironmentVariable("GTA_WEBGL_OUTPUT");
        if (string.IsNullOrWhiteSpace(output))
            throw new InvalidOperationException("Set GTA_WEBGL_OUTPUT to the WebGL output directory.");

        string scene = "Assets/Scenes/WebGLBuild.unity";
        string sceneFile = Path.Combine(Application.dataPath, "Scenes", "WebGLBuild.unity");
        Directory.CreateDirectory(Path.GetDirectoryName(sceneFile));
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        if (!EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), sceneFile))
            throw new InvalidOperationException("Could not create the temporary WebGL scene.");
        AssetDatabase.ImportAsset(scene, ImportAssetOptions.ForceSynchronousImport);
        AssetDatabase.SaveAssets();
        Directory.CreateDirectory(output);

        // Avoid requiring special Content-Encoding headers from the Spring Boot static server.
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
        PlayerSettings.WebGL.decompressionFallback = false;

        var options = new BuildPlayerOptions
        {
            scenes = new[] { scene },
            locationPathName = Path.GetFullPath(output),
            target = BuildTarget.WebGL,
            // GTA_WEBGL_DEV=1 makes a development build: crash messages then show real function names.
            options = Environment.GetEnvironmentVariable("GTA_WEBGL_DEV") == "1" ? BuildOptions.Development : BuildOptions.None,
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException("WebGL build failed: " + report.summary.result);

        Debug.Log("WebGL build succeeded: " + options.locationPathName);
    }
}


