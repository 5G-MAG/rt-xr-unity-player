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

using NUnit.Framework;
using rt.xr.unity.app;
using UnityEngine;
using UnityEngine.XR.ARFoundation;

namespace rt.xr.unity.tests
{
    public class FeaturePointTests
    {
        static readonly Vector3 Eyes = new Vector3(0f, 1.1f, 0f);

        [Test]
        public void FloorPointInFrontIsKept()
        {
            Assert.IsTrue(App.IsPlausibleFeaturePoint(new Vector3(0f, 0f, 1.5f), Eyes, false));
        }

        [Test]
        public void PointFarUnderTheFloorIsRejected()
        {
            // seen on a phone: 3.3 m below the floor and 9 m away
            Assert.IsFalse(App.IsPlausibleFeaturePoint(new Vector3(2.18f, -3.32f, -8.77f), Eyes, false));
        }

        [Test]
        public void PointTooFarIsRejected()
        {
            Assert.IsFalse(App.IsPlausibleFeaturePoint(new Vector3(0f, 0f, 7f), Eyes, false));
        }

        [Test]
        public void PointAboveTheEyesIsNoFloor()
        {
            Assert.IsFalse(App.IsPlausibleFeaturePoint(new Vector3(0f, 2.0f, 1f), Eyes, false));
        }

        [Test]
        public void WallPointAtEyeHeightIsKept()
        {
            Assert.IsTrue(App.IsPlausibleFeaturePoint(new Vector3(0f, 1.5f, 2f), Eyes, true));
        }
    }

    public class RaycastManagerTests
    {
        [Test]
        public void RaycastManagerGoesWithThePlaneManager()
        {
            var origin = new GameObject("origin");
            var other = new GameObject("other");
            try
            {
                var pm = origin.AddComponent<ARPlaneManager>();
                var rm = App.AddRaycastManager(pm, other);
                Assert.IsNotNull(rm);
                Assert.AreSame(origin, rm.gameObject, "a raycast manager elsewhere never learns the planes it hits");
                Assert.AreSame(rm, App.AddRaycastManager(pm, other), "a second call keeps the same component");
            }
            finally { Object.DestroyImmediate(origin); Object.DestroyImmediate(other); }
        }

        [Test]
        public void WithoutPlaneManagerTheFallbackHostIsUsed()
        {
            var host = new GameObject("host");
            try
            {
                Assert.AreSame(host, App.AddRaycastManager(null, host).gameObject);
                Assert.IsNull(App.AddRaycastManager(null, null));
            }
            finally { Object.DestroyImmediate(host); }
        }
    }

    // The spot where the floor of the anchors of a scene is placed on a headset: in front of the viewer, on the floor
    public class XrFloorPointTests
    {
        [Test]
        public void SpotIsInFrontOfTheViewerOnTheFloor()
        {
            var spot = App.XrFloorPoint(new Vector3(0f, 1.6f, 0f), Vector3.forward, 0f);
            Assert.AreEqual(new Vector3(0f, 0f, App.XrSceneDistance), spot);
        }

        [Test]
        public void SpotFollowsWhereTheViewerStandsAndLooks()
        {
            // seen on a Meta Quest 3: the viewer at (-0.97, 0.98, 0.67) looking towards -Z, a little down
            var spot = App.XrFloorPoint(new Vector3(-0.97f, 0.98f, 0.67f), new Vector3(0f, -0.2f, -1f), 0f);
            Assert.AreEqual(-0.97f, spot.x, 0.0001f);
            Assert.AreEqual(0f, spot.y);
            Assert.AreEqual(0.67f - App.XrSceneDistance, spot.z, 0.0001f);
        }

        [Test]
        public void SpotIsOnTheFloorOfTheTrackingSpace()
        {
            var spot = App.XrFloorPoint(new Vector3(1f, 2.1f, 1f), new Vector3(1f, 0f, 0f), 0.3f);
            Assert.AreEqual(0.3f, spot.y);
            Assert.AreEqual(1f + App.XrSceneDistance, spot.x, 0.0001f);
        }

        [Test]
        public void LookingStraightUpOrDownPlacesTheSpotAhead()
        {
            Assert.AreEqual(App.XrSceneDistance, App.XrFloorPoint(Vector3.zero, Vector3.up, 0f).z, 0.0001f);
            Assert.AreEqual(App.XrSceneDistance, App.XrFloorPoint(Vector3.zero, Vector3.down, 0f).z, 0.0001f);
        }
    }

    // Restart on the scene panel reopens the scene in the mode it was opened in
    public class RestartModeTests
    {
        [Test]
        public void SceneOpenedOnAHeadsetRestartsOnTheHeadset()
        {
            // a headset has no AR camera, but its scenes are not previews: Restart reopened them as flat previews
            Assert.IsFalse(App.RestartAsPreview(openedAsPreview: false));
        }

        [Test]
        public void PreviewRestartsAsPreview()
        {
            Assert.IsTrue(App.RestartAsPreview(openedAsPreview: true));
        }
    }
}
