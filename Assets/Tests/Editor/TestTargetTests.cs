/*
 * License: 5G-MAG Public License (v1.0)
 * Author: Jordi J. Gimenez (5G-MAG)
 * Copyright: (C) 2026 5G-MAG Association
 *
 * For full license terms please see the LICENSE file distributed with this
 * program. If this file is missing then the license can be retrieved from
 * https://www.5g-mag.com/license.
 */

// EditMode tests of the player. Run them in the editor (Window > General > Test Runner > EditMode) or with
// Unity -batchmode -projectPath . -runTests -testPlatform EditMode -testResults results.xml

using System.Collections.Generic;
using NUnit.Framework;
using rt.xr.unity.app;

namespace rt.xr.unity.tests
{
    public class TestTargetTests
    {
        static List<SceneEntry> Entries()
        {
            return new List<SceneEntry>
            {
                new SceneEntry { FileName = "scene.gltf", Uri = "file:///data/TV/scene.gltf" },
                new SceneEntry { FileName = "scene.gltf", Uri = "file:///data/video/scene.gltf" },
                new SceneEntry { FileName = "ar-video-plane-floor.gltf", Uri = "file:///data/ar-video-plane/ar-video-plane-floor.gltf" },
                new SceneEntry { FileName = "ar-video-plane.gltf", Uri = "file:///data/other/ar-video-plane.gltf" },
                new SceneEntry { FileName = "video-plane.gltf", Uri = "file:///data/ar-video-plane/video-plane.gltf" },
            };
        }

        [Test]
        public void FolderTellsEqualNamesApart()
        {
            Assert.AreEqual("file:///data/video/scene.gltf", App.FindTestEntry(Entries(), "video/scene.gltf").Uri);
            Assert.AreEqual("file:///data/TV/scene.gltf", App.FindTestEntry(Entries(), "TV/scene.gltf").Uri);
        }

        [Test]
        public void ExactFileNameWinsOverAContainingName()
        {
            // "video-plane.gltf" is also contained in "ar-video-plane.gltf", which comes first
            Assert.AreEqual("video-plane.gltf", App.FindTestEntry(Entries(), "video-plane.gltf").FileName);
        }

        [Test]
        public void PartOfANameStillMatches()
        {
            Assert.AreEqual("ar-video-plane-floor.gltf", App.FindTestEntry(Entries(), "floor").FileName);
            Assert.IsNull(App.FindTestEntry(Entries(), "nothing-like-this"));
        }
    }
}
