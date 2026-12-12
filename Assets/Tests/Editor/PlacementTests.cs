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

    // Placing a scene with a controller: the ray meets the floor where the scene goes
    public class XrFloorHitTests
    {
        [Test]
        public void RayPointingDownMeetsTheFloorAhead()
        {
            // the hand at 1 m, pointing forward and down at 45 degrees: the floor is 1 m ahead
            Vector3 point;
            Assert.IsTrue(App.XrFloorHit(new Vector3(0f, 1f, 0f), new Vector3(0f, -1f, 1f), 0f, out point));
            Assert.AreEqual(0f, point.y, 0.0001f);
            Assert.AreEqual(1f, point.z, 0.0001f);
        }

        [Test]
        public void TheFloorIsTheFloorOfTheTrackingSpace()
        {
            Vector3 point;
            Assert.IsTrue(App.XrFloorHit(new Vector3(2f, 1.3f, 2f), Vector3.down, 0.3f, out point));
            Assert.AreEqual(new Vector3(2f, 0.3f, 2f), point);
        }

        [Test]
        public void RayLevelOrUpDoesNotMeetTheFloor()
        {
            Vector3 point;
            Assert.IsFalse(App.XrFloorHit(new Vector3(0f, 1f, 0f), Vector3.forward, 0f, out point));
            Assert.IsFalse(App.XrFloorHit(new Vector3(0f, 1f, 0f), new Vector3(0f, 0.5f, 1f), 0f, out point));
        }

        [Test]
        public void RayPastTheRangeDoesNotPlaceTheScene()
        {
            // pointing almost level: the floor is far off
            Vector3 point;
            Assert.IsFalse(App.XrFloorHit(new Vector3(0f, 1f, 0f), new Vector3(0f, -0.05f, 1f), 0f, out point));
            Assert.IsTrue(App.XrFloorHit(new Vector3(0f, 1f, 0f), new Vector3(0f, -0.2f, 1f), 0f, out point));
        }

        [Test]
        public void HandBelowTheFloorDoesNotMeetIt()
        {
            Vector3 point;
            Assert.IsFalse(App.XrFloorHit(new Vector3(0f, -0.2f, 0f), Vector3.down, 0f, out point));
        }

        [Test]
        public void DirectionNeedNotBeAUnitVector()
        {
            Vector3 point;
            Assert.IsTrue(App.XrFloorHit(new Vector3(0f, 2f, 0f), new Vector3(0f, -10f, 10f), 0f, out point));
            Assert.AreEqual(2f, point.z, 0.0001f);
        }
    }

    // The right stick turns and resizes the scene while it is being placed
    public class XrSceneStepTests
    {
        [Test]
        public void StickAtRestChangesNothing()
        {
            float scale = 1f, yaw = 0f;
            Assert.IsFalse(App.XrSceneStep(new Vector2(0.1f, -0.2f), 1f, ref scale, ref yaw));
            Assert.AreEqual(1f, scale);
            Assert.AreEqual(0f, yaw);
        }

        [Test]
        public void StickRightTurnsTheSceneClockwiseAtFullTilt()
        {
            float scale = 1f, yaw = 0f;
            Assert.IsTrue(App.XrSceneStep(new Vector2(1f, 0f), 0.5f, ref scale, ref yaw));
            Assert.AreEqual(App.XrTurnSpeed * 0.5f, yaw, 0.0001f);
            Assert.AreEqual(1f, scale);
        }

        [Test]
        public void StickLeftTurnsTheOtherWay()
        {
            float scale = 1f, yaw = 0f;
            App.XrSceneStep(new Vector2(-1f, 0f), 0.5f, ref scale, ref yaw);
            Assert.AreEqual(-App.XrTurnSpeed * 0.5f, yaw, 0.0001f);
        }

        [Test]
        public void TurnStaysWithinHalfATurnEitherWay()
        {
            float scale = 1f, yaw = 170f;
            App.XrSceneStep(new Vector2(1f, 0f), 0.5f, ref scale, ref yaw);
            Assert.AreEqual(-145f, yaw, 0.0001f);
        }

        [Test]
        public void StickUpMakesTheSceneLargerAndDownSmaller()
        {
            float scale = 1f, yaw = 0f;
            App.XrSceneStep(new Vector2(0f, 1f), 1f, ref scale, ref yaw);
            Assert.Greater(scale, 1.9f);
            Assert.Less(scale, 2.1f);
            Assert.AreEqual(0f, yaw);
            float down = 1f;
            App.XrSceneStep(new Vector2(0f, -1f), 1f, ref down, ref yaw);
            Assert.Less(down, 0.55f);
        }

        [Test]
        public void SizeStaysWithinTheLimitsOfThePlacement()
        {
            float scale = 19.9f, yaw = 0f;
            App.XrSceneStep(new Vector2(0f, 1f), 10f, ref scale, ref yaw);
            Assert.AreEqual(20f, scale);
            App.XrSceneStep(new Vector2(0f, -1f), 100f, ref scale, ref yaw);
            Assert.AreEqual(0.05f, scale);
        }

        [Test]
        public void TheSpeedOfTheSizeDoesNotDependOnTheFrameRate()
        {
            float one = 1f, many = 1f, yaw = 0f;
            App.XrSceneStep(new Vector2(0f, 1f), 1f, ref one, ref yaw);
            for (int i = 0; i < 72; i++) App.XrSceneStep(new Vector2(0f, 1f), 1f / 72f, ref many, ref yaw);
            Assert.AreEqual(one, many, 0.001f);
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
