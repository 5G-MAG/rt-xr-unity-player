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

using GLTFast.Schema;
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

        // ACTION_MEDIA (ISO/IEC 23090-14:2024, Table 40) on the media players

        static readonly MediaControlBridge.Step[] None = new MediaControlBridge.Step[0];

        [Test]
        public void PlayStartsMediaThatIsNotPlaying()
        {
            CollectionAssert.AreEqual(new[] { MediaControlBridge.Step.Play },
                MediaControlBridge.Plan(MediaControl.MEDIA_PLAY, playing: false, paused: false, finished: false));
        }

        [Test]
        public void PlayContinuesPausedMediaWithoutStartingThePipelineAgain()
        {
            CollectionAssert.AreEqual(new[] { MediaControlBridge.Step.Resume },
                MediaControlBridge.Plan(MediaControl.MEDIA_PLAY, playing: true, paused: true, finished: false));
        }

        [Test]
        public void PlayOnMediaThatIsPlayingDoesNothing()
        {
            CollectionAssert.AreEqual(None,
                MediaControlBridge.Plan(MediaControl.MEDIA_PLAY, playing: true, paused: false, finished: false));
        }

        [Test]
        public void PlayStartsMediaThatPlayedToItsEnd()
        {
            CollectionAssert.AreEqual(new[] { MediaControlBridge.Step.Play },
                MediaControlBridge.Plan(MediaControl.MEDIA_PLAY, playing: true, paused: false, finished: true));
        }

        [Test]
        public void PlayAfterPauseAndStopResumesThenStarts()
        {
            CollectionAssert.AreEqual(new[] { MediaControlBridge.Step.Resume, MediaControlBridge.Step.Play },
                MediaControlBridge.Plan(MediaControl.MEDIA_PLAY, playing: false, paused: true, finished: false));
        }

        [Test]
        public void PauseResumeAndStopMapToThePlayer()
        {
            CollectionAssert.AreEqual(new[] { MediaControlBridge.Step.Pause },
                MediaControlBridge.Plan(MediaControl.MEDIA_PAUSE, playing: true, paused: false, finished: false));
            CollectionAssert.AreEqual(new[] { MediaControlBridge.Step.Resume },
                MediaControlBridge.Plan(MediaControl.MEDIA_RESUME, playing: true, paused: true, finished: false));
            CollectionAssert.AreEqual(new[] { MediaControlBridge.Step.Resume, MediaControlBridge.Step.Stop },
                MediaControlBridge.Plan(MediaControl.MEDIA_STOP, playing: true, paused: true, finished: false));
        }

        [Test]
        public void PlayPauseWithNoStartingBetweenKeepsOneStart()
        {
            // the A and B buttons of hello_xr: play, pause, play, pause, play. The pipeline is started once.
            bool playing = false, paused = false;
            int starts = 0;
            foreach (var control in new[] { MediaControl.MEDIA_PLAY, MediaControl.MEDIA_PAUSE, MediaControl.MEDIA_PLAY, MediaControl.MEDIA_PAUSE, MediaControl.MEDIA_PLAY })
            {
                foreach (var step in MediaControlBridge.Plan(control, playing, paused, finished: false))
                {
                    if (step == MediaControlBridge.Step.Play) { starts++; playing = true; }
                    else if (step == MediaControlBridge.Step.Pause) paused = true;
                    else if (step == MediaControlBridge.Step.Resume) paused = false;
                }
            }
            Assert.AreEqual(1, starts);
            Assert.IsFalse(paused);
        }
    }
}
