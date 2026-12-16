/*
 * License: 5G-MAG Public License (v1.0)
 * Author: Jordi J. Gimenez (5G-MAG)
 * Copyright: (C) 2026 5G-MAG Association
 *
 * For full license terms please see the LICENSE file distributed with this
 * program. If this file is missing then the license can be retrieved from
 * https://www.5g-mag.com/license.
 */

using NUnit.Framework;
using rt.xr.unity.app;

namespace rt.xr.unity.tests
{
    // The Play/Pause button after Stop: the clock of a media that was just stopped still moved a moment before, and the poll took
    // that for the media playing by itself, so the button went back to Pause (seen on a Meta Quest 3 panel)
    public class MediaStopTests
    {
        [Test]
        public void AStoppedMediaIsNotPlayingAgainBecauseItsClockMovedJustBefore()
        {
            Assert.IsFalse(App.PlayingWhenAdvancing(playing: false, advancing: true, stopped: true, secondsSinceUserToggle: 30f));
        }

        [Test]
        public void APausedMediaWhoseClockAdvancesByItselfPlays()
        {
            // a media that started by itself (autoplay) while the panel still says it is paused
            Assert.IsTrue(App.PlayingWhenAdvancing(playing: false, advancing: true, stopped: false, secondsSinceUserToggle: 30f));
        }

        [Test]
        public void ThePressOfTheUserWinsForAMoment()
        {
            Assert.IsFalse(App.PlayingWhenAdvancing(playing: false, advancing: true, stopped: false, secondsSinceUserToggle: 1f));
        }

        [Test]
        public void APlayingMediaKeepsPlaying()
        {
            Assert.IsTrue(App.PlayingWhenAdvancing(playing: true, advancing: false, stopped: false, secondsSinceUserToggle: 30f));
        }

        [Test]
        public void APausedMediaWithAStillClockStaysPaused()
        {
            Assert.IsFalse(App.PlayingWhenAdvancing(playing: false, advancing: false, stopped: false, secondsSinceUserToggle: 30f));
        }

        [Test]
        public void AfterStopTheButtonShowsPlay()
        {
            Assert.IsFalse(App.ShowsPause(started: true, stopped: true, playing: App.PlayingWhenAdvancing(false, true, true, 30f)));
        }
    }
}
