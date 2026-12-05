using System.Collections;
using System.Text.RegularExpressions;
using Monetizr.SDK.Debug;
using Monetizr.SDK.Prebid;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Monetizr.Tests
{
    /// <summary>
    /// Ad trackers (nurl, burl, imptrackers) come from the ad response, so the SDK cannot trust them. A plain http tracker
    /// makes SendWebRequest throw on a device (Unity 6 refuses http by default, like ATS on iOS; the Editor sends it anyway),
    /// and a malformed one makes the UnityWebRequest constructor throw everywhere.
    /// </summary>
    public class TrackingTests
    {
        [SetUp]
        public void SetUp ()
        {
            TestManager.Begin();
            MonetizrLogger.isEnabled = true;
            TestManager.CreateBareMonetizrInstance();
        }

        [TearDown]
        public void TearDown ()
        {
            TestManager.End();
        }

        [UnityTest]
        public IEnumerator MalformedTracker_IsReportedWithoutAnException ()
        {
            // Before: the exception escaped the tracker's coroutine and Unity logged it as an error.
            LogAssert.Expect(LogType.Warning, new Regex("Tracker failed: Blocked"));

            TrackingUtils.FireTrackers(new[] { "http://[invalid/track" });

            yield return null;
            yield return null;
        }
    }
}
