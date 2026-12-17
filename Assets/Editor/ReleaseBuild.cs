using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Builds the Android App Bundle (.aab) to upload to Google Play, after
// checking the settings that Play requires or that cannot change after the
// first upload. Menu: Pixel Painter > Build for Google Play.
public static class ReleaseBuild
{
    const string OUTPUT_FOLDER = "Builds";
    const string APPLICATION_ID = "com.cvesters.pixelpainterchallenge";
    // Google Play's minimum target API level for new apps and updates.
    const int MIN_TARGET_SDK = 35;

    [MenuItem("Pixel Painter/Build for Google Play")]
    static void Build()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
        {
            EditorUtility.DisplayDialog("Build for Google Play",
                "Switch the active build profile to Android first (File > Build Profiles).", "OK");
            return;
        }

        var problems = FindProblems();
        if (problems.Count > 0)
        {
            EditorUtility.DisplayDialog("Build for Google Play",
                "Fix these first:\n\n- " + string.Join("\n- ", problems), "OK");
            return;
        }

        var version = PlayerSettings.bundleVersion;
        var code = PlayerSettings.Android.bundleVersionCode;
        if (!EditorUtility.DisplayDialog("Build for Google Play",
                $"Version {version}, version code {code}.\n\n"
                + "Google Play refuses a version code it has seen before, so raise it "
                + "(Player Settings > Other Settings) before building an update.",
                "Build", "Cancel"))
            return;

        EditorUserBuildSettings.buildAppBundle = true;
        EditorUserBuildSettings.development = false;
        // The symbol table of the native code (IL2CPP and Unity), inside the
        // bundle, so that Google Play shows crashes with function names.
        UnityEditor.Android.UserBuildSettings.DebugSymbols.level = Unity.Android.Types.DebugSymbolLevel.SymbolTable;
        UnityEditor.Android.UserBuildSettings.DebugSymbols.format = Unity.Android.Types.DebugSymbolFormat.IncludeInBundle;

        Directory.CreateDirectory(OUTPUT_FOLDER);
        var path = Path.Combine(OUTPUT_FOLDER, $"PixelPainterChallenge-{version}-{code}.aab");
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
            locationPathName = path,
            target = BuildTarget.Android,
            options = BuildOptions.None,
        });

        if (report.summary.result == BuildResult.Succeeded)
        {
            Debug.Log($"Built {path} ({report.summary.totalSize / (1024 * 1024)} MB)");
            if (!HasDebugSymbols(path))
                Debug.LogWarning("The bundle has no native debug symbols, so Google Play will show crashes without function names.");
            EditorUtility.RevealInFinder(path);
        }
        else
        {
            Debug.LogError($"Build for Google Play failed: {report.summary.result}");
        }
    }

    static bool HasDebugSymbols(string bundle)
    {
        using var zip = System.IO.Compression.ZipFile.OpenRead(bundle);
        return zip.Entries.Any(entry => entry.FullName.StartsWith("BUNDLE-METADATA/com.android.tools.build.debugsymbols/"));
    }

    static List<string> FindProblems()
    {
        var problems = new List<string>();

        if (PlayerSettings.GetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android) != APPLICATION_ID)
            problems.Add($"The application ID must be {APPLICATION_ID}: it cannot change after the first upload.");

        if (PlayerSettings.GetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android) != ScriptingImplementation.IL2CPP)
            problems.Add("Use IL2CPP as the scripting backend, which Google Play needs for 64-bit.");

        if ((PlayerSettings.Android.targetArchitectures & AndroidArchitecture.ARM64) == 0)
            problems.Add("Include ARM64 in the target architectures.");

        var target = PlayerSettings.Android.targetSdkVersion;
        if (target != AndroidSdkVersions.AndroidApiLevelAuto && (int)target < MIN_TARGET_SDK)
            problems.Add($"Target API level {MIN_TARGET_SDK} or higher, or Automatic (highest installed).");

        if (!PlayerSettings.Android.useCustomKeystore)
        {
            problems.Add("Sign with your upload key: turn on Custom Keystore in Player Settings > Publishing Settings. "
                + "Builds signed with the debug key are refused.");
        }
        else
        {
            if (!File.Exists(PlayerSettings.Android.keystoreName))
                problems.Add($"The keystore {PlayerSettings.Android.keystoreName} does not exist.");
            if (string.IsNullOrEmpty(PlayerSettings.Android.keyaliasName))
                problems.Add("Choose the key alias in Publishing Settings.");
            // Unity does not save the passwords, so they are empty after every restart of the Editor.
            if (string.IsNullOrEmpty(PlayerSettings.Android.keystorePass) || string.IsNullOrEmpty(PlayerSettings.Android.keyaliasPass))
                problems.Add("Enter the keystore and key passwords in Publishing Settings (Unity forgets them when it restarts).");
        }

        if (!EditorBuildSettings.scenes.Any(scene => scene.enabled))
            problems.Add("No scenes are in the build.");

        return problems;
    }
}
