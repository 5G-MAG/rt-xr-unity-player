/*
 * License: 5G-MAG Public License (v1.0)
 * Author: Jordi J. Gimenez (5G-MAG)
 * Copyright: (C) 2026 5G-MAG Association
 *
 * For full license terms please see the LICENSE file distributed with this
 * program. If this file is missing then the license can be retrieved from
 * https://www.5g-mag.com/license.
 */

using GLTFast.Schema;
using UnityEngine;

namespace rt.xr.unity
{
    /// <summary>
    /// Connects ACTION_MEDIA (ISO/IEC 23090-14:2024, Table 40) to the media players of the scene viewer.
    /// </summary>
    public static class MediaControlBridge
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            GLTFast.MpegMediaControl.Handler = Apply;
        }

        /// <summary>One operation on a media player.</summary>
        public enum Step { Pause, Resume, Play, Stop }

        /// <summary>
        /// The operations that carry out a control on a media in the given state. MEDIA_PLAY on a media that is playing but paused
        /// continues it, and on a media that is playing does nothing: starting the pipeline again would restart the presentation clock
        /// while the pipeline keeps producing frames, and the video would not play. A media that is not playing (not started, or stopped)
        /// is started, and so is a media that has played to its end.
        /// </summary>
        public static Step[] Plan(MediaControl control, bool playing, bool paused, bool finished)
        {
            switch (control)
            {
                case MediaControl.MEDIA_PLAY:
                    if (!playing || finished) return paused ? new[] { Step.Resume, Step.Play } : new[] { Step.Play };
                    return paused ? new[] { Step.Resume } : new Step[0];
                case MediaControl.MEDIA_PAUSE:
                    return new[] { Step.Pause };
                case MediaControl.MEDIA_RESUME:
                    return new[] { Step.Resume };
                case MediaControl.MEDIA_STOP:
                    return new[] { Step.Resume, Step.Stop };
                default:
                    return new Step[0];
            }
        }

        static void Apply(int mediaIndex, MediaControl control)
        {
            var viewer = Object.FindFirstObjectByType<SceneViewer>();
            var players = viewer != null ? viewer.MediaPlayers : null;
            if (players == null || mediaIndex < 0 || mediaIndex >= players.Count || players[mediaIndex] == null)
            {
                Debug.LogWarning("ACTION_MEDIA: no media player for media index " + mediaIndex);
                return;
            }
            var mp = players[mediaIndex];
            foreach (var step in Plan(control, mp.Playing, mp.IsPausedByControl, mp.Finished))
            {
                switch (step)
                {
                    case Step.Pause: mp.PausePlayback(); break;
                    case Step.Resume: mp.ResumePlayback(); break;
                    case Step.Play: mp.Play(); break;
                    case Step.Stop: mp.Stop(); break;
                }
            }
        }
    }
}
