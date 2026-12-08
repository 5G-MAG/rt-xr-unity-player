/*
 * License: 5G-MAG Public License (v1.0)
 * Author: Jordi J. Gimenez (5G-MAG)
 * Copyright: (C) 2026 5G-MAG Association
 *
 * For full license terms please see the LICENSE file distributed with this
 * program. If this file is missing then the license can be retrieved from
 * https://www.5g-mag.com/license.
 */

// EditMode tests of the media controls of the player.

using NUnit.Framework;
using rt.xr.unity.app;

namespace rt.xr.unity.tests
{
    public class MediaControlTests
    {
        [Test]
        public void AutoplayedMediaShowsPause()
        {
            Assert.IsTrue(App.ShowsPause(started: true, stopped: false, playing: true));
        }

        [Test]
        public void MediaNotStartedShowsPlay()
        {
            Assert.IsFalse(App.ShowsPause(started: false, stopped: false, playing: true));
        }

        [Test]
        public void PausedMediaShowsPlay()
        {
            Assert.IsFalse(App.ShowsPause(started: true, stopped: false, playing: false));
        }

        [Test]
        public void StoppedMediaShowsPlay()
        {
            Assert.IsFalse(App.ShowsPause(started: true, stopped: true, playing: true));
        }

        [Test]
        public void ShownContentIsAudible()
        {
            Assert.AreEqual(1f, App.VolumeWhenShown(muted: false));
        }

        [Test]
        public void ShownContentStaysMutedWhenTheUserMutedIt()
        {
            Assert.AreEqual(0f, App.VolumeWhenShown(muted: true));
        }
    }
}
