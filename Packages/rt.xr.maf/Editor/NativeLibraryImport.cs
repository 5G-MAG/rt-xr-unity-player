/*
 * License: 5G-MAG Public License (v1.0)
 * Author: Jordi J. Gimenez (5G-MAG)
 * Copyright: (C) 2026 5G-MAG Association
 *
 * For full license terms please see the LICENSE file distributed with this
 * program. If this file is missing then the license can be retrieved from
 * https://www.5g-mag.com/license.
 */

// Import settings of the MAF native libraries, from the folder each library is installed in.
//
// The libraries are built (see README.md) and not kept in git. Unity removes the .meta file of a library that is missing,
// so tracked .meta files left every fresh clone dirty and went stale whenever a library changed its name (FFmpeg versions).
// Instead, the settings are set here each time Unity imports a library:
//   <platform>/<arch>  android/arm64 | osx/arm64 | win/x86_64
// under bin/ (libmaf, libmaf_cs, avpipeline), dependencies/ffmpeg/7.1/ (FFmpeg) or dependencies/libc++/ (libc++_shared).

using System;
using UnityEditor;

namespace maf.Editor
{
    public enum NativeLibraryPlatform { Android, MacOS, Windows }

    public struct NativeLibrarySettings
    {
        public NativeLibraryPlatform Platform;
        /// <summary>CPU as Unity names it in the import settings: ARM64 or x86_64.</summary>
        public string Cpu;
        /// <summary>Load on startup: loaded before the libraries that depend on it.</summary>
        public bool LoadOnStartup;
    }

    public class NativeLibraryImport : AssetPostprocessor
    {
        public const string PackageRoot = "Packages/rt.xr.maf/";

        /// <summary>
        /// The import settings of the library at <paramref name="assetPath"/>, or null when it is not a native library of
        /// this package in a known platform folder.
        /// </summary>
        public static NativeLibrarySettings? For(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath)) return null;
            string p = assetPath.Replace('\\', '/');
            if (!p.StartsWith(PackageRoot, StringComparison.Ordinal)) return null;
            p = p.Substring(PackageRoot.Length);
            string[] parts = p.Split('/');
            if (parts.Length < 4) return null;
            string file = parts[parts.Length - 1];
            string arch = parts[parts.Length - 2];
            string platform = parts[parts.Length - 3];
            bool inBin = parts[0] == "bin" && parts.Length == 4;
            bool inFfmpeg = p.StartsWith("dependencies/ffmpeg/", StringComparison.Ordinal);
            bool inLibcxx = p.StartsWith("dependencies/libc++/", StringComparison.Ordinal);
            if (!inBin && !inFfmpeg && !inLibcxx) return null;

            if (platform == "android" && arch == "arm64" && HasExtension(file, ".so"))
            {
                // Android does not load a library's dependencies from the app's folder by itself: load them all on startup
                return new NativeLibrarySettings { Platform = NativeLibraryPlatform.Android, Cpu = "ARM64", LoadOnStartup = true };
            }
            if (platform == "osx" && arch == "arm64" && HasExtension(file, ".dylib") && !inLibcxx)
            {
                // the install script sets rpaths, so each library finds its dependencies
                return new NativeLibrarySettings { Platform = NativeLibraryPlatform.MacOS, Cpu = "ARM64", LoadOnStartup = false };
            }
            if (platform == "win" && arch == "x86_64" && HasExtension(file, ".dll") && !inLibcxx)
            {
                // Windows does not search the folder of a library for its dependencies: load maf.dll and FFmpeg first
                bool first = inFfmpeg || string.Equals(file, "maf.dll", StringComparison.OrdinalIgnoreCase);
                return new NativeLibrarySettings { Platform = NativeLibraryPlatform.Windows, Cpu = "x86_64", LoadOnStartup = first };
            }
            return null;
        }

        static bool HasExtension(string file, string ext)
        {
            return file.EndsWith(ext, StringComparison.OrdinalIgnoreCase);
        }

        static readonly BuildTarget[] Targets =
        {
            BuildTarget.Android, BuildTarget.StandaloneOSX, BuildTarget.StandaloneWindows, BuildTarget.StandaloneWindows64,
            BuildTarget.StandaloneLinux64, BuildTarget.iOS, BuildTarget.WebGL,
        };

        // Unity calls this after each import, and after each script reload (didDomainReload): a clone whose .meta files Unity
        // wrote with other settings is corrected the first time the project opens with this script.
        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom, bool didDomainReload)
        {
            foreach (var path in imported) Ensure(path);
            if (didDomainReload)
            {
                foreach (var guid in AssetDatabase.FindAssets("", new[] { PackageRoot + "bin", PackageRoot + "dependencies" }))
                {
                    Ensure(AssetDatabase.GUIDToAssetPath(guid));
                }
            }
        }

        /// <summary>Sets the import settings of a library of this package when they differ, and imports it again.</summary>
        public static bool Ensure(string assetPath)
        {
            var s = For(assetPath);
            if (s == null) return false;
            var importer = AssetImporter.GetAtPath(assetPath) as PluginImporter;
            if (importer == null || Matches(importer, s.Value)) return false;
            Apply(importer, s.Value);
            importer.SaveAndReimport();
            return true;
        }

        static BuildTarget? TargetOf(NativeLibraryPlatform p)
        {
            switch (p)
            {
                case NativeLibraryPlatform.Android: return BuildTarget.Android;
                case NativeLibraryPlatform.MacOS: return BuildTarget.StandaloneOSX;
                case NativeLibraryPlatform.Windows: return BuildTarget.StandaloneWindows64;
            }
            return null;
        }

        public static bool Matches(PluginImporter importer, NativeLibrarySettings s)
        {
            if (importer.GetCompatibleWithAnyPlatform() || importer.isPreloaded != s.LoadOnStartup) return false;
            var target = TargetOf(s.Platform);
            foreach (var t in Targets)
            {
                if (importer.GetCompatibleWithPlatform(t) != (t == target)) return false;
            }
            if (importer.GetPlatformData(target.Value, "CPU") != s.Cpu) return false;
            bool editor = s.Platform != NativeLibraryPlatform.Android;
            if (importer.GetCompatibleWithEditor() != editor) return false;
            if (editor && importer.GetEditorData("CPU") != s.Cpu) return false;
            return true;
        }

        public static void Apply(PluginImporter importer, NativeLibrarySettings s)
        {
            importer.SetCompatibleWithAnyPlatform(false);
            foreach (var t in Targets) importer.SetCompatibleWithPlatform(t, false);
            importer.SetCompatibleWithEditor(false);
            switch (s.Platform)
            {
                case NativeLibraryPlatform.Android:
                    importer.SetCompatibleWithPlatform(BuildTarget.Android, true);
                    importer.SetPlatformData(BuildTarget.Android, "CPU", s.Cpu);
                    break;
                case NativeLibraryPlatform.MacOS:
                    importer.SetCompatibleWithEditor(true);
                    importer.SetEditorData("OS", "OSX");
                    importer.SetEditorData("CPU", s.Cpu);
                    importer.SetCompatibleWithPlatform(BuildTarget.StandaloneOSX, true);
                    importer.SetPlatformData(BuildTarget.StandaloneOSX, "CPU", s.Cpu);
                    break;
                case NativeLibraryPlatform.Windows:
                    importer.SetCompatibleWithEditor(true);
                    importer.SetEditorData("OS", "Windows");
                    importer.SetEditorData("CPU", s.Cpu);
                    importer.SetCompatibleWithPlatform(BuildTarget.StandaloneWindows64, true);
                    importer.SetPlatformData(BuildTarget.StandaloneWindows64, "CPU", s.Cpu);
                    break;
            }
            importer.isPreloaded = s.LoadOnStartup;
        }
    }
}
