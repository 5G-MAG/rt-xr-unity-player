/*
 * License: 5G-MAG Public License (v1.0)
 * Author: Nils Duval (MotionSpell)
 * Copyright: (C) 2026 MotionSpell
 *
 * For full license terms please see the LICENSE file distributed with this
 * program. If this file is missing then the license can be retrieved from
 * https://www.5g-mag.com/license.
 */

using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.MetaQuestSupport;

// The device the Android build is made for. Phones and the Meta Quest 3 share the Android build target, and so its XR loader
// list: an Android phone uses ARCore, the Quest uses OpenXR with the Meta Quest feature. With both loaders assigned the build
// is an ARCore app, which the Quest opens as a flat window.
//
// The XR Scene Player menu switches the project between the two: it assigns the one loader, enables the Meta Quest feature for
// the Quest, puts the XRScenePlayer scene alone in Scenes In Build and sets the Android package name. Building for Android with both
// loaders, or with none, is refused.
public enum AndroidXRDevice { None, Phone, Quest, Both }

public static class AndroidXRTarget
{
    public const string PackageName = "com.fivegmag.rtxrplayer";
    public const string Scene = "Assets/Scenes/XRScenePlayer.unity";
    private const string ARCoreLoader = "UnityEngine.XR.ARCore.ARCoreLoader";
    private const string OpenXRLoader = "UnityEngine.XR.OpenXR.OpenXRLoader";
    private const string PhoneMenu = "XR Scene Player/Android Phone (ARCore)";
    private const string QuestMenu = "XR Scene Player/Meta Quest 3 (OpenXR)";

    [MenuItem(PhoneMenu, false, 1)]
    private static void SelectPhone() { Apply(AndroidXRDevice.Phone); }

    [MenuItem(PhoneMenu, true)]
    private static bool SelectPhoneValidate()
    {
        Menu.SetChecked(PhoneMenu, Current == AndroidXRDevice.Phone);
        return !EditorApplication.isPlayingOrWillChangePlaymode;
    }

    [MenuItem(QuestMenu, false, 2)]
    private static void SelectQuest() { Apply(AndroidXRDevice.Quest); }

    [MenuItem(QuestMenu, true)]
    private static bool SelectQuestValidate()
    {
        Menu.SetChecked(QuestMenu, Current == AndroidXRDevice.Quest);
        return !EditorApplication.isPlayingOrWillChangePlaymode;
    }

    private static XRManagerSettings AndroidManager
    {
        get
        {
            var general = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Android);
            return general != null ? general.AssignedSettings : null;
        }
    }

    // The device the Android XR loaders are set for.
    public static AndroidXRDevice Current
    {
        get
        {
            var manager = AndroidManager;
            if (manager == null) return AndroidXRDevice.None;
            var types = manager.activeLoaders.Where(l => l != null).Select(l => l.GetType().FullName).ToList();
            bool arcore = types.Contains(ARCoreLoader), openxr = types.Contains(OpenXRLoader);
            if (arcore && openxr) return AndroidXRDevice.Both;
            if (arcore) return AndroidXRDevice.Phone;
            if (openxr) return AndroidXRDevice.Quest;
            return AndroidXRDevice.None;
        }
    }

    // Sets the project up to build for `device` (Phone or Quest). Returns false when the XR loaders could not be set.
    public static bool Apply(AndroidXRDevice device)
    {
        if (device != AndroidXRDevice.Phone && device != AndroidXRDevice.Quest)
        {
            Debug.LogError("AndroidXRTarget: choose the phone or the Quest, not " + device);
            return false;
        }
        bool quest = device == AndroidXRDevice.Quest;
        var manager = AndroidManager;
        if (manager == null)
        {
            Debug.LogError("AndroidXRTarget: no XR settings for the Android build target; open XR Plug-in Management once");
            return false;
        }
        string use = quest ? OpenXRLoader : ARCoreLoader, drop = quest ? ARCoreLoader : OpenXRLoader;
        XRPackageMetadataStore.RemoveLoader(manager, drop, BuildTargetGroup.Android);
        if (!XRPackageMetadataStore.AssignLoader(manager, use, BuildTargetGroup.Android))
        {
            Debug.LogError("AndroidXRTarget: could not assign the XR loader " + use + " to Android");
            return false;
        }
        EditorUtility.SetDirty(manager);

        if (quest) EnableMetaQuestFeature();

        var scenes = EditorBuildSettings.scenes;
        bool listed = false;
        foreach (var s in scenes)
        {
            s.enabled = s.path == Scene;
            listed |= s.enabled;
        }
        if (!listed) scenes = scenes.Append(new EditorBuildSettingsScene(Scene, true)).ToArray();
        EditorBuildSettings.scenes = scenes;

        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageName);

        AssetDatabase.SaveAssets();
        Debug.Log("AndroidXRTarget: Android builds are for the " + (quest ? "Meta Quest 3 (OpenXR)" : "phone (ARCore)") +
                  ", scene " + Scene + ", package " + PackageName);
        return true;
    }

    private static MetaQuestFeature AndroidMetaQuestFeature
    {
        get
        {
            var settings = OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Android);
            return settings != null ? settings.GetFeature<MetaQuestFeature>() : null;
        }
    }

    private static void EnableMetaQuestFeature()
    {
        var feature = AndroidMetaQuestFeature;
        if (feature == null)
        {
            Debug.LogWarning("AndroidXRTarget: the OpenXR Meta Quest feature is missing from the Android OpenXR settings");
            return;
        }
        if (feature.enabled) return;
        feature.enabled = true;
        EditorUtility.SetDirty(feature);
    }

    // Refuses an Android build whose XR loaders are not set for exactly one device.
    private class BuildCheck : IPreprocessBuildWithReport
    {
        public int callbackOrder { get { return -100; } }

        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.Android) return;
            switch (Current)
            {
                case AndroidXRDevice.Both:
                    throw new BuildFailedException("AndroidXRTarget: both ARCore and OpenXR are assigned to Android; choose " +
                                                   "the device in the XR Scene Player menu (the Quest would open the app flat)");
                case AndroidXRDevice.None:
                    throw new BuildFailedException("AndroidXRTarget: no XR loader is assigned to Android; choose the device " +
                                                   "in the XR Scene Player menu");
                case AndroidXRDevice.Quest:
                    var feature = AndroidMetaQuestFeature;
                    if (feature == null || !feature.enabled)
                        throw new BuildFailedException("AndroidXRTarget: the OpenXR Meta Quest feature is off for Android; " +
                                                       "choose Meta Quest 3 in the XR Scene Player menu");
                    break;
            }
            Debug.Log("AndroidXRTarget: building for the " + (Current == AndroidXRDevice.Quest ? "Meta Quest 3 (OpenXR)" : "phone (ARCore)"));
        }
    }
}
