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
    // On a headset with bare hands there is no ray and nothing responds (hands are not supported): the panel says why, once
    public class XrControllerHintTests
    {
        [Test]
        public void NothingIsSaidBeforeTheDelay()
        {
            Assert.IsNull(App.XrControllerHint(0f, alreadyShown: false));
            Assert.IsNull(App.XrControllerHint(App.XrControllerHintDelay - 0.1f, alreadyShown: false));
        }

        [Test]
        public void ThePanelSaysThatHandsAreNotSupportedAfterTheDelay()
        {
            var hint = App.XrControllerHint(App.XrControllerHintDelay, alreadyShown: false);
            Assert.IsNotNull(hint);
            StringAssert.Contains("controller", hint);
            StringAssert.Contains("hands are not supported", hint);
        }

        [Test]
        public void ItIsSaidOnlyOnce()
        {
            Assert.IsNull(App.XrControllerHint(60f, alreadyShown: true));
        }
    }
}
