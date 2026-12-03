/*
 * License: 5G-MAG Public License (v1.0)
 * Author: Nils Duval (MotionSpell)
 * Copyright: (C) 2026 MotionSpell
 *
 * For full license terms please see the LICENSE file distributed with this
 * program. If this file is missing then the license can be retrieved from
 * https://www.5g-mag.com/license.
 */

using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Command-line build of the Android app, for tools/build-android.sh:
//
//   Unity -batchmode -quit -projectPath . -buildTarget Android -executeMethod BuildCli.BuildAndroid \
//         [-buildOutput <apk>] [-development] [-quest]
//
// Without -quest: the phone app (ARCore loader). With -quest: the Meta Quest app (OpenXR loader with the Meta Quest feature).
// Both build the XRScenePlayer scene; on a headset the XR Scene Player switches to its headset mode by itself. Phones and the Quest
// share the Android build target: the build sets the project up for the device it builds for (as the XR Scene Player menu
// does, see AndroidXRTarget) and sets it back to the device chosen before afterwards. The editor exits with code 0 when the
// build succeeds and 1 otherwise.
public static class BuildCli
{
    private const string DefaultOutput = "Build/phone/rt-xr-unity-player.apk";
    private const string DefaultQuestOutput = "Build/quest/rt-xr-unity-player-quest.apk";

    public static void BuildAndroid()
    {
        int code = 1;
        bool quest = HasArg("-quest");
        AndroidXRDevice previous = AndroidXRTarget.Current;
        AndroidXRDevice device = quest ? AndroidXRDevice.Quest : AndroidXRDevice.Phone;
        bool switched = false;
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
            switched = true;
            if (!AndroidXRTarget.Apply(device)) return;
            string dir = Path.GetDirectoryName(Path.GetFullPath(output));
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            var options = new BuildPlayerOptions
            {
                scenes = new[] { AndroidXRTarget.Scene },
                locationPathName = output,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = development ? BuildOptions.Development : BuildOptions.None,
            };
            Debug.Log("BuildCli: building " + AndroidXRTarget.Scene + (quest ? " for Meta Quest (OpenXR)" : " for phones (ARCore)") + " to " + output +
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
            bool restore = switched && previous != device &&
                           (previous == AndroidXRDevice.Phone || previous == AndroidXRDevice.Quest);
            if (restore && !AndroidXRTarget.Apply(previous)) code = 1;
            EditorApplication.Exit(code);
        }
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
