/*
 * License: 5G-MAG Public License (v1.0)
 * Copyright: (C) 2026 5G-MAG Association
 *
 * For full license terms please see the LICENSE file distributed with this
 * program. If this file is missing then the license can be retrieved from
 * https://www.5g-mag.com/license.
 */

using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;

// Command-line build of the Android app, for tools/build-android.sh:
//
//   Unity -batchmode -quit -projectPath . -buildTarget Android -executeMethod BuildCli.BuildAndroid \
//         [-buildOutput <apk>] [-development] [-quest]
//
// Without -quest: the phone app (ARCore loader). With -quest: the Meta Quest app (OpenXR loader with the Meta Quest feature).
// Both build the MobileXR scene; on a headset the XR Scene Player switches to its headset mode by itself. Phones and the Quest
// share the Android build target, whose XR loader list is saved in the project with ARCore: a Quest build sets OpenXR for the
// build and puts ARCore back afterwards. The scene is given here, so the build does not depend on the Scenes In Build list
// saved in the project. The editor exits with code 0 when the build succeeds and 1 otherwise.
public static class BuildCli
{
    private const string Scene = "Assets/Scenes/MobileXR.unity";
    private const string DefaultOutput = "Build/mobilexr/rt-xr-unity-player.apk";
    private const string DefaultQuestOutput = "Build/quest/rt-xr-unity-player-quest.apk";
    private const string ARCoreLoader = "UnityEngine.XR.ARCore.ARCoreLoader";
    private const string OpenXRLoader = "UnityEngine.XR.OpenXR.OpenXRLoader";

    public static void BuildAndroid()
    {
        int code = 1;
        bool quest = HasArg("-quest");
        bool loaderSwapped = false;
        try
        {
            string output = Arg("-buildOutput") ?? (quest ? DefaultQuestOutput : DefaultOutput);
            bool development = HasArg("-development");

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android &&
                !EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
            {
                Debug.LogError("BuildCli: could not switch the active build target to Android");
                return;
            }
            if (quest)
            {
                loaderSwapped = true;
                if (!SetAndroidLoader(OpenXRLoader, ARCoreLoader)) return;
            }
            string dir = Path.GetDirectoryName(Path.GetFullPath(output));
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            var options = new BuildPlayerOptions
            {
                scenes = new[] { Scene },
                locationPathName = output,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = development ? BuildOptions.Development : BuildOptions.None,
            };
            Debug.Log("BuildCli: building " + Scene + (quest ? " for Meta Quest (OpenXR)" : " for phones (ARCore)") + " to " + output +
                      (development ? " (development)" : ""));
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary s = report.summary;
            long apk = File.Exists(output) ? new FileInfo(output).Length : 0;
            Debug.Log("BuildCli: " + s.result + ", APK " + (apk / (1024f * 1024f)).ToString("0.0") + " MB, " +
                      s.totalTime.TotalSeconds.ToString("0") + " s, " + s.totalErrors + " errors, " + s.totalWarnings + " warnings");
            if (s.result == BuildResult.Succeeded) code = 0;
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
        }
        finally
        {
            if (loaderSwapped && !SetAndroidLoader(ARCoreLoader, OpenXRLoader)) code = 1;
            EditorApplication.Exit(code);
        }
    }

    // Makes `use` the only one of the two loaders assigned to the Android build target, and saves the XR settings.
    private static bool SetAndroidLoader(string use, string drop)
    {
        var general = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Android);
        var manager = general != null ? general.AssignedSettings : null;
        if (manager == null)
        {
            Debug.LogError("BuildCli: no XR settings for the Android build target");
            return false;
        }
        XRPackageMetadataStore.RemoveLoader(manager, drop, BuildTargetGroup.Android);
        if (!XRPackageMetadataStore.AssignLoader(manager, use, BuildTargetGroup.Android))
        {
            Debug.LogError("BuildCli: could not assign the XR loader " + use + " to Android");
            return false;
        }
        EditorUtility.SetDirty(manager);
        AssetDatabase.SaveAssets();
        Debug.Log("BuildCli: Android XR loader " + use);
        return true;
    }

    private static string Arg(string name)
    {
        string[] args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
            if (args[i] == name) return args[i + 1];
        return null;
    }

    private static bool HasArg(string name)
    {
        return Array.IndexOf(Environment.GetCommandLineArgs(), name) >= 0;
    }
}
