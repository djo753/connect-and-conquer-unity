#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

// Headless entry point for CLI/batchmode Android builds.
// Invoke with:  -executeMethod AndroidBuilder.BuildDebugApk
public static class AndroidBuilder
{
    // Built-in shaders referenced only from code via Shader.Find(...). Because nothing in a
    // built scene/asset references them, the player strips them, Shader.Find returns null at
    // runtime, and `new Material(null)` throws ArgumentNullException (parameter name: shader).
    // Keeping them in Graphics Settings > Always Included Shaders prevents the strip.
    static readonly string[] RequiredShaders =
    {
        "Sprites/Default",                       // Art.LineAlpha
        "Legacy Shaders/Particles/Additive",     // Art.Additive, Fx particle material
    };

    public static void BuildDebugApk()
    {
        try
        {
            EnsureAlwaysIncludedShaders();

            string[] scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled)
                .Select(s => s.path)
                .ToArray();

            if (scenes.Length == 0)
                throw new Exception("No enabled scenes in Build Settings.");

            // Emit a standalone APK rather than an App Bundle (.aab).
            EditorUserBuildSettings.buildAppBundle = false;

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string outputDir = Path.Combine(projectRoot, "Builds", "Android");
            Directory.CreateDirectory(outputDir);
            string apkPath = Path.Combine(outputDir, PlayerSettings.productName + "-debug.apk");

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = apkPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                // Development build => debuggable, profilable, signed with the Android debug keystore.
                options = BuildOptions.Development | BuildOptions.AllowDebugging
            };

            Debug.Log("[AndroidBuilder] Building " + scenes.Length + " scene(s) -> " + apkPath);
            foreach (var s in scenes) Debug.Log("[AndroidBuilder]   scene: " + s);

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log("[AndroidBuilder] BUILD SUCCEEDED: " + apkPath
                          + " (" + summary.totalSize + " bytes) in " + summary.totalTime);
                EditorApplication.Exit(0);
            }
            else
            {
                Debug.LogError("[AndroidBuilder] BUILD " + summary.result
                               + " with " + summary.totalErrors + " error(s).");
                EditorApplication.Exit(1);
            }
        }
        catch (Exception e)
        {
            Debug.LogError("[AndroidBuilder] Exception: " + e);
            EditorApplication.Exit(2);
        }
    }

    // Ensures RequiredShaders are in Graphics Settings > Always Included Shaders. Idempotent;
    // persists the change to ProjectSettings/GraphicsSettings.asset so all builds stay safe.
    static void EnsureAlwaysIncludedShaders()
    {
        SerializedObject so = new SerializedObject(GraphicsSettings.GetGraphicsSettings());
        SerializedProperty list = so.FindProperty("m_AlwaysIncludedShaders");

        HashSet<Shader> present = new HashSet<Shader>();
        for (int i = 0; i < list.arraySize; i++)
            if (list.GetArrayElementAtIndex(i).objectReferenceValue is Shader s)
                present.Add(s);

        bool changed = false;
        foreach (string name in RequiredShaders)
        {
            Shader shader = Shader.Find(name);
            if (shader == null)
            {
                Debug.LogWarning("[AndroidBuilder] Shader not found in Editor, cannot include: " + name);
                continue;
            }
            if (present.Contains(shader)) continue;

            int idx = list.arraySize;
            list.InsertArrayElementAtIndex(idx);
            list.GetArrayElementAtIndex(idx).objectReferenceValue = shader;
            present.Add(shader);
            changed = true;
            Debug.Log("[AndroidBuilder] Added to Always Included Shaders: " + name);
        }

        if (changed)
        {
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            Debug.Log("[AndroidBuilder] GraphicsSettings updated with required shaders.");
        }
        else
        {
            Debug.Log("[AndroidBuilder] Always Included Shaders already complete.");
        }
    }
}
#endif
