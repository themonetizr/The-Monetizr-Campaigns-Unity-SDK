using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Monetizr.SDK.Campaigns;
using Monetizr.SDK.Debug;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Monetizr.Tests
{
    /// <summary>
    /// A fallback campaign that gets no ad (no fallback allowed, endpoint unreachable, unusable response) is dropped
    /// quietly. It used to throw a NullReferenceException once the fallback returned null, logged as
    /// "CampaignID: unknown processing failed". Nothing here touches the network.
    /// </summary>
    public class FallbackCampaignTests
    {
        private GameObject _host;
        private CampaignManager _previousInstance;

        [SetUp]
        public void SetUp ()
        {
            TestManager.Begin();
            _previousInstance = CampaignManager.Instance;
            _host = new GameObject("CampaignManager (test)");
        }

        [TearDown]
        public void TearDown ()
        {
            Object.Destroy(_host);
            CampaignManager.Instance = _previousInstance;
            TestManager.End();
        }

        [UnityTest]
        public IEnumerator ProcessCampaigns_DropsAFallbackCampaignWithoutAnAd ()
        {
            // Logged errors fail the test unless expected, so the NullReference log would fail it. TestManager.End restores the logger.
            MonetizrLogger.isEnabled = true;
            LogAssert.Expect(LogType.Error, new Regex("No fallback allowed"));

            CampaignManager manager = _host.AddComponent<CampaignManager>();
            List<ServerCampaign> campaigns = new List<ServerCampaign>
            {
                new ServerCampaign { id = "fallback-without-ad", content = "{\"is_fallback_campaign\": \"true\"}" },
            };

            Task<List<ServerCampaign>> processing = manager.ProcessCampaigns(campaigns);

            float deadline = Time.realtimeSinceStartup + 10f;
            while (!processing.IsCompleted && Time.realtimeSinceStartup < deadline) yield return null;

            Assert.IsTrue(processing.IsCompleted, "Processing did not finish within 10 seconds.");
            Assert.IsFalse(processing.IsFaulted, $"Processing threw: {processing.Exception?.GetBaseException()}");
            Assert.IsEmpty(processing.Result);
        }
    }
}
