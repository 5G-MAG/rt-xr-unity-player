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
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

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

    // Linux x86_64 player (headset mode through the rt.xr.openxr-linux provider), for tools/build-linux.sh:
    //
    //   Unity -batchmode -quit -projectPath . -buildTarget Linux64 -executeMethod BuildCli.BuildLinux \
    //         [-buildOutput Build/linux/XRScenePlayer.x86_64] [-development] [-noXR]
    //
    // Windows, macOS and Linux share the Standalone XR loader list, which holds Unity's OpenXRLoader (no Linux support).
    // For the build, the list holds only OpenXRLinuxLoader (or nothing with -noXR); it is restored afterwards, so the
    // Windows build keeps Unity's loader. The Linux graphics API is set to Vulkan only, which the provider needs.
    private const string LinuxLoaderType = "rt.xr.openxr.linux.OpenXRLinuxLoader";
    private const string LinuxLoaderAsset = "Assets/XR/Loaders/OpenXRLinuxLoader.asset";
    private const string DefaultLinuxOutput = "Build/linux/XRScenePlayer.x86_64";

    public static void BuildLinux()
    {
        int code = 1;
        // the loaders to put back, as asset paths: BuildPlayer reloads assets, so loader objects kept across it are stale
        List<string> savedLoaders = null;
        try
        {
            string output = Arg("-buildOutput") ?? DefaultLinuxOutput;
            bool development = HasArg("-development");
            bool noXr = HasArg("-noXR");

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneLinux64 &&
                !EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneLinux64))
            {
                Debug.LogError("BuildCli: could not switch the active build target to StandaloneLinux64");
                return;
            }
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneLinux64, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneLinux64, new[] { GraphicsDeviceType.Vulkan });

            var manager = StandaloneXRManager();
            if (manager == null)
            {
                Debug.LogError("BuildCli: no XR settings for Standalone in Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
                return;
            }
            savedLoaders = new List<string>();
            foreach (var l in manager.activeLoaders) savedLoaders.Add(AssetDatabase.GetAssetPath(l));
            var loaders = new List<UnityEngine.XR.Management.XRLoader>();
            if (!noXr)
            {
                var loader = LinuxLoader();
                if (loader == null) return;
                loaders.Add(loader);
            }
            if (!manager.TrySetLoaders(loaders))
            {
                Debug.LogError("BuildCli: could not set the Standalone XR loaders for the Linux build");
                return;
            }

            string dir = Path.GetDirectoryName(Path.GetFullPath(output));
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            var options = new BuildPlayerOptions
            {
                scenes = new[] { AndroidXRTarget.Scene }, // the player scene, the same on every platform
                locationPathName = output,
                target = BuildTarget.StandaloneLinux64,
                targetGroup = BuildTargetGroup.Standalone,
                options = development ? BuildOptions.Development : BuildOptions.None,
            };
            Debug.Log("BuildCli: building " + AndroidXRTarget.Scene + " to " + output + (development ? " (development)" : "") +
                      (noXr ? " with no XR loader" : " with " + LinuxLoaderType));
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary s = report.summary;
            Debug.Log("BuildCli: " + s.result + ", " + s.totalTime.TotalSeconds.ToString("0") + " s, " +
                      s.totalErrors + " errors, " + s.totalWarnings + " warnings");
            if (s.result == BuildResult.Succeeded) code = 0;
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
        }
        finally
        {
            if (savedLoaders != null && !RestoreStandaloneLoaders(savedLoaders))
            {
                Debug.LogError("BuildCli: could not restore the Standalone XR loaders; check Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
                code = 1;
            }
            EditorApplication.Exit(code);
        }
    }

    private static UnityEngine.XR.Management.XRManagerSettings StandaloneXRManager()
    {
        var perTarget = UnityEditor.XR.Management.XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Standalone);
        return perTarget != null ? perTarget.Manager : null;
    }

    private static bool RestoreStandaloneLoaders(List<string> paths)
    {
        var manager = StandaloneXRManager();
        if (manager == null) return false;
        var loaders = new List<UnityEngine.XR.Management.XRLoader>();
        foreach (var path in paths)
        {
            var l = AssetDatabase.LoadAssetAtPath<UnityEngine.XR.Management.XRLoader>(path);
            if (l == null)
            {
                Debug.LogError("BuildCli: XR loader asset not found: " + path);
                return false;
            }
            loaders.Add(l);
        }
        if (!manager.TrySetLoaders(loaders)) return false;
        Debug.Log("BuildCli: Standalone XR loaders restored: " + string.Join(", ", paths));
        return true;
    }

    // The provider's loader asset, created on first use. The type is looked up by name, so this file compiles when the
    // rt.xr.openxr-linux package is not in the project (then only -noXR builds work).
    private static UnityEngine.XR.Management.XRLoader LinuxLoader()
    {
        var loader = AssetDatabase.LoadAssetAtPath<UnityEngine.XR.Management.XRLoader>(LinuxLoaderAsset);
        if (loader != null) return loader;
        Type type = null;
        foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            if ((type = asm.GetType(LinuxLoaderType)) != null) break;
        if (type == null)
        {
            Debug.LogError("BuildCli: " + LinuxLoaderType + " not found: add the rt.xr.openxr-linux package, or build with -noXR");
            return null;
        }
        loader = (UnityEngine.XR.Management.XRLoader)ScriptableObject.CreateInstance(type);
        AssetDatabase.CreateAsset(loader, LinuxLoaderAsset);
        AssetDatabase.SaveAssets();
        return loader;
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
