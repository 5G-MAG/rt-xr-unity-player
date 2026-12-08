/*
 * License: 5G-MAG Public License (v1.0)
 * Author: Jordi J. Gimenez (5G-MAG)
 * Copyright: (C) 2026 5G-MAG Association
 *
 * For full license terms please see the LICENSE file distributed with this
 * program. If this file is missing then the license can be retrieved from
 * https://www.5g-mag.com/license.
 */

// EditMode tests of the import settings of the MAF native libraries (Packages/rt.xr.maf/Editor/NativeLibraryImport.cs).

using maf.Editor;
using NUnit.Framework;

namespace rt.xr.unity.tests
{
    public class NativeLibraryImportTests
    {
        const string P = "Packages/rt.xr.maf/";

        [TestCase("bin/android/arm64/libmaf.so")]
        [TestCase("bin/android/arm64/libavpipeline.so")]
        [TestCase("dependencies/ffmpeg/7.1/android/arm64/libavcodec.so")]
        [TestCase("dependencies/libc++/android/arm64/libc++_shared.so")]
        public void AndroidLibrariesAreAndroidArm64AndLoadOnStartup(string path)
        {
            var s = NativeLibraryImport.For(P + path);
            Assert.IsTrue(s.HasValue);
            Assert.AreEqual(NativeLibraryPlatform.Android, s.Value.Platform);
            Assert.AreEqual("ARM64", s.Value.Cpu);
            Assert.IsTrue(s.Value.LoadOnStartup);
        }

        [TestCase("bin/osx/arm64/libmaf_cs.dylib")]
        [TestCase("dependencies/ffmpeg/7.1/osx/arm64/libavcodec.61.dylib")]
        public void MacLibrariesAreEditorAndMacArm64(string path)
        {
            var s = NativeLibraryImport.For(P + path);
            Assert.IsTrue(s.HasValue);
            Assert.AreEqual(NativeLibraryPlatform.MacOS, s.Value.Platform);
            Assert.AreEqual("ARM64", s.Value.Cpu);
            Assert.IsFalse(s.Value.LoadOnStartup);
        }

        [TestCase("bin/win/x86_64/maf.dll", true)]
        [TestCase("dependencies/ffmpeg/7.1/win/x86_64/avcodec-61.dll", true)]
        [TestCase("bin/win/x86_64/avpipeline.dll", false)]
        [TestCase("bin/win/x86_64/libmaf_cs.dll", false)]
        public void WindowsLoadsMafAndFfmpegFirst(string path, bool loadOnStartup)
        {
            var s = NativeLibraryImport.For(P + path);
            Assert.IsTrue(s.HasValue);
            Assert.AreEqual(NativeLibraryPlatform.Windows, s.Value.Platform);
            Assert.AreEqual("x86_64", s.Value.Cpu);
            Assert.AreEqual(loadOnStartup, s.Value.LoadOnStartup);
        }

        [TestCase("Packages/rt.xr.maf/Plugins.cs")]
        [TestCase("Packages/rt.xr.maf/dependencies/ffmpeg/7.1/android/arm64/LICENSE")]
        [TestCase("Packages/rt.xr.maf/bin/linux/x86_64/libmaf.so")]
        [TestCase("Packages/rt.xr.maf/bin/osx/arm64/libmaf.so")]
        [TestCase("Packages/other/bin/android/arm64/libmaf.so")]
        [TestCase("Assets/Plugins/Android/libfoo.so")]
        [TestCase("")]
        [TestCase(null)]
        public void OtherFilesAreLeftAlone(string path)
        {
            Assert.IsFalse(NativeLibraryImport.For(path).HasValue);
        }

        [Test]
        public void WindowsPathSeparatorsAreAccepted()
        {
            Assert.IsTrue(NativeLibraryImport.For("Packages\\rt.xr.maf\\bin\\android\\arm64\\libmaf.so").HasValue);
        }
    }
}
